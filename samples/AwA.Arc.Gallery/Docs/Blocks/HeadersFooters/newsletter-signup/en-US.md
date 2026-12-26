---
title: "Newsletter signup"
summary: "An email signup framed by a stack of past issues; subscribing drops the next issue, addressed to you, onto the front."
---

<Demo name="Newsletter signup" />

## When to use

Use `NewsletterSignup` when the publication itself is the strongest reason to subscribe. Alongside the capsule email form, it renders a 3-card stacked deck of recent issues with procedural story artwork; once an email is accepted, the upcoming issue drops onto the front of the stack addressed directly to that subscriber (`To {email}`) and the reader counter increments by one.

- **A landing page section for a newsletter or changelog**: `NewsletterVariant.Inline` places the editorial headline and signup capsule beside the `"Margins"` issue stack and reader avatars.
- **A self-contained signup card**: `NewsletterVariant.Card` frames the issue stack inside a `460 px` card with a cropped top preview tray.
- **A focused waitlist band**: Disable `IsPublicationVisible` and `IsReadersVisible` to collapse the section into a centered single-column signup form.

## When not to use

- **Account sign-up or authentication**: Use [Sign in](/arc/sign-in) or [Signup form](/arc/signup-form) when passwords, OAuth providers, or multi-field onboarding are needed.
- **A secondary email field inside a page footer**: Use [Site footer](/arc/site-footer), which embeds a compact single-line newsletter input beneath the brand tagline.
- **A landing hero with a waitlist field**: Use [Hero signup](/arc/hero-signup) when the email capture sits at the very top of the page over a dot-grid backdrop.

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

<NewsletterSignup Variant="NewsletterVariant.Inline"
                  Title="Five minutes on interface craft, every Friday"
                  Placeholder="you@company.com"
                  ReaderCount="12480"
                  SubscribeAsync="@SubscribeToMarginsAsync"
                  OnSubscribed="@HandleSubscribed" />
```

### Imperative C# usage

```csharp
var signup = new NewsletterSignup
{
    Variant = NewsletterVariant.Card,
    Publication = NewsletterSignup.DefaultPublication,
    SubscribeAsync = async (email, ct) =>
    {
        await apiClient.SubscribeAsync(email, ct); // throw to trigger 360ms shake and "Try again"
    },
    OnSubscribed = email => analytics.Track("newsletter_subscribed", email),
};
```

## Examples

### Card variant

`NewsletterVariant.Card` renders a self-contained `460 px` card with a cropped `248 px` preview tray at the top holding the stacked issue cards, followed by the heading, capsule form, and reader proof row.

<Demo name="Card variant" />

### Form only

Set `IsPublicationVisible = false` and `IsReadersVisible = false` to hide the issue stack and reader row, turning the block into a centered `720 px` single-column signup band.

<Demo name="Form only" />

### Narrow container

Container queries automatically collapse the `Inline` two-column grid into a single column below `860 px` and tighten horizontal padding below `560 px`; setting `CompactLayout = true` also splits the capsule form into a full-width `52 px` input above a `48 px` submit button and hides story reading times on the issue cards.

<Demo name="Narrow container" />

## Anatomy and states

### Subscription phases (`NewsletterPhase`)

| Phase | Form behavior |
| --- | --- |
| `Idle` | Editable email `Input`, `"Subscribe"` pill button (switches to `"Try again"` after a failed `SubscribeAsync` attempt), and `PrivacyNote` + optional privacy link. |
| `Sending` | Input becomes `ReadOnly`, button enters its `IsLoading` spinner state, and duplicate submissions are ignored. |
| `Done` | Pill button turns green (`"Subscribed"` with checkmark), message line swaps to `"Check your inbox to confirm."` with `"Use a different email"` (`Reset()`), the upcoming issue drops onto depth `0` addressed `To {email}`, and `ReaderCount` increments (`"12,481 readers, including you"`). |

### Validation and async submission

- Submitting an empty string shows `"Enter your email address"`; an invalid format shows `"Enter an email like name@company.com"`.
- Before the first submission attempt, typing clears any shown error. Once submitted, validation updates on every edit.
- Leave `SubscribeAsync` `null` to run a simulated `1100 ms` subscription flow. Provide `SubscribeAsync` to call your backend; throwing any non-cancellation exception preserves the user's email, displays `"That didn't go through. Your email is kept, so try again."`, plays the `360 ms` horizontal shake, and switches the button label to `"Try again"`.

### Publication stack (`Publication`)

`Publication` holds the publication `Name`, `Upcoming` `NewsletterIssueData` (revealed on `Done`), and `Recent` issues (up to 3 stacked cards). Each `NewsletterStory` renders a procedural artwork tile via `SiteArtwork.PaintStoryTile` keyed by `TileKey`, title, and reading minutes.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root (`data-slot="arc-block-newsletter-signup"`), and `Rest` forwards unmatched attributes to the rendered root element.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Issue deck springs**: Cards sit at `Y = 0, -12, -24 px` and `scale = 1, 0.955, 0.91`. On successful subscription, the upcoming issue enters from `Y = +56 px` and `opacity = 0` on `SiteMotion.Smooth` / `SiteMotion.Snappy` springs while existing cards step back by one depth slot. Calling `Reset()` smoothly glides the original deck back to rest.
- **Validation & error shake**: Invalid input or failed `SubscribeAsync` triggers `SiteMotion.EvalShakePx` (`360 ms` damped horizontal oscillation) on the form capsule.
- **Reduced / Off motion**: Under `Reduced` or `Off` (`MotionLevel ?? ArcThemeManager.Peek().MotionLevel`), card positions snap immediately and capsule shake is skipped.

## Accessibility and keyboard

- **Read-only state during submit**: The `Input` sets `ReadOnly = true` while `Phase` is `Sending` or `Done` to prevent accidental edits during async network requests, and submits directly when pressing `Enter`.
- **Native form controls**: Uses Arc's `Input` (`InputType = "email"`) and native `<button type="button">` elements for submit, `"Use a different email"` reset, and the privacy link.
- **Clear error & confirmation feedback**: Validation errors render in `--arc-danger` directly beneath the capsule; confirmation renders alongside an inline reset button.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the email input, submit button, and privacy or reset button. |
| `Enter` / `Space` | Activates the focused submit, privacy, or `"Use a different email"` button. |

## API reference

Public properties, methods, and callbacks on `NewsletterSignup`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Variant` | `NewsletterVariant` | `Inline` | Layout mode: `Inline` (two-column editorial band) or `Card` (`460 px` card with top issue tray). |
| `Title` | `string?` | `null` | Primary heading; falls back to variant-specific default copy when `null`. |
| `Description` | `string?` | `null` | Supporting text under the title; falls back to variant-specific default copy when `null`. |
| `Placeholder` | `string` | `"you@company.com"` | Placeholder displayed inside the email `Input`. |
| `ButtonLabel` | `string` | `"Subscribe"` | Submit button label in the initial `Idle` phase. |
| `PrivacyNote` | `string` | `"No tracking pixels. Unsubscribe with one click."` | Helper note displayed beneath the email capsule prior to confirmation. |
| `PrivacyLinkLabel` | `string` | `"Privacy policy"` | Text of the optional link beside `PrivacyNote`. |
| `IsPrivacyLinkVisible` | `bool` | `true` | Controls visibility of the privacy link button. |
| `ReaderCount` | `int` | `12480` | Base reader count shown with faces; increments by `1` with `", including you"` when subscribed. |
| `IsReadersVisible` | `bool` | `true` | Controls visibility of the reader avatars and counter row. |
| `IsPublicationVisible` | `bool` | `true` | Controls visibility of the 3-card `Publication` issue stack. |
| `Publication` | `NewsletterPublication?` | `null` | Custom publication metadata and issues; uses `DefaultPublication` (`"Margins"`) when `null`. |
| `SubscribeAsync` | `Func<string, CancellationToken, Task>?` | `null` | Optional async handler; throwing triggers `360 ms` shake and `"Try again"`. |
| `CompactLayout` | `bool` | `false` | Enables narrow stacking for the layout, vertical input/button capsule, and compact card header. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-component override for `ArcThemeManager.MotionLevel`. |
| `Heading` | `string?` | `null` | Legacy alias for `Title` used when `Title` is `null`. |
| `Subheading` | `string?` | `null` | Legacy alias for `Description` used when `Description` is `null`. |
| `OnSubscribed` | `Action<string>?` | `null` | Invoked with the trimmed email address once subscription completes. |
| `OnReady` | `Action<NewsletterSignup>?` | `null` | Invoked once after mount when the component is ready. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Phase` | `NewsletterPhase` | `Idle` | Read-only current lifecycle phase (`Idle`, `Sending`, or `Done`). |
| `SubscribedEmail` | `string?` | `null` | Read-only email address accepted during the current `Done` state. |

Methods on `NewsletterSignup`: `Submit()`, `Submit(string email)`, `Reset()`.

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Plays capsule shake oscillation and spring drop-in animations on the issue deck. |
| `Reduced` | `1` | Skips capsule shake and snaps issue card stack transitions directly. |
| `Off` | `2` | Disables all motion timers and applies state changes immediately. |

### `NewsletterIssueData` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Number` | `int` | `—` | Sequential issue number displayed in the masthead (e.g. `Issue 149`). |
| `Date` | `string` | `—` | Formatted publication date string rendered beneath the masthead. |
| `Subject` | `string` | `—` | Main issue headline displayed above the story list. |
| `Stories` | `IReadOnlyList<NewsletterStory>` | `—` | Up to 3 featured stories rendered inside the issue card. |

### `NewsletterPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Waiting for input or ready to retry after a validation or server failure. |
| `Sending` | `1` | Submission in progress; input is read-only and the button shows its loading spinner. |
| `Done` | `2` | Subscription confirmed; upcoming issue is placed in front and reader count increments. |

### `NewsletterPublication` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Publication masthead name displayed on each stacked issue card. |
| `Upcoming` | `NewsletterIssueData` | `—` | Next issue dropped onto the front of the stack and addressed to the subscriber on `Done`. |
| `Recent` | `IReadOnlyList<NewsletterIssueData>` | `—` | Recent published issues (newest first) forming the initial resting stack. |

### `NewsletterStory` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Story headline shown beside the procedural thumbnail tile. |
| `Minutes` | `int` | `—` | Estimated reading time in minutes (hidden when `CompactLayout` is `true`). |
| `TileKey` | `string` | `"table-lamp"` | Artwork key passed to `SiteArtwork.PaintStoryTile` for the `44 × 44` thumbnail. |

### `NewsletterVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Inline` | `0` | Two-column editorial band with form on the left and stacked Margins issues + readers on the right. |
| `Card` | `1` | Self-contained 460px card with a cropped issue-stack preview tray on top and form below. |

## Related

- [Site header](/arc/site-header): A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.
- [Site footer](/arc/site-footer): A website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark.
- [CTA section](/arc/cta-section): A call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner.
- [Footer marquee](/arc/footer-marquee): A footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/NewsletterSignup.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
