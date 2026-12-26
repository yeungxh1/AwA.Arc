# Newsletter signup

> An email signup framed by a stack of past issues; subscribing drops the next issue, addressed to you, onto the front.

## Identity

- Kind: `block`
- Section / category: `Blocks` / `Headers and footers`
- Class: `AwA.Arc.Blocks.NewsletterSignup`
- Install package: `AwAUI.Arc.Blocks.Marketing`
- Gallery: https://awaui.com/arc/blocks/newsletter-signup
- Canonical markdown: https://awaui.com/arc/blocks/newsletter-signup.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need an email signup framed by a stack of past issues; subscribing drops the next issue, addressed to you, onto the front.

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

new NewsletterSignup
{
    Variant = NewsletterVariant.Inline,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ButtonLabel` | `string` | `"Subscribe"` | `set` | `configuration` | Text used for the button label. |
| `CompactLayout` | `bool` | `false` | `set` | `configuration` | Controls the compact layout behavior or state. |
| `Description` | `string?` | `null` | `set` | `configuration` | Descriptive text explaining the content, state, or purpose of the component. |
| `Heading` | `string?` | `null` | `set` | `configuration` | Primary heading displayed by the component. |
| `IsPrivacyLinkVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the privacy link visible state. |
| `IsPublicationVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the publication visible state. |
| `IsReadersVisible` | `bool` | `true` | `set` | `configuration` | Controls whether the component is in the readers visible state. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides or selects the Arc motion intensity used by this component. |
| `Placeholder` | `string` | `"you@company.com"` | `set` | `configuration` | Placeholder text displayed while the input value is empty. |
| `PrivacyLinkLabel` | `string` | `"Privacy policy"` | `set` | `configuration` | Text used for the privacy link label. |
| `PrivacyNote` | `string` | `"No tracking pixels. Unsubscribe with one click."` | `set` | `configuration` | Text value controlling the component's privacy note content. |
| `Publication` | `NewsletterPublication?` | `DefaultPublication (Margins)` | `set` | `configuration` | Margins issues 146–149 with procedural story thumbnails. |
| `ReaderCount` | `int` | `12480` | `set` | `configuration` | Displayed reader count; increments to +1 with ', including you' on signup. |
| `Subheading` | `string?` | `null` | `set` | `configuration` | Secondary heading displayed beneath the primary heading. |
| `Title` | `string?` | `null` | `set` | `configuration` | Primary title displayed by the component. |
| `Variant` | `NewsletterVariant` | `Inline` | `set` | `configuration` | Inline (two-column with issue stack) or Card (460px card with top tray). |
| `OnReady` | `Action<NewsletterSignup>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnSubscribed` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the subscribed event occurs; inspect the delegate signature for its event payload. |
| `SubscribeAsync` | `Func<string, CancellationToken, Task>?` | `null` | `set` | `callback` | Optional async handler; throwing triggers 360ms shake and 'Try again'. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Phase` | `NewsletterPhase` | `not extracted` | `get` | `read-only` | Read-only phase state exposed by the component. |
| `SubscribedEmail` | `string?` | `not extracted` | `get` | `read-only` | Read-only subscribed email state exposed by the component. |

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

### `NewsletterIssueData` (record)

One editorial issue in a NewsletterPublication stack.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Number` | `int` | `` | Numeric value supplied by the consuming application. |
| `Date` | `string` | `` | Text data supplied by the consuming application. |
| `Subject` | `string` | `` | Text data supplied by the consuming application. |
| `Stories` | `IReadOnlyList<NewsletterStory>` | `` | Collection data supplied by the consuming application. |

### `NewsletterPhase` (enum)

Submission lifecycle phase of NewsletterSignup.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` |  |
| `Sending` | `` | `1` |  |
| `Done` | `` | `2` |  |

### `NewsletterPublication` (record)

A publication with an upcoming issue (addressed to the subscriber on signup) and recent issues.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Upcoming` | `NewsletterIssueData` | `` | Structured data supplied by the consuming application. |
| `Recent` | `IReadOnlyList<NewsletterIssueData>` | `` | Collection data supplied by the consuming application. |

### `NewsletterStory` (record)

One story row inside a NewsletterIssueData card.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Minutes` | `int` | `` | Numeric value supplied by the consuming application. |
| `TileKey` | `string` | `` | Text data supplied by the consuming application. |

### `NewsletterVariant` (enum)

Presentation variant of NewsletterSignup.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Inline` | `` | `0` | Two-column editorial band with form on the left and stacked Margins issues + readers on the right. |
| `Card` | `` | `1` | Self-contained 460px card with a cropped issue-stack preview tray on top and form below. |

## Implementation notes

Newsletter signup ported from Arc's newsletter-signup block, as a two-column band (Inline) or a card (Card). Subscribing deals the upcoming issue, addressed to the subscriber, onto the front of the stack. An invalid or failed submission shakes the form and keeps the address.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.
- Treat this as a composition blueprint: preserve the state model and layout intent, then adapt data and actions to the host application.

## Examples

### Newsletter signup

Switch between Inline and Card layouts, toggle 'Fail the next send' to test the 360ms capsule shake and retry state, or enter any email to watch personalized Issue 149 of Margins drop onto the front of the stack and bump the reader count to 12,481.

````csharp
using AwA.Arc.Blocks;

new NewsletterSignup
{
    Variant = NewsletterVariant.Inline,
};
````

### Card variant

Self-contained 460px card with a cropped Margins issue-stack tray at the top and reader count below.

````csharp
new NewsletterSignup
{
    Variant = NewsletterVariant.Card,
};
````

### Form only

Hide both the publication stack and reader row for a focused single-column signup band.

````csharp
new NewsletterSignup
{
    IsPublicationVisible = false,
    IsReadersVisible = false,
};
````

### Narrow container

Stacks the email input and submit pill vertically at full width below 520px.

````csharp
new NewsletterSignup
{
    CompactLayout = true,
};
````

## Related

- [Site header](https://awaui.com/arc/blocks/site-header.md): A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.
- [Site footer](https://awaui.com/arc/blocks/site-footer.md): A website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark.
- [CTA section](https://awaui.com/arc/blocks/cta-section.md): A call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner.
- [Footer marquee](https://awaui.com/arc/blocks/footer-marquee.md): A footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover.

## Source and validation

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/NewsletterSignup.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
