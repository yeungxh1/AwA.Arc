---
title: "Site header"
summary: "A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet."
---

<Demo name="Site header" />

## When to use

`SiteHeader` is the top navigation bar for a marketing, product, or documentation site. It pairs the brand mark and primary/secondary CTAs with three desktop layouts (`Mega`, `Simple`, `Centered`), a scroll-hysteresis solid background transition, spring-gliding hover and active indicators, spring-height mega menu panels with a `16:10` feature card, and a collapsible mobile sheet.

- **A multi-product marketing site**: Use `SiteHeaderVariant.Mega` so items with child `Links` open a two-column panel beside an optional `SiteHeaderFeature` facade card while flat items act as direct destinations.
- **A documentation or guide portal**: Use `SiteHeaderVariant.Simple` for flat top-level links with a gliding hover pill and a bottom accent underline on the active section.
- **A minimal site with centered pill navigation**: Use `SiteHeaderVariant.Centered` for a balanced three-column grid with a raised capsule indicator around the current item.
- **A narrow viewport or sidebar host**: Automatically folds below `CollapseBelow` (`760 px` by default), or force it at any width with `CompactLayout = true`, replacing the desktop link row and secondary action with a `40 × 40` menu toggle and floating accordion sheet.

## When not to use

- **Navigation inside an application workspace**: Use [Sidebar](/arc/sidebar) or [Tabs](/arc/tabs) when switching between views or tools inside an app.
- **A page title bar with breadcrumbs and local filters**: Use [Page header](/arc/page-header).
- **A single command or account menu**: Use [Dropdown menu](/arc/dropdown-menu).

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and register Arc theme tokens and marketing block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<SiteHeader Variant="SiteHeaderVariant.Mega"
            BrandName="Arc"
            InitialCurrent="product"
            PrimaryActionLabel="Get Arc"
            SecondaryActionLabel="Sign in"
            OnNavigate="@HandleHeaderNavigate"
            OnCurrentChange="@HandleSectionChanged" />
```

### Imperative C# usage

```csharp
var header = new SiteHeader
{
    Variant = SiteHeaderVariant.Mega,
    BrandName = "Studio",
    Items =
    [
        new SiteHeaderItem(
            "guides",
            "Guides",
            Links:
            [
                new SiteHeaderLink("Quick start", "Install and theme in five minutes", ArcIcons.BookOpen, "/guides/start"),
                new SiteHeaderLink("Motion", "Springs, curves, and reduced motion", ArcIcons.Sparkles, "/guides/motion"),
            ],
            Feature: new SiteHeaderFeature("What's new in 2.4", "Headers, footers, and hero sections.", "/changelog")),
        new SiteHeaderItem("pricing", "Pricing", "/pricing"),
    ],
    OnNavigate = e => Navigate(e.Href ?? e.Label, e.Kind),
};
```

## Examples

### Simple · Custom brand & links

`SiteHeaderVariant.Simple` renders flat top-level links without mega-menu chevrons, using a gliding hover pill and a bottom accent line beneath the `InitialCurrent` link.

<Demo name="Simple · Custom brand & links" />

### Events

Attach `OnNavigate` to receive `SiteHeaderNavigateEventArgs` (`Label`, `Href`, `Section`, and `SiteHeaderNavigationKind`) whenever a user clicks the brand button, a top-level item, a mega-panel link, the feature card, or either CTA button.

<Demo name="Events" />

### Narrow container

Containers narrower than `CollapseBelow` (`760 px` by default) automatically switch to the mobile layout, or you can force it with `CompactLayout = true`: top-level items collapse behind a `40 × 40` menu toggle (`aria-label="Open menu"` / `"Close menu"`) that reveals an accordion sheet with expandable link groups and equal-width action buttons.

<Demo name="Narrow container" />

## Anatomy and states

### Variants (`SiteHeaderVariant`)

| `SiteHeaderVariant` | Navigation bar appearance |
| --- | --- |
| `Mega` | Left brand, navigation items with chevron triggers that open floating spring-height mega panels and an optional feature card, plus right-aligned actions. |
| `Simple` | Left brand, flat navigation links with a gliding hover pill and a `2 px` bottom accent underline on the active link, plus right-aligned actions. |
| `Centered` | Three-column grid placing links inside a pill capsule in the center with a raised active pill indicator. |

### Scroll hysteresis (`IsSticky`, `Scroller`, and `UpdateScrollOffset`)

When `IsSticky` is `true`, the header sticks to the top (`sticky top-0`) and automatically follows the nearest ancestor scroll container (or an explicit `Scroller`), and you can also call `UpdateScrollOffset(scrollY)` directly:

- Transitions to solid (`IsScrolled == true`, showing `bg-background`, bottom border, and optional `shadow-resting`) when `scrollY > ScrollThreshold` (`8.0` by default).
- Returns to transparent only when `scrollY <= ScrollThreshold * 0.5`, preventing border flicker near the threshold. The bar also stays solid while a mega panel or the mobile sheet is open.

### Mega panel hover intent & programmatic control

- Hovering a trigger with `Links` opens its floating panel after `70 ms` without pushing page content down; moving across adjacent triggers cross-fades immediately with a `36 px` directional slide and reverses cleanly if you move back mid-flight.
- Leaving the header schedules panel closure after `180 ms`; clicking a trigger toggles its panel immediately, and pressing outside or hitting `Escape` closes it.
- Use `OpenPanel(value)`, `ClosePanel()`, `ToggleMenu()`, `CloseMenu()`, and `SetCurrent(value)` for programmatic control, or inspect `Current`, `OpenItemValue`, `IsMenuOpen`, and `IsScrolled`.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root (`data-slot="arc-block-site-header"`), and `Rest` forwards unmatched attributes to the rendered root element.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Hover & active indicators**: The hover pill tracks pointer movement on `SiteMotion.Glide` (`Snappy` alpha fade) while the active underline or centered pill glides smoothly on `SiteMotion.Morph`.
- **Mega panel springs**: Opening, switching, and closing panels animate height via `SiteMotion.Grow` and `SiteMotion.Shrink`, with directional `36 px` horizontal face slide (`SiteMotion.Slide`) and subtle hover zoom (`scale(1.03)`) on the feature facade card.
- **Reduced / Off motion**: Under `Reduced` or `Off`, hover/active indicators, panels, and the mobile sheet snap without spatial spring interpolation.

## Accessibility and keyboard

- **ARIA attributes**: Mega-panel triggers set `aria-expanded` (`"true"` / `"false"`), the active navigation item sets `aria-current="page"`, and the mobile menu button toggles `aria-label` between `"Open menu"` and `"Close menu"` alongside `aria-expanded`.
- **Native button controls**: All brand, navigation, panel, feature, and action triggers render as `<button type="button">` elements for reliable keyboard focus and activation.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus through the brand button, navigation triggers, action buttons, and (when open) mega-panel links or mobile sheet rows. |
| `ArrowLeft` / `ArrowRight` | Moves focus across top-level triggers; if a mega panel is open, switches to the matching panel or closes it. |
| `ArrowDown` / `ArrowUp` / `Home` / `End` | `ArrowDown` on a trigger opens its panel and focuses the first link; inside a panel, navigates links and `ArrowUp` from the first link closes and restores focus. |
| `Enter` / `Space` | Activates the focused link or action, toggles a mega panel, or expands/collapses a group in the mobile sheet. |
| `Escape` | Closes the open mega panel or mobile menu sheet and restores focus to its trigger. |

## API reference

Public properties, methods, and callbacks on `SiteHeader`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Variant` | `SiteHeaderVariant` | `Mega` | Desktop header layout: `Mega`, `Simple`, or `Centered`. |
| `BrandName` | `string` | `"Arc"` | Brand name rendered beside the `22 × 22` Arc arch mark. |
| `BrandHref` | `string?` | `null` | Optional URI passed in `SiteHeaderNavigateEventArgs` when clicking the brand button. |
| `Items` | `IReadOnlyList<SiteHeaderItem>?` | `null` | Top-level navigation items; defaults to `DefaultItems` (`Product`, `Resources`, `Pricing`, `Customers`). |
| `InitialCurrent` | `string?` | `null` | Initial `Current` item `Value` applied on mount (defaults to `"product"` internally when `null`). |
| `PrimaryActionLabel` | `string` | `"Get Arc"` | Label for the primary right-hand CTA button. |
| `PrimaryActionHref` | `string?` | `null` | Optional destination URI for the primary CTA. |
| `IsPrimaryActionVisible` | `bool` | `true` | Controls visibility of the primary CTA button. |
| `SecondaryActionLabel` | `string` | `"Sign in"` | Label for the secondary action button (hidden on narrow wide-bar view, shown in sheet). |
| `SecondaryActionHref` | `string?` | `null` | Optional destination URI for the secondary action. |
| `IsSecondaryActionVisible` | `bool` | `true` | Controls visibility of the secondary action button. |
| `IsSticky` | `bool` | `true` | Sticks the bar to the top (`sticky top-0`) and automatically follows the enclosing scroll container. |
| `Scroller` | `ScrollController?` | `null` | Explicit `ScrollController` to follow when the scroll container is not an ancestor of the header. |
| `ScrollThreshold` | `double` | `8.0` | Scroll offset in pixels above which `IsScrolled` becomes `true` (with `0.5×` hysteresis). |
| `CompactLayout` | `bool` | `false` | Forces the mobile menu toggle and accordion sheet regardless of container width. |
| `CollapseBelow` | `double` | `760.0` | Container width below which navigation automatically folds into the mobile sheet (`0` disables). |
| `ShowShadowWhenSolid` | `bool` | `true` | Adds `shadow-resting` when the header transitions to its solid background state. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-component override for `ArcThemeManager.MotionLevel`. |
| `PrimaryCta` | `string?` | `null` | Legacy alias overriding `PrimaryActionLabel` when non-null. |
| `OnNavigate` | `Action<SiteHeaderNavigateEventArgs>?` | `null` | Invoked when the brand, a nav item, a panel link, a feature card, or an action button is clicked. |
| `OnCurrentChange` | `Action<string?>?` | `null` | Invoked when `Current` changes via `SetCurrent()` or destination selection. |
| `OnReady` | `Action<SiteHeader>?` | `null` | Invoked once after mount when the header is ready for calls like `UpdateScrollOffset()`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Current` | `string?` | `"product"` | Read-only active item `Value`. |
| `OpenItemValue` | `string?` | `null` | Read-only `Value` of the item whose mega panel is currently open. |
| `IsMenuOpen` | `bool` | `false` | Read-only flag indicating whether the `CompactLayout` mobile sheet is open. |
| `IsScrolled` | `bool` | `false` | Read-only flag reflecting solid scrolled header state. |

Methods on `SiteHeader`: `UpdateScrollOffset(double scrollY)`, `SetCurrent(string? value)`, `OpenPanel(string value)`, `ClosePanel()`, `ToggleMenu()`, `CloseMenu()`, `CreateExampleItems(bool includeFacade = true)`.

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Enables spring-gliding hover/active indicators, panel height springs, and horizontal face slides. |
| `Reduced` | `1` | Jumps hover, active, panel, and mobile sheet transitions immediately without spring motion. |
| `Off` | `2` | Disables all motion timers and applies layout changes instantaneously. |

### `SiteHeaderFeature` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Headline rendered below the preview artwork inside the feature card. |
| `Description` | `string` | `—` | Short summary line inside the mega-panel feature card. |
| `Href` | `string?` | `null` | Optional destination URI passed to `OnNavigate`. |
| `ShowFacadeArtwork` | `bool` | `true` | Renders the `16:10` procedural `SiteArtwork.PaintFacade` preview when `true`. |

### `SiteHeaderItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Value` | `string` | `—` | Stable key used for `Current`, `OpenItemValue`, and `Section`. |
| `Label` | `string` | `—` | Visible text label displayed on the top-level navigation item. |
| `Href` | `string?` | `null` | Optional direct URI used when the item does not open a mega panel. |
| `Links` | `IReadOnlyList<SiteHeaderLink>?` | `null` | Child links rendered in the `Mega` panel and `CompactLayout` accordion group. |
| `Feature` | `SiteHeaderFeature?` | `null` | Optional right-hand feature card rendered inside the `Mega` panel. |

### `SiteHeaderLink` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Destination title rendered inside the panel grid and mobile sheet. |
| `Description` | `string` | `—` | One-line summary displayed beneath `Label` inside the mega panel. |
| `Icon` | `SvgDocument?` | `null` | Optional SVG glyph; defaults to `ArcIcons.Sparkles` when `null`. |
| `Href` | `string?` | `null` | Optional destination URI forwarded in `SiteHeaderNavigateEventArgs`. |

### `SiteHeaderNavigateEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Display text of the clicked brand, link, feature card, or action button. |
| `Href` | `string?` | `null` | Optional URI associated with the activated destination. |
| `Section` | `string?` | `null` | Parent `SiteHeaderItem.Value` for items, panel links, and feature cards; `null` for brand/actions. |
| `Kind` | `SiteHeaderNavigationKind` | `—` | Classification of the clicked target (`Item`, `PanelLink`, `Feature`, `Brand`, `PrimaryAction`, or `SecondaryAction`). |

### `SiteHeaderNavigationKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Item` | `0` | Top-level flat navigation item without an open mega panel. |
| `PanelLink` | `1` | Child destination link inside a mega panel or mobile sheet group. |
| `Feature` | `2` | Featured highlight card on the right side of a mega panel. |
| `Brand` | `3` | Brand mark and name button on the left side of the header. |
| `PrimaryAction` | `4` | Primary right-side call-to-action button. |
| `SecondaryAction` | `5` | Secondary action button (e.g. `"Sign in"`). |

### `SiteHeaderVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Mega` | `0` | Left brand, nav items with spring-height mega panels and gliding hover/active indicators, right actions. |
| `Simple` | `1` | Left brand, flat navigation links with gliding hover pill and active underline, right actions. |
| `Centered` | `2` | Three-column grid with centered pill navigation container and morphing active pill. |

## Related

- [Site footer](/arc/site-footer): A website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark.
- [CTA section](/arc/cta-section): A call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner.
- [Newsletter signup](/arc/newsletter-signup): An email signup framed by a stack of past issues; subscribing drops the next issue, addressed to you, onto the front.
- [Footer marquee](/arc/footer-marquee): A footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/SiteHeader.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
