# Trial banner

> Free trial remaining days & credits callout banner.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.TrialBanner`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Growth`
- Gallery: https://awaui.com/arc/ai/trial-banner
- Canonical markdown: https://awaui.com/arc/components/trial-banner.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need free trial remaining days & credits callout banner.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new TrialBanner
{
    Variant = TrialBannerVariant.Banner,
    Plan = "Pro",
    Workspace = "Arc Studio",
    LossSummary = "SAML SSO and 14 seats",
    DaysLeft = 9,
    TrialDays = 14,
    WarnAt = 3,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CollapseTo` | `TrialBannerCollapse` | `TrialBannerCollapse.Pill` | `set` | `configuration` | After a dismiss or snooze: fold into the trial pill, or render nothing. |
| `CompactWidthOverride` | `double?` | `null` | `set` | `configuration` | Optional width override for responsive `CompactBelow` (600 px) layout testing. |
| `DaysLeft` | `int?` | `4` | `set` | `configuration` | Whole days left from your billing provider; 0 or less shows Expired. Null counts from EndsAt (or empty trial if both null). |
| `EndsAt` | `DateTimeOffset?` | `null` | `set` | `configuration` | When the trial ends (used for date copy, and days left when DaysLeft is null). |
| `IsCollapsed` | `bool` | `false` | `set` | `configuration` | Initial folded state after a dismiss or snooze. |
| `IsDismissible` | `bool` | `true` | `set` | `configuration` | Shows the dismiss button. |
| `IsSnoozable` | `bool` | `true` | `set` | `configuration` | Shows the snooze menu button. |
| `IsUpgraded` | `bool` | `false` | `set` | `configuration` | Initial upgraded state (whether a payment method is already on file). |
| `Labels` | `TrialBannerLabels` | `TrialBannerLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `LossSummary` | `string` | `""` | `set` | `configuration` | Short loss phrase for the banner's second line (e.g. "SAML SSO and 14 seats"). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `NoteDuration` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | How long a simulated note stays visible before auto-clearing (default 2400 ms). |
| `Plan` | `string` | `"Pro"` | `set` | `configuration` | The plan being trialed (e.g. "Pro"). |
| `SimulatedBillingDuration` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | How long simulated checkout takes when AddPaymentHandler is null (default 900 ms). |
| `TimeProvider` | `TimeProvider` | `SystemTimeProvider` | `set` | `configuration` | Clock used for local calendar days from EndsAt and snooze dates. |
| `TrialDays` | `int` | `14` | `set` | `configuration` | The trial's total length in days. The ring shows DaysLeft of this total. |
| `Variant` | `TrialBannerVariant` | `Card` | `set` | `configuration` | Presentation face: Banner (slim row), Card (sidebar card with features), or Pill (header capsule + popover). |
| `WarnAt` | `int` | `5` | `set` | `configuration` | The last N days switch to the warning tone and name the end day. |
| `Workspace` | `string` | `"Arc Studio"` | `set` | `configuration` | The workspace name shown in expired and upgraded copy. |
| `Features` | `IReadOnlyList<TrialFeature>?` | `DefaultFeatures` | `set` | `data` | Feature rows listed in Card variant; marks turn to Lock when Expired and Success when Upgraded. |
| `AddPaymentHandler` | `Func<CancellationToken, Task>?` | `null (900 ms sim)` | `set` | `callback` | Async checkout handler. Return to enter Upgraded; throw to show checkout error + Try again. |
| `OnAddPayment` | `Action?` | `null` | `set` | `callback` | Invoked when the user triggers Add payment. |
| `OnComparePlans` | `Action?` | `null` | `set` | `callback` | Invoked when the user clicks Compare plans. When null, a short simulated note is shown. |
| `OnDismiss` | `Action?` | `null` | `set` | `callback` | Invoked when the user dismisses the banner. |
| `OnManageBilling` | `Action?` | `null` | `set` | `callback` | Invoked when Manage billing is clicked in the Upgraded state. When null, a simulated note is shown. |
| `OnReady` | `Action<TrialBanner>?` | `null` | `set` | `callback` | Invoked once mounted with this component instance. |
| `OnSnoozeDays` | `Action<int>?` | `null` | `set` | `callback` | Invoked with the number of snoozed days (1, 3, or days until warning). |
| `OnSnoozed` | `Action<TrialSnoozedEventArgs>?` | `null` | `set` | `callback` | Invoked when a snooze option is chosen, with the option and local-midnight end instant. |
| `OnUpgraded` | `Action?` | `null` | `set` | `callback` | Invoked when the trial transitions into Upgraded. |
| `Class` | `string?` | `null` | `set` | `shared` | Optional extra CSS classes on the root element. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string?` | `not extracted` | `get` | `read-only` | Read-only announcement state exposed by the component. |
| `HasTrial` | `bool` | `not extracted` | `get` | `read-only` | Read-only has trial state exposed by the component. |
| `IsPopoverOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is popover open state exposed by the component. |
| `IsSnoozeMenuOpen` | `bool` | `not extracted` | `get` | `read-only` | Read-only is snooze menu open state exposed by the component. |
| `Status` | `TrialStatus` | `not extracted` | `get` | `read-only` | Read-only status state exposed by the component. |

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

### `TrialBannerCollapse` (enum)

What a TrialBanner becomes after it is dismissed or snoozed.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Pill` | `` | `0` | A compact header pill that opens the card in a popover. |
| `None` | `` | `1` | It renders nothing. |

### `TrialBannerLabels` (class)

Every word TrialBanner shows or says, in English by default (1:1 port of official `TKCode.Arc.TrialBannerLabels`). Replace the whole object to localize or reword; lines that carry values are format functions. Dates are local calendar days.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Days` | `Func<int, string>` | `` | A number of days: "1 day", "9 days". |
| `Date` | `Func<DateOnly, string>` | `` | A date in the copy: "Nov 5". |
| `Weekday` | `Func<DateOnly, string>` | `` | The end day in the warning copy, for an end two to six days away: "Thursday". |
| `EndsToday` | `string` | `` | The end day in the warning copy when the trial ends today. |
| `EndsTomorrow` | `string` | `` | The end day in the warning copy when the trial ends tomorrow. |
| `Region` | `Func<string, string>` | `` | The name of the banner and card region, from the plan: "Pro trial". |
| `EmptyTitle` | `string` | `` | The title, card heading and accessible name when there is no trial to show (no days and no end date). |
| `EmptyPill` | `string` | `` | The pill's label when there is no trial to show. |
| `DefaultWorkspace` | `string` | `` | The workspace in the copy when Workspace is empty. |
| `ActiveTitle` | `Func<string, string, string>` | `` | The banner's first line while days are left, from the days and the plan: "9 days left in your Pro trial". |
| `ActiveDetail` | `Func<string, string, string>` | `` | The banner's second line while days are left, from what is lost and the end date. |
| `WarningTitle` | `Func<string, string, string>` | `` | The banner's first line in the last days, from the plan and the end day: "Your Pro trial ends Thursday". |
| `WarningDetail` | `Func<int, string, string>` | `` | The banner's second line in the last days, from the days left (0 = less than a day) and what is lost. |
| `ExpiredTitle` | `Func<string, string>` | `` | The banner's first line once the trial has ended, from the plan. |
| `ExpiredDetail` | `Func<string, string, string>` | `` | The banner's second line once the trial has ended, from the workspace and what was lost. |
| `UpgradedTitle` | `Func<string, string>` | `` | The banner's first line once a payment method is on file, from the plan. |
| `UpgradedDetail` | `Func<string, string, string>` | `` | The banner's second line once a payment method is on file, from the workspace and what it keeps. |
| `CardActive` | `Func<string, string, string>` | `` | The card's subtitle while days are left, from the days and the end date: "9 days left · ends Nov 5". |
| `CardWarning` | `Func<string, string, string>` | `` | The card's subtitle in the last days, from the end day and date: "Ends Thursday, Nov 5". |
| `CardExpired` | `Func<string, string>` | `` | The card's subtitle once the trial has ended, from the end date. |
| `CardUpgraded` | `Func<string, string>` | `` | The card's subtitle once a payment method is on file, from the plan. |
| `KeepLead` | `string` | `` | The line above the feature list while the trial runs. |
| `LostLead` | `Func<string, string>` | `` | The line above the feature list once the trial has ended, from the workspace. |
| `KeptLead` | `Func<string, string>` | `` | The line above the feature list once a payment method is on file, from the workspace. |
| `PillActive` | `Func<string, string>` | `` | The pill's label while days are left, from the days: "9 days left". |
| `PillWarning` | `Func<string, string>` | `` | The pill's label in the last days, from the end day: "Ends Thursday". |
| `PillExpired` | `string` | `` | The pill's label once the trial has ended. |
| `PillUpgraded` | `Func<string, string>` | `` | The pill's label once a payment method is on file, from the plan. |
| `OpenDetails` | `string` | `` | What the pill does, after its label: it opens the card (pill variant) or the banner again (folded). |
| `AddPayment` | `string` | `` | The primary action. |
| `TryAgain` | `string` | `` | The primary action after checkout failed. |
| `ComparePlans` | `string` | `` | The secondary action. |
| `ManageBilling` | `string` | `` | The action once a payment method is on file. |
| `Snooze` | `string` | `` | The snooze button's name. |
| `Dismiss` | `string` | `` | The dismiss button's name. |
| `SnoozeTomorrow` | `string` | `` | The snooze menu's row for tomorrow. |
| `SnoozeThreeDays` | `string` | `` | The snooze menu's row for three days. |
| `SnoozeUntilWarning` | `Func<string, string>` | `` | The snooze menu's row that waits for the warning, from the first day of the warning. |
| `Opening` | `string` | `` | The line while checkout opens. |
| `Failed` | `string` | `` | The line after checkout failed. |
| `PlansNote` | `string` | `` | The short note when Compare plans has no handler. |
| `BillingNote` | `string` | `` | The short note when Manage billing has no handler. |
| `AnnounceUpgraded` | `Func<string, bool, string>` | `` | Announced when a payment method is on file, from the plan and whether the call was simulated. |
| `AnnounceFailed` | `string` | `` | Announced when checkout failed. |
| `AnnounceSnoozed` | `Func<string, string>` | `` | Announced after a snooze, from the date it ends. |
| `AnnounceDismissed` | `string` | `` | Announced after a dismiss. |

### `TrialBannerVariant` (enum)

How a TrialBanner is drawn.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Banner` | `` | `0` | A slim row for the top of an app: the ring, two lines of copy and the actions. |
| `Card` | `` | `1` | A sidebar card (up to 340 px wide) with the list of what the workspace loses. |
| `Pill` | `` | `2` | A compact header pill that opens the card in a popover. |

### `TrialFeature` (record)

Feature highlighted as expiring at the end of the trial. Backward-compatible with `new TrialFeature(label, detail)` while supporting optional Id and 24×24 Icon.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Detail` | `string?` | `` | Text data supplied by the consuming application. |
| `Id` | `string?` | `` | Stable identifier for the model instance. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |

### `TrialSnoozeOption` (enum)

The snooze choices of a TrialBanner.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Tomorrow` | `` | `0` | Until the start of tomorrow. |
| `ThreeDays` | `` | `1` | Until the start of the day three days from today (offered while more than three days are left). |
| `UntilWarning` | `` | `2` | Until the first day of the warning (offered while the warning has not started). |

### `TrialSnoozedEventArgs` (record)

The arguments of OnSnoozed: the chosen option and when the snooze ends.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Option` | `TrialSnoozeOption` | `` | Structured data supplied by the consuming application. |
| `Until` | `DateTimeOffset` | `` | Structured data supplied by the consuming application. |

### `TrialStatus` (enum)

Lifecycle status of a workspace trial in TrialBanner.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Active` | `` | `0` | Days left before the warning starts: the accent ring and the days in the copy. |
| `Warning` | `` | `1` | The last days (WarnAt): the warning tone, and the copy names the end day. |
| `Expired` | `` | `2` | The trial has ended: a lock in place of the ring, and the copy says what the workspace lost. |
| `Upgraded` | `` | `3` | A payment method is on file: a check in a full ring and a Manage billing action. |

## Implementation notes

Trial status banner, sidebar card, or compact header pill with popover (1:1 fidelity rebuild of official `TKCode.Arc.TrialBanner` with strictly 0 per-frame DOM rebuilds and 0 idle timers when settled or unmounted). Features a critically damped countdown ring (`0.24 s`, zero bounce), crossfading copy &amp; center marks (`100 ms` out / `160 ms` in + `2 px` rise), bounce-free `0.33 s` stage surface morph between Banner, Card, and Pill faces, responsive `&lt; 600 px` compact row layout, calendar-aware TimeProvider days &amp; snooze menu, async AddPaymentHandler checkout with busy spinner &amp; error recovery, and Light/Dark OKLCH palette compliance.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Features a critically damped countdown ring (`0.24 s`, zero bounce), crossfading copy &amp; center marks (`100 ms` out / `160 ms` in + `2 px` rise), bounce-free `0.33 s` stage surface morph between Banner, Card, and Pill faces, responsive `&lt; 600 px` compact row layout, calendar-aware TimeProvider days &amp; snooze menu, async AddPaymentHandler checkout with busy spinner &amp; error recovery, and Light/Dark OKLCH palette compliance.

## Responsive and platform behavior

- Features a critically damped countdown ring (`0.24 s`, zero bounce), crossfading copy &amp; center marks (`100 ms` out / `160 ms` in + `2 px` rise), bounce-free `0.33 s` stage surface morph between Banner, Card, and Pill faces, responsive `&lt; 600 px` compact row layout, calendar-aware TimeProvider days &amp; snooze menu, async AddPaymentHandler checkout with busy spinner &amp; error recovery, and Light/Dark OKLCH palette compliance.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive Playground

Switch between Banner, Card, and Pill faces, step through Active, Warning, Expired, Upgraded, and Empty states, open the calendar-aware Snooze menu, or run the 900 ms checkout flow — every ring spring, copy crossfade, and stage morph runs with 0 per-frame DOM rebuilds.

````csharp
new TrialBanner
{
    Variant = TrialBannerVariant.Banner,
    Plan = "Pro",
    Workspace = "Arc Studio",
    LossSummary = "SAML SSO and 14 seats",
    DaysLeft = 9,
    TrialDays = 14,
    WarnAt = 3,
};
````

### Four Lifecycle Stages

Active uses Accent, Warning shifts surface to WarningSubtle and names the end day, Expired swaps the ring mark to a Lock and pauses features, and Upgraded fills the ring in Success with a Check.

````csharp
new TrialBanner { Variant = TrialBannerVariant.Banner, DaysLeft = 9, WarnAt = 3 };
new TrialBanner { Variant = TrialBannerVariant.Banner, DaysLeft = 2, WarnAt = 3 };
new TrialBanner { Variant = TrialBannerVariant.Banner, DaysLeft = 0, WarnAt = 3 };
new TrialBanner { Variant = TrialBannerVariant.Banner, DaysLeft = 9, IsUpgraded = true };
````

### Async Checkout & Error Recovery

Provide AddPaymentHandler to wire real Stripe/billing checkout. Returning upgrades the banner; throwing enters the Failed phase with Try again recovery and a polite live-region announcement.

````csharp
new TrialBanner
{
    Variant = TrialBannerVariant.Card,
    Plan = "Pro",
    DaysLeft = 3,
    WarnAt = 3,
    AddPaymentHandler = async ct =>
    {
        await Task.Delay(700, ct);
        if (simulateError) throw new InvalidOperationException("Checkout failed.");
    },
};
````

### Pill Variant & Popover Card

Compact 30 px header capsule with an 18 px countdown ring; clicking opens the 300 px feature card in a popover directly below.

````csharp
new TrialBanner { Variant = TrialBannerVariant.Pill, Plan = "Pro", DaysLeft = 2, WarnAt = 3 };
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Growth/Ai/TrialBanner.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
