# Code suggestion

> Inline AI code diff suggestion with Accept / Reject.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.CodeSuggestion`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Writing`
- Gallery: https://awaui.com/arc/ai/code-suggestion
- Canonical markdown: https://awaui.com/arc/components/code-suggestion.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need inline AI code diff suggestion with Accept / Reject.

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
new CodeSuggestion
{
    Simulation = CodeSuggestionSimulation.CreateBackoff(),
    MaxCodeHeight = 420,
    ShowCopyButton = false,
    ShowViewModeToggle = false,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AllowsRegenerate` | `bool` | `true` | `set` | `configuration` | Shows Regenerate after review and Retry on Error. |
| `AllowsStop` | `bool` | `false` | `set` | `configuration` | Shows Stop during Thinking / Streaming. |
| `AreShortcutsEnabled` | `bool` | `true` | `set` | `configuration` | Ctrl/Cmd+Enter Accept all, Ctrl/Cmd+Backspace Reject all, Ctrl/Cmd+Z Undo. |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Simulation self-review and replay loop under Full motion. |
| `Code` | `string?` | `null` | `set` | `configuration` | Original file contents (lines split on \n). Leave null with Simulation to play a simulation. |
| `DiffViewMode` | `CodeSuggestionDiffViewMode` | `Unified` | `set` | `configuration` | Unified inline diff or side-by-side Split diff. |
| `ErrorText` | `string` | `"The model stopped responding. Nothing was changed."` | `set` | `configuration` | Message shown when EffectiveStatus is Error. |
| `FileName` | `string` | `"RetryPolicy.cs"` | `set` | `configuration` | The file name shown in the tab; its extension selects syntax highlighting and the language monogram. |
| `FilePath` | `string?` | `"src/Net/RetryPolicy.cs"` | `set` | `configuration` | The folder/path shown after the file name above 520 px. |
| `Instruction` | `string` | `"Use exponential backoff with jitter and skip 4xx errors"` | `set` | `configuration` | What the user asked for, shown as the header title. |
| `Labels` | `CodeSuggestionLabels` | `CodeSuggestionLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `MaxCodeHeight` | `float` | `Infinity` | `set` | `configuration` | Optional maximum height for the code area (infinity shows all lines without vertical scroll). |
| `ModelMark` | `SvgDocument?` | `null` | `set` | `configuration` | Optional custom 24 × 24 stroked model mark glyph (defaults to Sparkles). |
| `ModelMarkColor` | `Color?` | `null` | `set` | `configuration` | Optional tint color for ModelMark. |
| `ModelName` | `string?` | `"Claude Sonnet"` | `set` | `configuration` | The model name shown under the instruction title. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override (defaults to MotionLevel). |
| `ShowCopyButton` | `bool` | `true` | `set` | `configuration` | Shows the morphing Copy → Check patched code button. |
| `ShowViewModeToggle` | `bool` | `true` | `set` | `configuration` | Shows the Unified / Split diff mode toggle button in the header. |
| `ShowsFileMark` | `bool` | `true` | `set` | `configuration` | Whether the file tab shows the 2-letter language monogram badge. |
| `Simulation` | `CodeSuggestionSimulation?` | `null` | `set` | `configuration` | Built-in streaming & self-review simulation (e.g. FetchInvoice, RetryPolicy). |
| `Status` | `CodeSuggestionStatus?` | `null` | `set` | `configuration` | Lifecycle status (Thinking, Streaming, Ready, Error). |
| `UsesManualTime` | `bool` | `false` | `set` | `configuration` | When true, internal animations and simulation beats advance exclusively via Advance. |
| `Hunks` | `IReadOnlyList<CodeSuggestionHunk>?` | `null` | `set` | `data` | Proposed diff hunks (supports both legacy line lists and file-anchored Start/Remove/Insert spans). |
| `OnCopy` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the patched code is copied. |
| `OnDecision` | `Action<CodeSuggestionHunk, CodeSuggestionDecision>?` | `null` | `set` | `callback` | Invoked when a hunk decision changes. |
| `OnDecisionMade` | `Action<CodeSuggestionDecisionEvent>?` | `null` | `set` | `callback` | Official callback invoked with the hunk, decision, and patched file text. |
| `OnReady` | `Action<CodeSuggestion>?` | `null` | `set` | `callback` | Invoked once mounted with this component instance (useful for imperative control and tests). |
| `OnRegenerate` | `Action?` | `null` | `set` | `callback` | Invoked when Regenerate or Retry is pressed. |
| `OnResolved` | `Action<CodeSuggestionResolvedEvent>?` | `null` | `set` | `callback` | Invoked once all hunks are decided with the final patched code. |
| `OnStop` | `Action?` | `null` | `set` | `callback` | Invoked when Stop is pressed during Thinking or Streaming. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `EffectiveStatus` | `CodeSuggestionStatus` | `not extracted` | `get` | `read-only` | Read-only effective status state exposed by the component. |
| `PendingCount` | `int` | `not extracted` | `get` | `read-only` | Read-only pending count state exposed by the component. |
| `UsesSample` | `bool` | `not extracted` | `get` | `read-only` | Read-only uses sample state exposed by the component. |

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

### `CodeSuggestionDecision` (enum)

Reviewer decision for a single hunk in CodeSuggestion.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Pending` | `` | `0` | Not decided yet. |
| `Accepted` | `` | `1` | Kept: its removed lines fold away and its new lines settle into the file. |
| `Rejected` | `` | `2` | Dropped: its new lines fold away and the original lines stay. |

### `CodeSuggestionDecisionEvent` (record)

Event data delivered when a hunk decision is made in CodeSuggestion.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Hunk` | `CodeSuggestionHunk` | `` | Structured data supplied by the consuming application. |
| `Decision` | `CodeSuggestionDecision` | `` | Structured data supplied by the consuming application. |
| `Code` | `string` | `` | The original file contents, lines split on `\n`. |

### `CodeSuggestionDiffViewMode` (enum)

Layout mode for rendering diff hunks inside CodeSuggestion.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Unified` | `` | `0` | Inline unified diff (official TKCode.Arc default): removed lines above added lines. |
| `Split` | `` | `1` | Side-by-side split diff: original file on the left, proposed file on the right. |

### `CodeSuggestionHunk` (record)

One proposed diff hunk inside CodeSuggestion. Supports both legacy line-list construction `(id, summary, removedLines, addedLines)` and official file-anchored span construction `(id, start, remove, params insert)`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Summary` | `string` | `` | Text data supplied by the consuming application. |
| `RemovedLines` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `AddedLines` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `Start` | `int` | `` | Zero-based line index of the first removed line (or insertion point when Remove is 0) in Code. Negative (`-1`) indicates a legacy standalone hunk whose context is synthesized automatically when no full Code is supplied. |
| `Remove` | `int` | `` | Number of original lines removed by this hunk (0 for a pure insertion). Defaults to RemovedLines count when not explicitly specified. |
| `EffectiveRemove` | `int` | `` | Numeric value supplied by the consuming application. |
| `Insert` | `IReadOnlyList<string>` | `` | Collection data supplied by the consuming application. |
| `InsertText` | `string` | `` | Text data supplied by the consuming application. |

### `CodeSuggestionLabels` (class)

Every word CodeSuggestion shows or announces, in English by default (1:1 port of official `TKCode.Arc.CodeSuggestionLabels`). Replace the whole object to localize or reword.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `CardName` | `Func<string, string>` | `` | The card's accessible name, from the instruction: "Code suggestion: Add retry with backoff". |
| `CodeName` | `Func<string, string>` | `` | The code area's accessible name, from the file name. |
| `Reading` | `Func<string, string>` | `` | The status while the model reads the file: "Reading fetch-invoice.ts". |
| `Writing` | `string` | `` | The status while the hunks stream in. |
| `ToReview` | `Func<int, string>` | `` | The status while hunks wait for a decision: "3 changes to review". |
| `Applied` | `Func<int, int, string>` | `` | The status once every hunk is decided and some were kept, from the accepted and total counts. |
| `RejectedAll` | `Func<int, string>` | `` | The status once every hunk was rejected, from the total. |
| `NoChanges` | `string` | `` | The status of a finished suggestion with no hunks. |
| `Accept` | `string` | `` | The Accept button under a hunk. |
| `Reject` | `string` | `` | The Reject button under a hunk. |
| `Undo` | `string` | `` | The Undo button for a decided hunk. |
| `AcceptHunk` | `Func<string, string>` | `` | The Accept button's accessible name, from the hunk's summary: "Accept Retry 429 and 5xx with backoff". |
| `RejectHunk` | `Func<string, string>` | `` | The Reject button's accessible name, from the hunk's summary. |
| `Change` | `Func<int, string>` | `` | What a hunk without a summary is called, from its position: "change 2". |
| `AcceptAll` | `string` | `` | The footer's Accept all. |
| `RejectAll` | `string` | `` | The footer's Reject all. |
| `AcceptAllHintMac` | `string` | `` | The shortcut hint on Accept all on macOS. |
| `AcceptAllHint` | `string` | `` | The shortcut hint on Accept all elsewhere. |
| `Stop` | `string` | `` | The Stop button while the model reads or writes. |
| `Regenerate` | `string` | `` | The Regenerate button once the review is done. |
| `Retry` | `string` | `` | The Retry button of a failed suggestion. |
| `CopyCode` | `string` | `` | The Copy patched code button's accessible name. |
| `CopiedCode` | `string` | `` | The Copy button's accessible name right after copying. |
| `UnifiedView` | `string` | `` | The Unified diff mode label. |
| `SplitView` | `string` | `` | The Split diff mode label. |
| `Removed` | `string` | `` | The hidden word before a pending removed line. |
| `Added` | `string` | `` | The hidden word before a pending added line. |
| `Counts` | `Func<int, int, string>` | `` | The name of the tab's counts, from the lines added and removed: "4 lines added, 1 removed". |
| `AcceptedAnnouncement` | `Func<string, string>` | `` | Said after a hunk is accepted, from its summary: "Accepted: Add retry limits.". |
| `RejectedAnnouncement` | `Func<string, string>` | `` | Said after a hunk is rejected, from its summary. |
| `UndoneAnnouncement` | `Func<string, string>` | `` | Said after a hunk decision is undone. |
| `Simulated` | `string` | `` | Added to the result when the built-in sample finishes. |

### `CodeSuggestionResolvedEvent` (record)

Event data delivered once every hunk in CodeSuggestion has been decided.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Code` | `string` | `` | The original file contents, lines split on `\n`. |
| `Accepted` | `IReadOnlyList<string>` | `` | Kept: its removed lines fold away and its new lines settle into the file. |
| `Rejected` | `IReadOnlyList<string>` | `` | Dropped: its new lines fold away and the original lines stay. |

### `CodeSuggestionSimulation` (class)

A simulated suggestion for CodeSuggestion (1:1 port of official `TKCode.Arc.CodeSuggestionSimulation`): reads Code for 0.8 s, then opens each hunk (removed lines tint red in 240 ms) and streams its new lines one every 38 ms. With AutoPlay enabled under Full motion, it then self-reviews (one hunk at a time on odd runs, Accept all on even runs) and replays 2.6 s after resolving until a person interacts.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `InlineReview` | `bool` | `` | Use a compact inline review with line numbers for the proposed file. |
| `FailFirstRun` | `bool` | `` | Begin in the error state and let Retry play the suggestion. |
| `Review` | `IReadOnlyList<CodeSuggestionDecision>?` | `` | Optional scripted first review, in file order. The next pass accepts all changes. |
| `Code` | `string?` | `` | The original file contents, lines split on `\n`. |
| `Hunks` | `IReadOnlyList<CodeSuggestionHunk>?` | `` | The complete hunks the simulated model streams, in file order. |
| `FileName` | `string?` | `` | Optional file name metadata for the simulation. |
| `FilePath` | `string?` | `` | Optional folder/file path metadata for the simulation. |
| `Instruction` | `string?` | `` | Optional instruction header for the simulation. |
| `ModelName` | `string?` | `` | Optional model display name for the simulation. |
| `ModelMark` | `SvgDocument?` | `` | Optional custom model mark icon. |
| `ModelMarkColor` | `Color?` | `` | Optional custom model mark accent color. |

### `CodeSuggestionStatus` (enum)

Lifecycle status of a CodeSuggestion.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Thinking` | `` | `0` | The model is reading the file: a shimmering label over the plain file, no hunks yet. |
| `Streaming` | `` | `1` | The model is writing: hunks show as they grow, new lines fade in one by one. |
| `Ready` | `` | `2` | The suggestion is complete: every hunk has Reject and Accept under it. |
| `Error` | `` | `3` | The suggestion failed: the plain file, the error message and Retry. |

## Implementation notes

Inline AI code diff reviewer (1:1 fidelity rebuild of official `TKCode.Arc.CodeSuggestion`) built on retained DrawingSurface layers driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers when settled or unmounted: Header: model mark box (28 × 28, 8 px radius), instruction title (14/20), model subtitle (12/16), Unified/Split diff toggle, and morphing Copy → Check patched code button (1.9 s hold). Editor panel: file tab with language monogram (`C#`, `TS`, `PY`, …), file name, folder path (hides below 520 px), and retained tabular `+N −M` diff counts. Code area: retained CodeSuggestionViewEngine with OKLCH Light/Dark syntax highlighting, cached per-line `TextLayout`s, pinned line-number gutter, `−`/`+` signs, 120 ms stream-in fade/open, 240 ms tint transitions, and 0.26 s settle spring folds. Per-hunk review bars: 38 px bars opening on a 0.24 s critically damped spring with Reject / Accept actions, plus per-hunk and last-decision Undo (`Ctrl/Cmd+Z` or Undo button), bulk Accept all (`Ctrl/Cmd+Enter`) / Reject all (`Ctrl/Cmd+Backspace`), Stop, and Regenerate / Retry. Full CodeSuggestionSimulation runner with 0.8 s reading, 240 ms hunk opening, 38 ms line streaming, alternating self-review autoplay, and instant handover on user interaction. Responsive 520 / 440 px breakpoints, `Full / Reduced / Off` motion compliance, and 100% backward compatibility with all existing `AwA.Arc.Special.Ai.CodeSuggestion` properties, callbacks, and `data-slot` attributes.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Inline AI code diff reviewer (1:1 fidelity rebuild of official `TKCode.Arc.CodeSuggestion`) built on retained DrawingSurface layers driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers when settled or unmounted: Header: model mark box (28 × 28, 8 px radius), instruction title (14/20), model subtitle (12/16), Unified/Split diff toggle, and morphing Copy → Check patched code button (1.9 s hold).
- Code area: retained CodeSuggestionViewEngine with OKLCH Light/Dark syntax highlighting, cached per-line `TextLayout`s, pinned line-number gutter, `−`/`+` signs, 120 ms stream-in fade/open, 240 ms tint transitions, and 0.26 s settle spring folds.
- Per-hunk review bars: 38 px bars opening on a 0.24 s critically damped spring with Reject / Accept actions, plus per-hunk and last-decision Undo (`Ctrl/Cmd+Z` or Undo button), bulk Accept all (`Ctrl/Cmd+Enter`) / Reject all (`Ctrl/Cmd+Backspace`), Stop, and Regenerate / Retry.
- Responsive 520 / 440 px breakpoints, `Full / Reduced / Off` motion compliance, and 100% backward compatibility with all existing `AwA.Arc.Special.Ai.CodeSuggestion` properties, callbacks, and `data-slot` attributes.

## Responsive and platform behavior

- Code area: retained CodeSuggestionViewEngine with OKLCH Light/Dark syntax highlighting, cached per-line `TextLayout`s, pinned line-number gutter, `−`/`+` signs, 120 ms stream-in fade/open, 240 ms tint transitions, and 0.26 s settle spring folds.
- Responsive 520 / 440 px breakpoints, `Full / Reduced / Off` motion compliance, and 100% backward compatibility with all existing `AwA.Arc.Special.Ai.CodeSuggestion` properties, callbacks, and `data-slot` attributes.

## Performance

- Code area: retained CodeSuggestionViewEngine with OKLCH Light/Dark syntax highlighting, cached per-line `TextLayout`s, pinned line-number gutter, `−`/`+` signs, 120 ms stream-in fade/open, 240 ms tint transitions, and 0.26 s settle spring folds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive inline AI diff review

Review the proposed edits as they stream in. Accept and reject individual changes, use the bulk actions, or retry an interrupted generation.

````csharp
new CodeSuggestion
{
    Simulation = CodeSuggestionSimulation.CreateBackoff(),
    MaxCodeHeight = 420,
    ShowCopyButton = false,
    ShowViewModeToggle = false,
};
````

### Split diff view (C# RetryPolicy)

Switch to side-by-side Split diff mode to compare original lines on the left against proposed lines on the right, with full per-hunk Accept / Reject / Undo and Copy patched code.

````csharp
new CodeSuggestion
{
    DiffViewMode = CodeSuggestionDiffViewMode.Split,
};
````

### Error recovery state

When Status = CodeSuggestionStatus.Error, the plain file remains untouched while the footer shows the error alert and Retry button.

````csharp
new CodeSuggestion
{
    Status = CodeSuggestionStatus.Error,
    ErrorText = "The model stopped responding. Nothing was changed.",
    AllowsRegenerate = true,
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Writing/Ai/CodeSuggestion.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
