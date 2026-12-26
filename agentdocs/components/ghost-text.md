# Ghost text

> Inline tab-to-accept predictive ghost-text completion.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.GhostText`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Writing`
- Gallery: https://awaui.com/arc/ai/ghost-text
- Canonical markdown: https://awaui.com/arc/components/ghost-text.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need inline tab-to-accept predictive ghost-text completion.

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
new GhostText
{
    Label = "Follow-up note",
    Footer = "Tab to accept · ⌘ → word · Alt+] next · Esc dismiss",
    Model = new GhostTextModel("GPT-4o mini"),
    OnAccepted = accepted => Console.WriteLine($"Accepted: {accepted}"),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Delay` | `TimeSpan` | `TimeSpan` | `set` | `configuration` | Debounce delay before calling the suggest function (official 1:1 alias for DelayMs). |
| `DelayMs` | `int` | `220` | `set` | `configuration` | Debounce delay in milliseconds before requesting a new completion. |
| `Disabled` | `bool` | `false` | `set` | `configuration` | Disables interaction and reduces opacity to 0.55. |
| `IsHintVisible` | `bool` | `true` | `set` | `configuration` | Shows the chip and keyboard shortcut hints. |
| `IsMultiline` | `bool` | `true` | `set` | `configuration` | Growing multi-line field with label/footer rows, or 44 px single-line field with inline chip. |
| `Label` | `string?` | `null` | `set` | `configuration` | Optional quiet label shown above a multi-line field. |
| `Labels` | `GhostTextLabels` | `Default` | `set` | `configuration` | All localizable chip, keycap, hint, and screen-reader strings. |
| `MaxRows` | `int` | `10` | `set` | `configuration` | Maximum visible lines before scrolling in multi-line mode (default 10). |
| `MinLength` | `int` | `3` | `set` | `configuration` | Minimum trimmed characters required before requesting. |
| `Model` | `GhostTextModel?` | `null` | `set` | `configuration` | Model metadata (name + optional 12 px mark + mark color) matching official `TKCode.Arc.GhostText.Model`. |
| `ModelName` | `string` | `"GPT-4o mini"` | `set` | `configuration` | Model name shown in the idle chip (legacy convenience property; overridden by Model when set). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `Notice` | `string?` | `null` | `set` | `configuration` | A one-off polite screen-reader announcement. |
| `Placeholder` | `string` | `"Start typing to trigger inline AI completion..."` | `set` | `configuration` | Placeholder shown when the field is empty. |
| `Rows` | `int` | `3` | `set` | `configuration` | Minimum visible lines in multi-line mode (default 3). |
| `Simulation` | `GhostTextSimulation?` | `null` | `set` | `configuration` | Scripted typing, streaming, and accept loop; clicking or focusing takes over. |
| `Text` | `string?` | `Default starter / empty with Simulation` | `set` | `configuration` | Initial or controlled field text. |
| `Variant` | `GhostTextVariant` | `Default / Field` | `set` | `configuration` | Bordered field, Compact, or Plain flush layout. |
| `Footer` | `string?` | `null` | `set` | `slot` | Optional note shown at the start of the footer row in multi-line mode. |
| `OnAccepted` | `Action<string>?` | `null` | `set` | `callback` | Invoked when a completion (or next word) is accepted (legacy callback). |
| `OnAcceptedDetail` | `Action<GhostTextAcceptedEventArgs>?` | `null` | `set` | `callback` | Invoked with full GhostTextAcceptedEventArgs when a completion or word is accepted. |
| `OnDismissed` | `Action?` | `null` | `set` | `callback` | Invoked when a completion is dismissed (legacy callback). |
| `OnDismissedDetail` | `Action<GhostTextDismissedEventArgs>?` | `null` | `set` | `callback` | Invoked with full GhostTextDismissedEventArgs when a completion is dismissed. |
| `OnReady` | `Action<GhostText>?` | `null` | `set` | `callback` | Invoked once when the component has mounted (useful for imperative handles and tests). |
| `OnStatusChanged` | `Action<GhostTextStatus>?` | `null` | `set` | `callback` | Invoked when the suggestion status changes (legacy callback). |
| `OnStatusChangedDetail` | `Action<GhostTextStatusChangedEventArgs>?` | `null` | `set` | `callback` | Invoked with full GhostTextStatusChangedEventArgs when the status changes. |
| `OnTextChanged` | `Action<string>?` | `null` | `set` | `callback` | Invoked whenever the text changes. |
| `Suggest` | `Func<string, string>?` | `null` | `set` | `callback` | Legacy synchronous completion resolver given the current text. |
| `SuggestAsync` | `GhostTextSuggest?` | `null` | `set` | `callback` | Official 1:1 suggestion resolver supporting text, Task{TResult}, IAsyncEnumerable{T} streams, or candidates. |
| `SuggestCandidates` | `Func<string, IReadOnlyList<string>>?` | `null` | `set` | `callback` | Optional multi-candidate resolver enabling Alt+] candidate cycling. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CandidateCount` | `int` | `not extracted` | `get` | `read-only` | Read-only candidate count state exposed by the component. |
| `CandidateIndex` | `int` | `not extracted` | `get` | `read-only` | Read-only candidate index state exposed by the component. |
| `IsStreaming` | `bool` | `not extracted` | `get` | `read-only` | Read-only is streaming state exposed by the component. |
| `Status` | `GhostTextStatus` | `not extracted` | `get` | `read-only` | Read-only status state exposed by the component. |
| `Suggestion` | `string` | `not extracted` | `get` | `read-only` | Read-only suggestion state exposed by the component. |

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

### `GhostTextAcceptMode` (enum)

How much of a suggestion was accepted.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `All` | `` | `0` | The whole suggestion (Tab, a tap on the chip, or AcceptAll). |
| `Word` | `` | `1` | The next word (Cmd, Ctrl, Option or Alt + Right, or AcceptWord). |

### `GhostTextAcceptedEventArgs` (class)

Arguments describing an accepted suggestion.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `AcceptedText` | `string` | `` | The text that was accepted: the whole suggestion or the next word. |
| `Mode` | `GhostTextAcceptMode` | `` | Whether the whole suggestion or one word was accepted. |

### `GhostTextDismissedEventArgs` (class)

Arguments describing a dismissed suggestion.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Suggestion` | `string` | `` | The suggestion that was dismissed (what was still showing). |

### `GhostTextLabels` (class)

Every word a GhostText shows or announces, in English by default: the chip in each state, the key hints, the keys description read with the field, and polite announcements. 1:1 port of official `TKCode.Arc.GhostTextLabels`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `DefaultModelName` | `string` | `` | The model name the idle chip shows when no model name is set. |
| `Thinking` | `string` | `` | The chip while a request waits for its first words (it shimmers). |
| `ToAccept` | `string` | `` | The words after the Tab key cap when a suggestion is ready ("Tab to accept"). |
| `TapToAccept` | `string` | `` | The ready chip on touch screens, where there is no Tab key. |
| `Accepted` | `string` | `` | The chip right after a suggestion was accepted. |
| `NoSuggestion` | `string` | `` | The chip when the suggest function failed. |
| `Retry` | `string` | `` | The action in the failed chip. |
| `TabKey` | `string` | `` | The Tab key cap. |
| `EscapeKey` | `string` | `` | The Escape key cap. |
| `MacWordModifier` | `string` | `` | The modifier of the word key cap on macOS. |
| `WordModifier` | `string` | `` | The modifier of the word key cap on other systems. |
| `WordHint` | `string` | `` | The words after the word key cap ("⌘ → word"). |
| `DismissHint` | `string` | `` | The words after the Escape key cap ("Esc dismiss"). |
| `NextKey` | `string` | `` | The candidate-cycle key cap shown when multiple candidates are available. |
| `NextHint` | `string` | `` | The words after the candidate-cycle key cap. |
| `AcceptSuggestion` | `string` | `` | The chip's accessible name while a suggestion is ready. |
| `RetrySuggestion` | `string` | `` | The chip's accessible name when the request failed. |
| `ModelChip` | `Func<string, string>` | `` | The chip's accessible name otherwise; the argument is the model's name. |
| `KeysDescription` | `string` | `` | The field's description of the keys, read by screen readers. |
| `SuggestionAnnouncement` | `Func<string, string>` | `` | The announcement of a finished suggestion; the argument is its text. |
| `AcceptedAnnouncement` | `string` | `` | The announcement after Tab or a tap on the chip. |
| `DismissedAnnouncement` | `string` | `` | The announcement after Escape. |
| `ErrorAnnouncement` | `string` | `` | The announcement when the suggest function failed. |

### `GhostTextModel` (record)

Model metadata shown in the GhostText chip (name and 12 px mark).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Mark` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `` | Structured data supplied by the consuming application. |

### `GhostTextSimulation` (class)

Deterministic simulated session for GhostText (1:1 port of official `TKCode.Arc.GhostTextSimulation`): types each line of Script, pauses, streams the scripted suggestion in 3–6 word chunks after a 520 ms think with 90 ms chunk gaps, and accepts it (even lines via `Tab`, odd lines word-by-word via `Cmd/Ctrl+Right` twice then `Tab`), then rests and loops in Full motion (or stops once in Reduced/Off motion). Driven purely by the owner's UIClock with zero background threads or idle timers.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Script` | `IReadOnlyList<GhostTextSimulationLine>?` | `` | The lines to type and the suggestions that continue them, in order. |
| `Suggest` | `GhostTextSuggest?` | `` | Suggestions for text the script does not cover, such as what the person types after taking the field over; null suggests nothing there. |
| `IsRunning` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `GhostTextSimulationLine` (class)

One line of a GhostTextSimulation: the words it types, and the suggestion that continues them.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Typed` | `string` | `` | The words the simulation types (lines after the first follow a space). |
| `Reply` | `string` | `` | The suggestion streamed for them, usually starting with a space. |

### `GhostTextStatus` (enum)

Completion status of GhostText.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | No suggestion and no request: the chip shows the model's name. |
| `Thinking` | `` | `1` | A request is waiting for its first words: the chip shows a shimmering "Thinking". |
| `Loading` | `` | `1` | 1:1 alias for Thinking matching official `TKCode.Arc.GhostTextStatus.Loading`. |
| `Ready` | `` | `2` | A suggestion sits at the caret (it may still be streaming): Tab accepts it. |
| `Error` | `` | `3` | The suggest function threw or faulted: the chip shows "No suggestion" with Retry. |

### `GhostTextStatusChangedEventArgs` (class)

Arguments describing a GhostTextStatus transition.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OldStatus` | `GhostTextStatus` | `` | Structured data supplied by the consuming application. |
| `NewStatus` | `GhostTextStatus` | `` | Structured data supplied by the consuming application. |

### `GhostTextVariant` (enum)

Visual chrome / density variant of GhostText.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Default` | `` | `0` | A bordered field with its own background, hover border and keyboard focus ring (default). |
| `Field` | `` | `0` | 1:1 alias for Default matching official `TKCode.Arc.GhostTextVariant.Field`. |
| `Compact` | `` | `1` | Compact bordered field without the starter prompt row. |
| `Plain` | `` | `2` | No border, background or ring: the text sits flush inside a card you already have. |

## Implementation notes

Inline AI ghost-text autocomplete editor (1:1 fidelity rebuild of official `TKCode.Arc.GhostText`) engineered on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: Unified single-paragraph text + dimmed inline ghost completion (GhostTextEditorEngine) using `ParagraphBuilder` fast recolor reuse: 140 ms per-chunk opacity fade-in, 110 ms exit fade-out, 200 ms OKLab ink-merge from ghost ink to text ink with subtle accept flash, and smooth 530 ms blinking caret. 180 ms bounce-free multi-line height tween (`Rows` to `MaxRows`) and single-line inline chip layout. Retained 24 px pill chip (GhostTextChipEngine) with 200 ms right-edge-anchored width tween, 100/160 ms state crossfade, shimmering `Thinking`, `Tab to accept` / `Tap to accept`, 1400 ms `Accepted` hold, and `No suggestion · Retry`. Full keyboard workflow: `Tab` full accept, `Cmd/Ctrl/Alt+Right` word-by-word partial accept, `Escape` dismiss, `Alt+]` candidate cycling, and typing through the ghost in place without re-requesting. Debounced suggestion pipeline supporting sync resolvers, Task{TResult}, IAsyncEnumerable{T} streams, multi-candidate lists, and deterministic GhostTextSimulation.

Use GhostText for inline predictive completions where users can type through suggestions naturally, accept with Tab, accept word-by-word with Cmd/Ctrl+Right, cycle alternatives with Alt+], or dismiss with Escape.

## Accessibility and interaction

- Full keyboard workflow: `Tab` full accept, `Cmd/Ctrl/Alt+Right` word-by-word partial accept, `Escape` dismiss, `Alt+]` candidate cycling, and typing through the ghost in place without re-requesting.

## Motion

- Inline AI ghost-text autocomplete editor (1:1 fidelity rebuild of official `TKCode.Arc.GhostText`) engineered on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: Unified single-paragraph text + dimmed inline ghost completion (GhostTextEditorEngine) using `ParagraphBuilder` fast recolor reuse: 140 ms per-chunk opacity fade-in, 110 ms exit fade-out, 200 ms OKLab ink-merge from ghost ink to text ink with subtle accept flash, and smooth 530 ms blinking caret.
- Retained 24 px pill chip (GhostTextChipEngine) with 200 ms right-edge-anchored width tween, 100/160 ms state crossfade, shimmering `Thinking`, `Tab to accept` / `Tap to accept`, 1400 ms `Accepted` hold, and `No suggestion · Retry`.

## Responsive and platform behavior

- 180 ms bounce-free multi-line height tween (`Rows` to `MaxRows`) and single-line inline chip layout.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive inline AI autocomplete

Ported 1:1 from official TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: unified text + ghost layout via ParagraphBuilder fast recolor reuse, 140 ms per-chunk fades, 200 ms OKLab ink-merge with subtle accept flash, 180 ms bounce-free height tween, right-edge-anchored 200 ms pill chip, and full Tab / Cmd+Right / Alt+] / Esc shortcuts.

````csharp
new GhostText
{
    Label = "Follow-up note",
    Footer = "Tab to accept · ⌘ → word · Alt+] next · Esc dismiss",
    Model = new GhostTextModel("GPT-4o mini"),
    OnAccepted = accepted => Console.WriteLine($"Accepted: {accepted}"),
};
````

### Scripted live simulation

Attach GhostTextSimulation.CreateDefault() with empty text to play a looping demonstration: types each line with deterministic cadence, thinks for 520 ms, streams 3–6 word chunks every 90 ms, accepts with Tab and word-by-word, and hands over immediately on click or focus.

````csharp
new GhostText
{
    Label = "Autonomous preview (click to take over)",
    Model = new GhostTextModel("Claude 3.7 Sonnet"),
    Simulation = GhostTextSimulation.CreateDefault(),
};
````

### Single-line & Plain card variants

Set IsMultiline = false to place the hints and chip inline at the trailing edge of a 44 px single-line field, or Variant = GhostTextVariant.Plain to sit flush inside your own card container.

````csharp
new GhostText
{
    IsMultiline = false,
    Text = "We shipped",
};

new GhostText
{
    Variant = GhostTextVariant.Plain,
    Text = "Please review",
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Writing/Ai/GhostText.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
