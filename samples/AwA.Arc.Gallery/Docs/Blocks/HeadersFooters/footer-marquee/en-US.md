---
title: "Footer marquee"
summary: "A footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover."
---

<Demo name="Footer marquee" />

## When to use

`FooterMarquee` closes a marketing or studio site with structured multi-column navigation above a full-bleed kinetic wordmark band. The oversized wordmark drifts continuously across a zero-allocation `DrawingSurface`, accelerates and skews smoothly when you pass vertical scroll deltas, slows to a crawl on pointer hover, and supports 1:1 horizontal drag scrubbing with momentum fling. A utility bar sits above the strip with copyright, legal links, a Pause/Resume toggle, and a Back to top button.

- **A flagship landing page or design studio site** that wants an unmistakable typographic sign-off.
- **A product website** pairing four-column navigation, badge highlights (`New`, `Hiring`), and a live headquarters time-zone clock (`Zurich · HH:mm`) with a kinetic brand strip.
- **Pages inside a scroll container** where `ApplyScrollDelta(deltaY)` or wheel events over the strip energize the wordmark speed and lean angle.

## When not to use

- **A footer with an inline newsletter form or minimal two-row layout**: Use [Site footer](/arc/site-footer), which provides `Columns`, `Minimal`, and fading `Logo` arch variants.
- **A closing conversion band above the footer**: Place [CTA section](/arc/cta-section) directly above the footer and keep the footer dedicated to navigation and brand identity.
- **A customer or partner logo strip**: Use [Logo marquee](/arc/logo-marquee) when you want a scrolling band of marks rather than a full site footer.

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

<FooterMarquee Wordmark="Northwind"
               Tagline="Operations software for teams that move physical things."
               Company="Northwind Labs"
               Location="@(new FooterMarqueeLocation("Zurich", "Europe/Zurich"))"
               BaseSpeed="68"
               HoverSpeedFactor="0.18"
               OnNavigate="@HandleFooterNavigate"
               OnBackToTop="@ScrollPageToTop" />
```

### Imperative C# usage

```csharp
var footer = new FooterMarquee
{
    Wordmark = "SOLSTICE",
    Tagline = "Design systems and runtime tools for calm desktop applications.",
    Company = "Solstice Systems",
    Location = new FooterMarqueeLocation("Tokyo", "Asia/Tokyo"),
    SeparatorText = " · ",
    BaseSpeed = 54,
    MaxSkewDegrees = 10,
    Columns =
    [
        new FooterMarqueeColumn("Platform",
        [
            new FooterMarqueeLink("Components", "/components"),
            new FooterMarqueeLink("Tokens", "/tokens", Badge: "New"),
        ]),
        new FooterMarqueeColumn("Studio",
        [
            new FooterMarqueeLink("Careers", "/careers", Badge: "Hiring"),
            new FooterMarqueeLink("Status", "https://status.solstice.example", IsExternal: true),
        ]),
    ],
    OnNavigate = e => Navigate(e.Link.Href, e.Section),
    OnBackToTop = () => ScrollToTop(),
};
```

## Examples

### Custom brand · Solstice (Tokyo)

Customize `Wordmark`, `Tagline`, `Company`, live `Location` clock (`Asia/Tokyo`), custom `SeparatorText`, `BaseSpeed`, and hide the Back to top control with `IsBackToTopVisible = false`.

<Demo name="Custom brand · Solstice (Tokyo)" />

### Reduced motion

When `MotionLevel` (or `ArcThemeManager.MotionLevel`) is `Reduced` or `Off`, the marquee settles into a single centered upright wordmark with zero idle animation timers and hides the `Pause` button.

<Demo name="Reduced motion" />

### Narrow container

Container queries adapt the layout automatically below `860 px` and `560 px`, or set `CompactLayout = true` to force narrow stacking: the brand intro stacks above a two-column link grid, the legal and utility row stacks vertically, and the marquee strip narrows from `172 px` to `108 px`.

<Demo name="Narrow container" />

## Anatomy and states

### Anatomy

1. **Brand intro**: Concave 4-point editorial star glyph, `Wordmark`, optional `Tagline`, and live headquarters time (`City · HH:mm` via `TimeZoneInfo`) paired with a green status dot when `Location` is non-null.
2. **Navigation grid**: Renders `Columns` (`DefaultColumns` provides 4 columns—Product, Solutions, Resources, Company—with optional `Badge` pills and outward external arrows).
3. **Legal and utility bar**: Renders `© {Year} {Company}`, `LegalLinks` (`DefaultLegalLinks` provides Privacy, Terms, Security, Cookies), the `Pause` / `Resume` button (when `Animates` is true), and the `Back to top` button (when `IsBackToTopVisible` is true).
4. **Kinetic wordmark strip**: Full-bleed `DrawingSurface` with cached `TextLayout` instances (`0 B/frame` during 60–120 Hz paint), rotating concave 4-point star separators (`0.008 rad/px`) or custom typographic `SeparatorText`, pointer drag/fling, wheel scroll coupling, and velocity-coupled horizontal skew.

### Kinetic motion and programmatic control

- `BaseSpeed` (`68.0` px/s by default) controls resting cruise velocity; `HoverSpeedFactor` (`0.18` by default) slows the strip smoothly when hovered.
- `ScrollBoost` (`1.8` by default) scales wheel scroll and `ApplyScrollDelta(deltaY)` impulses into spring-tracked velocity and horizontal skew clamped to `±MaxSkewDegrees` (`12°` by default).
- `IsDraggable` (`true` by default) enables 1:1 horizontal pointer scrubbing and momentum fling (up to `3600 px/s`, decaying with `τ = 0.55 s`).
- `TogglePause()` switches `IsPaused` between `false` (`Pause`) and `true` (`Resume`).

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root (`data-slot="arc-block-footer-marquee"`), and `Rest` forwards unmatched attributes to the rendered root element.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Continuous wordmark strip**: Cruises on the `Root.Clock` frame schedule, automatically couples to the enclosing scroll container, and stops completely while scrolled out of view; translation, dynamic horizontal skew (`k = 220, c = 26`), spring-coupled scroll velocity (`k = 180, c = 26`), hover slowdown (`τ = 0.16s` enter / `0.22s` exit), and rotating star separators (`0.008 rad/px`) run on compositor slots with zero layout or repaint while moving.
- **Reduced / Off motion**: Stops the animation loop (`IsAnimationLoopActive == false`), hides the Pause toggle, and draws a single centered upright wordmark fitted to the container width.

## Accessibility and keyboard

- **Semantic controls**: All column links, legal links, the Pause/Resume toggle, and the Back to top action render as native `<button type="button">` elements with clear text labels and focus states.
- **High-contrast tokens**: Uses `--arc-foreground`, `--arc-secondary`, and `--arc-muted` OKLCH tokens across Light and Dark appearances; `tabular-nums` prevents layout jitter in the live headquarters clock.
- **Custom attribute forwarding**: Use `Rest` to attach `aria-label` or `role="contentinfo"` landmark metadata at the root container if needed.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus sequentially through column links, legal links, the Pause/Resume toggle, and the Back to top button. |
| `Enter` / `Space` | Activates the focused navigation link, toggles marquee playback, or triggers `OnBackToTop`. |

## API reference

Public properties, methods, and callbacks on `FooterMarquee`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Wordmark` | `string` | `"Northwind"` | Oversized wordmark displayed in the brand intro and repeated across the kinetic marquee strip. |
| `Tagline` | `string?` | `"Operations software for teams that move physical things."` | Short description shown beneath the brand mark in the intro column. |
| `Company` | `string` | `"Northwind Labs"` | Legal entity name rendered in the copyright line (`© {Year} {Company}`). |
| `Year` | `int?` | `null` | Optional copyright year override; defaults to `DateTime.Now.Year` when `null`. |
| `Location` | `FooterMarqueeLocation?` | `DefaultLocation` (`Zurich`, `Europe/Zurich`) | Headquarters city and IANA/system time zone ID used for the live clock; set `null` to hide. |
| `Columns` | `IReadOnlyList<FooterMarqueeColumn>?` | `null` | Navigation link columns; falls back to `DefaultColumns` (4 columns) when `null` or empty. |
| `LegalLinks` | `IReadOnlyList<FooterMarqueeLink>?` | `null` | Legal links beside the copyright line; falls back to `DefaultLegalLinks` when `null` or empty. |
| `SeparatorText` | `string?` | `"✦"` | Separator between repeated wordmarks; `"✦"` renders a rotating 4-point star vector path. |
| `BaseSpeed` | `double` | `68.0` | Resting marquee cruise speed in pixels per second. |
| `HoverSpeedFactor` | `double` | `0.18` | Speed multiplier smoothly applied while a pointer hovers over the marquee strip. |
| `MaxSkewDegrees` | `double` | `12.0` | Maximum velocity-coupled horizontal skew angle in degrees. |
| `ScrollBoost` | `double` | `1.8` | Gain applied to wheel and `ApplyScrollDelta(deltaY)` scroll impulses (`0` disables scroll coupling). |
| `IsDraggable` | `bool` | `true` | Enables 1:1 horizontal pointer drag scrubbing and momentum fling on the strip. |
| `IsBackToTopVisible` | `bool` | `true` | Controls visibility of the `Back to top` utility button. |
| `ShowTopBorder` | `bool` | `true` | Renders a top border along the footer root container. |
| `CompactLayout` | `bool` | `false` | Stacks the brand intro above a 2-column link grid and reduces marquee height from `172 px` to `108 px`. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-component override for `ArcThemeManager.MotionLevel`. |
| `OnNavigate` | `Action<FooterMarqueeNavigateEventArgs>?` | `null` | Invoked when any column or legal link is clicked. |
| `OnBackToTop` | `Action?` | `null` | Invoked when the `Back to top` button is clicked. |
| `OnReady` | `Action<FooterMarquee>?` | `null` | Invoked once after mount when the footer is ready. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsPaused` | `bool` | `false` | Read-only property indicating whether marquee cruise motion is paused. |

Methods on `FooterMarquee`: `TogglePause()`, `ApplyScrollDelta(double deltaY)`.

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Enables continuous marquee drift, scroll boost, skew springs, hover slowdown, and drag fling. |
| `Reduced` | `1` | Renders a single static centered wordmark with zero animation timers and hides the Pause button. |
| `Off` | `2` | Same static centered rendering with all motion timers disabled. |

### `FooterMarqueeColumn` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Column heading displayed above its vertical stack of links. |
| `Links` | `IReadOnlyList<FooterMarqueeLink>` | `—` | Ordered list of navigation links rendered in the column. |

### `FooterMarqueeLink` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Visible text label for the link button. |
| `Href` | `string?` | `null` | Optional destination URI carried in `FooterMarqueeNavigateEventArgs`. |
| `Badge` | `string?` | `null` | Optional inline pill badge (such as `"New"` or `"Hiring"`) displayed beside the label. |
| `IsExternal` | `bool` | `false` | Appends an outward diagonal arrow icon when `true`. |

### `FooterMarqueeLocation` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `City` | `string` | `—` | Headquarters city name displayed before the live clock (e.g. `"Zurich"`). |
| `TimeZoneId` | `string` | `—` | System or IANA time zone ID passed to `TimeZoneInfo.FindSystemTimeZoneById`. |

### `FooterMarqueeNavigateEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Link` | `FooterMarqueeLink` | `—` | The `FooterMarqueeLink` record that was clicked. |
| `Section` | `string` | `—` | Column title for column links, or `"Legal"` for legal bar links. |

## Related

- [Site header](/arc/site-header): A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.
- [Site footer](/arc/site-footer): A website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark.
- [CTA section](/arc/cta-section): A call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner.
- [Newsletter signup](/arc/newsletter-signup): An email signup framed by a stack of past issues; subscribing drops the next issue, addressed to you, onto the front.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/FooterMarquee.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
