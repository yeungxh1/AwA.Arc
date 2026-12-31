# AI workflow

> Multi-stage AI pipeline status and node preview.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.AiWorkflow`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Agents`
- Gallery: https://awaui.com/arc/ai/ai-workflow
- Canonical markdown: https://awaui.com/arc/components/ai-workflow.md
- Generated from AwA.Arc `0.4.0`

## Agent selection contract

### Use this when
- Use when you need multi-stage AI pipeline status and node preview.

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
new AiWorkflow
{
    Simulation = AiWorkflowSimulation.CreateSupportTriage(),
    AutoPlay = true,
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `AutoPlay` | `bool` | `false` | `set` | `configuration` | Automatically plays and repeats simulated runs while on screen until the user interacts with the card. |
| `Description` | `string?` | `"Runs on every new email to support@example.com"` | `set` | `configuration` | One line of context under the name. Null shows the simulation's description while its flow is shown. |
| `IsEditable` | `bool` | `true` | `set` | `configuration` | Shows the add-step menu and row remove buttons. Triggers cannot be removed. |
| `IsLoading` | `bool` | `false` | `set` | `configuration` | Shows three skeleton steps while the workflow loads; Test run and Add step are unavailable. |
| `Labels` | `AiWorkflowLabels` | `Default` | `set` | `configuration` | Complete localization table for buttons, statuses, route phrases, footer summary, and screen-reader announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `Simulation` | `AiWorkflowSimulation?` | `CreateDefault()` | `set` | `configuration` | Built-in branching workflow played when Steps is null. Set explicitly to null for the empty state. |
| `Title` | `string?` | `"Escalate urgent support email"` | `set` | `configuration` | The workflow's name in the header. Null shows the simulation's name while its flow is shown. |
| `Catalog` | `IReadOnlyList<AiWorkflowCatalogItem>?` | `Simulation catalog` | `set` | `data` | Entries for the empty trigger picker and Add step command menu (search, Up/Down/Enter/Escape, 1–9 shortcuts). |
| `Steps` | `IReadOnlyList<AiWorkflowStep>?` | `null (simulated)` | `set` | `data` | Ordered steps; a Branch carries its paths and sits last at top level. Null plays Simulation; empty list shows the trigger picker. |
| `OnReady` | `Action<AiWorkflow>?` | `null` | `set` | `callback` | Optional callback invoked once when the component mounts (useful for host/test handles). |
| `OnRunCompleted` | `Action?` | `null` | `set` | `callback` | Backward-compatible callback invoked when a test run finishes. |
| `OnRunCompletedDetail` | `Action<AiWorkflowRunCompletedEvent>?` | `null` | `set` | `callback` | Rich 1:1 TKCode.Arc callback with status, total duration, outputs dictionary, and failed step id. |
| `OnStepsChanged` | `Action<IReadOnlyList<AiWorkflowStep>>?` | `null` | `set` | `callback` | Backward-compatible callback invoked whenever steps are added, removed, or reordered. |
| `OnStepsChangedDetail` | `Action<AiWorkflowStepsChangedEvent>?` | `null` | `set` | `callback` | Rich 1:1 TKCode.Arc callback with change kind and affected step. |
| `RunStep` | `AiWorkflowStepRunner?` | `null (simulated)` | `set` | `callback` | Async delegate executing each step for real. Null runs the built-in step simulation and shows the Simulated badge. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `IsRunning` | `bool` | `not extracted` | `get` | `read-only` | Read-only is running state exposed by the component. |

Shared shell properties use AwA.Arc conventions: `Class` merges utility classes, `Rest` forwards unmatched attributes, `Ref` exposes the root element, and `Children` is a `NodeList` content slot. Callback properties are C# delegates, not DOM/React event names.

## Supporting API models

These public enums, records, and data objects appear in the component API. Use their exact member names when constructing data; do not substitute anonymous or loosely typed shapes.

### `AiWorkflowApp` (class)

The app a step of an AiWorkflow belongs to: a name read to screen readers and shown in the add step menu, and a mark (a 24 × 24 stroked glyph) drawn in a small 20 × 20 hairline square on the rail.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | A short id (`"mail"`, `"ai"`, ...); built-in apps are found by it. |
| `Name` | `string` | `` | The name read with the step (`"Create issue, Tracker, Done in 700ms"`). |
| `Mark` | `SvgDocument?` | `` | The mark: a 24 × 24 stroked glyph, drawn in foreground or accent color. |
| `IsAccent` | `bool` | `` | Draws the mark in the accent color (the AI steps). |

### `AiWorkflowBranchPath` (class)

One path of a branch step: a label for its tab and the steps that run when the branch picks it.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | A short id (`"mail"`, `"ai"`, ...); built-in apps are found by it. |
| `Label` | `string` | `` | The tab's label (`"Urgent"`). |
| `Steps` | `List<AiWorkflowStep>` | `` | The steps on this path, in order. |

### `AiWorkflowCatalogItem` (class)

An entry of the add step menu of an AiWorkflow: the same shape as a step without an id. Triggers are offered in the empty state; everything else is in the menu.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Kind` | `AiWorkflowStepKind` | `` | Structured data supplied by the consuming application. |
| `App` | `AiWorkflowApp?` | `` | The app this step belongs to (mark, display name, and accent flag). |
| `Title` | `string` | `` | Display title shown in the UI. |
| `Detail` | `string?` | `` | One line of detail beside/under the title (`"Support team"`). |
| `Activity` | `string?` | `` | What the step says while it runs; the detail line crossfades to it and shimmers. |
| `Output` | `AiWorkflowOutput?` | `` | Structured output shown by a simulated run. |
| `Duration` | `TimeSpan?` | `` | Structured data supplied by the consuming application. |
| `Error` | `string?` | `` | A simulated run fails with this message on its first attempt; Retry then passes. |
| `Paths` | `List<AiWorkflowBranchPath>` | `` | A branch's paths (each with its own ordered steps). |

### `AiWorkflowChangeKind` (enum)

What changed in the steps of an AiWorkflow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Added` | `` | `0` | A step was added from the add step menu or the empty state. |
| `Removed` | `` | `1` | A step was removed with its remove button. |
| `Reordered` | `` | `2` | A step was reordered within its step list. |

### `AiWorkflowLabels` (class)

Every word AiWorkflow shows or says, in English by default (1:1 port of `TKCode.Arc.AiWorkflowLabels`). Replace the whole object to localize or reword; sentences carrying a value are format functions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Confidence` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `RunAgain` | `string` | `` | Text data supplied by the consuming application. |
| `Now` | `string` | `` | Text data supplied by the consuming application. |
| `Trigger` | `string` | `` | Text data supplied by the consuming application. |
| `AiStep` | `string` | `` | Text data supplied by the consuming application. |
| `Branch` | `string` | `` | Text data supplied by the consuming application. |
| `ActionStep` | `string` | `` | Text data supplied by the consuming application. |
| `AddTo` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `StepsReady` | `Func<int, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `SimulatedPassed` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `TriggerHeading` | `string` | `` | Text data supplied by the consuming application. |
| `TriggerHint` | `string` | `` | Text data supplied by the consuming application. |
| `LoadingSteps` | `string` | `` | Text data supplied by the consuming application. |
| `RunningTest` | `string` | `` | Text data supplied by the consuming application. |
| `TestRun` | `string` | `` | Text data supplied by the consuming application. |
| `Stop` | `string` | `` | Text data supplied by the consuming application. |
| `Retry` | `string` | `` | Text data supplied by the consuming application. |
| `AddStep` | `string` | `` | Text data supplied by the consuming application. |
| `SearchPlaceholder` | `string` | `` | Text data supplied by the consuming application. |
| `NoMatches` | `string` | `` | Text data supplied by the consuming application. |
| `MenuName` | `string` | `` | Text data supplied by the consuming application. |
| `ChooseTrigger` | `string` | `` | Text data supplied by the consuming application. |
| `NoSteps` | `string` | `` | Text data supplied by the consuming application. |
| `Remove` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Running` | `string` | `` | Text data supplied by the consuming application. |
| `Failed` | `string` | `` | Text data supplied by the consuming application. |
| `Skipped` | `string` | `` | Text data supplied by the consuming application. |
| `Duration` | `Func<TimeSpan, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `DoneSpoken` | `Func<TimeSpan?, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `NotRun` | `string` | `` | Text data supplied by the consuming application. |
| `StepName` | `Func<string, string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Simulated` | `string` | `` | Text data supplied by the consuming application. |
| `Ready` | `string` | `` | Text data supplied by the consuming application. |
| `Passed` | `Func<TimeSpan, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `FailedAt` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Testing` | `string` | `` | Text data supplied by the consuming application. |
| `Stopped` | `string` | `` | Text data supplied by the consuming application. |
| `Route` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Paths` | `string` | `` | Text data supplied by the consuming application. |
| `PathName` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `StepsName` | `string` | `` | Text data supplied by the consuming application. |
| `Loading` | `string` | `` | Text data supplied by the consuming application. |
| `AnnounceStarted` | `string` | `` | Text data supplied by the consuming application. |
| `AnnounceStepDone` | `Func<string, TimeSpan, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceStepFailed` | `Func<string, string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnouncePassed` | `Func<TimeSpan, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceStopped` | `string` | `` | Text data supplied by the consuming application. |
| `AnnounceSimulated` | `string` | `` | Text data supplied by the consuming application. |
| `AnnounceAdded` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceRemoved` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `AnnounceReordered` | `Func<string, string>` | `` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |

### `AiWorkflowOutput` (class)

The output preview of a step of an AiWorkflow, rendered inline in small muted text under the step, aligned with its title.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Summary` | `string` | `` | The output in one line of plain text (read in the run's announcements). |

### `AiWorkflowRunCompletedEvent` (record)

Event payload when a test run of an AiWorkflow passes or stops on a failed step.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Status` | `AiWorkflowRunStatus` | `` | Structured data supplied by the consuming application. |
| `Duration` | `TimeSpan` | `` | Structured data supplied by the consuming application. |
| `Outputs` | `IReadOnlyDictionary<string, AiWorkflowOutput>` | `` | Collection data supplied by the consuming application. |
| `FailedStepId` | `string?` | `` | Text data supplied by the consuming application. |

### `AiWorkflowRunStatus` (enum)

How a test run of an AiWorkflow ended.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Passed` | `` | `0` | Every step on the taken path finished. |
| `Failed` | `` | `1` | Failed: its error and Retry show. |

### `AiWorkflowSimulation` (class)

A flow an AiWorkflow shows and test-runs on its own while the app sets no Steps (1:1 port of `TKCode.Arc.AiWorkflowSimulation`): a name, a line of context, the steps, and the add-step catalog. Each simulated run plays the steps' Output, EstimatedDuration, and Error.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Title` | `string?` | `` | The flow's name in the header (the card's own Title wins). |
| `Description` | `string?` | `` | One line of context under the name (the card's own Description wins). |
| `Steps` | `IList<AiWorkflowStep>?` | `` | The steps, in order; a branch carries its paths and must be the last top-level step. Adding or removing a step produces a new list and leaves this simulation intact. |
| `Catalog` | `IList<AiWorkflowCatalogItem>?` | `` | The add-step menu's entries while this flow is shown (the card's own Catalog wins). |
| `ShowActivityLog` | `bool` | `` | Show app marks, step types and a simulated run summary in the activity log. |

### `AiWorkflowStep` (record)

One automation node in an AiWorkflow. Preserves 100% backward compatibility with the positional 7-parameter record constructor while supporting full `TKCode.Arc` rich metadata (App, Detail, Activity, Output, EstimatedDuration, Error, and Paths).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | A short id (`"mail"`, `"ai"`, ...); built-in apps are found by it. |
| `Kind` | `AiWorkflowStepKind` | `` | Structured data supplied by the consuming application. |
| `Title` | `string` | `` | Display title shown in the UI. |
| `AppName` | `string` | `` | Text data supplied by the consuming application. |
| `OutputPreview` | `string?` | `` | Text data supplied by the consuming application. |
| `Duration` | `string?` | `` | Text data supplied by the consuming application. |
| `Status` | `AiWorkflowStepStatus` | `` | Structured data supplied by the consuming application. |
| `App` | `AiWorkflowApp?` | `` | The app this step belongs to (mark, display name, and accent flag). |
| `Detail` | `string?` | `` | One line of detail beside/under the title (`"Support team"`). |
| `Activity` | `string?` | `` | What the step says while it runs; the detail line crossfades to it and shimmers. |
| `Output` | `AiWorkflowOutput?` | `` | Structured output shown by a simulated run. |
| `EstimatedDuration` | `TimeSpan?` | `` | How long a simulated run takes (600 ms when null and Duration is empty). |
| `Error` | `string?` | `` | A simulated run fails with this message on its first attempt; Retry then passes. |
| `Paths` | `List<AiWorkflowBranchPath>` | `` | A branch's paths (each with its own ordered steps). |

### `AiWorkflowStepKind` (enum)

Functional kind of one step in an AiWorkflow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Trigger` | `` | `0` | Starts the flow (a new email, a schedule, a webhook). Always the first step; it cannot be removed. |
| `Ai` | `` | `1` | A model step: classify, summarize, draft or extract. |
| `Action` | `` | `2` | Does something in an app: posts a message, creates an issue, adds a row. |
| `Branch` | `` | `3` | Picks one of its paths. One per flow, as the last top-level step. |

### `AiWorkflowStepStatus` (enum)

Runtime test status of one step in an AiWorkflow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Idle` | `` | `0` | Not reached yet (or no run). |
| `Running` | `` | `1` | Running now: the activity line shimmers. |
| `Done` | `` | `2` | Finished: its duration and output preview show. |
| `Failed` | `` | `3` | Failed: its error and Retry show. |
| `Skipped` | `` | `4` | On a branch path the run did not take. |

### `AiWorkflowStepsChangedEvent` (record)

Event payload when a step is added, removed, or reordered in an AiWorkflow.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Steps` | `IReadOnlyList<AiWorkflowStep>` | `` | The steps on this path, in order. |
| `Kind` | `AiWorkflowChangeKind` | `` | Structured data supplied by the consuming application. |
| `Step` | `AiWorkflowStep` | `` | Structured data supplied by the consuming application. |

### `ArcMotionLevel` (enum)

Global animation level for Arc components.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Full` | `` | `0` | Full spring physics and transitions. |
| `Reduced` | `` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `` | `2` |  |

## Implementation notes

Interactive AI workflow automation card (1:1 fidelity rebuild of official `TKCode.Arc.AiWorkflow`) built on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: 1 px bordered Surface card (max-width 640 px, radius 16 px) with responsive &lt; 480 px narrow layout. 32 px step rows (44 px narrow) on a retained 1 px hairline vertical rail: 20 px app mark squares, crossfading/shimmering detail/activity line, fixed 72 px (64 px narrow) status slot with 450°/s spinner, and hover/focus-revealed remove button. Live step runner with 220 ms pause + 240 ms gliding 5 px Accent dot &amp; filled connector line, spring-animated inline previews for all 6 output types (Email, Label+Confidence+Streamed Reason, Route, Message, Record, Streamed Text), 5-word/34 ms chunked streaming, Branch path tabs with gliding Surface pill &amp; 100 ms/160 ms crossfade + 0.22 s spring height swap, failure error + Retry recovery, and polite screen-reader announcements. Compact Add step command menu with live search filtering, gliding highlight pill, Up/Down/Enter/Escape and 1–9 digit shortcuts, empty-state trigger picker, and 3-row loading skeleton.

Use AiWorkflow to visualize, edit, and test-run multi-step AI automation pipelines with branching routes, streaming model outputs, and failure recovery.

## Accessibility and interaction

- 32 px step rows (44 px narrow) on a retained 1 px hairline vertical rail: 20 px app mark squares, crossfading/shimmering detail/activity line, fixed 72 px (64 px narrow) status slot with 450°/s spinner, and hover/focus-revealed remove button.

## Motion

- Live step runner with 220 ms pause + 240 ms gliding 5 px Accent dot &amp; filled connector line, spring-animated inline previews for all 6 output types (Email, Label+Confidence+Streamed Reason, Route, Message, Record, Streamed Text), 5-word/34 ms chunked streaming, Branch path tabs with gliding Surface pill &amp; 100 ms/160 ms crossfade + 0.22 s spring height swap, failure error + Retry recovery, and polite screen-reader announcements.
- Compact Add step command menu with live search filtering, gliding highlight pill, Up/Down/Enter/Escape and 1–9 digit shortcuts, empty-state trigger picker, and 3-row loading skeleton.

## Responsive and platform behavior

- Interactive AI workflow automation card (1:1 fidelity rebuild of official `TKCode.Arc.AiWorkflow`) built on retained DrawingSurface layers and imperative style/attribute overrides driven by a single UIClock loop with 0 per-frame DOM rebuilds and 0 idle timers: 1 px bordered Surface card (max-width 640 px, radius 16 px) with responsive &lt; 480 px narrow layout.
- 32 px step rows (44 px narrow) on a retained 1 px hairline vertical rail: 20 px app mark squares, crossfading/shimmering detail/activity line, fixed 72 px (64 px narrow) status slot with 450°/s spinner, and hover/focus-revealed remove button.

## Performance

- No component-specific performance notes were extracted. Avoid unnecessary rebuilds, unbounded item counts, and repeated allocation in update loops.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Interactive AI workflow card

Watch an incoming email move through classification and branching. Switch to Fails and retry the Linear step, or start a new flow with Empty. All actions are simulated.

````csharp
new AiWorkflow
{
    Simulation = AiWorkflowSimulation.CreateSupportTriage(),
    AutoPlay = true,
};
````

### Real async runner & failure Retry recovery

Wire RunStep to execute real async logic per node (the Simulated pill hides automatically). Throw from any step to display the inline error block and Retry button, which resumes the workflow from that step while preserving earlier outputs.

````csharp
new AiWorkflow
{
    Title = "Production checkout triage",
    Description = "Live async runner with custom branch routing and Retry",
    Steps = AiWorkflowSimulation.CreateDefaultSteps(),
    RunStep = async (step, ctx) =>
    {
        await Task.Delay(350, ctx.Cancellation);
        if (step.Id == "issue" && ctx.Attempt == 1)
            throw new InvalidOperationException("Tracker API rate limit exceeded");
        return step.Output;
    },
};
````

### Narrow responsive card (< 480 px)

Below 480 px card width, header actions stack cleanly, paddings tighten, status slots narrow from 72 px to 64 px, and step rows expand to 44 px with the detail line stacked below the title — all imperatively with zero DOM rebuilds.

````csharp
new Div
{
    Class = "max-w-[380px]",
    Children = [new AiWorkflow()],
};
````

### Empty trigger picker & loading skeleton

With Simulation = null and an empty step list, the card offers the catalog's triggers directly; setting IsLoading = true displays three measured skeleton rows while disabling Run and hiding the footer.

````csharp
new Div
{
    Class = "flex w-full min-w-0 flex-col gap-4",
    Children =
    [
        new AiWorkflow { Simulation = null, Catalog = AiWorkflowSimulation.CreateDefaultCatalog() },
        new AiWorkflow { IsLoading = true },
    ],
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Agents/Ai/AiWorkflow.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.4.0. Do not edit this file directly; update the generator or its curated metadata.
