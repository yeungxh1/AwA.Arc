# Agent status

> Compact live agent activity status pill.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.AgentStatus`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Agents`
- Gallery: https://awaui.com/arc/ai/agent-status
- Canonical markdown: https://awaui.com/arc/components/agent-status.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need compact live agent activity status pill.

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
new AgentStatus
{
    Simulation = new AgentRunSimulation(AgentRunScenario.CreateBilling()),
    OnAction = e => Console.WriteLine($"{e.Action} ({e.State})"),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Actions` | `AgentStatusActions` | `All` | `set` | `configuration` | Flags selecting which buttons may appear (Pause, Resume, Stop, Approve, Deny, Retry, OpenRun). |
| `Activity` | `string?` | `null` | `set` | `configuration` | Backward-compatible activity headline string. For icon + live count support, use CurrentActivity. |
| `Agent` | `AgentStatusModel?` | `null` | `set` | `configuration` | Agent identity (name, optional 24×24 SVG mark, optional tint color). |
| `AgentName` | `string` | `"Agent"` | `set` | `configuration` | Backward-compatible agent display name. Prefer Agent for custom icon mark and tint. |
| `CurrentActivity` | `AgentStatusActivity?` | `null` | `set` | `configuration` | Structured current activity (label, optional 24×24 SVG icon, optional live count "8 of 12"). |
| `DefaultExpanded` | `bool` | `false` | `set` | `configuration` | Whether the panel starts expanded on initial mount (default false). |
| `EndedAt` | `DateTimeOffset?` | `null` | `set` | `configuration` | When the run ended; defaults to the instant Completed/Stopped was observed. |
| `IsExpanded` | `bool?` | `null` | `set` | `configuration` | Controlled expanded state; leave null to manage expansion via Expand/Collapse/Toggle. |
| `Labels` | `AgentStatusLabels` | `Default` | `set` | `configuration` | Complete localization table for status labels, buttons, counters, duration formats, and announcements. |
| `MaxSteps` | `int` | `5` | `set` | `configuration` | How many latest non-pending steps the panel lists (default 5; minimum 1). |
| `ModelName` | `string` | `"claude-sonnet"` | `set` | `configuration` | Backward-compatible model name property. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `Notice` | `string?` | `null` | `set` | `configuration` | One-off polite announcement notice appended to the status announcement. |
| `PanelAlignment` | `AgentStatusPanelAlignment` | `Center` | `set` | `configuration` | Edge from which the open panel expands (Start, Center, End). |
| `Scheduler` | `IAgentStatusScheduler?` | `null` | `set` | `configuration` | Optional deterministic scheduler (tests pass AgentStatusManualScheduler; live UI uses UIClock). |
| `SettleAfter` | `TimeSpan?` | `4s` | `set` | `configuration` | Delay after Completed/Stopped before settling back to Ready; null keeps the result on screen. |
| `Simulation` | `AgentRunSimulation?` | `null` | `set` | `configuration` | Optional scripted simulation (CreateCoding / CreateResearch) driving the pill when no host data is set. |
| `StartedAt` | `DateTimeOffset?` | `null` | `set` | `configuration` | When the run started; active timer counts from here excluding paused and failed stretches. |
| `Status` | `AgentStatusRunState?` | `null (simulated)` | `set` | `configuration` | Controlled run state (Idle, Running/Working, Paused, WaitingApproval/NeedsInput, Completed/Done, Failed, Stopped). |
| `Steps` | `IReadOnlyList<AgentStatusStep>?` | `null` | `set` | `data` | All steps of the run (including Pending so the segmented progress bar knows the total). |
| `OnAction` | `Action<AgentStatusActionEvent>?` | `null` | `set` | `callback` | Invoked when the control's primary action is triggered. |
| `OnApprove` | `Action?` | `null` | `set` | `callback` | Invoked when the approve event occurs; inspect the delegate signature for its event payload. |
| `OnDeny` | `Action?` | `null` | `set` | `callback` | Invoked when the deny event occurs; inspect the delegate signature for its event payload. |
| `OnExpandedChanged` | `Action<bool>?` | `null` | `set` | `callback` | Invoked after expanded changes; inspect the delegate signature for the updated value or event payload. |
| `OnOpenRun` | `Action?` | `null` | `set` | `callback` | Invoked when the open run event occurs; inspect the delegate signature for its event payload. |
| `OnPause` | `Action?` | `null` | `set` | `callback` | Invoked when the pause event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<AgentStatus>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnResume` | `Action?` | `null` | `set` | `callback` | Invoked when the resume event occurs; inspect the delegate signature for its event payload. |
| `OnRetry` | `Action?` | `null` | `set` | `callback` | Invoked when the user requests a retry. |
| `OnSettled` | `Action?` | `null` | `set` | `callback` | Invoked when the settled event occurs; inspect the delegate signature for its event payload. |
| `OnStatusChanged` | `Action<AgentStatusRunState>?` | `null` | `set` | `callback` | Invoked after status changes; inspect the delegate signature for the updated value or event payload. |
| `OnStop` | `Action?` | `null` | `set` | `callback` | Invoked when the stop event occurs; inspect the delegate signature for its event payload. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `AgentRunScenario` (class)

A scripted agent run for AgentRunSimulation: the agent, its steps with their timing, the outcome, and the notices the simulation announces for each action.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | A short id such as "coding". |
| `Agent` | `AgentStatusModel` | `` | The agent that runs. |
| `Steps` | `IReadOnlyList<AgentRunScenarioStep>` | `` | The steps, in order. |
| `Outcome` | `string` | `` | The outcome shown after "Done in …" ("5 files touched"). |
| `DeniedOutcome` | `string?` | `` | The outcome when an approval was denied; null uses Outcome. |
| `StoppedStepLabel` | `string` | `` | The label the running step takes when the run is stopped. |
| `ApprovedNotice` | `string` | `` | Announced after an approval. |
| `DeniedNotice` | `string` | `` | Announced after a denial. |
| `PausedNotice` | `string` | `` | Announced after a pause. |
| `ResumedNotice` | `string` | `` | Announced after a resume. |
| `RetryNotice` | `string` | `` | Announced after a retry. |
| `StoppedNotice` | `string` | `` | Announced after a stop. |
| `OpenRunNotice` | `string` | `` | Announced after Open run. |

### `AgentRunScenarioStep` (class)

One step of an AgentRunScenario: present- and past-tense labels, icon and active duration, optional count that ticks in place, optional approval gate before it runs, and optional failure on its first attempt.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | A short id such as "coding". |
| `ActiveLabel` | `string` | `` | The label while it runs, in the present tense ("Scanning 9 modules"); the count follows it. |
| `DoneLabel` | `string` | `` | The label once done, in the past tense ("Scanned 9 modules"). |
| `Icon` | `SvgDocument?` | `` | Optional 24×24 stroked SVG icon drawn at 16px before the label. |
| `Duration` | `TimeSpan` | `` | How long a finished step took; shown with one decimal ("1.9s"). |
| `ProgressTotal` | `int?` | `` | A count shown as "k of total" that starts at 1 and ticks up every ProgressInterval; null for none. |
| `ProgressInterval` | `TimeSpan` | `` | The time between two ticks of the count. |
| `Request` | `string?` | `` | The pill's request when the step waits for an approval before it runs; null for no gate. |
| `WaitingLabel` | `string?` | `` | The step's label while it waits for the approval. |
| `SkippedLabel` | `string?` | `` | The step's label when the approval was denied. |
| `FailAtProgress` | `int?` | `` | The count at which the first attempt fails; null for a step that never fails. |
| `Failure` | `string?` | `` | The pill's label after the failure ("Fetch failed · 2 pages did not load"). |
| `FailedLabel` | `string?` | `` | The step's label after the failure ("2 pages did not load"). |
| `RetryDuration` | `TimeSpan` | `` | How long the retried attempt runs. |

### `AgentRunSimulation` (class)

Plays an AgentRunScenario as a live run (1:1 port of official `TKCode.Arc.AgentRunSimulation`): after StartDelay of Ready it works through the steps on exact scenario timings, ticks counts in place, waits indefinitely on an approval or a failure, and reacts to Pause, Resume, Stop, Approve, Deny, Retry, and Open run.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Scenario` | `AgentRunScenario` | `` | The run to play. Setting another scenario restarts with StartDelay of Ready (once started); setting the same instance does nothing; null resets to an empty scenario that stays Ready. |
| `StartDelay` | `TimeSpan` | `` | Ready time before a run starts (0.9 seconds), on Start and after a scenario change. |
| `ReplayDelay` | `TimeSpan` | `` | Ready time before the run starts again after Replay (0.5 seconds). |
| `Scheduler` | `IAgentStatusScheduler` | `` | Structured data supplied by the consuming application. |
| `Agent` | `AgentStatusModel` | `` | Structured data supplied by the consuming application. |
| `Status` | `AgentStatusRunState` | `` | The run's state now. |
| `Activity` | `AgentStatusActivity?` | `` | What the agent does now (request, outcome, or failure in those states); null while Ready or stopped. |
| `Steps` | `IReadOnlyList<AgentStatusStep>` | `` | Collection data supplied by the consuming application. |
| `StartedAt` | `DateTimeOffset?` | `` | When the current run started working; null while Ready. |
| `EndedAt` | `DateTimeOffset?` | `` | When the current run ended (done or stopped); null while it goes on. |
| `Notice` | `string?` | `` | The latest action's message for screen readers, or null. |
| `IsStarted` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `AgentStatusActionEvent` (struct)

Public struct used by the component API.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Action` | `AgentStatusActions` | `` | Structured data supplied by the consuming application. |
| `State` | `AgentStatusRunState` | `` | Structured data supplied by the consuming application. |

### `AgentStatusActions` (enum)

The actions an AgentStatus may offer. A button appears only while its action is allowed here and fits the run's state (Pause while working, Resume while paused, Stop while working or paused, Approve and Deny while input is needed, Retry after a failure, Open run always).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | No action buttons. |
| `Pause` | `` | `1` | Pause in the panel while working. |
| `Resume` | `` | `2` | Resume in the panel while paused. |
| `Stop` | `` | `4` | Stop in the panel while working or paused. |
| `Approve` | `` | `8` | Approve, inline and in the panel, while input is needed. |
| `Deny` | `` | `16` | Deny, inline and in the panel, while input is needed. |
| `Retry` | `` | `32` | Retry, inline and in the panel, after a failure. |
| `OpenRun` | `` | `64` | Open run in the panel, for a full log or trace view. |
| `All` | `` | `127` | Every action. |

### `AgentStatusActivity` (record)

What an agent is doing now: a short present-tense label ("Reading 12 files"), an optional 24×24 stroked SVG icon, and an optional count that ticks in place ("8 of 12"). While input is needed the label is the request, when done it is the outcome that follows "Done in …", and after a failure it is the failure. Immutable: set a new instance to change it; a new label or icon rolls in, a changed count only changes its digits.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `` | Optional 24×24 stroked SVG icon drawn at 16px before the label. |
| `ProgressValue` | `int?` | `` | Structured data supplied by the consuming application. |
| `ProgressTotal` | `int?` | `` | A count shown as "k of total" that starts at 1 and ticks up every ProgressInterval; null for none. |
| `HasProgress` | `bool` | `` | Boolean state or feature flag supplied by the consuming application. |

### `AgentStatusLabels` (class)

Every word an AgentStatus shows or announces, in English by default (1:1 port of official `TKCode.Arc.AgentStatusLabels`). Replace the instance to translate or reword.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `DefaultAgentName` | `string` | `` | The agent's name when neither Agent nor AgentName is set. |
| `Ready` | `string` | `` | The idle label, and the label once a finished run has settled. |
| `Paused` | `string` | `` | The label while paused. |
| `Working` | `string` | `` | The label while working when no activity is given. |
| `NeedsInput` | `string` | `` | The label while input is needed when no request is given. |
| `Failed` | `string` | `` | The label after a failure when no failure is given. |
| `DoneIn` | `Func<string, string, string>` | `` | The done label: the formatted total and the outcome (null when none), "Done in 2m 23s · 5 files touched". |
| `DoneInSpoken` | `Func<string, string, string>` | `` | The done announcement after the agent's name: "done in 14 seconds, 5 files touched". |
| `StoppedAfter` | `Func<string, string>` | `` | The stopped label: "Stopped after 7s". |
| `StoppedAfterSpoken` | `Func<string, string>` | `` | The stopped announcement after the agent's name: "stopped after 7 seconds". |
| `Count` | `Func<int, int, string>` | `` | An activity's count: "8 of 12". |
| `StepOf` | `Func<int, int, string>` | `` | The panel's step counter while the run is live: "Step 3 of 6". |
| `StepsFinished` | `Func<int, int, string>` | `` | The panel's step counter once the run ended: "6 of 6 steps". |
| `ProgressValueText` | `Func<int, int, string>` | `` | The progress bar's value text: "4 of 6 steps finished". |
| `RunProgress` | `string` | `` | The progress bar's accessible name. |
| `RunDetails` | `Func<string, string>` | `` | The panel's accessible name: "Research agent run details". |
| `EmptyPanel` | `Func<string, string>` | `` | The panel's text before a run has any step. |
| `PillName` | `Func<string, string, string, string>` | `` | The pill's accessible name: "Coding agent: Checking specs 8 of 12, 0:09 elapsed". |
| `Announcement` | `Func<string, string, string, string>` | `` | A polite announcement: "Coding agent: Paused. The run holds where it is.". |
| `Pause` | `string` | `` | The Pause button. |
| `Resume` | `string` | `` | The Resume button. |
| `Stop` | `string` | `` | The Stop button. |
| `Approve` | `string` | `` | The Approve button. |
| `Deny` | `string` | `` | The Deny button. |
| `Retry` | `string` | `` | The Retry button. |
| `OpenRun` | `string` | `` | The Open run button. |
| `Opened` | `string` | `` | The Open run button's confirmation for a moment after it was pressed. |
| `FormatTimer` | `Func<TimeSpan, string>` | `` | The timer: active time as shown, "2:20". |
| `FormatTotal` | `Func<TimeSpan, string>` | `` | A run's total as shown in "Done in …" and "Stopped after …", "2m 23s". |
| `FormatTotalSpoken` | `Func<TimeSpan, string>` | `` | A run's total in words for announcements, "2 minutes 23 seconds". |
| `FormatStepDuration` | `Func<TimeSpan, string>` | `` | A finished step's duration, "1.9s". |
| `FormatLiveStepDuration` | `Func<TimeSpan, string>` | `` | A running or waiting step's time so far, "12s". |

### `AgentStatusModel` (record)

Model or agent identity behind an AgentStatus run: display name, optional 24×24 SVG mark, and optional mark tint color (null follows theme Foreground).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display or lookup name for the model instance. |
| `Mark` | `SvgDocument?` | `` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `` | Structured data supplied by the consuming application. |

### `AgentStatusPanelAlignment` (enum)

Which edge of the pill the panel grows from.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Start` | `` | `0` | The panel's left edge stays on the pill's left edge. |
| `Center` | `` | `1` | The panel grows evenly to both sides of the pill's center. |
| `End` | `` | `2` | The panel's right edge stays on the pill's right edge. |

### `AgentStatusRunState` (enum)

Live run state displayed by AgentStatus.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Nothing runs: the pill reads "Ready" and shows only the agent's mark. |
| `Running` | `` | `1` | The agent works: the ring spins, the activity shimmers and the timer counts. |
| `Working` | `` | `1` | Alias for Running matching official `TKCode.Arc.AgentStatusRunState.Working`. |
| `Paused` | `` | `2` | The run is paused: the ring and the timer freeze and the label reads "Paused". |
| `WaitingApproval` | `` | `3` | The agent waits for a person: an accent dot, the request as the label, and Approve and Deny. |
| `NeedsInput` | `` | `3` | Alias for WaitingApproval matching official `TKCode.Arc.AgentStatusRunState.NeedsInput`. |
| `Completed` | `` | `4` | The run finished: the ring closes around a check and the label reads "Done in …". |
| `Done` | `` | `4` | Alias for Completed matching official `TKCode.Arc.AgentStatusRunState.Done`. |
| `Failed` | `` | `5` | The run failed: the ring closes around a cross, the label is the failure, and Retry shows. |
| `Stopped` | `` | `6` | The run was stopped: a small square and "Stopped after …". |

### `AgentStatusStep` (record)

One activity step shown inside AgentStatus. Preserves 100% positional backward compatibility with `new AgentStatusStep(id, label, state, detail)` while supporting full `TKCode.Arc.AgentStatusStep` metadata (Icon, StartedAt, Duration).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | A short id such as "coding". |
| `Label` | `string` | `` | Display label shown in the UI. |
| `State` | `AgentStatusStepState` | `` | Structured data supplied by the consuming application. |
| `Detail` | `string?` | `` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `` | Optional 24×24 stroked SVG icon drawn at 16px before the label. |
| `StartedAt` | `DateTimeOffset?` | `` | When an active or waiting step started; its time counts in whole seconds from here, leaving out paused/failed time. |
| `Duration` | `TimeSpan?` | `` | How long a finished step took; shown with one decimal ("1.9s"). |

### `AgentStatusStepState` (enum)

State of one step row inside the expanded AgentStatus drawer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Pending` | `` | `0` | Not started; counts in the progress bar but is not listed. |
| `Active` | `` | `1` | Running now; its label shimmers and its time counts in whole seconds. |
| `Done` | `` | `2` | Alias for Completed matching official `TKCode.Arc.AgentStatusRunState.Done`. |
| `Waiting` | `` | `3` | Waiting for a person (an approval); its icon takes the accent color and its time counts. |
| `Failed` | `` | `4` | The run failed: the ring closes around a cross, the label is the failure, and Retry shows. |
| `Skipped` | `` | `5` | Skipped or cancelled; listed in the muted color without a duration. |

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

## Implementation notes

Compact live expandable agent status pill and panel (1:1 fidelity rebuild of official `TKCode.Arc.Special.Ai.AgentStatus`) built on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: 40 px pill with 24 px live orb (track, 86.4° arc spinning at 400°/s with OKLab pause crossfade, 440 ms closed ring draw-in for Done/Failed, spring-scaled Mark / stroked Check / stroked Cross / Stop glyphs, NeedsInput dot + single 900 ms ping), rolling activity labels with 2.4 s shimmer sweep and 24 px right-edge fade, and tabular live elapsed clock. Smooth spring-expanding panel (≥ 384 px wide, 20→22 px radius morph, 200 ms delayed body reveal) with agent meta header, 3 px segmented step progress bar (480 ms fill tweens), wrapped step list with active shimmer, tense-change fade, eviction fade, Smooth spring row sliding, live per-step durations, and contextual Pause / Resume / Stop / Approve / Deny / Retry / Open run buttons. Event-driven AgentRunSimulation with Coding &amp; Research scenarios, Light/Dark OKLCH palette, responsive &lt; 400 px compact mode, Escape-to-collapse, and Full/Reduced/Off motion compliance.

Use AgentStatus as a low-chrome header or toolbar pill that stays compact while an agent works, surfaces Approve/Deny or Retry inline when blocked, and expands smoothly into a step trace panel on demand.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- Compact live expandable agent status pill and panel (1:1 fidelity rebuild of official `TKCode.Arc.Special.Ai.AgentStatus`) built on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: 40 px pill with 24 px live orb (track, 86.4° arc spinning at 400°/s with OKLab pause crossfade, 440 ms closed ring draw-in for Done/Failed, spring-scaled Mark / stroked Check / stroked Cross / Stop glyphs, NeedsInput dot + single 900 ms ping), rolling activity labels with 2.4 s shimmer sweep and 24 px right-edge fade, and tabular live elapsed clock.
- Smooth spring-expanding panel (≥ 384 px wide, 20→22 px radius morph, 200 ms delayed body reveal) with agent meta header, 3 px segmented step progress bar (480 ms fill tweens), wrapped step list with active shimmer, tense-change fade, eviction fade, Smooth spring row sliding, live per-step durations, and contextual Pause / Resume / Stop / Approve / Deny / Retry / Open run buttons.
- Event-driven AgentRunSimulation with Coding &amp; Research scenarios, Light/Dark OKLCH palette, responsive &lt; 400 px compact mode, Escape-to-collapse, and Full/Reduced/Off motion compliance.

## Responsive and platform behavior

- Event-driven AgentRunSimulation with Coding &amp; Research scenarios, Light/Dark OKLCH palette, responsive &lt; 400 px compact mode, Escape-to-collapse, and Full/Reduced/Off motion compliance.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Live expandable agent status pill

Ported 1:1 from official TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: 40 px pill with 24 px live orb (400°/s spinning arc, OKLab pause crossfade, 440 ms closed ring draw-in, stroked check/cross, NeedsInput dot + ping), rolling shimmering activity labels, tabular active-time clock, and a Smooth spring-expanding step panel.

````csharp
new AgentStatus
{
    Simulation = new AgentRunSimulation(AgentRunScenario.CreateBilling()),
    OnAction = e => Console.WriteLine($"{e.Action} ({e.State})"),
};
````

### All seven lifecycle states

Idle (Ready), Working (shimmer + live timer), NeedsInput (accent dot + inline Approve/Deny), Paused (frozen arc + muted tone), Done (green closed ring + check), Failed (red cross + inline Retry), and Stopped (square + total duration).

````csharp
new Div
{
    Class = "flex w-full min-w-0 flex-col gap-4",
    Children =
    [
        new AgentStatus { Status = AgentStatusRunState.Working, CurrentActivity = new("Checking specs", ArcIcons.ListChecks, 8, 12) },
        new AgentStatus { Status = AgentStatusRunState.NeedsInput, CurrentActivity = new("Waiting on you to deploy to staging", ArcIcons.CloudUpload) },
        new AgentStatus { Status = AgentStatusRunState.Done, CurrentActivity = new("5 files touched") },
    ],
};
````

### Expanded panel & segmented progress

Press the pill (or mount with DefaultExpanded = true) to inspect the agent header, 3 px segmented step bar with 480 ms left-to-right fills, wrapped step list with live timings, and contextual footer actions.

````csharp
new AgentStatus
{
    Status = AgentStatusRunState.WaitingApproval,
    Agent = new AgentStatusModel("Juniper Code 3", ArcIcons.Sparkles),
    CurrentActivity = new("Waiting on you to deploy to staging", ArcIcons.CloudUpload),
    DefaultExpanded = true,
    Steps =
    [
        new("scan", "Scanned 9 modules", AgentStatusStepState.Done) { Icon = ArcIcons.Search, Duration = TimeSpan.FromMilliseconds(1917) },
        new("patch", "Patched lib/dates/parse-due.ts", AgentStatusStepState.Done) { Icon = ArcIcons.FileCode, Duration = TimeSpan.FromMilliseconds(2533) },
        new("specs", "12 of 12 specs green", AgentStatusStepState.Done) { Icon = ArcIcons.ListChecks, Duration = TimeSpan.FromMilliseconds(3316) },
        new("deploy", "Approval needed to deploy to staging", AgentStatusStepState.Waiting) { Icon = ArcIcons.CloudUpload, StartedAt = DateTimeOffset.UtcNow.AddSeconds(-2) },
    ],
};
````

### Compact mode (< 400 px container)

Below 400 px container width, inline Approve/Deny/Retry and Open run buttons collapse to crisp 30/36 px icon-only pills and the timer yields room to the request label.

````csharp
new Div
{
    Class = "max-w-[340px]",
    Children = [new AgentStatus { Status = AgentStatusRunState.NeedsInput }],
};
````

## Related

- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.
- [Reasoning block](https://awaui.com/arc/components/reasoning-block.md): Collapsible chain-of-thought reasoning disclosure block.

## Source and validation

- `src/AwA.Arc.Special.Ai.Agents/Ai/AgentStatus.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
