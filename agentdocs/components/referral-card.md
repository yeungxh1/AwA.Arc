# Referral card

> Credit referral invite card with copyable link.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.ReferralCard`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Growth`
- Gallery: https://awaui.com/arc/ai/referral-card
- Canonical markdown: https://awaui.com/arc/components/referral-card.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need credit referral invite card with copyable link.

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
new ReferralCard
{
    Reward = 20,
    Currency = "USD",
    InviteLink = "https://arc.app/r/maya-84k2",
    Milestone = new ReferralMilestone(5, "3 months free Pro", "Applied automatically to your next invoice"),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Currency` | `string` | `"USD"` | `set` | `configuration` | ISO 4217 currency code used to format Reward and earned totals (default "USD"). |
| `Description` | `string?` | `null` | `set` | `configuration` | Subtitle under the heading. When null, computed from Reward and Labels. |
| `EmailSubject` | `string?` | `null` | `set` | `configuration` | Optional email subject when sharing via Email. |
| `InviteLink` | `string` | `"https://arc.app/r/maya-84k2"` | `set` | `configuration` | Shareable invite URL. The domain renders muted and the code in full foreground color. |
| `Labels` | `ReferralCardLabels` | `Default` | `set` | `configuration` | Complete localization table for visible copy, hints, errors, and polite live announcements. |
| `Link` | `string` | `"https://arc.app/r/maya-84k2"` | `set` | `configuration` | Alias for InviteLink matching official `TKCode.Arc.ReferralCard.Link`. |
| `MaxInvites` | `int` | `10` | `set` | `configuration` | Maximum email chips allowed in a single invite batch. |
| `Milestone` | `ReferralMilestone?` | `null` | `set` | `configuration` | Bonus milestone unlocked after reaching a target count of earned referrals. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `NetworkShareUrlFormat` | `string?` | `null` | `set` | `configuration` | URL template for Network supporting `{url}` and `{text}`. |
| `PostShareUrlFormat` | `string?` | `null` | `set` | `configuration` | URL template for Post supporting `{url}` and `{text}`. |
| `Reward` | `int` | `20` | `set` | `configuration` | Credit each side earns in whole currency units (default 20 → "$20"). Set 0 to omit amounts. |
| `ShareMessage` | `string?` | `null` | `set` | `configuration` | Optional message accompanying the link in share channels. |
| `ShowMilestone` | `bool` | `true` | `set` | `configuration` | Shows or hides the milestone bar section (default true). |
| `Simulate` | `bool?` | `null` | `set` | `configuration` | Whether to play simulation beats and advance simulated sends through funnel stages. Null defaults to true when using Simulation. |
| `Simulation` | `ReferralCardSimulation?` | `ReferralCardSimulation` | `set` | `configuration` | Simulation program shown while Referrals is null. Set explicitly to null for an empty card. |
| `Title` | `string?` | `null` | `set` | `configuration` | Heading text. When null, computed from Reward and Labels ("Give $20, get $20"). |
| `Referrals` | `IReadOnlyList<ReferralEntry>?` | `null (uses Simulation)` | `set` | `data` | Explicit list of referrals (newest first) driving funnel counts, milestone, and list. |
| `InviteHandler` | `Func<IReadOnlyList<string>, CancellationToken, Task>?` | `null (simulated)` | `set` | `callback` | Async send callback with spinner state, cancellation on unmount, and inline error recovery. |
| `OnCopyLink` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the user copies the invite link. |
| `OnInvite` | `Action<string>?` | `null` | `set` | `callback` | Invoked for each email address sent via the invite composer. |
| `OnInvitesSent` | `Action<ReferralInvitesEventArgs>?` | `null` | `set` | `callback` | Raised after an invite batch is sent (or simulated). |
| `OnMilestoneReached` | `Action<ReferralMilestone>?` | `null` | `set` | `callback` | Invoked once when earned referrals cross the milestone goal. |
| `OnReady` | `Action<ReferralCard>?` | `null` | `set` | `callback` | Invoked once mounted with this component instance. |
| `OnShare` | `Action<ReferralShareChannel, string>?` | `null` | `set` | `callback` | Invoked when a share channel button is clicked. |
| `OnShareRequested` | `Action<ReferralShareEventArgs>?` | `null` | `set` | `callback` | Raised when a share button is clicked with a ready URL; set Handled to mark as handled. |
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

### `ReferralCardLabels` (class)

Complete localization table for every visible string and screen-reader announcement in ReferralCard (1:1 port of official `TKCode.Arc.ReferralCardLabels`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `Func<string, string>` | `` | Display title shown in the UI. |
| `Description` | `Func<string, string>` | `` | Human-readable descriptive text. |
| `TitleWithoutReward` | `string` | `` | Text data supplied by the consuming application. |
| `DescriptionWithoutReward` | `string` | `` | Text data supplied by the consuming application. |
| `LinkLabel` | `string` | `` | Text data supplied by the consuming application. |
| `Copy` | `string` | `` | Text data supplied by the consuming application. |
| `Copied` | `string` | `` | Text data supplied by the consuming application. |
| `CopyLink` | `string` | `` | Text data supplied by the consuming application. |
| `LinkCopied` | `string` | `` | Text data supplied by the consuming application. |
| `SharePost` | `string` | `` | Text data supplied by the consuming application. |
| `ShareNetwork` | `string` | `` | Text data supplied by the consuming application. |
| `ShareEmail` | `string` | `` | Text data supplied by the consuming application. |
| `Shared` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ShareSimulated` | `string` | `` | Text data supplied by the consuming application. |
| `EmailLabel` | `string` | `` | Text data supplied by the consuming application. |
| `EmailPlaceholder` | `string` | `` | Text data supplied by the consuming application. |
| `Send` | `string` | `` | Text data supplied by the consuming application. |
| `RemoveChip` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `NotValid` | `string` | `` | Text data supplied by the consuming application. |
| `HintIdle` | `string` | `` | Text data supplied by the consuming application. |
| `HintReady` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `HintSending` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `HintSent` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `HintSimulated` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ErrorInvalid` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ErrorFixChips` | `string` | `` | Text data supplied by the consuming application. |
| `ErrorDuplicate` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ErrorAlreadyInvited` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ErrorLimit` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ErrorEmpty` | `string` | `` | Text data supplied by the consuming application. |
| `ErrorSend` | `string` | `` | Text data supplied by the consuming application. |
| `Invited` | `string` | `` | The invite went out; the friend has not signed up yet. |
| `SignedUp` | `string` | `` | The friend created an account but has not paid yet. |
| `Earned` | `string` | `` | The friend subscribed, so both sides earned the reward. |
| `StageInvited` | `string` | `` | Text data supplied by the consuming application. |
| `StageSignedUp` | `string` | `` | Text data supplied by the consuming application. |
| `StageEarned` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `MilestoneToGo` | `Func<int, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `MilestoneUnlocked` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `MilestoneValue` | `Func<int, int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `MilestoneName` | `string` | `` | Text data supplied by the consuming application. |
| `MilestoneAnnouncement` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `ListLabel` | `string` | `` | Text data supplied by the consuming application. |
| `ListEmpty` | `string` | `` | Text data supplied by the consuming application. |
| `StageAnnouncement` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Date` | `Func<DateTimeOffset, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `ReferralCardSimulation` (class)

A referral program for ReferralCard to play while Referrals is null: its starting list and optional beats that move friends through the funnel stages.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Referrals` | `IReadOnlyList<ReferralEntry>` | `` | Everyone invited when the program starts, newest first. |
| `Beats` | `IReadOnlyList<ReferralCardSimulationBeat>` | `` | Ordered beats that advance referrals through stages. |

### `ReferralCardSimulationBeat` (class)

One beat of a ReferralCardSimulation: after Delay, the referral Id moves to Stage (taking Name when it has none yet).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Delay` | `TimeSpan` | `` | Pause before this beat at full motion (halved under reduced motion). |
| `Id` | `string` | `` | The referral id to update. |
| `Stage` | `ReferralStage` | `` | The target stage for this beat. |
| `Name` | `string?` | `` | Optional friend name assigned when the referral does not yet have one. |

### `ReferralEntry` (record)

A single referral record displayed inside ReferralCard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | The referral id to update. |
| `Email` | `string` | `` | An email from the user's own mail app (mail glyph and `mailto:` link). |
| `Stage` | `ReferralStage` | `` | The target stage for this beat. |
| `Name` | `string?` | `` | Optional friend name assigned when the referral does not yet have one. |
| `InvitedLabel` | `string?` | `` | Text data supplied by the consuming application. |
| `InvitedAt` | `DateTimeOffset?` | `` | Optional timestamp for when the invite was sent; formatted via Date when InvitedLabel is null. |

### `ReferralInvitesEventArgs` (class)

Event payload raised after invites have been sent (or simulated) in ReferralCard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Emails` | `IReadOnlyList<string>` | `` | The email addresses that were sent, in order. |
| `IsSimulated` | `bool` | `` | True when no InviteHandler was configured and the send was simulated. |

### `ReferralMilestone` (record)

Bonus milestone unlocked after reaching a target count of earned referrals.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Goal` | `int` | `` | Numeric value supplied by the consuming application. |
| `Reward` | `string` | `` | Text data supplied by the consuming application. |
| `Detail` | `string?` | `` | Text data supplied by the consuming application. |

### `ReferralShareChannel` (enum)

Share destination channel for ReferralCard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Post` | `` | `0` | A public post on a social network (send glyph). |
| `Network` | `` | `1` | A share to a professional network or group (people glyph). |
| `Email` | `` | `2` | An email from the user's own mail app (mail glyph and `mailto:` link). |

### `ReferralShareEventArgs` (class)

Event payload raised when a share button is pressed in ReferralCard. Set Handled to true when the host app opens Url; otherwise the card treats the share as simulated.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Channel` | `ReferralShareChannel` | `` | The share channel button that was pressed. |
| `Url` | `string` | `` | A ready share URL built via BuildShareUrl. |
| `Link` | `string` | `` | The full invite link. |
| `Message` | `string?` | `` | The optional message accompanying the link. |
| `Handled` | `bool` | `` | Set to true by a listener that handled opening Url. |

### `ReferralStage` (enum)

Progress stage of an invited friend in ReferralCard.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Invited` | `` | `0` | The invite went out; the friend has not signed up yet. |
| `SignedUp` | `` | `1` | The friend created an account but has not paid yet. |
| `Earned` | `` | `2` | The friend subscribed, so both sides earned the reward. |

## Implementation notes

SaaS give-and-get referral reward card (1:1 fidelity rebuild of official `TKCode.Arc.ReferralCard` with extreme performance: retained DrawingSurface layers driven by a single UIClock loop, strictly 0 per-frame DOM rebuilds, and 0 idle timers when settled or unmounted).

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- No component-specific motion notes were extracted. Respect ArcThemeManager.MotionLevel and never force animation when reduced motion is requested.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- SaaS give-and-get referral reward card (1:1 fidelity rebuild of official `TKCode.Arc.ReferralCard` with extreme performance: retained DrawingSurface layers driven by a single UIClock loop, strictly 0 per-frame DOM rebuilds, and 0 idle timers when settled or unmounted).

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive Playground

Copy the referral link to watch the Copy → Check spring morph, press a share button for channel confirmation, type or paste multiple emails separated by commas/spaces/Enter to stage chips (invalid addresses turn danger with an alert glyph), and press Send to watch the spinner, height-spring row reveal, rolling odometers, and milestone fill — all with 0 per-frame DOM rebuilds.

````csharp
new ReferralCard
{
    Reward = 20,
    Currency = "USD",
    InviteLink = "https://arc.app/r/maya-84k2",
    Milestone = new ReferralMilestone(5, "3 months free Pro", "Applied automatically to your next invoice"),
};
````

### Live Simulation Beats

Pass ReferralCardSimulation.CreateDefault(includeBeats: true) to watch invited friends sign up and subscribe in place while the earned odometer rolls up and the segmented milestone bar fills smoothly.

````csharp
new ReferralCard
{
    Simulation = ReferralCardSimulation.CreateDefault(includeBeats: true),
};
````

### Async InviteHandler with Failure Recovery

Wire InviteHandler to your backend endpoint. The Send button displays a rotating spinner while awaiting; if the first request fails, staged email chips stay intact with an inline danger alert so the user can retry.

````csharp
new ReferralCard
{
    InviteHandler = async (emails, ct) =>
    {
        await referralApi.SendInvitesAsync(emails, ct);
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

- `src/AwA.Arc.Special.Growth/Ai/ReferralCard.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
