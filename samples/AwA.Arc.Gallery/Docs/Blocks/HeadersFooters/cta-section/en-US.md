---
title: "CTA section"
summary: "A call to action as a centered closing section, a split beside a setup card that completes itself, or a dismissible banner."
---

<Demo name="CTA section" />

## When to use

A call to action asks one thing of the reader: start a trial, book a demo, or sign up. `CtaSection` gives that request three shapes—`Centered`, `Split`, and `Banner`—so the same component can close a landing page, sit beside a live setup card in the middle of one, or run across the top of an application. With no copy overridden, it renders Arc's default text and actions for the variant you choose.

- **The closing band of a landing page**: Use `CtaVariant.Centered` for a tinted card with a balanced headline, one short paragraph, two actions, overlapping portrait faces, and a reassurance note.
- **An in-page prompt beside a product outcome**: Use `CtaVariant.Split` to place benefit checkmarks and actions on the left beside the self-completing `Northwind` setup card on the right, showing visitors what clicking the button accomplishes.
- **A slim promotional strip above app content**: Use `CtaVariant.Banner` for a compact single-row callout with one primary action and an optional dismiss button that smoothly collapses its height when closed.

## When not to use

- **The opening screen of a marketing page**: Use [Hero section](/arc/hero-section) or [Aurora hero](/arc/hero-aurora). A call to action closes or punctuates a narrative rather than opening it.
- **Collecting a visitor's email address**: Use [Newsletter signup](/arc/newsletter-signup), which validates the address, handles async submission, and confirms in place.
- **A persistent system-wide notice**: Use [Announcement bar](/arc/announcement-bar) for sticky top notices rather than a dismissible promotional CTA.
- **A high-consequence confirmation**: Use [Dialog](/arc/dialog) or [Alert](/arc/alert) when an action needs explicit confirmation or inline error framing.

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

<CtaSection Variant="CtaVariant.Split"
            SetupWorkspace="Northwind"
            Title="Your team, set up before lunch"
            Description="Import your projects, bring everyone in, and keep working the way you already do."
            PrimaryAction="@(new CtaAction("Create a workspace", ConfirmedLabel: "Workspace created"))"
            SecondaryAction="@(new CtaAction("Book a demo", "https://example.com/demo"))"
            OnActionInvoked="@HandleCtaAction" />
```

### Imperative C# usage

```csharp
var cta = new CtaSection
{
    Variant = CtaVariant.Banner,
    Title = "Workflows are here",
    Description = "Automate handoffs between teams with no code.",
    PrimaryAction = new CtaAction("See how it works", ConfirmedLabel: "Opened"),
    IsDismissible = true,
    OnDismiss = () => SaveBannerDismissed(),
    OnActionInvoked = e => TrackCta(e.Action.Label, e.IsPrimary, e.IsConfirmed),
};
```

## Examples

### Split · Self-completing setup card

In `CtaVariant.Split`, the stage automatically plays a 3-step completion timeline for `SetupWorkspace` (`"Northwind"` by default), ticking off steps at `520 ms`, `1140 ms`, and `1760 ms` as the progress bar advances and the status swaps from `Setting up` to `Ready`. Call `ReplaySetup()` to restart the timeline on demand.

<Demo name="Split · Self-completing setup card" />

### Custom visual

Pass any custom `Node` into `Visual` to replace the default setup card inside the `Split` stage while keeping the two-column layout, benefit checklist, and framed stage container.

<Demo name="Custom visual" />

### Narrow container

Container queries adapt the layout automatically below `860 px` and `560 px`, or set `CompactLayout` to `true` to force narrow stacking: action buttons expand to full width, the `Split` grid collapses into a single column, `Banner` stacks text above its action row, and outer padding and title scale tighten.

<Demo name="Narrow container" />

## Anatomy and states

### Variants

| `CtaVariant` | Layout | Actions |
| --- | --- | --- |
| `Centered` | Tinted card with balanced headline (`max-w-[18ch]`), description, actions, overlapping faces, and `Note` | Primary and optional secondary |
| `Split` | Headline, description, `Points` checklist with green checkmarks, and actions beside the right-hand stage | Primary and optional secondary |
| `Banner` | Compact single-row bar with title, description, small action button, and optional dismiss button | Primary only |

### Action confirmation and callbacks

Each `CtaAction` takes a `Label`, an optional `Href`, and an optional `ConfirmedLabel`:

- When `Href` is `null` or empty, clicking the button toggles an in-place confirmation state (displaying a checkmark and `ConfirmedLabel ?? Label`) and invokes `OnActionInvoked` with `IsConfirmed`.
- When `Href` is set, clicking invokes `OnActionInvoked` without toggling the in-place confirmation state so your router or link handler can navigate directly.

### Banner lifecycle and setup timeline

- **Banner visibility (`IsOpen`)**: `Banner` starts open (`IsOpen == true`). Calling `Dismiss()` (or clicking the dismiss `X` button when `IsDismissible` is `true`) animates height and opacity to zero and sets `IsOpen` to `false`, then raises `OnDismiss`. Calling `Show()` restores the banner immediately.
- **Setup replay (`CompletedSteps` / `ReplaySetup()`)**: `CompletedSteps` tracks how many `SetupSteps` have completed (`0` through `SetupSteps.Count`). On mount in `Split` mode (when `Visual` is `null`), the timeline schedules each step automatically; call `ReplaySetup()` to reset and replay it.

### Composition and shell properties

`CtaSection` exposes standard AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root container, and `Rest` forwards unmatched attributes to the rendered root element (`data-slot="arc-block-cta-section"`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### Content guidelines

- Keep centered headlines concise (`18ch` max line measure) so they wrap cleanly in two balanced lines.
- Write action labels as short verb phrases (`"Start free trial"`, `"Create a workspace"`) and use outcome-oriented `ConfirmedLabel` strings (`"Workspace created"` rather than `"Done"`).
- Limit `Points` in `Split` mode to three concise, single-line statements.

## Motion

- **Split setup card**: The stage rises in at `35%` visibility and the setup timeline starts once `50%` is in view, scheduling step completion at `520 + i × 620 ms` (`520 ms`, `1140 ms`, `1760 ms` for 3 steps) entirely on compositor slots as dashed rings cross-fade to active rings and green checkmarks, the 2 px progress bar scales (`scaleX`), and teammate avatars reveal on the final row.
- **Banner dismissal**: Collapses the banner wrapper height using `SiteMotion.Smooth` while fading opacity over `160 ms` (`SiteMotion.Fast`) before unmounting the bar and invoking `OnDismiss`.
- **Motion levels**: Respects `MotionLevel` or `ArcThemeManager.MotionLevel`. Under `Reduced` or `Off`, `Split` steps complete immediately on mount and `Banner` dismissal closes immediately without spring height animation.

## Accessibility and keyboard

- **Dismiss button label**: When `IsDismissible` is `true` on `Banner`, the close icon button renders with `type="button"` and `aria-label="Dismiss"`.
- **Native button semantics**: All primary, secondary, and dismiss triggers render as native `<button type="button">` elements so keyboard activation works consistently.
- **Decorative visual elements**: Overlapping avatar faces and the right-hand setup card serve as visual reinforcement for the adjacent headline, description, and checklist.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across the primary action, secondary action (when visible), and banner dismiss button. |
| `Enter` / `Space` | Activates the focused action button or dismisses the banner. |

## API reference

Public properties, methods, and callbacks on `CtaSection`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Variant` | `CtaVariant` | `Centered` | Presentation shape: `Centered`, `Split` (with self-completing setup card), or `Banner` (dismissible). |
| `Title` | `string?` | `null` | Primary headline displayed by the section; falls back to variant-specific Arc default copy when `null`. |
| `Description` | `string?` | `null` | Supporting copy beneath the headline; falls back to variant-specific Arc default copy when `null`. |
| `PrimaryAction` | `CtaAction?` | `null` | Primary button configuration; falls back to variant-specific defaults when `null`. |
| `SecondaryAction` | `CtaAction?` | `null` | Secondary button configuration shown in `Centered` and `Split` variants. |
| `IsSecondaryActionVisible` | `bool` | `true` | Controls whether the secondary action button is rendered in `Centered` and `Split`. |
| `Note` | `string?` | `"No credit card required"` | Small reassurance text beside the overlapping faces in `Centered` mode. |
| `ShowFaces` | `bool` | `true` | Shows overlapping portrait avatars in `Centered` note row and on the final `Split` setup step. |
| `Points` | `IReadOnlyList<string>?` | `null` | Benefit checklist items rendered in `Split` mode; uses 3 default items when `null`. |
| `Visual` | `Node?` | `null` | Optional custom `Node` replacing the default self-completing setup card in `Split` mode. |
| `SetupWorkspace` | `string` | `"Northwind"` | Workspace name and monogram initial displayed on the `Split` setup card. |
| `SetupSteps` | `IReadOnlyList<string>?` | `null` | Custom step labels for the `Split` setup card; uses 3 default steps when `null` or empty. |
| `IsDismissible` | `bool` | `false` | Renders the dismiss (`X`) button on `Banner` with smooth spring height collapse. |
| `CompactLayout` | `bool` | `false` | Enables narrow-container stacking, full-width buttons, and compact spacing. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-component override for `ArcThemeManager.MotionLevel`. |
| `Heading` | `string?` | `null` | Legacy alias for `Title` used when `Title` is `null`. |
| `Subheading` | `string?` | `null` | Legacy alias for `Description` used when `Description` is `null`. |
| `OnActionInvoked` | `Action<CtaActionEventArgs>?` | `null` | Invoked when either the primary or secondary action button is clicked. |
| `OnDismiss` | `Action?` | `null` | Invoked after a dismissible `Banner` finishes closing. |
| `OnReady` | `Action<CtaSection>?` | `null` | Invoked once after the component mounts and is ready for programmatic calls such as `ReplaySetup()`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsOpen` | `bool` | `true` | Read-only visibility state of the `Banner` variant. |
| `CompletedSteps` | `int` | `0` | Read-only count of completed steps in the `Split` setup card. |

Methods on `CtaSection`: `Show()`, `Dismiss()`, `ReplaySetup()`.

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, step timers, and smooth height transitions. |
| `Reduced` | `1` | Reduced motion: skips spatial spring collapse and auto-completes setup steps immediately. |
| `Off` | `2` | Motion disabled: all state transitions apply instantaneously without timers or animations. |

### `CtaAction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Button text displayed in the default resting state. |
| `Href` | `string?` | `null` | Optional destination URL; when `null`, clicking toggles in-place confirmation. |
| `ConfirmedLabel` | `string?` | `null` | Optional label displayed alongside a checkmark after in-place confirmation. |

### `CtaActionEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Action` | `CtaAction` | `—` | The `CtaAction` instance associated with the activated button. |
| `IsPrimary` | `bool` | `—` | `true` when the primary action was clicked; `false` for the secondary action. |
| `IsConfirmed` | `bool` | `—` | `true` when clicking entered the in-place confirmed state; `false` otherwise. |

### `CtaVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Centered` | `0` | Centered closing card with headline, description, two actions, overlapping faces, and note. |
| `Split` | `1` | Two-column layout with benefit checklist on the left and a self-completing workspace setup card on the right. |
| `Banner` | `2` | Compact single-row dismissible banner with smooth spring height collapse. |

## Related

- [Site header](/arc/site-header): A sticky website header that turns solid on scroll, with a gliding active link, mega menu panels, and a mobile sheet.
- [Site footer](/arc/site-footer): A website footer with link columns and newsletter, a minimal layout, and a large fading Arc mark.
- [Newsletter signup](/arc/newsletter-signup): An email signup framed by a stack of past issues; subscribing drops the next issue, addressed to you, onto the front.
- [Footer marquee](/arc/footer-marquee): A footer with a giant wordmark marquee that accelerates and leans with scroll, scrubs and throws under a drag, and slows to a crawl on hover.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/HeadersFooters/CtaSection.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
