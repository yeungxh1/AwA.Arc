# Social proof toast

> Live signup/adoption social proof notification toast.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.SocialProofToast`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Growth`
- Gallery: https://awaui.com/arc/ai/social-proof-toast
- Canonical markdown: https://awaui.com/arc/components/social-proof-toast.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need live signup/adoption social proof notification toast.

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
new SocialProofToast
{
    Simulation = SocialProofToastSimulation.CreateSample(),
    Prefill = 3,
    MaxVisible = 3,
    IsSelectable = true,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Whether the stack automatically cycles through events (default true). |
| `ExpandOnHover` | `bool` | `true` | `set` | `configuration` | Fans the stack out while it is hovered or holds keyboard focus (default true). |
| `InitialDelay` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Time before the first toast when not prefilled (default 800 ms). |
| `Interval` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Time between toasts (default 3.6 s). The countdown keeps its remaining time across hover and focus pauses. |
| `IntervalMs` | `int` | `3600` | `set` | `configuration` | Time between toasts in milliseconds (default 3600). Synced with Interval. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Pauses the cycle from outside, for example while a modal or cookie banner is open. |
| `IsSelectable` | `bool` | `false` | `set` | `configuration` | Makes each toast clickable to raise OnSelect. |
| `Labels` | `SocialProofToastLabels` | `SocialProofToastLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `Limit` | `int?` | `null` | `set` | `configuration` | Stops after this many toasts in a session, so the page stays calm. Null shows toasts indefinitely. |
| `Loop` | `bool` | `true` | `set` | `configuration` | Starts the feed over when it ends. False stops after the last event (default true). |
| `MaxVisible` | `int` | `3` | `set` | `configuration` | How many toasts stack at once (1..5, default 3). Older ones fade out from the back. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Overrides the global ArcMotionLevel for this stack. |
| `Position` | `SocialProofToastPosition` | `Inline` | `set` | `configuration` | Inline in layout or pinned to BottomLeft, BottomRight, TopLeft, or TopRight (top corners stack downward). |
| `Prefill` | `int` | `0` | `set` | `configuration` | How many toasts already show when the stack appears, without an entrance. |
| `ShowDwellHairline` | `bool` | `true` | `set` | `configuration` | Shows a subtle dwell progress hairline along the bottom edge of the front toast (default true). |
| `Simulation` | `SocialProofToastSimulation?` | `null` | `set` | `configuration` | Simulated feed whose relative times are recomputed fresh on each pass so copy never drifts. |
| `Events` | `IReadOnlyList<SocialProofEvent>?` | `Default feed` | `set` | `data` | Ordered feed (oldest first). Wins over Simulation when non-empty. |
| `OnDismiss` | `Action<SocialProofEvent>?` | `null` | `set` | `callback` | Raised when a visitor dismisses a toast. |
| `OnReady` | `Action<SocialProofToast>?` | `null` | `set` | `callback` | Optional callback invoked after mount with this instance (useful for imperative control &amp; tests). |
| `OnSelect` | `Action<SocialProofEvent>?` | `null` | `set` | `callback` | Raised when a visitor clicks/activates a toast while selectable. |
| `OnShown` | `Action<SocialProofEvent>?` | `null` | `set` | `callback` | Raised each time a toast appears, for impression tracking. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsCycling` | `bool` | `not extracted` | `get` | `read-only` | Read-only is cycling state exposed by the component. |
| `IsFanned` | `bool` | `not extracted` | `get` | `read-only` | Read-only is fanned state exposed by the component. |
| `IsHovered` | `bool` | `not extracted` | `get` | `read-only` | Read-only is hovered state exposed by the component. |
| `Remaining` | `double` | `not extracted` | `get` | `read-only` | Read-only remaining state exposed by the component. |
| `ShownCount` | `int` | `not extracted` | `get` | `read-only` | Read-only shown count state exposed by the component. |
| `VisibleEvents` | `IReadOnlyList<SocialProofEvent>` | `not extracted` | `get` | `read-only` | The events currently on screen, front first (excluding exiting toasts). |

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

### `SocialProofActor` (enum)

Who a SocialProofEvent is about, which decides how its mark is drawn.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Person` | `` | `0` | A person: a round avatar with their portrait/mark, or their initials. |
| `Company` | `` | `1` | A company: a rounded square with its logo mark, or the first letter of its name. |

### `SocialProofEvent` (record)

One entry in a SocialProofToast feed: a person or a company, what they did, and when. 100% backward compatible with existing AwA.Arc positional record constructors and 1:1 with official `TKCode.Arc.SocialProofEvent`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Action` | `string` | `` | Text data supplied by the consuming application. |
| `Meta` | `string?` | `` | Text data supplied by the consuming application. |
| `TimeText` | `string?` | `` | Text data supplied by the consuming application. |
| `Actor` | `SocialProofActor` | `` | Structured data supplied by the consuming application. |
| `IsVerified` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `VerifiedLabel` | `string?` | `` | Text data supplied by the consuming application. |
| `Time` | `DateTimeOffset?` | `` | Structured data supplied by the consuming application. |
| `Logo` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `AvatarTint` | `Color?` | `` | Structured data supplied by the consuming application. |
| `ShowsVerified` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `Sentence` | `string` | `` | Text data supplied by the consuming application. |

### `SocialProofToastLabels` (class)

Every word SocialProofToast shows or announces, in English by default (1:1 port of official `TKCode.Arc.SocialProofToastLabels`). Replace the whole object to localize or reword.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Region` | `string` | `` | The accessible name of the stack's region. |
| `Verified` | `string` | `` | The verified badge's label when the event does not give its own. |
| `Separator` | `string` | `` | What goes between the meta and the time. |
| `JustNow` | `string` | `` | A time less than a minute ago. |
| `MinutesAgo` | `Func<long, string>` | `` | A time minutes ago: "4 min ago". |
| `HoursAgo` | `Func<long, string>` | `` | A time hours ago: "2 h ago". |
| `DaysAgo` | `Func<long, string>` | `` | A time days ago: "3 d ago". |
| `Dismiss` | `Func<string, string>` | `` | The name of a toast's dismiss button, from its sentence: "Dismiss: Sofia started a Pro trial". |
| `DismissedStatus` | `Func<string, string>` | `` | What the polite status announces after a dismissal, from the toast's sentence. |

### `SocialProofToastPosition` (enum)

Where a SocialProofToast sits.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Inline` | `` | `0` | In the layout, filling its container's width (docs and previews). New toasts arrive at the bottom. |
| `BottomLeft` | `` | `1` | Pinned to the viewport's bottom left corner, 24px from the edges. |
| `BottomRight` | `` | `2` | Pinned to the viewport's bottom right corner, 24px from the edges. |
| `TopLeft` | `` | `3` | Pinned to the viewport's top left corner, 24px from the edges; the stack grows downward. |
| `TopRight` | `` | `4` | Pinned to the viewport's top right corner, 24px from the edges; the stack grows downward. |

### `SocialProofToastSimulation` (class)

A simulated feed for a SocialProofToast that has no Events, with times measured back from the start of each pass (1:1 port of `TKCode.Arc.SocialProofToastSimulation`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Events` | `IReadOnlyList<SocialProofToastSimulationEvent>` | `` | The events, oldest first. |

### `SocialProofToastSimulationEvent` (class)

One entry of a SocialProofToastSimulation: an event and how long before each pass it happened.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Event` | `SocialProofEvent?` | `` | What happened and who did it. Its Time is replaced by now minus Ago on every pass. |
| `Ago` | `TimeSpan` | `` | How long before the pass started it happened, so the feed reads "14 min ago" on every pass instead of drifting. |

## Implementation notes

Depth-stacked live social proof notifications for landing and pricing pages (1:1 fidelity rebuild of official `TKCode.Arc.SocialProofToast`) engineered for extreme performance with strictly 0 per-frame DOM rebuilds and 0 idle timers: Single retained DrawingSurface rendering the depth-stacked toast deck, avatar/monogram/logo marks, single-line title, meta/time + verified badge row, dismiss button, and subtle bottom dwell progress hairline. Bounce-free `MoveSpring (0.24 s, bounce 0)` for entrance rise (16 px), stepping back (10 px, -5% scale per depth), hover/focus fan-out (8 px gap), and gap closing on dismiss, with covered back-card content fading out in 160 ms. Hover and keyboard focus pause the dwell countdown while preserving remaining time and fan the stack out; `Escape` dismisses the focused or front toast and announces politely via `aria-live="polite"`. Supports real event feeds (Events), Push for live incoming events, Simulation passes with non-drifting relative times, Prefill, Limit, Loop, Labels localization, Light/Dark OKLCH parity, and `Full`/`Reduced`/`Off` motion compliance.

## Accessibility and interaction

- Bounce-free `MoveSpring (0.24 s, bounce 0)` for entrance rise (16 px), stepping back (10 px, -5% scale per depth), hover/focus fan-out (8 px gap), and gap closing on dismiss, with covered back-card content fading out in 160 ms.
- Hover and keyboard focus pause the dwell countdown while preserving remaining time and fan the stack out; `Escape` dismisses the focused or front toast and announces politely via `aria-live="polite"`.

## Motion

- Bounce-free `MoveSpring (0.24 s, bounce 0)` for entrance rise (16 px), stepping back (10 px, -5% scale per depth), hover/focus fan-out (8 px gap), and gap closing on dismiss, with covered back-card content fading out in 160 ms.
- Supports real event feeds (Events), Push for live incoming events, Simulation passes with non-drifting relative times, Prefill, Limit, Loop, Labels localization, Light/Dark OKLCH parity, and `Full`/`Reduced`/`Off` motion compliance.

## Responsive and platform behavior

- Bounce-free `MoveSpring (0.24 s, bounce 0)` for entrance rise (16 px), stepping back (10 px, -5% scale per depth), hover/focus fan-out (8 px gap), and gap closing on dismiss, with covered back-card content fading out in 160 ms.
- Hover and keyboard focus pause the dwell countdown while preserving remaining time and fan the stack out; `Escape` dismisses the focused or front toast and announces politely via `aria-live="polite"`.

## Performance

- Depth-stacked live social proof notifications for landing and pricing pages (1:1 fidelity rebuild of official `TKCode.Arc.SocialProofToast`) engineered for extreme performance with strictly 0 per-frame DOM rebuilds and 0 idle timers: Single retained DrawingSurface rendering the depth-stacked toast deck, avatar/monogram/logo marks, single-line title, meta/time + verified badge row, dismiss button, and subtle bottom dwell progress hairline.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive Playground

Hover over the stack to pause the dwell hairline and fan every toast out on a bounce-free MoveSpring (0.24 s). Click the × button on any toast or press Escape while focused to dismiss it — all rendered on a single retained DrawingSurface with 0 per-frame DOM rebuilds.

````csharp
new SocialProofToast
{
    Simulation = SocialProofToastSimulation.CreateSample(),
    Prefill = 3,
    MaxVisible = 3,
    IsSelectable = true,
};
````

### Live Push & Imperative Controls

Push real-time billing or signup events immediately to the front of the stack, pause/resume while keeping remaining dwell time, or restart the feed.

````csharp
toast.Push(new SocialProofEvent(
    "live-1",
    "Elena Vance",
    "upgraded to Enterprise",
    Meta: "64 seats",
    Time: DateTimeOffset.Now,
    Actor: SocialProofActor.Person,
    IsVerified: true,
    VerifiedLabel: "Verified purchase"));
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Growth/Ai/SocialProofToast.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
