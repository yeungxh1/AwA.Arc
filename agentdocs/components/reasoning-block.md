# Reasoning block

> Collapsible chain-of-thought reasoning disclosure block.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.ReasoningBlock`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Agents`
- Gallery: https://awaui.com/arc/ai/reasoning-block
- Canonical markdown: https://awaui.com/arc/components/reasoning-block.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need collapsible chain-of-thought reasoning disclosure block.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiAgentsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new ReasoningBlock
{
    Simulation = ReasoningBlockSimulation.CreateDefault(),
    AllowsStop = true,
    ShowReplay = true,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowsStop` | `bool` | `true` | `set` | `configuration` | Displays the Stop pill button while thinking and invokes OnStop. |
| `AutoCollapse` | `bool` | `false` | `set` | `configuration` | When true, automatically collapses an expanded drawer after AutoCollapseDelay once thinking finishes. |
| `AutoCollapseDelay` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Delay before AutoCollapse folds a settled drawer (defaults to 450 ms). |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Automatically streams the built-in 4-step simulation on mount when Status, Simulation, Steps, Reasoning, and Elapsed are all unset. Set to `false` to display the exact `TKCode.Arc` empty state (`"Thought process"`). |
| `Elapsed` | `TimeSpan?` | `null` | `set` | `configuration` | Explicit elapsed thinking duration (`TimeSpan`); null counts live while thinking and keeps the count after. |
| `ElapsedSeconds` | `double?` | `null` | `set` | `configuration` | Explicit elapsed thinking duration in seconds (backward-compatible alias for Elapsed). |
| `ErrorText` | `string?` | `null` | `set` | `configuration` | Reason text rendered at the end of the body when Status is Error. |
| `IsExpanded` | `bool` | `false` | `set` | `configuration` | Controls whether the full reasoning rail body is expanded. |
| `Labels` | `ReasoningBlockLabels` | `Default` | `set` | `configuration` | All visible copy, duration formatters, and screen-reader labels. |
| `Mark` | `SvgDocument?` | `null` | `set` | `configuration` | The 18 px mark icon at the left of the head (defaults to Sparkles). |
| `MarkColor` | `Color?` | `null` | `set` | `configuration` | Optional custom color for Mark (defaults to theme `Accent`, switching to `Danger` on Error). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance override. |
| `Reasoning` | `string?` | `null` | `set` | `configuration` | Single growing reasoning string; blank lines split paragraphs and **Heading** / ## Heading start steps. |
| `ShowReplay` | `bool` | `false` | `set` | `configuration` | Optionally shows a Replay pill button in the head once settled. |
| `Simulation` | `ReasoningBlockSimulation?` | `null` | `set` | `configuration` | Deterministic 3 words / 45 ms playback simulation when the block has no own data. |
| `Status` | `ReasoningStatus?` | `null (auto/Done)` | `set` | `configuration` | Explicit lifecycle state: Idle, Thinking, Done, Stopped, or Error. |
| `Variant` | `ReasoningBlockVariant` | `Card` | `set` | `configuration` | Visual chrome density: Card (16 px surface), Plain (flush inline), or Minimal. |
| `Steps` | `IReadOnlyList<ReasoningStep>?` | `null` | `set` | `data` | Structured chain-of-thought steps rendered on the 16 px vertical hairline rail. |
| `OnCopied` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the user copies the plain-text reasoning from the footer. |
| `OnExpandedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked when the drawer expands or collapses. |
| `OnReady` | `Action<ReasoningBlock>?` | `null` | `set` | `callback` | Invoked once on mount with this component instance. |
| `OnRetry` | `Action?` | `null` | `set` | `callback` | Invoked when the user clicks Retry or Replay. |
| `OnStop` | `Action?` | `null` | `set` | `callback` | Invoked when the user clicks Stop while thinking. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveSimulation` | `ReasoningBlockSimulation?` | `not extracted` | `get` | `read-only` | The simulation currently driving the block, or null when showing own data / empty state. |
| `DisplayedLabel` | `string` | `not extracted` | `get` | `read-only` | The primary head word ("Thinking", "Thought", "Thought process", "Stopped", "Thinking interrupted", or "Reasoning ready"). |
| `DisplayedSeconds` | `long?` | `not extracted` | `get` | `read-only` | Whole seconds shown in the head, or null when no duration is known. |
| `DisplayedStatus` | `ReasoningStatus` | `not extracted` | `get` | `read-only` | Read-only displayed status state exposed by the component. |
| `DisplayedTime` | `string` | `not extracted` | `get` | `read-only` | The duration phrase after the head word, or empty when hidden. |
| `HasOwnData` | `bool` | `not extracted` | `get` | `read-only` | Read-only has own data state exposed by the component. |
| `IsSimulating` | `bool` | `not extracted` | `get` | `read-only` | Read-only is simulating state exposed by the component. |
| `ToggleAccessibleName` | `string` | `not extracted` | `get` | `read-only` | Accessible name of the head toggle button. |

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

### `ReasoningBlockLabels` (class)

Every word ReasoningBlock displays or announces, in English by default (1:1 port of `TKCode.Arc.ReasoningBlockLabels`). Replace the object to localize or reword.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Thinking` | `string` | `` | The head label while the model thinks. |
| `Thought` | `string` | `` | The head label once thinking finishes with a known duration ("Thought for 7s"). |
| `ThoughtProcess` | `string` | `` | The head label of a finished block whose duration is not known. |
| `Stopped` | `string` | `` | The head label when the user stopped thinking ("Stopped after 4s"). |
| `Interrupted` | `string` | `` | The head label when thinking failed. |
| `Ready` | `string` | `` | The head label when status is explicitly Idle. |
| `Duration` | `Func<long, string>` | `` | The time phrase after "Thinking" and "Thought", from whole seconds: "for 7s", "for 1m 5s". |
| `After` | `Func<long, string>` | `` | The time phrase after "Stopped", from whole seconds: "after 4s". |
| `Done` | `string` | `` | The footer status text of a finished block. |
| `StoppedStatus` | `string` | `` | The footer status text of a stopped block. |
| `Stop` | `string` | `` | The Stop button label while thinking. |
| `Retry` | `string` | `` | The Retry button label when failed. |
| `Replay` | `string` | `` | The optional Replay button label when settled. |
| `CopyReasoning` | `string` | `` | The accessible name of the footer Copy button. |
| `Copied` | `string` | `` | Screen-reader announcement after copying succeeds. |
| `CopyFailed` | `string` | `` | Screen-reader announcement when copying fails. |
| `Show` | `string` | `` | The accessible action phrase on the head button when collapsed. |
| `Hide` | `string` | `` | The accessible action phrase on the head button when expanded. |
| `ErrorFallback` | `string` | `` | Fallback error message when ErrorText is empty. |

### `ReasoningBlockSimulation` (class)

Plays a reasoning string into a ReasoningBlock the way a model streams it, for demos, prototypes, and deterministic tests (1:1 port of `TKCode.Arc.ReasoningBlockSimulation`): the block thinks, the seconds count, and Reasoning arrives three words every 45 ms; then the block finishes with the exact time it took.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Reasoning` | `string?` | `` | The whole reasoning to stream, formatted as Reasoning reads it (blank lines split paragraphs, `**Heading**` or `## Heading` starts a step). Changes take effect the next time Restart is called. |
| `Status` | `ReasoningStatus` | `` | Structured data supplied by the consuming application. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `Elapsed` | `TimeSpan` | `` | Structured data supplied by the consuming application. |
| `HasStarted` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsPlaying` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `ReasoningBlockVariant` (enum)

Visual chrome density for ReasoningBlock.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Card` | `` | `0` | A quiet bordered surface card (16 px radius, 1 px border). |
| `Minimal` | `` | `1` | Quiet tinted inline panel styling (backward-compatible variant). |
| `Plain` | `` | `2` | No border and no side padding, sitting flush inside a message bubble (1:1 TKCode.Arc Plain). |

### `ReasoningStatus` (enum)

Lifecycle phase of ReasoningBlock.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Idle / ready before thinking starts (backward-compatible state). |
| `Thinking` | `` | `1` | The model is thinking: the label shimmers, the seconds count, and the latest reasoning streams. |
| `Done` | `` | `2` | The model has finished: "Thought for 7s", with the full reasoning behind the toggle. |
| `Error` | `` | `3` | The thinking failed: "Thinking interrupted", with Retry and the reason at the end of the reasoning. |
| `Stopped` | `` | `4` | The user stopped thinking: "Stopped after 4s", preserving what streamed so far. |

### `ReasoningStep` (record)

One structured chain-of-thought step rendered inside ReasoningBlock: an optional heading and the text under it.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Heading` | `string?` | `` | Text data supplied by the consuming application. |
| `Text` | `string?` | `` | Text data supplied by the consuming application. |
| `HasHeading` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

## Implementation notes

Collapsible AI reasoning / chain-of-thought block (1:1 fidelity rebuild of official `TKCode.Arc.ReasoningBlock`) engineered on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: Head row (44 px): 18 px mark (`Sparkles` in Accent / `CircleAlert` in Danger on Error), `ToolCallTextEngine` shimmering label with Lift swap (`"Thinking"` → `"Thought"` / `"Thought process"` / `"Stopped"` / `"Thinking interrupted"`), live tabular duration (`"for 7s"`, `"for 1m 5s"`, `"after 4s"`), inline pill Stop / Retry / optional Replay actions, and 16 px spring-rotating chevron. Live 2-line streaming preview while thinking and collapsed: fixed 40 px bottom-aligned box with 0.24 s bounce-free line-wrap upward glide and smooth 140 ms per-chunk fade-in. Expanded reasoning body on a 0.26 s critically damped settle spring: vertical 1 px hairline rail with 7 px hollow dots, step headings + multi-paragraph text with per-step and per-chunk fade-in, inline Error reason, and 32 px Done/Stopped footer with morphing Copy → Check button (1.9 s hold). 100% backward compatible with legacy `AwA.Arc.Special.Ai.ReasoningBlock` APIs, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

1:1 fidelity Arc collapsible chain-of-thought ReasoningBlock built on retained DrawingSurfaces with 0 per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Collapsible AI reasoning / chain-of-thought block (1:1 fidelity rebuild of official `TKCode.Arc.ReasoningBlock`) engineered on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: Head row (44 px): 18 px mark (`Sparkles` in Accent / `CircleAlert` in Danger on Error), `ToolCallTextEngine` shimmering label with Lift swap (`"Thinking"` → `"Thought"` / `"Thought process"` / `"Stopped"` / `"Thinking interrupted"`), live tabular duration (`"for 7s"`, `"for 1m 5s"`, `"after 4s"`), inline pill Stop / Retry / optional Replay actions, and 16 px spring-rotating chevron.
- Live 2-line streaming preview while thinking and collapsed: fixed 40 px bottom-aligned box with 0.24 s bounce-free line-wrap upward glide and smooth 140 ms per-chunk fade-in.
- Expanded reasoning body on a 0.26 s critically damped settle spring: vertical 1 px hairline rail with 7 px hollow dots, step headings + multi-paragraph text with per-step and per-chunk fade-in, inline Error reason, and 32 px Done/Stopped footer with morphing Copy → Check button (1.9 s hold).
- 100% backward compatible with legacy `AwA.Arc.Special.Ai.ReasoningBlock` APIs, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

## Responsive and platform behavior

- No component-specific responsive notes were extracted. Use layout constraints and touch target sizes appropriate to the host platform.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Live streaming chain-of-thought

Ported 1:1 from TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: a 1.8 s bell-band shimmering label counts whole seconds while the latest reasoning glides upward in a fixed 2-line preview, then settles into "Thought for Ns" with a spring-animated vertical rail and Copy confirmation morph.

````csharp
new ReasoningBlock
{
    Simulation = ReasoningBlockSimulation.CreateDefault(),
    AllowsStop = true,
    ShowReplay = true,
};
````

### Settled multi-step rail & footer

Expanded finished block showing the 16 px vertical hairline rail with 7 px hollow dots (first line starts at the dot center, last ends at the dot center), medium headings over wrapped secondary prose, and the 32 px Done footer with an icon-only Copy → Check button.

````csharp
new ReasoningBlock
{
    Status = ReasoningStatus.Done,
    Elapsed = TimeSpan.FromSeconds(7),
    Reasoning = ReasoningBlockText.DefaultReasoning,
    IsExpanded = true,
};
````

### Stopped, Error & Empty states

Every lifecycle outcome matches TKCode.Arc: Stopped preserves partial reasoning with "Stopped after 4s" and a square status mark; Error swaps the sparkle for a Danger alert glyph with Retry and inline reason text (no footer); an empty block reads "Thought process" with nothing to expand.

````csharp
new ReasoningBlock
{
    Status = ReasoningStatus.Error,
    Reasoning = "Partial reasoning...",
    ErrorText = "The connection dropped before reasoning completed.",
    IsExpanded = true,
};
````

### Plain inline variant & localization

ReasoningBlockVariant.Plain drops the card border and side padding to sit flush inside an assistant reply bubble, and ReasoningBlockLabels replaces every visible word and duration formatter.

````csharp
new ReasoningBlock
{
    Variant = ReasoningBlockVariant.Plain,
    Status = ReasoningStatus.Done,
    Elapsed = TimeSpan.FromSeconds(65),
    Reasoning = ReasoningBlockText.DefaultReasoning,
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Agents/Ai/ReasoningBlock.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
