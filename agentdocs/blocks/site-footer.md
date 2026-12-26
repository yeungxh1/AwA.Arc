# Site footer

> A website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Headers and footers`
- Class: `AwA.Arc.Blocks.SiteFooter`
- Install package: `AwAUI.Arc.Blocks.Marketing`
- Gallery: https://awaui.com/arc/blocks/site-footer
- Canonical markdown: https://awaui.com/arc/blocks/site-footer.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark.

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

new SiteFooter
{
    Variant = SiteFooterVariant.Columns,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `BrandHref` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's brand href content. |
| `BrandName` | `string` | `"Arc"` | `set` | `configuration` | Brand name in the intro and copyright line. |
| `CompactLayout` | `bool` | `false` | `set` | `configuration` | Controls the compact layout behavior or state. |
| `IsNewsletterVisible` | `bool` | `true` | `set` | `configuration` | Shows the inline validated newsletter form in Columns variant. |
| `IsStatusVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the status visible state. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `NewsletterDescription` | `string` | `"One email a month. Unsubscribe anytime."` | `set` | `configuration` | Text value controlling the component's newsletter description content. |
| `NewsletterPlaceholder` | `string` | `"you@example.com"` | `set` | `configuration` | Placeholder text displayed while the input value is empty. |
| `NewsletterSubscribeLabel` | `string` | `"Subscribe"` | `set` | `configuration` | Text used for the newsletter subscribe label. |
| `NewsletterSubscribedLabel` | `string` | `"Subscribed"` | `set` | `configuration` | Text used for the newsletter subscribed label. |
| `NewsletterTitle` | `string` | `"Get the monthly release notes"` | `set` | `configuration` | Text value controlling the component's newsletter title content. |
| `ShowTopBorder` | `bool` | `true` | `set` | `configuration` | Controls whether the top border is visible. |
| `StatusHref` | `string?` | `null` | `set` | `configuration` | Text value controlling the component's status href content. |
| `StatusLabel` | `string` | `"All systems normal"` | `set` | `configuration` | Text used for the status label. |
| `StatusTone` | `SiteStatusTone` | `Success` | `set` | `configuration` | Success (green), Warning (amber), or Danger (red) dot with 3px halo. |
| `Tagline` | `string?` | `"Interface components that move with intent."` | `set` | `configuration` | Text value controlling the component's tagline content. |
| `Variant` | `SiteFooterVariant` | `Columns` | `set` | `configuration` | Columns (with newsletter), Minimal (two rows), or Logo (oversized fading arch). |
| `Year` | `int?` | `null` | `set` | `configuration` | Controls the year setting. |
| `Columns` | `IReadOnlyList<SiteFooterColumn>?` | `DefaultColumns (3)` | `set` | `data` | Product, Resources, and Company columns. |
| `LegalLinks` | `IReadOnlyList<SiteFooterLink>?` | `null` | `set` | `data` | Collection or structured legal links data consumed by the component. |
| `Links` | `IReadOnlyList<SiteFooterLink>?` | `null` | `set` | `data` | Collection or structured links data consumed by the component. |
| `SocialLinks` | `IReadOnlyList<SiteFooterLink>?` | `null` | `set` | `data` | Collection or structured social links data consumed by the component. |
| `OnNavigate` | `Action<SiteFooterNavigateEventArgs>?` | `null` | `set` | `callback` | Invoked when the navigate event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<SiteFooter>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnSubscribed` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the subscribed event occurs; inspect the delegate signature for its event payload. |
| `SubscribeAsync` | `Func<string, CancellationToken, Task>?` | `null` | `set` | `callback` | Optional async handler (defaults to 900ms simulated subscribe). |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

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

### `SiteFooterColumn` (record)

One titled column of footer links.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Links` | `IReadOnlyList<SiteFooterLink>` | `` | Collection data supplied by the consuming application. |

### `SiteFooterLink` (record)

One footer link.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Href` | `string?` | `` | Text data supplied by the consuming application. |
| `IsExternal` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `SiteFooterNavigateEventArgs` (record)

Navigation event payload emitted by SiteFooter.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Link` | `SiteFooterLink` | `` | Structured data supplied by the consuming application. |
| `Kind` | `SiteFooterNavigationKind` | `` | Structured data supplied by the consuming application. |

### `SiteFooterNavigationKind` (enum)

Link origin kind in SiteFooter.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Brand` | `` | `0` |  |
| `Column` | `` | `1` |  |
| `Legal` | `` | `2` |  |
| `Social` | `` | `3` |  |
| `Status` | `` | `4` |  |

### `SiteFooterVariant` (enum)

Presentation variant of SiteFooter.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Columns` | `` | `0` | Link columns beside brand intro and inline newsletter signup, plus legal/status/social row. |
| `Minimal` | `` | `1` | Quiet two-row layout: brand + single link row, then copyright + status + social. |
| `Logo` | `` | `2` | Columns layout closing with an oversized, bottom-cropped, vertically fading Arc arch in brand gradient. |

### `SiteStatusTone` (enum)

Status indicator dot tone in SiteFooter.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Success` | `` | `0` |  |
| `Warning` | `` | `1` |  |
| `Danger` | `` | `2` |  |

## Implementation notes

Marketing website footer ported from Arc's site-footer block: link columns beside an inline newsletter signup (Columns), two quiet rows (Minimal), or a closing arch that rises in when it scrolls into view (Logo). It adapts to the width of its container.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- A website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Site footer

Switch between Columns (with inline validated newsletter), Minimal (quiet two-row bar), and Logo (closing with the oversized, bottom-cropped, vertically fading Arc brand arch).

````csharp
using AwA.Arc.Blocks;

new SiteFooter
{
    Variant = SiteFooterVariant.Columns,
};
````

### Custom brand & status

Replace columns, tagline, links, and status tone (Success / Warning / Danger).

````csharp
new SiteFooter
{
    BrandName = "Northwind",
    StatusLabel = "EU-West degraded",
    StatusTone = SiteStatusTone.Warning,
    Columns = customColumns,
};
````

### Subscribe handler (fail then succeed)

Attach SubscribeAsync to control server validation: the first submission fails with an error message, and retrying succeeds.

````csharp
new SiteFooter
{
    SubscribeAsync = async (email, ct) =>
    {
        await Task.Delay(700, ct);
        if (firstAttempt) throw new InvalidOperationException();
    },
};
````

### Narrow container

Below 520px the link columns wrap into a clean two-column grid and the legal bar stacks.

````csharp
new SiteFooter
{
    CompactLayout = true,
};
````

## Related

- [Site header](https://awaui.com/arc/blocks/site-header.md): A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.
- [CTA section](https://awaui.com/arc/blocks/cta-section.md): A call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner.
- [Newsletter signup](https://awaui.com/arc/blocks/newsletter-signup.md): An email signup framed by a stack of past issues; subscribing drops the next issue, addressed to you, onto the front.
- [Footer marquee](https://awaui.com/arc/blocks/footer-marquee.md): A footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover.

## Source and validation

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/SiteFooter.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
