---
title: "Site footer"
summary: "A website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark."
---

<Demo name="Site footer" />

## When to use

`SiteFooter` closes a marketing, product, or documentation site with structured link columns, legal links, a live system-status badge with halo ring, social links, and an optional inline newsletter signup—available across three distinct layouts (`Columns`, `Minimal`, and `Logo`).

- **A product website with release notes signup**: `SiteFooterVariant.Columns` pairs your brand mark, tagline, and an inline validated email signup beside three navigation columns and a legal/status bar.
- **A documentation or help center footer**: `SiteFooterVariant.Minimal` condenses navigation into one quiet row of links above a compact copyright, tagline, status, and social row.
- **A flagship landing page ending with the brand**: `SiteFooterVariant.Logo` omits the newsletter form and finishes with an oversized, bottom-cropped (`64/30`), vertically fading Arc arch mark rendered on a `DrawingSurface` that rises smoothly when scrolled into view.

## When not to use

- **A closing conversion band above the footer**: Place [CTA section](/arc/cta-section) above the footer so the footer remains focused on navigation and legal links.
- **A full editorial newsletter pitch with past issues**: Use [Newsletter signup](/arc/newsletter-signup) when the email form and stacked issue preview are the centerpiece of the section.
- **An oversized kinetic wordmark marquee**: Use [Footer marquee](/arc/footer-marquee) when you want a continuous scroll- and drag-coupled wordmark strip at the bottom of the page.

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

<SiteFooter Variant="SiteFooterVariant.Columns"
            BrandName="Northwind"
            BrandHref="https://northwind.example"
            Tagline="Dispatch and routing infrastructure built for real-world fleets."
            StatusLabel="All systems normal"
            StatusTone="SiteStatusTone.Success"
            OnNavigate="@HandleFooterNavigate"
            OnSubscribed="@HandleSubscribed" />
```

### Imperative C# usage

```csharp
var footer = new SiteFooter
{
    Variant = SiteFooterVariant.Logo,
    BrandName = "Arc",
    Tagline = "Interface components that move with intent.",
    Columns =
    [
        new SiteFooterColumn("Platform", [new("Components"), new("Blocks"), new("Pricing")]),
        new SiteFooterColumn("Resources", [new("Docs"), new("Changelog"), new("Status", IsExternal: true)]),
    ],
    OnNavigate = e => Router.Open(e.Link.Href ?? e.Link.Label, e.Kind),
};
```

## Examples

### Custom brand & status

Customize `BrandName`, `Tagline`, `Columns`, `LegalLinks`, `SocialLinks`, and `StatusTone` (`Success`, `Warning`, or `Danger`), or hide the inline signup with `IsNewsletterVisible = false`.

<Demo name="Custom brand & status" />

### Subscribe handler (fail then succeed)

Attach `SubscribeAsync` to connect the inline newsletter form to your API. Throwing an exception returns the form to idle with an error message while keeping the typed email intact; returning normally transitions to the confirmed state and triggers `OnSubscribed`.

<Demo name="Subscribe handler (fail then succeed)" />

### Narrow container

Container queries adapt the layout automatically below `760 px` and `520 px`, or set `CompactLayout = true` to force narrow stacking: the brand intro stacks above a two-column link grid, the newsletter pill expands to full width, and the copyright, legal, status, and social bar stacks vertically.

<Demo name="Narrow container" />

## Anatomy and states

### Variants (`SiteFooterVariant`)

| `SiteFooterVariant` | Structure |
| --- | --- |
| `Columns` | Brand intro (`ArcMarkSvg` + `BrandName` + `Tagline` + inline newsletter), 3-column link grid, and bottom legal/status/social bar. |
| `Minimal` | Compact two-row bar: brand + single flat link row (`Links`, or auto-picked links from `Columns` and `LegalLinks`), followed by copyright + tagline + status + social links. |
| `Logo` | Same top grid and legal bar as `Columns` (without the newsletter form), closing with an oversized `64/30` bottom-cropped fading Arc arch mark. |

### Navigation events (`OnNavigate`)

Every interactive target—brand button, column link, legal link, social link, and status badge—invokes `OnNavigate` with a `SiteFooterNavigateEventArgs` carrying the `SiteFooterLink` and its `SiteFooterNavigationKind` (`Brand`, `Column`, `Legal`, `Social`, or `Status`). External links (`IsExternal = true`) append an outward diagonal arrow icon (`ArrowUpRightSvg`).

### Inline newsletter validation

- Empty submission shows `"Enter your email address"`; malformed addresses show `"That email doesn't look right"`.
- Once the form has been submitted (`_touched`), validation re-runs on every keystroke; before the first submit attempt, typing clears any error message.
- When `SubscribeAsync` is `null`, submitting runs a `900 ms` simulated delay and confirms with `"Check {email} to confirm"`.

### Status indicator (`StatusTone`)

Renders a `7 px` semantic dot inside a `13 px` translucent halo ring (`bg-success`, `bg-warning`, or `bg-danger`) beside `StatusLabel`. Set `IsStatusVisible = false` to omit the badge.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root (`data-slot="arc-block-site-footer"`), and `Rest` forwards unmatched attributes to the rendered root element.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Logo arch reveal**: In `SiteFooterVariant.Logo`, once at least `30%` of the arch enters view, it animates on compositor slots over `900 ms` using `SiteEase.Enter`, fading opacity from `0` to `1` while rising `40 px` into place.
- **CSS transitions**: Link colors, button backgrounds, and input border tones transition smoothly on hover, focus, and validation states.
- **Reduced / Off motion**: When `MotionLevel` or `ArcThemeManager.MotionLevel` is below `Full`, the `Logo` arch paints immediately at full opacity and resting offset with no frame loop.

## Accessibility and keyboard

- **Native interactive buttons**: Brand button, column/legal/social links, status badge, and newsletter submit all render as `<button type="button">` elements so keyboard activation works consistently.
- **Input semantics**: The inline email `Input` uses `InputType = "email"`, submits on `Enter`, and sets `ReadOnly = true` while `Sending` or `Done`.
- **Landmark extensibility**: Forward `role="contentinfo"` or a custom `aria-label` via `Rest` if your page layout wraps multiple footer regions.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across the brand button, newsletter input, subscribe button, column links, legal links, status badge, and social links. |
| `Enter` / `Space` | Activates the focused link, brand, status badge, or subscribe button. |

## API reference

Public properties and callbacks on `SiteFooter`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Variant` | `SiteFooterVariant` | `Columns` | Footer layout: `Columns` (with newsletter), `Minimal` (two rows), or `Logo` (oversized fading arch). |
| `BrandName` | `string` | `"Arc"` | Brand name displayed beside the Arc mark and in the copyright line. |
| `BrandHref` | `string?` | `null` | Optional URI passed in `SiteFooterNavigateEventArgs` when clicking the brand button. |
| `Tagline` | `string?` | `"Interface components that move with intent."` | Short description rendered under the brand mark (or beside copyright in `Minimal`). |
| `Columns` | `IReadOnlyList<SiteFooterColumn>?` | `null` | Titled navigation columns; defaults to `DefaultColumns` (Product, Resources, Company). |
| `Links` | `IReadOnlyList<SiteFooterLink>?` | `null` | Flat link list used in `Minimal` mode; auto-derived from columns and legal links when `null`. |
| `LegalLinks` | `IReadOnlyList<SiteFooterLink>?` | `null` | Legal links beside the copyright line; defaults to `DefaultLegalLinks` (Privacy, Terms, Licenses). |
| `SocialLinks` | `IReadOnlyList<SiteFooterLink>?` | `null` | Social links on the right side of the bottom row; defaults to `DefaultSocialLinks` (X, GitHub, LinkedIn). |
| `IsNewsletterVisible` | `bool` | `true` | Shows the inline validated newsletter form inside `Columns` variant. |
| `NewsletterTitle` | `string` | `"Get the monthly release notes"` | Heading shown above the inline newsletter input. |
| `NewsletterDescription` | `string` | `"One email a month. Unsubscribe anytime."` | Helper line shown below the newsletter input prior to confirmation. |
| `NewsletterPlaceholder` | `string` | `"you@example.com"` | Placeholder displayed inside the newsletter email `Input`. |
| `NewsletterSubscribeLabel` | `string` | `"Subscribe"` | Submit button text in the resting idle state. |
| `NewsletterSubscribedLabel` | `string` | `"Subscribed"` | Submit button text alongside the checkmark after confirmation. |
| `SubscribeAsync` | `Func<string, CancellationToken, Task>?` | `null` | Optional async subscription handler; defaults to a `900 ms` simulated delay. |
| `IsStatusVisible` | `bool` | `true` | Controls visibility of the live system-status badge in the bottom row. |
| `StatusLabel` | `string` | `"All systems normal"` | Text displayed beside the semantic status dot. |
| `StatusTone` | `SiteStatusTone` | `Success` | Semantic dot and halo color (`Success`, `Warning`, or `Danger`). |
| `StatusHref` | `string?` | `null` | Optional destination URI carried when clicking the status badge. |
| `Year` | `int?` | `null` | Optional copyright year override; defaults to `DateTime.Now.Year`. |
| `ShowTopBorder` | `bool` | `true` | Renders a top border across the footer root container. |
| `CompactLayout` | `bool` | `false` | Switches columns to a 2-column grid and stacks the intro and legal rows vertically. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-component override for `ArcThemeManager.MotionLevel`. |
| `OnNavigate` | `Action<SiteFooterNavigateEventArgs>?` | `null` | Invoked when the brand, any link, or the status badge is clicked. |
| `OnSubscribed` | `Action<string>?` | `null` | Invoked with the confirmed email address after newsletter subscription succeeds. |
| `OnReady` | `Action<SiteFooter>?` | `null` | Invoked once after mount when the footer is initialized. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Plays the `900 ms` rising arch entrance animation on the `Logo` variant. |
| `Reduced` | `1` | Skips the rising arch animation and draws the fading arch mark immediately. |
| `Off` | `2` | Disables motion timers and renders all states instantaneously. |

### `SiteFooterColumn` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Heading rendered at the top of the link column. |
| `Links` | `IReadOnlyList<SiteFooterLink>` | `—` | Vertical list of footer links belonging to this column. |

### `SiteFooterLink` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Visible text label rendered inside the link button. |
| `Href` | `string?` | `null` | Optional target URL forwarded inside `SiteFooterNavigateEventArgs`. |
| `IsExternal` | `bool` | `false` | Appends an outward arrow glyph when `true`. |

### `SiteFooterNavigateEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Link` | `SiteFooterLink` | `—` | The activated link record (synthesized from `BrandName` or `StatusLabel` for brand/status clicks). |
| `Kind` | `SiteFooterNavigationKind` | `—` | Origin region of the navigation event (`Brand`, `Column`, `Legal`, `Social`, or `Status`). |

### `SiteFooterNavigationKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Brand` | `0` | Click originated from the top brand mark and name button. |
| `Column` | `1` | Click originated from a column link or `Minimal` navigation link. |
| `Legal` | `2` | Click originated from a legal link beside the copyright text. |
| `Social` | `3` | Click originated from a social link in the bottom-right row. |
| `Status` | `4` | Click originated from the system-status indicator button. |

### `SiteFooterVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Columns` | `0` | Link columns beside brand intro and inline newsletter signup, plus legal/status/social row. |
| `Minimal` | `1` | Quiet two-row layout: brand + single link row, then copyright + status + social. |
| `Logo` | `2` | Columns layout closing with an oversized, bottom-cropped, vertically fading Arc arch in brand gradient. |

### `SiteStatusTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Success` | `0` | Green status dot and halo indicating normal system health. |
| `Warning` | `1` | Amber status dot and halo indicating degraded or partial availability. |
| `Danger` | `2` | Red status dot and halo indicating a service outage or critical incident. |

## Related

- [Site header](/arc/site-header): A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.
- [CTA section](/arc/cta-section): A call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner.
- [Newsletter signup](/arc/newsletter-signup): An email signup framed by a stack of past issues; subscribing drops the next issue, addressed to you, onto the front.
- [Footer marquee](/arc/footer-marquee): A footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/SiteFooter.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
