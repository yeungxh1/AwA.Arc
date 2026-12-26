# Starter prompts

> Grid of clickable starter prompt suggestion pills.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.StarterPrompts`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Writing`
- Gallery: https://awaui.com/arc/ai/starter-prompts
- Canonical markdown: https://awaui.com/arc/components/starter-prompts.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need grid of clickable starter prompt suggestion pills.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiWritingControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new StarterPrompts
{
    Greeting = "What are we working on, Maya?",
    ModelName = "Model X",
    Placeholder = "Ask anything, or pick a starter above",
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Count` | `int?` | `null` | `set` | `configuration` | Optional alias for VisibleCount (1:1 `TKCode.Arc.StarterPrompts.Count`). |
| `Description` | `string?` | `"Pick a starter below or write your own instruction."` | `set` | `configuration` | One quiet line under the heading; null or empty hides it. |
| `Greeting` | `string?` | `"What would you like to work on?"` | `set` | `configuration` | The heading above the tabs; null or empty hides it. |
| `IsLoading` | `bool` | `false` | `set` | `configuration` | Shows breathing placeholder skeleton cards and disables Shuffle and card clicks. |
| `Labels` | `StarterPromptsLabels` | `Default` | `set` | `configuration` | Complete localization table for visible copy, accessible card names, and polite announcements. |
| `ModelMark` | `SvgDocument?` | `SvgDocument` | `set` | `configuration` | Optional 24×24 stroked model mark shown beside ModelName; defaults to Sparkles. |
| `ModelName` | `string?` | `null` | `set` | `configuration` | Optional model name shown in the composer footer. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `Placeholder` | `string?` | `"Ask anything..."` | `set` | `configuration` | Composer placeholder text. |
| `SelectedCategory` | `string` | `"all"` | `set` | `configuration` | Initial active category id; All interleaves categories round-robin. |
| `ShowsComposer` | `bool` | `true` | `set` | `configuration` | Whether to show the built-in prompt composer below the card grid. |
| `SimulatedSendDuration` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Simulated send duration when no custom async task is supplied in OnSubmitAsync. |
| `Text` | `string?` | `null` | `set` | `configuration` | Initial composer text. |
| `VisibleCount` | `int` | `4` | `set` | `configuration` | Number of card slots visible at once (clamped to 1..12). Fixed slots prevent layout jump. |
| `Categories` | `IReadOnlyList<StarterPromptCategory>?` | `null` | `set` | `data` | The category filter tabs in order. `All` is prepended automatically and empty tabs are hidden. |
| `Prompts` | `IReadOnlyList<StarterPrompt>?` | `null` | `set` | `data` | The starter prompts catalog. Null uses DefaultPrompts; empty shows no cards. |
| `OnCategoryChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the active category tab changes. |
| `OnPromptSelected` | `Action<StarterPrompt>?` | `null` | `set` | `callback` | Invoked when a starter card is picked. |
| `OnReady` | `Action<StarterPrompts>?` | `null` | `set` | `callback` | Invoked once when mounted, exposing the live component instance. |
| `OnSendStatusChanged` | `Action<StarterPromptsSendStatus>?` | `null` | `set` | `callback` | Invoked when SendStatus changes. |
| `OnSubmit` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the composer submits a non-empty prompt. |
| `OnSubmitAsync` | `Action<StarterPromptsSubmitContext>?` | `null` | `set` | `callback` | Optional async submit handler receiving StarterPromptsSubmitContext. Assign Sending to drive real async sending, cancellation, and error states. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional CSS utility classes on the root surface. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveCategory` | `string` | `not extracted` | `get` | `read-only` | Read-only active category state exposed by the component. |
| `CurrentText` | `string` | `not extracted` | `get` | `read-only` | Read-only current text state exposed by the component. |
| `SendError` | `string?` | `not extracted` | `get` | `read-only` | Read-only send error state exposed by the component. |
| `SendStatus` | `StarterPromptsSendStatus` | `not extracted` | `get` | `read-only` | Read-only send status state exposed by the component. |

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

### `StarterPrompt` (record)

One suggested starter prompt card inside StarterPrompts: a short verb-first Title, an optional quiet Description, and the full Prompt that is placed in the composer when the card is picked.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Category` | `string` | `` | Text data supplied by the consuming application. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Prompt` | `string` | `` | The starter prompt the message came from, or null when written manually. |
| `Description` | `string?` | `` | Human-readable descriptive text. |
| `AppName` | `string?` | `` | Text data supplied by the consuming application. |
| `App` | `StarterPromptApp?` | `` | Structured data supplied by the consuming application. |

### `StarterPromptApp` (class)

A connected app a StarterPrompt uses, such as a mail, code, docs, issues, or calendar integration. Its mark shows in a tinted square on the card and its name reads beside it and in the card's accessible name.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | The app's name as people know it ("Mail"); shown on the card and read by screen readers. |
| `Mark` | `SvgDocument?` | `` | The app's mark: a 24×24 stroked glyph drawn in a tinted square. Null shows the first letter of the name. |

### `StarterPromptCategory` (record)

Category filter tab for StarterPrompts.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |

### `StarterPromptsLabels` (class)

Every word StarterPrompts shows or says, in English by default (the greeting, description and placeholder are properties of the control). Replace the whole object to localize or reword; sentences that carry a value are format functions. 1:1 parity with `TKCode.Arc.StarterPromptsLabels`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `All` | `string` | `` | The first tab, holding every starter. |
| `Shuffle` | `string` | `` | The shuffle button. |
| `ShuffleName` | `string` | `` | The shuffle button's accessible name. |
| `Loading` | `string` | `` | The name of the starter cards while they load. |
| `CardName` | `Func<string, string, string, string>` | `` | A card's accessible name, from its title, its app's name (or null) and its category's label (or null). |
| `Composer` | `string` | `` | The composer's accessible name. |
| `Send` | `string` | `` | The send button's name. |
| `StopSending` | `string` | `` | The send button's name while a message is in flight. |
| `Sending` | `string` | `` | The footer status while sending. |
| `Sent` | `string` | `` | The footer status once sent. |
| `SentSimulated` | `string` | `` | The footer status once a simulated send finished. |
| `Stopped` | `string` | `` | The footer status after the person stopped a send. |
| `Failed` | `string` | `` | The footer status of a failed send whose error has no message. |
| `Retry` | `string` | `` | The button that sends a failed message again. |
| `ModelName` | `Func<string, string>` | `` | The name of the model chip in the footer, from the model's name. |
| `Picked` | `Func<string, string>` | `` | Announced when a card is picked, from its title. |
| `Shuffled` | `Func<int, string>` | `` | Announced after a shuffle, from the number of cards on screen. |
| `SendingAnnouncement` | `string` | `` | Announced when a send starts. |
| `SentAnnouncement` | `string` | `` | Announced when a send finished. |
| `SentSimulatedAnnouncement` | `string` | `` | Announced when a simulated send finished. |
| `StoppedAnnouncement` | `string` | `` | Announced when the person stopped a send. |
| `FailedAnnouncement` | `Func<string, string>` | `` | Announced when a send failed, from the error text. |

### `StarterPromptsSendStatus` (enum)

Where the composer of a StarterPrompts is with its message.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Nothing is being sent. |
| `Sending` | `` | `1` | The in-flight send task. Throw from it to enter Failed; leave null to simulate. |
| `Sent` | `` | `2` | The message was sent: a check and "Sent", and the composer is empty again. |
| `Stopped` | `` | `3` | The person stopped the send; the text is kept. |
| `Failed` | `` | `4` | The send failed: an alert icon, the message and Retry; the text is kept. |

### `StarterPromptsSubmitContext` (class)

Context passed to OnSubmitAsync when the composer submits a message. Assign Sending to attach a real async task honoring CancellationToken; leave Sending null to simulate the send.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Message` | `string` | `` | The composer's trimmed message text. |
| `Prompt` | `StarterPrompt?` | `` | The starter prompt the message came from, or null when written manually. |
| `CancellationToken` | `CancellationToken` | `` | Cancelled when the person presses Stop or Escape, or when the control unmounts. |
| `Sending` | `Task?` | `` | The in-flight send task. Throw from it to enter Failed; leave null to simulate. |

## Implementation notes

Empty-state AI launcher (1:1 port of official `TKCode.Arc.StarterPrompts`) rebuilt on retained DrawingSurface layers driven by a single UIClock loop with strictly zero per-frame DOM rebuilds: Greeting heading and quiet description line with responsive Narrow step (&lt; 480 px). Category filter tabs (All first, empty categories hidden) with a critically damped 0.26 s gliding active pill, roving tabindex, and `ArrowLeft`/`ArrowRight`/`Home`/`End` keyboard navigation. Shuffle button with a retained Lucide crossing-arrows spin kick and icon-only compact mode (&lt; 440 px); guaranteed to show unseen prompts while the category pool exceeds VisibleCount. Fixed-slot responsive card grid (2 columns ≥ 560 px, 1 column below) where each card renders on a retained DrawingSurface with staggered 2-phase crossfade (`35 ms × slot` stagger, `100 ms` fade out, `160 ms` fade in + `2 px` rise), spring hover lift + top-right `ArrowUpRight` reveal, connected app mark squares, loading skeleton breathing, and full 2D arrow-key navigation. Integrated composer with 160 ms picked-prompt fade-in, model chip, retained footer status crossfade (Sending spinner / Sent check / Stopped square / Failed alert + Retry), round ArrowUp ↔ Stop square morph button, and polite live-region announcements.

## Accessibility and interaction

- Category filter tabs (All first, empty categories hidden) with a critically damped 0.26 s gliding active pill, roving tabindex, and `ArrowLeft`/`ArrowRight`/`Home`/`End` keyboard navigation.

## Motion

- Category filter tabs (All first, empty categories hidden) with a critically damped 0.26 s gliding active pill, roving tabindex, and `ArrowLeft`/`ArrowRight`/`Home`/`End` keyboard navigation.
- Fixed-slot responsive card grid (2 columns ≥ 560 px, 1 column below) where each card renders on a retained DrawingSurface with staggered 2-phase crossfade (`35 ms × slot` stagger, `100 ms` fade out, `160 ms` fade in + `2 px` rise), spring hover lift + top-right `ArrowUpRight` reveal, connected app mark squares, loading skeleton breathing, and full 2D arrow-key navigation.
- Integrated composer with 160 ms picked-prompt fade-in, model chip, retained footer status crossfade (Sending spinner / Sent check / Stopped square / Failed alert + Retry), round ArrowUp ↔ Stop square morph button, and polite live-region announcements.

## Responsive and platform behavior

- Empty-state AI launcher (1:1 port of official `TKCode.Arc.StarterPrompts`) rebuilt on retained DrawingSurface layers driven by a single UIClock loop with strictly zero per-frame DOM rebuilds: Greeting heading and quiet description line with responsive Narrow step (&lt; 480 px).
- Fixed-slot responsive card grid (2 columns ≥ 560 px, 1 column below) where each card renders on a retained DrawingSurface with staggered 2-phase crossfade (`35 ms × slot` stagger, `100 ms` fade out, `160 ms` fade in + `2 px` rise), spring hover lift + top-right `ArrowUpRight` reveal, connected app mark squares, loading skeleton breathing, and full 2D arrow-key navigation.

## Performance

- Fixed-slot responsive card grid (2 columns ≥ 560 px, 1 column below) where each card renders on a retained DrawingSurface with staggered 2-phase crossfade (`35 ms × slot` stagger, `100 ms` fade out, `160 ms` fade in + `2 px` rise), spring hover lift + top-right `ArrowUpRight` reveal, connected app mark squares, loading skeleton breathing, and full 2D arrow-key navigation.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive Playground

Filter across All, Write, Code, Analyze, and Plan with a 0.26 s gliding active pill. Shuffle rotates unseen starters with a 35 ms staggered crossfade and 2 px rise; hovering lifts cards and reveals an ArrowUpRight cue; clicking fills the composer with a 160 ms text fade-in — all with 0 per-frame DOM rebuilds.

````csharp
new StarterPrompts
{
    Greeting = "What are we working on, Maya?",
    ModelName = "Model X",
    Placeholder = "Ask anything, or pick a starter above",
};
````

### Cards-Only Deck (External Composer)

Disable ShowsComposer to pair the category tabs, shuffle deck, and starter cards with your own custom chat input. Card picks still invoke OnPromptSelected.

````csharp
new StarterPrompts
{
    Greeting = "Quick starters",
    ShowsComposer = false,
    VisibleCount = 4,
    OnPromptSelected = prompt => HandlePick(prompt),
};
````

### Loading Skeleton Rhythm

While starters are fetched asynchronously, placeholder cards hold the exact grid geometry and breathe gently on a 1.6 s cycle under Full motion.

````csharp
new StarterPrompts
{
    Greeting = "Preparing your workspace…",
    IsLoading = true,
    ModelName = "Model X",
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Writing/Ai/StarterPrompts.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
