# Footer marquee

> A footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Headers and footers`
- Class: `AwA.Arc.Blocks.FooterMarquee`
- Install package: `AwAUI.Arc.Blocks.Marketing`
- Gallery: https://awaui.com/arc/blocks/footer-marquee
- Canonical markdown: https://awaui.com/arc/blocks/footer-marquee.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need a footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover.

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

new FooterMarquee();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `BaseSpeed` | `double` | `68` | `set` | `configuration` | Controls the base speed setting. |
| `CompactLayout` | `bool` | `false` | `set` | `configuration` | Controls the compact layout behavior or state. |
| `Company` | `string` | `"Northwind Labs"` | `set` | `configuration` | Text value controlling the component's company content. |
| `HoverSpeedFactor` | `double` | `0.18` | `set` | `configuration` | Controls the hover speed factor setting. |
| `IsBackToTopVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the back to top visible state. |
| `IsDraggable` | `bool` | `true` | `set` | `configuration` | Enables 1:1 horizontal drag scrub and momentum fling. |
| `Location` | `FooterMarqueeLocation?` | `Zurich (Europe/Zurich)` | `set` | `configuration` | Headquarters city and live local time zone clock. |
| `MaxSkewDegrees` | `double` | `12` | `set` | `configuration` | Controls the max skew degrees setting. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `ScrollBoost` | `double` | `1.8` | `set` | `configuration` | Controls the scroll boost setting. |
| `SeparatorText` | `string?` | `"✦"` | `set` | `configuration` | Text value controlling the component's separator text content. |
| `ShowTopBorder` | `bool` | `true` | `set` | `configuration` | Controls whether the top border is visible. |
| `Tagline` | `string?` | `"Operations software for teams that move physical things."` | `set` | `configuration` | Text value controlling the component's tagline content. |
| `Wordmark` | `string` | `"Northwind"` | `set` | `configuration` | Oversized kinetic wordmark repeated across the full-bleed strip. |
| `Year` | `int?` | `null` | `set` | `configuration` | Controls the year setting. |
| `Columns` | `IReadOnlyList<FooterMarqueeColumn>?` | `DefaultColumns (4)` | `set` | `data` | Product, Solutions, Resources, and Company columns with badges. |
| `LegalLinks` | `IReadOnlyList<FooterMarqueeLink>?` | `null` | `set` | `data` | Collection or structured legal links data consumed by the component. |
| `OnBackToTop` | `Action?` | `null` | `set` | `callback` | Invoked when the back to top event occurs; inspect the delegate signature for its event payload. |
| `OnNavigate` | `Action<FooterMarqueeNavigateEventArgs>?` | `null` | `set` | `callback` | Invoked when the navigate event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<FooterMarquee>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsPaused` | `bool` | `not extracted` | `get` | `read-only` | Read-only is paused state exposed by the component. |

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

### `FooterMarqueeColumn` (record)

One titled column of links inside FooterMarquee.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Links` | `IReadOnlyList<FooterMarqueeLink>` | `` | Collection data supplied by the consuming application. |

### `FooterMarqueeLink` (record)

One navigation link inside FooterMarquee.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Href` | `string?` | `` | Text data supplied by the consuming application. |
| `Badge` | `string?` | `` | Text data supplied by the consuming application. |
| `IsExternal` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `FooterMarqueeLocation` (record)

Headquarters location and time zone shown with a live local clock in FooterMarquee.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `City` | `string` | `` | Text data supplied by the consuming application. |
| `TimeZoneId` | `string` | `` | Text data supplied by the consuming application. |

### `FooterMarqueeNavigateEventArgs` (record)

Navigation event emitted when a link inside FooterMarquee is clicked.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Link` | `FooterMarqueeLink` | `` | Structured data supplied by the consuming application. |
| `Section` | `string` | `` | Text data supplied by the consuming application. |

## Implementation notes

Marketing footer that closes with a moving wordmark: brand intro with a local clock, link columns, a legal row, and a strip that cruises, slows under the pointer, follows drags and flings, speeds up with the page scroll, and leans with its velocity. Below Full the strip is one still wordmark.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- A footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover.
- Marketing footer that closes with a moving wordmark: brand intro with a local clock, link columns, a legal row, and a strip that cruises, slows under the pointer, follows drags and flings, speeds up with the page scroll, and leans with its velocity.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Footer marquee

Northwind editorial footer with live Zurich clock, 4 navigation columns with badges, Pause/Play & Back-to-top controls, and a full-bleed kinetic wordmark strip with rotating 4-point stars—hover to slow down, drag & fling horizontally with momentum, or scroll over the strip to accelerate and lean.

````csharp
using AwA.Arc.Blocks;

new FooterMarquee();
````

### Custom brand · Solstice (Tokyo)

Customize wordmark, tagline, live Tokyo clock, custom dot separator, cruise speed, and event logging.

````csharp
new FooterMarquee
{
    Wordmark = "SOLSTICE",
    Tagline = "Design systems and runtime tools for calm desktop applications.",
    Company = "Solstice Systems",
    Location = new("Tokyo", "Asia/Tokyo"),
    SeparatorText = " · ",
    BaseSpeed = 54,
    IsBackToTopVisible = false,
};
````

### Reduced motion

Under Reduced motion the strip settles into a single centered upright wordmark with zero idle timers and hides the Pause button.

````csharp
new FooterMarquee
{
    MotionLevel = ArcMotionLevel.Reduced,
};
````

### Narrow container

Stacks brand intro above a two-column link grid with a compact marquee strip.

````csharp
new FooterMarquee
{
    CompactLayout = true,
};
````

## Related

- [Site header](https://awaui.com/arc/blocks/site-header.md): A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.
- [Site footer](https://awaui.com/arc/blocks/site-footer.md): A website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark.
- [CTA section](https://awaui.com/arc/blocks/cta-section.md): A call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner.
- [Newsletter signup](https://awaui.com/arc/blocks/newsletter-signup.md): An email signup framed by a stack of past issues; subscribing drops the next issue, addressed to you, onto the front.

## Source and validation

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/FooterMarquee.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
