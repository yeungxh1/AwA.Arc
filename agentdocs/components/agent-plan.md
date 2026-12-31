# Agent plan

> Step-by-step executable agent plan checklist.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.AgentPlan`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Agents`
- Gallery: https://awaui.com/arc/ai/agent-plan
- Canonical markdown: https://awaui.com/arc/components/agent-plan.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need step-by-step executable agent plan checklist.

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
new AgentPlan
{
    Simulation = AgentPlanSimulation.CreateRateLimit(),
    OnApproved = steps => Console.WriteLine($"Approved {steps.Count} steps"),
    OnStatusChanged = status => Console.WriteLine($"Status: {status}"),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `CanKeepPlanning` | `bool` | `true` | `set` | `configuration` | False disables Keep planning (the agent has no more suggestions). |
| `Goal` | `string?` | `null` | `set` | `configuration` | What the plan is for, shown under the header and in the plan's accessible name. |
| `IsPlanning` | `bool` | `false` | `set` | `configuration` | True while Keep planning is waiting for a suggested step (renders spinner in the button). |
| `Labels` | `AgentPlanLabels` | `Default` | `set` | `configuration` | Complete localization table for headings, counts, positions, buttons, durations, and screen-reader announcements. |
| `Model` | `AgentPlanModel?` | `null` | `set` | `configuration` | Model identity (name, optional 24×24 SVG mark, optional color) leading the header and agent-originated notes. |
| `ModelName` | `string` | `""` | `set` | `configuration` | Model name shown in Draft header (backward-compatible string property; prefer Model for custom mark/color). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `Simulation` | `AgentPlanSimulation?` | `CreateDefault()` | `set` | `configuration` | Scripted event-driven simulation with exact measured beats, mid-run inserts, and failure-once Retry/Skip. Set null for empty draft. |
| `Status` | `AgentPlanStatus?` | `null (simulated)` | `set` | `configuration` | Explicit lifecycle status (Draft, Running, Paused, Completed/Done, Failed). Leave null to drive via Simulation. |
| `Summary` | `string?` | `null` | `set` | `configuration` | One-line summary streamed after `"Done in …"` when the plan finishes. |
| `Steps` | `IReadOnlyList<AgentPlanStep>?` | `null (simulated)` | `set` | `data` | Ordered plan steps with state, activities, note/noteKind, error, and elapsed duration. |
| `OnApproved` | `Action<IReadOnlyList<AgentPlanStep>>?` | `null` | `set` | `callback` | Invoked when the approved event occurs; inspect the delegate signature for its event payload. |
| `OnChanged` | `Action<AgentPlanChange>?` | `null` | `set` | `callback` | Invoked when the changed event occurs; inspect the delegate signature for its event payload. |
| `OnKeepPlanningRequested` | `Action?` | `null` | `set` | `callback` | Invoked when the keep planning requested event occurs; inspect the delegate signature for its event payload. |
| `OnPauseChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked after pause changes; inspect the delegate signature for the updated value or event payload. |
| `OnReady` | `Action<AgentPlan>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnStartOverRequested` | `Action?` | `null` | `set` | `callback` | Invoked when the start over requested event occurs; inspect the delegate signature for its event payload. |
| `OnStatusChanged` | `Action<AgentPlanStatus>?` | `null` | `set` | `callback` | Invoked after status changes; inspect the delegate signature for the updated value or event payload. |
| `OnStepAction` | `Action<AgentPlanStepAction>?` | `null` | `set` | `callback` | Invoked when the step action event occurs; inspect the delegate signature for its event payload. |
| `OnStepRemoved` | `Action<AgentPlanStep>?` | `null` | `set` | `callback` | Invoked when the step removed event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentStatus` | `AgentPlanStatus` | `not extracted` | `get` | `read-only` | Read-only current status state exposed by the component. |
| `CurrentSteps` | `IReadOnlyList<AgentPlanStep>` | `not extracted` | `get` | `read-only` | Read-only current steps state exposed by the component. |
| `EffectiveGoal` | `string?` | `not extracted` | `get` | `read-only` | Read-only effective goal state exposed by the component. |
| `EffectiveModel` | `AgentPlanModel?` | `not extracted` | `get` | `read-only` | Effective model shown in header and notes. |
| `EffectiveSummary` | `string?` | `not extracted` | `get` | `read-only` | Read-only effective summary state exposed by the component. |
| `Progress` | `double` | `not extracted` | `get` | `read-only` | Read-only progress state exposed by the component. |
| `TotalDuration` | `TimeSpan` | `not extracted` | `get` | `read-only` | Read-only total duration state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `AgentPlanChange` (record)

Payload delivered by OnChanged after a draft edit.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Steps` | `IReadOnlyList<AgentPlanStep>` | `` | Collection data supplied by the consuming application. |
| `Kind` | `AgentPlanChangeKind` | `` | Structured data supplied by the consuming application. |
| `Step` | `AgentPlanStep?` | `` | Structured data supplied by the consuming application. |

### `AgentPlanChangeKind` (enum)

The kind of draft edit an OnChanged callback reports.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Rename` | `` | `0` | A step title was saved (Enter or leaving the field). |
| `Move` | `` | `1` | A step was moved (dropped after a drag, or moved with the keyboard). |
| `Remove` | `` | `2` | A step was removed (its remove button, Backspace in an empty title, or an emptied title losing focus). |
| `Add` | `` | `3` | An empty step was added at the end (Add step). |
| `SuggestionStreamed` | `` | `4` | A suggested step finished streaming in and became editable. |

### `AgentPlanLabels` (class)

Every word an AgentPlan shows or announces, in English by default (1:1 port of `TKCode.Arc.AgentPlanLabels`). Replace the instance to translate or reword; texts with numbers or names are functions so word order and plurals can vary.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Heading` | `string` | `` | The bold word that starts the header ("Plan"). |
| `HeadingSeparator` | `string` | `` | What separates Heading from the step count. |
| `StepCount` | `Func<int, string>` | `` | The step count after the heading; the argument is the number of steps ("6 steps", "1 step"). |
| `Position` | `Func<int, int, string>` | `` | The run position on the right of the header; arguments are current step (1-based) and count. |
| `PlanName` | `Func<string, string, string>` | `` | The plan's accessible name; arguments are the model's name (null without a model) and the goal. |
| `StepsName` | `string` | `` | The accessible name of the list of steps. |
| `ActivityName` | `string` | `` | The accessible name of a step's activity lines. |
| `TitlePlaceholder` | `string` | `` | The placeholder of an empty step title. |
| `TitleName` | `Func<int, string>` | `` | The accessible name of a step's title field; argument is the 1-based position. |
| `MoveName` | `Func<int, string, string>` | `` | The accessible name of a step's drag handle; arguments are its 1-based position and title. |
| `RemoveName` | `Func<int, string, string>` | `` | The accessible name of a step's remove button; arguments are its 1-based position and title. |
| `EditHint` | `string` | `` | The hidden hint that describes every title field, drag handle and remove button. |
| `EmptyPlan` | `string` | `` | The sentence shown while the draft has no steps. |
| `AddStep` | `string` | `` | The button under the steps that adds an empty one. |
| `KeepPlanning` | `string` | `` | The button that asks the agent for one more step. |
| `Approve` | `string` | `` | The button that approves the draft and starts the run. |
| `Pause` | `string` | `` | The button that pauses the run. |
| `Resume` | `string` | `` | The button that resumes a paused run. |
| `Retry` | `string` | `` | The button that runs a failed step again. |
| `Skip` | `string` | `` | The button that leaves a failed step. |
| `StartOver` | `string` | `` | The button that goes back to the draft once the plan is done. |
| `Suggested` | `string` | `` | The note of a suggested step (Suggested). |
| `AddedByAgent` | `string` | `` | The note of a step the agent inserted while running (AddedByAgent). |
| `FailedPrefix` | `string` | `` | The word before a failed step's reason. |
| `SkippedTag` | `string` | `` | The word on the right of a skipped step. |
| `StatePending` | `string` | `` | The state words read before each title while the plan runs. |
| `StateActive` | `string` | `` | Text data supplied by the consuming application. |
| `StateDone` | `string` | `` | Text data supplied by the consuming application. |
| `StateFailed` | `string` | `` | Text data supplied by the consuming application. |
| `StateSkipped` | `string` | `` | Text data supplied by the consuming application. |
| `Working` | `Func<int, string>` | `` | The footer while a step runs; argument is the current step's 1-based position. |
| `Paused` | `Func<int, string>` | `` | The footer while paused; argument is the 1-based position of the paused step. |
| `Failed` | `Func<int, string>` | `` | The footer while a failed step waits for Retry or Skip; argument is its 1-based position. |
| `DoneIn` | `Func<string, string>` | `` | The bold start of the done line; argument is the formatted total time. |
| `ProgressName` | `string` | `` | The accessible name of the progress line. |
| `ProgressValue` | `Func<int, int, string>` | `` | The progress line's value text; arguments are finished steps (done or skipped) and total count. |
| `Duration` | `Func<TimeSpan, string>` | `` | Formats a step or total duration ("23s", "1m 07s"). |
| `AnnounceRenamed` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceMoved` | `Func<int, int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceRemoved` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceRemovedEmpty` | `string` | `` | Text data supplied by the consuming application. |
| `AnnounceAdded` | `string` | `` | Text data supplied by the consuming application. |
| `AnnouncePlanning` | `string` | `` | Text data supplied by the consuming application. |
| `AnnounceSuggested` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceApproved` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceSimulated` | `string` | `` | Text data supplied by the consuming application. |
| `AnnounceDone` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceInserted` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceFailed` | `Func<int, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceRetrying` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceSkipped` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnouncePaused` | `string` | `` | Text data supplied by the consuming application. |
| `AnnounceResumed` | `string` | `` | Text data supplied by the consuming application. |
| `AnnounceFinished` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceBackToDraft` | `string` | `` | Text data supplied by the consuming application. |

### `AgentPlanModel` (record)

Model or agent identity behind an AgentPlan: a display name and an optional 24×24 SVG mark + color.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Mark` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `` | Structured data supplied by the consuming application. |

### `AgentPlanNoteKind` (enum)

What a step's note says about where the step came from; it decides whether the model's mark leads the note.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | A plain note (Note) with no mark, or no note at all. |
| `Suggested` | `` | `1` | A step the agent suggested while planning (Keep planning): the mark and "Suggested". |
| `AddedByAgent` | `` | `2` | A step the agent inserted while running: the mark and "Added by agent". |

### `AgentPlanScriptedStep` (record)

A step paired with its AgentPlanStepScript for AgentPlanSimulation.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Script` | `AgentPlanStepScript` | `` | Structured data supplied by the consuming application. |

### `AgentPlanSimulation` (class)

Event-driven simulated agent for AgentPlan (1:1 port of official `TKCode.Arc.AgentPlanSimulation`). Plays a scripted run with exact measured beats: 280 ms approve-to-first, 372 ms active-to-first-line, 540 ms line interval, 470 ms last-line-to-done, 290 ms done-to-next, mid-run agent step insertion (417 ms / 578 ms), failure-once waiting for Retry/Skip (500 ms), Pause preserving exact remaining timer duration, and 720 ms Keep planning suggestion streaming. Zero idle timers when Draft, Paused, waiting on Failed, Done, or Suspended/Detached.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Steps` | `IReadOnlyList<AgentPlanScriptedStep>` | `` | Collection data supplied by the consuming application. |
| `Suggestions` | `IReadOnlyList<AgentPlanScriptedStep>` | `` | Collection data supplied by the consuming application. |
| `GenericScript` | `AgentPlanStepScript?` | `` | Structured data supplied by the consuming application. |
| `Goal` | `string?` | `` | Text data supplied by the consuming application. |
| `Model` | `AgentPlanModel?` | `` | Structured data supplied by the consuming application. |
| `Summary` | `string?` | `` | Text data supplied by the consuming application. |
| `Status` | `AgentPlanStatus` | `` | Structured data supplied by the consuming application. |
| `IsAttached` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `CanKeepPlanning` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |
| `IsWaiting` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `AgentPlanStatus` (enum)

Overall lifecycle status of an AgentPlan.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Draft` | `` | `0` | The plan is a draft: steps can be renamed, moved, removed and added, then approved. |
| `Running` | `` | `1` | The plan was approved and the agent is working through it. |
| `Paused` | `` | `2` | The run is paused; Resume continues it. |
| `Completed` | `` | `3` | Every step is finished; the footer shows the total time and the summary. |
| `Failed` | `` | `4` | The run halted in a failed state. |
| `Done` | `` | `3` | Alias for Completed matching official `TKCode.Arc.AgentPlanStatus.Done`. |

### `AgentPlanStep` (record)

One editable, runnable step inside an AgentPlan. Preserves 100% positional backward compatibility with `new AgentPlanStep(id, title, detail, state, duration)` while supporting full `TKCode.Arc.AgentPlanStep` features (Activities, Note, NoteKind, Error, Elapsed).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | Stable identifier for the model instance. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Detail` | `string?` | `` | Text data supplied by the consuming application. |
| `State` | `AgentPlanStepState` | `` | Structured data supplied by the consuming application. |
| `Duration` | `string?` | `` | The time shown once the step is done. |
| `Activities` | `IReadOnlyList<string>?` | `` | Short past-tense activity lines the agent reports while working on the step ("Read 5 files", "Ran 9 tests"). Shown under the active and failed step and folded away when the step is done or skipped. |
| `Note` | `string?` | `` | Optional note under the title. Null falls back to the default text of NoteKind ("Suggested", "Added by agent") or Detail when provided. |
| `NoteKind` | `AgentPlanNoteKind` | `` | Where the step came from: agent-originated notes are led by the model's mark. |
| `Error` | `string?` | `` | Why the step failed, shown after the word "Failed" while State is Failed. |
| `Elapsed` | `TimeSpan?` | `` | Structured duration of a finished step (added to TotalDuration and formatted on the right). |

### `AgentPlanStepAction` (record)

Payload delivered by OnStepAction when Retry or Skip is clicked on a failed step.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Kind` | `AgentPlanStepActionKind` | `` | Structured data supplied by the consuming application. |
| `Step` | `AgentPlanStep` | `` | Structured data supplied by the consuming application. |

### `AgentPlanStepActionKind` (enum)

What someone asked for on a failed step.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Retry` | `` | `0` | Run the failed step again. |
| `Skip` | `` | `1` | Leave the failed step and continue with the next one. |

### `AgentPlanStepScript` (class)

How an AgentPlanSimulation runs one step: the activity lines it reports, the time it took, optional first-attempt failure with retry lines and duration, and an optional step inserted mid-run.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Activities` | `IReadOnlyList<string>` | `` | Short past-tense activity lines the agent reports while working on the step ("Read 5 files", "Ran 9 tests"). Shown under the active and failed step and folded away when the step is done or skipped. |
| `Duration` | `TimeSpan` | `` | The time shown once the step is done. |
| `FailureReason` | `string?` | `` | When set, the step fails once after its last activity line with this reason and waits for Retry or Skip. |
| `RetryActivities` | `IReadOnlyList<string>` | `` | The activity lines appended when the failed step is retried. |
| `RetryDuration` | `TimeSpan?` | `` | The time shown when the step finishes after a retry (null falls back to Duration). |
| `Inserts` | `AgentPlanScriptedStep?` | `` | A step the agent inserts after this one while running (null for none). |
| `InsertAfterActivity` | `int` | `` | The 0-based activity line index after which Inserts is inserted. |

### `AgentPlanStepState` (enum)

Execution state of one step in an AgentPlan.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Pending` | `` | `0` | Not started yet: an empty ring. |
| `Running` | `` | `1` | The plan was approved and the agent is working through it. |
| `Done` | `` | `2` | Alias for Completed matching official `TKCode.Arc.AgentPlanStatus.Done`. |
| `Failed` | `` | `3` | The run halted in a failed state. |
| `Skipped` | `` | `4` | Skipped after a failure: a dashed ring, muted title and the word Skipped. |
| `Active` | `` | `1` | Alias for Running matching official `TKCode.Arc.AgentPlanStepState.Active`. |

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

## Implementation notes

Interactive agent plan card (1:1 fidelity rebuild of official `TKCode.Arc.AgentPlan`) built on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: Header with model mark, `"Plan · N steps"` rolling tabular counter, crossfading model name / `"M of N"` rolling position, goal subtitle, and 2 px spring-animated bottom Accent progress hairline. Draft editing: inline title editing (Enter commits, Escape reverts, Backspace on empty or empty blur removes, Alt+Up/Down reorders), pointer drag-to-reorder with 1:1 tracking and FLIP/Drop spring settling, keyboard arrow reorder on drag handle, Add step, Remove step, and Keep planning chunked word streaming. Live run checklist: 6 distinct vector step glyphs (Pending ring, Active 450°/s quarter-arc spinner with Reduced-motion breath pulse, Paused ring+bars, Done with a 45 ms delayed 220 ms check stroke draw-in, Failed ring+exclamation, Skipped dashed ring+bar), 1.8 s bell-band active title shimmer, 240 ms OKLab title settling, spring-animated verb-icon activity lines, mid-run agent-inserted 8% Accent wash, and inline Failure block with Retry &amp; Skip. Built-in 6-step AgentPlanSimulation with exact measured beats, Light/Dark OKLCH palette, responsive &lt; 420 px narrow layout, and Full/Reduced/Off motion compliance.

Use AgentPlan whenever an agent proposes a multi-step execution plan for human review before running, then transitions the same card into a live checklist with real-time progress, activity traces, failure recovery, and summary.

## Accessibility and interaction

- Draft editing: inline title editing (Enter commits, Escape reverts, Backspace on empty or empty blur removes, Alt+Up/Down reorders), pointer drag-to-reorder with 1:1 tracking and FLIP/Drop spring settling, keyboard arrow reorder on drag handle, Add step, Remove step, and Keep planning chunked word streaming.

## Motion

- Interactive agent plan card (1:1 fidelity rebuild of official `TKCode.Arc.AgentPlan`) built on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: Header with model mark, `"Plan · N steps"` rolling tabular counter, crossfading model name / `"M of N"` rolling position, goal subtitle, and 2 px spring-animated bottom Accent progress hairline.
- Draft editing: inline title editing (Enter commits, Escape reverts, Backspace on empty or empty blur removes, Alt+Up/Down reorders), pointer drag-to-reorder with 1:1 tracking and FLIP/Drop spring settling, keyboard arrow reorder on drag handle, Add step, Remove step, and Keep planning chunked word streaming.
- Live run checklist: 6 distinct vector step glyphs (Pending ring, Active 450°/s quarter-arc spinner with Reduced-motion breath pulse, Paused ring+bars, Done with a 45 ms delayed 220 ms check stroke draw-in, Failed ring+exclamation, Skipped dashed ring+bar), 1.8 s bell-band active title shimmer, 240 ms OKLab title settling, spring-animated verb-icon activity lines, mid-run agent-inserted 8% Accent wash, and inline Failure block with Retry &amp; Skip.
- Built-in 6-step AgentPlanSimulation with exact measured beats, Light/Dark OKLCH palette, responsive &lt; 420 px narrow layout, and Full/Reduced/Off motion compliance.

## Responsive and platform behavior

- Draft editing: inline title editing (Enter commits, Escape reverts, Backspace on empty or empty blur removes, Alt+Up/Down reorders), pointer drag-to-reorder with 1:1 tracking and FLIP/Drop spring settling, keyboard arrow reorder on drag handle, Add step, Remove step, and Keep planning chunked word streaming.
- Built-in 6-step AgentPlanSimulation with exact measured beats, Light/Dark OKLCH palette, responsive &lt; 420 px narrow layout, and Full/Reduced/Off motion compliance.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive agent execution plan

Ported 1:1 from official TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: edit step titles inline (Enter saves, Escape reverts, Alt+Up/Down reorders), drag by the grip handle, press Keep planning to stream a new suggestion in 3–5 word chunks, or Approve plan to watch the live scripted run with 450°/s spinner, 1.8 s title shimmer, verb-picked activity icons, mid-run agent insertion wash, failure Retry/Skip, and streamed Done summary.

````csharp
new AgentPlan
{
    Simulation = AgentPlanSimulation.CreateRateLimit(),
    OnApproved = steps => Console.WriteLine($"Approved {steps.Count} steps"),
    OnStatusChanged = status => Console.WriteLine($"Status: {status}"),
};
````

### Controlled host with live telemetry

Set Status explicitly to control every transition from your own agent orchestrator. This demo wires Approve, Pause/Resume, Keep planning, Retry, Skip, and Start over with live event reporting.

````csharp
Node BuildExample()
{
    var plan = new AgentPlan
    {
        Status = AgentPlanStatus.Running,
        Model = new AgentPlanModel("Lumen 2 Pro", ArcIcons.Sparkles),
        Goal = "Add full-text search to the help center",
        Steps = [
        new("inventory", "Inventory the article fields the help center stores", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(23) },
        new("index", "Build a search index from every published article", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(46) },
        new("rank", "Rank results by title match, then by freshness", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(26) },
        new("tests", "Write tests for typos, stop words and empty queries", State: AgentPlanStepState.Failed)
        {
            Activities = ["Created search.test.ts", "Ran 14 tests"],
            Error = "3 of 14 tests failed: typo matching skips two-letter words",
        },
        new("docs", "Describe the search syntax in the help center guide", State: AgentPlanStepState.Pending),
    ],
    };
    plan.OnPauseChanged = paused => plan.Status = paused ? AgentPlanStatus.Paused : AgentPlanStatus.Running;
    plan.OnStepAction = action =>
    {
        Console.WriteLine(action.Kind);
        plan.Steps = [
        new("inventory", "Inventory the article fields the help center stores", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(23) },
        new("index", "Build a search index from every published article", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(46) },
        new("cache", "Cache the index in object storage for ten minutes", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(35) },
        new("fallback", "Rebuild the index from disk when the cache is empty", State: AgentPlanStepState.Done)
        {
            NoteKind = AgentPlanNoteKind.AddedByAgent,
            Elapsed = TimeSpan.FromSeconds(31),
        },
        new("tests", "Write tests for typos, stop words and empty queries", State: AgentPlanStepState.Skipped),
        new("docs", "Describe the search syntax in the help center guide", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(18) },
    ];
        plan.Status = AgentPlanStatus.Completed;
    };
    return plan;
}
````

### Narrow responsive card (< 420 px)

Below 420 px card width, header/list/footer paddings tighten automatically and Draft footer buttons expand into equal-width columns with zero DOM rebuilds.

````csharp
new Div
{
    Class = "max-w-[360px]",
    Children = [new AgentPlan()],
};
````

### Done summary & empty draft states

Completed runs sum only Done step durations (excluding Skipped steps) into the bold Done in prefix and stream the summary; Simulation = null renders the clean empty draft prompt.

````csharp
new Div
{
    Class = "flex w-full min-w-0 flex-col gap-4",
    Children =
    [
        new AgentPlan { Status = AgentPlanStatus.Completed, Steps = [
        new("inventory", "Inventory the article fields the help center stores", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(23) },
        new("index", "Build a search index from every published article", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(46) },
        new("cache", "Cache the index in object storage for ten minutes", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(35) },
        new("fallback", "Rebuild the index from disk when the cache is empty", State: AgentPlanStepState.Done)
        {
            NoteKind = AgentPlanNoteKind.AddedByAgent,
            Elapsed = TimeSpan.FromSeconds(31),
        },
        new("tests", "Write tests for typos, stop words and empty queries", State: AgentPlanStepState.Skipped),
        new("docs", "Describe the search syntax in the help center guide", State: AgentPlanStepState.Done) { Elapsed = TimeSpan.FromSeconds(18) },
    ], Summary = "Controlled run finished cleanly." },
        new AgentPlan { Simulation = null },
    ],
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.
- [Reasoning block](https://awaui.com/arc/components/reasoning-block.md): Collapsible chain-of-thought reasoning disclosure block.

## Source and validation

- `src/AwA.Arc.Special.Ai.Agents/Ai/AgentPlan.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
