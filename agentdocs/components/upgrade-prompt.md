# Upgrade prompt

> Contextual plan upgrade card unlocking higher AI quotas.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.UpgradePrompt`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Growth`
- Gallery: https://awaui.com/arc/ai/upgrade-prompt
- Canonical markdown: https://awaui.com/arc/components/upgrade-prompt.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need contextual plan upgrade card unlocking higher AI quotas.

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
new UpgradePrompt
{
    Used = 480,
    Limit = 500,
    Unit = "AI credits",
    ResetsOn = "Nov 1",
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `ContainerWidthOverride` | `double?` | `null` | `set` | `configuration` | Optional explicit width override (in px) for deterministic narrow-breakpoint testing (&lt; 420 px). |
| `Description` | `string?` | `null` | `set` | `configuration` | Replaces the line under the offer's title. Null writes it from the plan and reset date. |
| `Interval` | `UpgradePromptInterval` | `Yearly` | `set` | `configuration` | Active billing cadence (Monthly or Yearly) driving the gliding pill and rolling price odometer. |
| `KeepSuccessOnContinue` | `bool` | `false` | `set` | `configuration` | When true, clicking Continue invokes OnContinue without resetting back to Offer. |
| `Labels` | `UpgradePromptLabels` | `Default` | `set` | `configuration` | Complete localization table for all copy, notes, buttons, and polite screen-reader announcements. |
| `Limit` | `double` | `500` | `set` | `configuration` | The current plan's limit (default 500). At or over it the meter reads Limit reached. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `Plan` | `UpgradePromptPlan?` | `Default Pro plan` | `set` | `configuration` | Offered plan with monthly/yearly prices, currency, unlocks, and new limits. Set explicitly to null for the empty state. |
| `ResetsOn` | `string` | `"Nov 1"` | `set` | `configuration` | When the current limit resets ("Nov 1"). |
| `SimulatedDuration` | `TimeSpan` | `1100 ms` | `set` | `configuration` | Duration of the built-in simulated upgrade when UpgradeHandler is null. |
| `Title` | `string?` | `null` | `set` | `configuration` | Replaces the limit title of the offer. Null writes it from the usage. |
| `Unit` | `string` | `"AI credits"` | `set` | `configuration` | What is counted, plural ("AI credits", "seats", "generations"). |
| `Used` | `double` | `480` | `set` | `configuration` | How much of the limit is used (default 480). |
| `OnContinue` | `Action?` | `null` | `set` | `callback` | Raised by Continue on the success state (resets to offer unless KeepSuccessOnContinue is true). |
| `OnDismiss` | `Action?` | `null` | `set` | `callback` | Raised by Maybe later when entering Reminder. |
| `OnIntervalChanged` | `Action<UpgradePromptInterval>?` | `null` | `set` | `callback` | Raised when the billing interval button is clicked. |
| `OnReady` | `Action<UpgradePrompt>?` | `null` | `set` | `callback` | Optional callback invoked after mount with this instance (useful for imperative control &amp; tests). |
| `OnUpgrade` | `Action<UpgradePromptPlan, UpgradePromptInterval>?` | `null` | `set` | `callback` | Backward-compatible callback invoked when an upgrade starts. |
| `OnUpgradeFailed` | `Action<UpgradePromptSelection, Exception>?` | `null` | `set` | `callback` | Raised when UpgradeHandler throws. |
| `OnUpgraded` | `Action<UpgradePromptSelection>?` | `null` | `set` | `callback` | Raised once the upgrade succeeds, after entering Success. |
| `UpgradeHandler` | `Func<UpgradePromptSelection, CancellationToken, Task>?` | `null (simulated)` | `set` | `callback` | Async upgrade handler; throwing displays the error in the reserved billing-note slot with Try again. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentSelection` | `UpgradePromptSelection` | `not extracted` | `get` | `read-only` | What Upgrade would start now: the plan, interval, today's charge, and ISO currency code. |
| `ErrorMessage` | `string?` | `not extracted` | `get` | `read-only` | Read-only error message state exposed by the component. |
| `IsEmpty` | `bool` | `not extracted` | `get` | `read-only` | Read-only is empty state exposed by the component. |
| `IsNarrow` | `bool` | `not extracted` | `get` | `read-only` | Read-only is narrow state exposed by the component. |
| `ShownPlan` | `UpgradePromptPlan` | `not extracted` | `get` | `read-only` | Read-only shown plan state exposed by the component. |
| `State` | `UpgradePromptState` | `not extracted` | `get` | `read-only` | Read-only state state exposed by the component. |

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

### `UpgradePromptFeature` (record)

One unlock an UpgradePromptPlan lists in the offer, such as more credits or a better model. Backward compatible with the original 2-argument `(Id, Label)` positional record while supporting optional Mark glyph and MarkColor.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Mark` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `` | Structured data supplied by the consuming application. |

### `UpgradePromptInterval` (enum)

Billing cadence toggle for UpgradePrompt (1:1 with official `TKCode.Arc.UpgradePromptInterval`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Monthly` | `` | `0` | Billed every month at the monthly price. |
| `Yearly` | `` | `1` | Billed once a year at the yearly per-month price times twelve. |

### `UpgradePromptLabels` (class)

Every word an UpgradePrompt shows or announces, in English by default (1:1 port of official `TKCode.Arc.UpgradePromptLabels`). Replace the instance to translate or reword; sentences with values are functions so word order can change.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Region` | `Func<string, string>` | `` | The accessible name of the card; the argument is the plan. |
| `TitleAtLimit` | `Func<string, string, string>` | `` | The title at or over the limit; the arguments are the limit and the unit. |
| `TitleBelowLimit` | `Func<string, string, string>` | `` | The title below the limit; the arguments are what is left and the unit. |
| `Description` | `Func<string, string, string, string, string>` | `` | The line under the title in the offer; the arguments are the plan, its limit, the unit and the reset date. |
| `EmptyTitle` | `string` | `` | The title of the empty card (no plan to offer). |
| `EmptyUpgrade` | `string` | `` | The disabled Upgrade button of the empty card. |
| `SuccessTitle` | `Func<string, string>` | `` | The title once the upgrade succeeded; the argument is the plan. |
| `SuccessDescription` | `string` | `` | The line under the success title. |
| `ReminderTitle` | `string` | `` | The title of the reminder after Maybe later. |
| `ReminderDescription` | `Func<string, string, string>` | `` | The line under the reminder title; the arguments are the unit and the reset date. |
| `MeterLabel` | `Func<string, string>` | `` | The label over the usage meter; the argument is the unit ("AI credits"). |
| `MeterCount` | `Func<string, string, string>` | `` | The counts beside the meter label; the arguments are the used amount and the limit. |
| `MeterValue` | `Func<string, string, string, string>` | `` | The meter's accessible value; the arguments are the used amount, the limit and the unit. |
| `LimitReached` | `string` | `` | The meter status at or over the limit. |
| `Left` | `Func<string, string, string>` | `` | The meter status below the limit; the arguments are what is left and the unit. |
| `ResetsOn` | `Func<string, string>` | `` | The meter note at the limit; the argument is the reset date. |
| `PlanLimit` | `Func<string, string>` | `` | The meter note after the upgrade; the argument is the plan. |
| `PerMonth` | `string` | `` | The period after the rolling price. |
| `BilledYearly` | `Func<string, string>` | `` | The note under a yearly price; the argument is the yearly charge ("$192"). |
| `BilledMonthly` | `string` | `` | The note under a monthly price. |
| `PriceText` | `Func<string, string, string>` | `` | The accessible price; the arguments are the per month price and the billing note. |
| `Monthly` | `string` | `` | The Monthly option of the billing toggle. |
| `Yearly` | `string` | `` | The Yearly option of the billing toggle. |
| `BillingPeriod` | `string` | `` | The accessible name of the billing toggle. |
| `SavePercent` | `Func<int, string>` | `` | The badge on Yearly; the argument is the saving in percent. |
| `Unlocks` | `Func<string, string>` | `` | The heading over the unlocks; the argument is the plan. |
| `NewLimits` | `string` | `` | The heading over the new limits. |
| `Charged` | `Func<string, string>` | `` | The note under the new limits; the argument is the amount charged ("$192"). |
| `SimulatedCharge` | `string` | `` | The note under the new limits when the upgrade was simulated. |
| `ReminderLine` | `Func<string, string>` | `` | The reminder's main line; the argument is the unit. |
| `ReminderHint` | `Func<string, string>` | `` | The reminder's second line; the argument is the plan. |
| `Upgrade` | `Func<string, string>` | `` | The Upgrade button; the argument is the plan. |
| `Upgrading` | `string` | `` | The Upgrade button while the upgrade runs. |
| `TryAgain` | `string` | `` | The Upgrade button after an error. |
| `MaybeLater` | `string` | `` | The dismiss button. |
| `Continue` | `string` | `` | The button of the success state. |
| `SeeAgain` | `Func<string, string>` | `` | The button of the reminder; the argument is the plan. |
| `GenericError` | `string` | `` | The message when the upgrade failed without a message of its own. |
| `AnnounceUpgrading` | `Func<string, string>` | `` | Announced when the upgrade starts; the argument is the plan. |
| `AnnounceSimulating` | `Func<string, string>` | `` | Announced when a simulated upgrade starts; the argument is the plan. |
| `AnnounceUpgraded` | `Func<string, string, string, string>` | `` | Announced when the upgrade succeeded; the arguments are the plan, its limit and the unit. |
| `AnnounceFailed` | `Func<string, string>` | `` | Announced when the upgrade failed; the argument is the message. |
| `AnnounceReminder` | `Func<string, string>` | `` | Announced after Maybe later; the argument is the reset date. |

### `UpgradePromptLimit` (record)

One of the new limits an UpgradePrompt lists once the upgrade succeeded (1:1 `TKCode.Arc`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Value` | `string` | `` | Primary value carried by the model. |
| `Mark` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `` | Structured data supplied by the consuming application. |

### `UpgradePromptPlan` (record)

Target plan details offered by UpgradePrompt (1:1 with `TKCode.Arc.UpgradePromptPlan` while preserving 100% backward compatibility with the 5/6-argument positional constructor).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `MonthlyPrice` | `decimal` | `` | Numeric value supplied by the consuming application. |
| `YearlyPrice` | `decimal` | `` | Numeric value supplied by the consuming application. |
| `NewLimit` | `double` | `` | Numeric value supplied by the consuming application. |
| `Features` | `IReadOnlyList<UpgradePromptFeature>` | `` | Collection data supplied by the consuming application. |
| `CurrencySymbol` | `string` | `` | Text data supplied by the consuming application. |
| `Limits` | `IReadOnlyList<UpgradePromptLimit>?` | `` | Collection data supplied by the consuming application. |
| `Currency` | `string?` | `` | Text data supplied by the consuming application. |
| `Limit` | `double` | `` | Numeric value supplied by the consuming application. |
| `EffectiveCurrency` | `string` | `` | Text data supplied by the consuming application. |

### `UpgradePromptSelection` (record)

What the person chose: the plan, the interval, the amount charged today, and its currency (1:1 `TKCode.Arc`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Plan` | `UpgradePromptPlan` | `` | Structured data supplied by the consuming application. |
| `Interval` | `UpgradePromptInterval` | `` | Structured data supplied by the consuming application. |
| `Amount` | `decimal` | `` | Numeric value supplied by the consuming application. |
| `Currency` | `string` | `` | Text data supplied by the consuming application. |

### `UpgradePromptState` (enum)

Presentation state of UpgradePrompt (1:1 with official `TKCode.Arc.UpgradePromptState`). All states share one cell, so the card keeps its size across Offer, Processing, Error, Success, and Reminder.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Offer` | `` | `0` | The offer: the limit, the price with the billing toggle, the unlocks, Maybe later and Upgrade. |
| `Processing` | `` | `1` | The upgrade is running: Upgrade shows a spinner and stays focusable; the toggle and Maybe later are off. |
| `Error` | `` | `2` | The upgrade failed: the message shows under the price and Upgrade reads Try again. |
| `Success` | `` | `3` | The plan is active: the meter settles to the new limit and the new limits are listed with Continue. |
| `Reminder` | `` | `4` | After Maybe later: a calm reminder of when the limit resets, with See Pro again. |

## Implementation notes

Contextual SaaS quota-limit upgrade card (1:1 fidelity rebuild of official `TKCode.Arc.UpgradePrompt`) engineered for extreme performance with strictly 0 per-frame DOM rebuilds and 0 idle timers: Retained DrawingSurface header (36 px tinted badge with pop-swapped glyph, 18/24 semibold title, 2-line 14/20 description crossfading in place). Retained DrawingSurface usage quota meter with 8 px clipped pill bar animating on `FillSpring (0.5 s, bounce 0)` so the rounded end never stretches, settling to the new plan limit in `Success` green upon upgrade. Retained DrawingSurface rolling price odometer (`PriceRoll = Spring(0.28 s, bounce 0)`) with tabular numerals and per-digit vertical reel clip, paired with a bounce-free spring gliding Monthly ↔ Yearly billing toggle and automatic savings badge. Constant-height overlapping grid cell for Offer / Success / Reminder body and footer panels (100 ms exit, 100 ms delay + 160 ms enter with 4 px rise) so the card never changes size across states. Async UpgradeHandler with rotating `LoaderCircle` spinner, cancellation on unmount/reset, error recovery (`Try again`) in the reserved billing-note slot, deterministic UIClock simulation, Light/Dark OKLCH parity, and `Full`/`Reduced`/`Off` motion compliance.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Retained DrawingSurface usage quota meter with 8 px clipped pill bar animating on `FillSpring (0.5 s, bounce 0)` so the rounded end never stretches, settling to the new plan limit in `Success` green upon upgrade.
- Retained DrawingSurface rolling price odometer (`PriceRoll = Spring(0.28 s, bounce 0)`) with tabular numerals and per-digit vertical reel clip, paired with a bounce-free spring gliding Monthly ↔ Yearly billing toggle and automatic savings badge.
- Async UpgradeHandler with rotating `LoaderCircle` spinner, cancellation on unmount/reset, error recovery (`Try again`) in the reserved billing-note slot, deterministic UIClock simulation, Light/Dark OKLCH parity, and `Full`/`Reduced`/`Off` motion compliance.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- Contextual SaaS quota-limit upgrade card (1:1 fidelity rebuild of official `TKCode.Arc.UpgradePrompt`) engineered for extreme performance with strictly 0 per-frame DOM rebuilds and 0 idle timers: Retained DrawingSurface header (36 px tinted badge with pop-swapped glyph, 18/24 semibold title, 2-line 14/20 description crossfading in place).

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive Playground

Toggle Monthly ↔ Yearly to watch the gliding pill and spring price odometer roll in place, click Upgrade to run the simulated flow and watch the quota bar settle to 2,000 credits, or click Maybe later for the constant-height reminder — all with 0 per-frame DOM rebuilds.

````csharp
new UpgradePrompt
{
    Used = 480,
    Limit = 500,
    Unit = "AI credits",
    ResetsOn = "Nov 1",
};
````

### Async UpgradeHandler & Error Recovery

Demonstrates a real async UpgradeHandler: toggle simulated payment failure to see the Danger CircleAlert message appear in the reserved billing-note slot without shifting card height, then retry cleanly.

````csharp
new UpgradePrompt
{
    Used = 500,
    Limit = 500,
    UpgradeHandler = async (selection, ct) =>
    {
        await Task.Delay(700, ct);
        if (failNext) throw new InvalidOperationException("Card was declined. Update billing details.");
    },
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Growth/Ai/UpgradePrompt.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
