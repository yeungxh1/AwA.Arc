# Agent cursor

> Live collaborative AI agent cursor with action badge.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.AgentCursor`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Agents`
- Gallery: https://awaui.com/arc/ai/agent-cursor
- Canonical markdown: https://awaui.com/arc/components/agent-cursor.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need live collaborative AI agent cursor with action badge.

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
new AgentCursor
{
    Simulation = AgentCursorSimulation.CreateBillingLaunch(),
    ShowPlaybackControls = false,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Agent` | `AgentCursorAgent?` | `null` | `set` | `configuration` | Agent identity (name, 24×24 SVG mark, cursor/tint color). Null uses the simulation's agent. |
| `AgentName` | `string` | `"Claude Opus 5.5"` | `set` | `configuration` | Display name of the agent (backward-compatible string property; overrides Agent name if explicitly set). |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Starts the run automatically on mount; when false, the header offers an Ask button. |
| `Collaborator` | `AgentCursorCollaborator?` | `null` | `set` | `configuration` | Human collaborator shown as a second cursor with initials and first name. |
| `CollaboratorName` | `string` | `"Maya Ortiz"` | `set` | `configuration` | Display name of the collaborator (backward-compatible string property). |
| `ContainerWidthOverride` | `double?` | `null` | `set` | `configuration` | Optional container width override for responsive testing. |
| `IsCollaboratorVisible` | `bool` | `true` | `set` | `configuration` | Whether the collaborator cursor and avatar are shown. |
| `IsSimulated` | `bool?` | `null` | `set` | `configuration` | Appends "Simulated, nothing was saved" to announcements. Null follows PlayingSimulation. |
| `Labels` | `AgentCursorLabels` | `AgentCursorLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `Loop` | `bool?` | `null` | `set` | `configuration` | Replays the run after the teammate accepts in Full motion. Null loops only while a Simulation plays. |
| `Meta` | `string?` | `"Maya Ortiz · Target date Nov 14"` | `set` | `configuration` | Muted line under the title (owner / target date). Null uses the simulation's meta line. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `ShowPlaybackControls` | `bool` | `true` | `set` | `configuration` | Shows interactive Pause/Resume and Take over controls in the header. |
| `Simulation` | `AgentCursorSimulation?` | `CreateDefault()` | `set` | `configuration` | Built-in looping demo session; set to null for an empty document. |
| `Speed` | `double` | `1` | `set` | `configuration` | Playback speed multiplier for cursor travel, streaming and pauses (must be &gt; 0). |
| `Blocks` | `IReadOnlyList<AgentCursorBlock>?` | `null (simulated)` | `set` | `data` | Document blocks (Title, Heading, Paragraph) with stable IDs. App data wins over Simulation. |
| `Edits` | `IReadOnlyList<AgentCursorEdit>?` | `null (simulated)` | `set` | `data` | Ordered edits (Rewrite, Insert, Fix) played by the cursor; ignored when Run is set. |
| `OnAccepted` | `Action<IReadOnlyList<AgentCursorBlock>>?` | `null` | `set` | `callback` | Raised with the edited document blocks when changes are accepted. |
| `OnDocumentEdited` | `Action<IReadOnlyList<AgentCursorBlock>>?` | `null` | `set` | `callback` | Raised when the user edits document text directly in Take-over mode. |
| `OnPhaseChanged` | `Action<AgentCursorPhase>?` | `null` | `set` | `callback` | Raised when Phase changes (backward-compatible callback). |
| `OnPhaseTransition` | `Action<AgentCursorPhaseChange>?` | `null` | `set` | `callback` | Raised with both old and new phases when Phase changes (1:1 TKCode.Arc PhaseChanged). |
| `OnReady` | `Action<AgentCursor>?` | `null` | `set` | `callback` | Raised once after mount with the mounted component instance. |
| `OnUndone` | `Action?` | `null` | `set` | `callback` | Raised when changes are undone (backward-compatible callback). |
| `OnUndoneDocument` | `Action<IReadOnlyList<AgentCursorBlock>>?` | `null` | `set` | `callback` | Raised with the restored document blocks when changes are undone (1:1 TKCode.Arc Undone). |
| `Run` | `Func<CancellationToken, Task<IReadOnlyList<AgentCursorEdit>>>?` | `null` | `set` | `callback` | Async edit fetcher cancelled automatically on Stop; failures show Retry. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `EffectiveLoop` | `bool` | `not extracted` | `get` | `read-only` | Read-only effective loop state exposed by the component. |
| `EffectiveMotionLevel` | `ArcMotionLevel` | `not extracted` | `get` | `read-only` | Read-only effective motion level state exposed by the component. |
| `EffectiveSimulated` | `bool` | `not extracted` | `get` | `read-only` | Read-only effective simulated state exposed by the component. |
| `IsCompact` | `bool` | `not extracted` | `get` | `read-only` | Read-only is compact state exposed by the component. |
| `IsPaused` | `bool` | `not extracted` | `get` | `read-only` | Read-only is paused state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only is playing state exposed by the component. |
| `IsReviewBarShown` | `bool` | `not extracted` | `get` | `read-only` | Read-only is review bar shown state exposed by the component. |
| `IsTakenOver` | `bool` | `not extracted` | `get` | `read-only` | Read-only is taken over state exposed by the component. |
| `PendingChanges` | `int` | `not extracted` | `get` | `read-only` | Read-only pending changes state exposed by the component. |
| `Phase` | `AgentCursorPhase` | `not extracted` | `get` | `read-only` | Read-only phase state exposed by the component. |
| `PlayingSimulation` | `AgentCursorSimulation?` | `not extracted` | `get` | `read-only` | Read-only playing simulation state exposed by the component. |
| `StatusShimmers` | `bool` | `not extracted` | `get` | `read-only` | Read-only status shimmers state exposed by the component. |
| `StatusText` | `string` | `not extracted` | `get` | `read-only` | Read-only status text state exposed by the component. |
| `TeammateShown` | `bool` | `not extracted` | `get` | `read-only` | Read-only teammate shown state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `AgentCursorAgent` (record)

Agent identity behind an AgentCursor: its display name on the cursor badge, its 24×24 SVG mark in the header avatar, and an optional cursor/selection/tint color (theme accent when null).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Mark` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `` | Structured data supplied by the consuming application. |

### `AgentCursorBlock` (record)

One block of text inside an AgentCursor document.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Kind` | `AgentCursorBlockKind` | `` | Structured data supplied by the consuming application. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |

### `AgentCursorBlockKind` (enum)

Structural role of a document block in AgentCursor.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `` | `0` | The document's title. |
| `Heading` | `` | `1` | A section heading. |
| `Paragraph` | `` | `2` | A paragraph of body text. |

### `AgentCursorCollaborator` (record)

A person in an AgentCursor document, drawn as a second cursor with their initials and first name.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Color` | `Color?` | `` | Structured data supplied by the consuming application. |

### `AgentCursorEdit` (record)

One edit the agent makes in an AgentCursor document. Preserves 100% positional backward compatibility with `new AgentCursorEdit(blockId, kind, newText, note)` while supporting full `TKCode.Arc.AgentCursorEdit` features (Rewrite, Insert, Fix, InsertKind, NewBlockId, Word, Replacement, Description).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `BlockId` | `string` | `` | Text data supplied by the consuming application. |
| `Kind` | `AgentCursorEditKind` | `` | Structured data supplied by the consuming application. |
| `NewText` | `string` | `` | Text data supplied by the consuming application. |
| `Note` | `string?` | `` | Text data supplied by the consuming application. |
| `InsertKind` | `AgentCursorBlockKind` | `` | What an inserted block is (a paragraph by default). |
| `NewBlockId` | `string?` | `` | The id of an inserted block; one is made up when empty. |
| `Word` | `string?` | `` | The exact word a fix replaces (the first whole-word match in the block). |
| `Replacement` | `string?` | `` | The word a fix puts in its place. |
| `Text` | `string` | `` | Text data supplied by the consuming application. |
| `Description` | `string?` | `` | Human-readable descriptive text. |

### `AgentCursorEditKind` (enum)

Kind of edit applied by the agent in AgentCursor.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Rewrite` | `` | `0` | Selects a block and streams in new text for it. |
| `Insert` | `` | `1` | Adds a new block after another one. |
| `Fix` | `` | `2` | Replaces one word inside a block, flagged with a wavy underline first. |

### `AgentCursorLabels` (class)

Every word AgentCursor shows or says, in English by default (1:1 port of `TKCode.Arc.AgentCursorLabels`). Replace the whole object to localize or reword; texts that hold a name or a count are format functions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Agent` | `string` | `` | The agent's name when the agent has none (on its cursor and in the statuses). |
| `ReadDoc` | `string` | `` | Text data supplied by the consuming application. |
| `Dropped` | `string` | `` | Text data supplied by the consuming application. |
| `BeforeEdits` | `string` | `` | Text data supplied by the consuming application. |
| `ReviewReady` | `string` | `` | Text data supplied by the consuming application. |
| `Edits` | `string` | `` | Text data supplied by the consuming application. |
| `AcceptedEdits` | `string` | `` | Text data supplied by the consuming application. |
| `UndidEdits` | `string` | `` | Text data supplied by the consuming application. |
| `AcceptShort` | `string` | `` | Text data supplied by the consuming application. |
| `Idle` | `Func<string, string>` | `` | The status before a run, from the agent's name: "Agent can edit this doc". |
| `Reading` | `Func<string, string>` | `` | The status while the agent reads, from its name: "Agent is reading". |
| `Rewriting` | `string` | `` | The status of a rewrite with no description of its own. |
| `AddingHeading` | `string` | `` | The status of an inserted heading with no description of its own. |
| `AddingParagraph` | `string` | `` | The status of an inserted paragraph with no description of its own. |
| `FixingTypo` | `string` | `` | The status of a fix with no description of its own. |
| `Ready` | `Func<int, string>` | `` | The status once the edits are done, from their count: "3 edits ready". |
| `Accepted` | `string` | `` | The status after the changes were accepted. |
| `AcceptedBy` | `Func<string, string>` | `` | The status after the collaborator accepted the changes, from their first name: "Maya accepted the changes". |
| `Reverted` | `string` | `` | The status after the changes were undone. |
| `Stopped` | `string` | `` | The status after Stop. |
| `Paused` | `string` | `` | The status while paused by the user. |
| `TakenOver` | `string` | `` | The status while the user has taken over live editing. |
| `Empty` | `string` | `` | The status when the agent had nothing to change. |
| `Error` | `string` | `` | The status when the edits could not be fetched. |
| `Changes` | `Func<int, string>` | `` | The review bar's count: "3 changes". |
| `By` | `Func<string, string>` | `` | What follows the count in the review bar on a wide card, from the agent's name: "by Agent". |
| `Undo` | `string` | `` | The review bar's Undo button. |
| `Accept` | `string` | `` | The review bar's Accept button. |
| `Ask` | `Func<string, string>` | `` | The header's button before a run when it does not start on its own, from the agent's name: "Ask Agent". |
| `Stop` | `string` | `` | The header's button while the agent works. |
| `Pause` | `string` | `` | The header's button to pause the active run. |
| `Resume` | `string` | `` | The header's button to resume a paused or taken-over run. |
| `TakeOver` | `string` | `` | The header's button to take over live editing from the agent. |
| `RunAgain` | `string` | `` | The header's button after a run. |
| `Retry` | `string` | `` | The header's button after a failed run. |
| `Simulated` | `string` | `` | Added to every announcement of a simulated run. |
| `Document` | `string` | `` | The accessible name of the document. |
| `Review` | `string` | `` | The accessible name of the review bar. |

### `AgentCursorPhase` (enum)

Lifecycle phase of an AgentCursor editing session (1:1 TKCode.Arc parity + legacy aliases).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Nothing has run yet; with AutoPlay off the header offers Ask. |
| `Thinking` | `` | `1` | The agent's cursor has left its avatar and reads the document (and fetches the edits). |
| `Editing` | `` | `2` | The agent is making its edits one by one. |
| `Review` | `` | `3` | The edits are done and stay tinted until someone accepts or undoes them from the review bar. |
| `Accepted` | `` | `4` | Someone accepted the changes. |
| `Undone` | `` | `5` | Someone undid the changes; the document is back to where it was. |
| `Stopped` | `` | `6` | Someone pressed Stop; finished edits stay for review. |
| `Empty` | `` | `7` | The agent had no edits to make. |
| `Error` | `` | `8` | Fetching the edits failed; the header offers Retry. |
| `Reverted` | `` | `5` | Alias for Undone matching official `TKCode.Arc.AgentCursorPhase.Reverted`. |

### `AgentCursorPhaseChange` (record)

Arguments describing a phase transition of AgentCursor.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `OldPhase` | `AgentCursorPhase` | `` | Structured data supplied by the consuming application. |
| `Phase` | `AgentCursorPhase` | `` | Structured data supplied by the consuming application. |

### `AgentCursorSimulation` (class)

A document session an AgentCursor plays without an agent, from data you give it: the document, the edits the agent makes, the agent and a teammate who reads along, and the muted line under the title (1:1 port of `TKCode.Arc.AgentCursorSimulation`).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Blocks` | `IReadOnlyList<AgentCursorBlock>?` | `` | The document as title, heading and paragraph blocks with stable ids. |
| `Edits` | `IReadOnlyList<AgentCursorEdit>?` | `` | The edits the agent makes, in order (rewrite, insert, fix). |
| `Agent` | `AgentCursorAgent?` | `` | The agent: its name on the cursor, its mark and its color. |
| `Collaborator` | `AgentCursorCollaborator?` | `` | The teammate who reads along and accepts when the session loops. |
| `Meta` | `string?` | `` | A muted line under the title, such as the owner and a target date. |

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

## Implementation notes

A live collaborative document where an AI agent edits like a teammate (1:1 fidelity rebuild of official `TKCode.Arc.AgentCursor`) built on retained DrawingSurface layers driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: Header with overlapping agent &amp; collaborator avatars, crossfading status icon + shimmering label, and interactive Pause / Take over / Ask / Stop / Run again / Retry controls. Retained document surface (AgentCursorDocumentEngine) with title, meta, headings and paragraphs, bounce-free 0.24 s height springs, rounded per-line drag-selection sweep &amp; change tints, quadratic-bezier wavy typo flag, 110 ms / 160 ms text fades, 140 ms per-chunk glyph fade-in (zero text re-layout), blinking agent caret, and direct click-to-take-over live keyboard editing. Card-spanning multiplayer cursor overlay (AgentCursorOverlayEngine) with quadratic Bezier arc flights, velocity-preserving spring follow, teammate idle drift, presence scale/fade out of the header avatar, luminance-adaptive pill tags, and automatic right-edge left-flip. Floating bottom review bar rising 8 px over 200 ms with Undo &amp; Accept changes, compact &lt; 480 px mode, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

Use AgentCursor whenever an AI agent edits structured prose alongside a human collaborator so users can follow every rewrite, insertion, and typo fix spatially, take over at any moment, and accept or revert as one atomic review.

## Accessibility and interaction

- Retained document surface (AgentCursorDocumentEngine) with title, meta, headings and paragraphs, bounce-free 0.24 s height springs, rounded per-line drag-selection sweep &amp; change tints, quadratic-bezier wavy typo flag, 110 ms / 160 ms text fades, 140 ms per-chunk glyph fade-in (zero text re-layout), blinking agent caret, and direct click-to-take-over live keyboard editing.

## Motion

- Retained document surface (AgentCursorDocumentEngine) with title, meta, headings and paragraphs, bounce-free 0.24 s height springs, rounded per-line drag-selection sweep &amp; change tints, quadratic-bezier wavy typo flag, 110 ms / 160 ms text fades, 140 ms per-chunk glyph fade-in (zero text re-layout), blinking agent caret, and direct click-to-take-over live keyboard editing.
- Card-spanning multiplayer cursor overlay (AgentCursorOverlayEngine) with quadratic Bezier arc flights, velocity-preserving spring follow, teammate idle drift, presence scale/fade out of the header avatar, luminance-adaptive pill tags, and automatic right-edge left-flip.
- Floating bottom review bar rising 8 px over 200 ms with Undo &amp; Accept changes, compact &lt; 480 px mode, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.

## Responsive and platform behavior

- Retained document surface (AgentCursorDocumentEngine) with title, meta, headings and paragraphs, bounce-free 0.24 s height springs, rounded per-line drag-selection sweep &amp; change tints, quadratic-bezier wavy typo flag, 110 ms / 160 ms text fades, 140 ms per-chunk glyph fade-in (zero text re-layout), blinking agent caret, and direct click-to-take-over live keyboard editing.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Autonomous collaborative AI cursor

Watch Claude rewrite the goals, add a heading and fix a typo. Stop mid-edit, review the changes or try a dropped connection.

````csharp
new AgentCursor
{
    Simulation = AgentCursorSimulation.CreateBillingLaunch(),
    ShowPlaybackControls = false,
};
````

### Interactive Take-over, Pause & Async Run host

Wire your own async Run delegate and inspect live phase transitions, Pause/Resume, direct Take-over editing, and Accept/Undo callbacks in real time.

````csharp
new AgentCursor
{
    AutoPlay = false,
    Blocks = [
        new("title", AgentCursorBlockKind.Title, "Release brief: Real-time sync"),
        new("summary-h", AgentCursorBlockKind.Heading, "Overview"),
        new("summary", AgentCursorBlockKind.Paragraph,
            "Real-time sync keeps workspace edits consistent across browser tabs and desktop clients. In this milestone we are replacing polling with a compact binary delta stream."),
        new("notes", AgentCursorBlockKind.Paragraph,
            "Canary tenants switch on Monday morning and full rollout follows after telemetry confirms recieve latency stays under 40ms."),
    ],
    Run = _ => Task.FromResult<System.Collections.Generic.IReadOnlyList<AgentCursorEdit>>([
        AgentCursorEdit.Rewrite(
            "summary",
            "Real-time sync keeps edits consistent across every desktop and browser client using a compact binary delta stream instead of polling.",
            "Tightening the overview"),
        AgentCursorEdit.Insert(
            "summary",
            AgentCursorBlockKind.Heading,
            "Rollout",
            "rollout-h",
            "Adding a Rollout heading"),
        AgentCursorEdit.Fix(
            "notes",
            "recieve",
            "receive",
            "Fixing a typo"),
    ]),
    OnPhaseChanged = phase => Console.WriteLine(phase),
    OnAccepted = blocks => Console.WriteLine($"Accepted {blocks.Count} blocks."),
    OnDocumentEdited = blocks => Console.WriteLine($"Manual edit ({blocks.Count} blocks)."),
};
````

### Compact responsive card (< 480 px)

Below 480 px width, document padding tightens automatically and the floating review bar drops the agent attribution ('3 changes' instead of '3 changes by Claude Opus 5.5') with zero DOM rebuilds.

````csharp
new Div
{
    Class = "w-full max-w-[400px]",
    Children = [new AgentCursor()],
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Agents/Ai/AgentCursor.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
