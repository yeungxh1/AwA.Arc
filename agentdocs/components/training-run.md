# Training run

> Live fine-tuning run telemetry, epoch and loss readout.

## Identity

- Kind: `component`
- Section / category: `Special components` / `AI`
- Class: `AwA.Arc.Special.Ai.TrainingRun`
- Install package: `AwAUI.Arc.Special.Ai`
- Implementation package: `AwAUI.Arc.Special.Ai.Ops`
- Gallery: https://awaui.com/arc/ai/training-run
- Canonical markdown: https://awaui.com/arc/components/training-run.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need live fine-tuning run telemetry, epoch and loss readout.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
new TrainingRun
{
    Scenario = TrainingRunScenario.Healthy,
    OnStatusChanged = s => Console.WriteLine(s),
};
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Actions` | `TrainingRunActions` | `All` | `set` | `configuration` | Bitmask controlling Pause, Resume, Cancel, Retry, Restart, and Deploy visibility. |
| `Activity` | `string?` | `null` | `set` | `configuration` | Activity line shown over the empty chart while queued or starting. |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Whether the built-in simulation auto-advances on mount (default true). |
| `BaseModel` | `string` | `"llama-3.3-8b"` | `set` | `configuration` | Backward-compatible base model name string (e.g. "llama-3.3-8b"). |
| `ContainerWidthOverride` | `double?` | `null` | `set` | `configuration` | Optional explicit container width (px) for testing/showcasing the narrow (&lt; 440 px) layout. |
| `Dataset` | `TrainingRunDataset?` | `null` | `set` | `configuration` | The training dataset shown in the footer with its 14px mark and example count. |
| `DatasetName` | `string` | `"org/support-tickets-18k"` | `set` | `configuration` | Backward-compatible dataset name string. |
| `Elapsed` | `TimeSpan?` | `null` | `set` | `configuration` | Time spent training so far, excluding pauses. |
| `Epochs` | `int` | `3` | `set` | `configuration` | Total epochs in the run; splits the chart into alternating bands and progress segments. |
| `ErrorText` | `string?` | `null` | `set` | `configuration` | Failure reason shown in the footer in place of the dataset. |
| `Eta` | `TimeSpan?` | `null` | `set` | `configuration` | Estimated time remaining. Shown as "About 18m 40s" while queued. |
| `IsPaused` | `bool` | `false` | `set` | `configuration` | Freezes all animations and simulation clock when true (ideal for inspection/demos). |
| `JobName` | `string?` | `Simulation name` | `set` | `configuration` | Title shown in the header; falls back to Simulation.JobName or Labels.DefaultName. |
| `Labels` | `TrainingRunLabels` | `Default` | `set` | `configuration` | Complete localization table for statuses, stats, buttons, chart ARIA names, and formatters. |
| `LearningRate` | `double?` | `null` | `set` | `configuration` | Current learning rate (formatted as "1.84e-4"). |
| `Model` | `TrainingRunModel?` | `null` | `set` | `configuration` | Base model identity and optional 24px SVG mark. Takes precedence over BaseModel. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | `set` | `configuration` | Per-instance Full / Reduced / Off motion compliance. |
| `Notice` | `string?` | `null` | `set` | `configuration` | One-off screen-reader announcement message. |
| `Scenario` | `TrainingRunScenario` | `TrainingRunScenario.Healthy` | `set` | `configuration` | How Simulation plays while Status is null: Healthy or Oom. |
| `Simulation` | `TrainingRunSimulation?` | `null` | `set` | `configuration` | Simulated job played while Status is null. Set explicitly to null for an empty queued card. |
| `Status` | `TrainingRunStatus?` | `null (simulated)` | `set` | `configuration` | Explicit lifecycle state (Queued, Running, Paused, Completed, Failed, Cancelled). Leave null to play Simulation. |
| `Step` | `int` | `0` | `set` | `configuration` | Optimizer steps completed. |
| `TotalSteps` | `int` | `1200` | `set` | `configuration` | Total optimizer steps in the run; fixes the chart X-axis from sample 0. |
| `Curve` | `IReadOnlyList<TrainingRunLossPoint>?` | `null` | `set` | `data` | Backward-compatible loss curve samples list (oldest first). |
| `Details` | `IReadOnlyList<string>?` | `["LoRA r16", "8× H200"]` | `set` | `data` | Concise facts joined with middle dots in the header subtitle. |
| `Events` | `IReadOnlyList<TrainingRunEvent>?` | `Simulated` | `set` | `data` | Chronological event log (oldest first); newest 3 render with a 0.24 s spring slide. |
| `Loss` | `IReadOnlyList<TrainingRunLossPoint>?` | `[]` | `set` | `data` | Alias for Curve matching TKCode.Arc terminology. |
| `Metrics` | `IReadOnlyList<TrainingRunMetric>?` | `Auto-computed` | `set` | `data` | Up to 4 completion results replacing live stats without changing card height. |
| `DeployHandler` | `Func<CancellationToken, Task<string>>?` | `Simulated` | `set` | `callback` | Async deploy callback returning an endpoint; aborted automatically on unmount or status change. |
| `OnCancelRequested` | `Action?` | `null` | `set` | `callback` | Invoked when the cancel requested event occurs; inspect the delegate signature for its event payload. |
| `OnCopyEndpoint` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the copy endpoint event occurs; inspect the delegate signature for its event payload. |
| `OnDeploy` | `Action?` | `null` | `set` | `callback` | Invoked when the deploy event occurs; inspect the delegate signature for its event payload. |
| `OnDeployed` | `Action<string>?` | `null` | `set` | `callback` | Invoked when the deployed event occurs; inspect the delegate signature for its event payload. |
| `OnInspectedChanged` | `Action<int?>?` | `null` | `set` | `callback` | Invoked after inspected changes; inspect the delegate signature for the updated value or event payload. |
| `OnPauseRequested` | `Action?` | `null` | `set` | `callback` | Invoked when the pause requested event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<TrainingRun>?` | `null` | `set` | `callback` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnRestartRequested` | `Action?` | `null` | `set` | `callback` | Invoked when the restart requested event occurs; inspect the delegate signature for its event payload. |
| `OnResumeRequested` | `Action?` | `null` | `set` | `callback` | Invoked when the resume requested event occurs; inspect the delegate signature for its event payload. |
| `OnRetryRequested` | `Action?` | `null` | `set` | `callback` | Invoked when the retry requested event occurs; inspect the delegate signature for its event payload. |
| `OnStatusChanged` | `Action<TrainingRunStatus>?` | `null` | `set` | `callback` | Invoked after status changes; inspect the delegate signature for the updated value or event payload. |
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

### `TrainingRunActions` (enum)

The action buttons a TrainingRun may offer. A button also needs the right status.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` | No buttons: a read-only monitor. |
| `Pause` | `` | `1` | Pause while running. |
| `Resume` | `` | `2` | Resume while paused. |
| `Cancel` | `` | `4` | Cancel while queued, running or paused (a second press confirms). |
| `Retry` | `` | `8` | Retry from checkpoint after a failure. |
| `Restart` | `` | `16` | Run again after the run completed, failed or was cancelled. |
| `Deploy` | `` | `32` | Deploy after completion (also needs DeployHandler, OnDeploy, or simulation). |
| `All` | `` | `63` | Every button. |

### `TrainingRunDataset` (class)

The training dataset of a TrainingRun, shown in the footer.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display name of the base model (e.g. "Llama 3.3 70B"). |
| `Examples` | `int?` | `` | How many examples it holds; null omits the count. |
| `Mark` | `SvgDocument?` | `` | Optional SVG mark drawn at 24px; null draws a rounded monogram badge. |

### `TrainingRunEvent` (record)

Milestone event emitted during a TrainingRun. Preserves 100% compatibility with both legacy `(Step, Message, IsWarning)` and TKCode.Arc `(Id, Kind, Label, Step)` shapes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `` | A stable id, unique within the run; a new id at the top of the log slides the list down. |
| `Kind` | `TrainingRunEventKind` | `` | What the event reports. |
| `Label` | `string` | `` | The text of the row. |
| `Step` | `int?` | `` | The optimizer step. |
| `Message` | `string` | `` | Backward-compatible alias for Label. |
| `IsWarning` | `bool` | `` | Backward-compatible alias checking Warning. |

### `TrainingRunEventKind` (enum)

What a TrainingRunEvent reports; picks the row's icon and semantic color.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Start` | `` | `0` | The run started or resumed. |
| `Checkpoint` | `` | `1` | A checkpoint was saved. |
| `Eval` | `` | `2` | An evaluation finished. |
| `Epoch` | `` | `3` | An epoch finished. |
| `Info` | `` | `4` | Neutral information. |
| `Warning` | `` | `5` | Something worth a look that did not stop the run. |
| `Error` | `` | `6` | An error that stopped the run. |
| `Done` | `` | `7` | The run finished. |

### `TrainingRunLabels` (class)

Every word TrainingRun shows or says, in English by default (1:1 port of `TKCode.Arc.TrainingRunLabels`). Replace the whole object to localize or reword; counts, steps and times are format functions.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `DefaultName` | `string` | `` | The title when no job name is given. |
| `Queued` | `string` | `` | The status while queued. |
| `Starting` | `string` | `` | The status while running with no loss samples yet. |
| `Training` | `string` | `` | The status while training. |
| `Paused` | `string` | `` | The status while paused. |
| `Completed` | `string` | `` | The status once the run completed. |
| `Failed` | `string` | `` | The status after a failure. |
| `Cancelled` | `string` | `` | The status after a cancel. |
| `Deployed` | `string` | `` | What screen readers hear once a deploy has finished. |
| `WaitingInQueue` | `string` | `` | The line over the empty chart while queued, when no activity is given. |
| `StartingUp` | `string` | `` | The line over the empty chart while starting, when no activity is given. |
| `Train` | `string` | `` | The legend entry of the train loss. |
| `Validation` | `string` | `` | The legend entry of the validation loss. |
| `ValidationShort` | `string` | `` | The validation legend entry on a narrow card (under 440px). |
| `Step` | `string` | `` | The step stat. |
| `LearningRate` | `string` | `` | The learning rate stat. |
| `Elapsed` | `string` | `` | The elapsed time stat. |
| `Eta` | `string` | `` | The time left stat. |
| `About` | `string` | `` | The word before the ETA while queued ("About 18m 40s"). |
| `Missing` | `string` | `` | A value that is not known yet. |
| `HoursUnit` | `string` | `` | The units after the hours, minutes and seconds of a time ("12m 4s"). |
| `MinutesUnit` | `string` | `` | The minutes unit. |
| `SecondsUnit` | `string` | `` | The seconds unit. |
| `Epoch` | `Func<int, string>` | `` | The label of an epoch under the axis, from its number: "Epoch 2". |
| `EpochOf` | `Func<int, int, string>` | `` | The epoch readout beside the legend, from the current epoch and the total: "Epoch 2 of 3". |
| `StepAt` | `Func<int, string>` | `` | A step in the event log and the inspected step: "step 800". |
| `StepTotal` | `Func<int, string>` | `` | The total after the step counter: " / 2,400". |
| `Examples` | `Func<int, string>` | `` | The dataset size in the footer: "48,210 examples". |
| `Pause` | `string` | `` | The Pause button. |
| `Resume` | `string` | `` | The Resume button. |
| `Cancel` | `string` | `` | The Cancel button. |
| `ConfirmCancel` | `string` | `` | The Cancel button after one press; a second press within 3 seconds cancels. |
| `ConfirmCancelNotice` | `string` | `` | What screen readers hear after the first press on Cancel. |
| `RetryFromCheckpoint` | `string` | `` | The Retry button after a failure. |
| `RunAgain` | `string` | `` | The Run again button after the run completed, failed or was cancelled. |
| `Deploy` | `string` | `` | The Deploy button. |
| `Deploying` | `string` | `` | The Deploy button's name while the deploy runs. |
| `RetryDeploy` | `string` | `` | The button after a deploy failed. |
| `DeployFailed` | `string` | `` | The footer after a deploy failed without a message. |
| `DeployedTo` | `string` | `` | The footer once deployed, before the endpoint (or alone when there is none). |
| `CopyEndpoint` | `string` | `` | The name of the button that copies the endpoint. |
| `Chart` | `string` | `` | The name of the chart. |
| `NoSamples` | `string` | `` | The chart's name while it has no samples. |
| `TrainLoss` | `Func<string, string>` | `` | The train loss in the chart's name: "train loss 0.812". |
| `ValidationLoss` | `Func<string, string>` | `` | The validation loss in the chart's name: "validation loss 0.874". |
| `Stats` | `string` | `` | The name of the stats list. |
| `EventLog` | `string` | `` | The name of the event log. |
| `FinalTrainLoss` | `string` | `` | The default results: the final train loss. |
| `FinalValidationLoss` | `string` | `` | The default results: the final validation loss. |
| `Steps` | `string` | `` | The default results: the steps. |
| `Duration` | `string` | `` | The default results: the duration. |
| `From` | `Func<string, string>` | `` | The hint under the final train loss, from the first one: "from 2.310". |
| `BestAt` | `Func<int, string>` | `` | The hint under the final validation loss, from the step of the best one: "best at step 2,200". |
| `EpochCount` | `Func<int, string>` | `` | The hint under the steps: "3 epochs". |

### `TrainingRunLossPoint` (record)

Single training and optional validation loss sample for TrainingRun. Preserves 100% compatibility with both legacy `(Step, TrainLoss, ValidationLoss)` and TKCode.Arc `(Step, Train, Validation)` shapes.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Step` | `int` | `` | The optimizer step. |
| `Train` | `double?` | `` | The train loss at the step, or null when this sample only carries validation. |
| `Validation` | `double?` | `` | The validation loss at the step, or null when no evaluation ran there. |
| `TrainLoss` | `double` | `` | Backward-compatible non-nullable alias for Train. |
| `ValidationLoss` | `double?` | `` | Backward-compatible alias for Validation. |

### `TrainingRunMetric` (class)

One result a completed TrainingRun shows in place of the live stats.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `` | The text of the row. |
| `Value` | `string` | `` | The value as shown, such as "0.468". |
| `Hint` | `string?` | `` | A short note under the value, or null. |

### `TrainingRunModel` (class)

Base model identity and optional 24×24 SVG mark shown in the TrainingRun header.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `` | Display name of the base model (e.g. "Llama 3.3 70B"). |
| `Mark` | `SvgDocument?` | `` | Optional SVG mark drawn at 24px; null draws a rounded monogram badge. |
| `MarkColor` | `Color?` | `` | Optional explicit color for Mark; null uses the card foreground. |

### `TrainingRunScenario` (enum)

How a TrainingRun plays its TrainingRunSimulation.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Healthy` | `` | `0` | A run that trains through its three epochs and completes. |
| `Oom` | `` | `1` | A run that runs out of GPU memory once at step 940, so Retry from checkpoint can be tried. |

### `TrainingRunSimulation` (class)

The fine-tuning job a TrainingRun plays on its own while the app sets no Status: its name, base model, details, dataset, hardware, and the endpoint a simulated deploy returns.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `JobName` | `string?` | `` | The job or output model name (the card's own JobName wins). |
| `Model` | `TrainingRunModel?` | `` | The base model and its mark (the card's own Model / BaseModel wins). |
| `Details` | `IReadOnlyList<string>?` | `` | Short facts after the model, such as the method and hardware (the card's own Details win). |
| `Dataset` | `TrainingRunDataset?` | `` | The training data (the card's own Dataset wins). |
| `Hardware` | `string?` | `` | The hardware the job waits for and trains on ("8× H200"), named in the queue and start texts; "GPUs" when null. |
| `Endpoint` | `string?` | `` | The address a simulated deploy returns; null deploys without one. |

### `TrainingRunStatus` (enum)

Lifecycle state of a fine-tuning job in TrainingRun.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Queued` | `` | `0` | Waiting for hardware: the chart is empty and the ETA reads "About 18m 40s". |
| `Running` | `` | `1` | Training. With no loss samples yet it reads as starting up. |
| `Paused` | `` | `2` | Held by the person; Resume carries on from the same step. |
| `Completed` | `` | `3` | Finished: the results replace the live stats and Deploy is offered. |
| `Failed` | `` | `4` | Stopped by an error: the reason shows in the footer and Retry from checkpoint is offered. |
| `Cancelled` | `` | `5` | Cancelled by the person. |

## Implementation notes

Fine-tuning and model training dashboard (1:1 port of official `TKCode.Arc.TrainingRun`) built on retained DrawingSurface layers driven by a single UIClock loop with zero per-frame DOM rebuilds: Header with base-model 24 px SVG mark or rounded monogram, job name, model &amp; hardware details, and spinning/semantic status glyph with 160 ms crossfading status word (`Queued`, `Starting`, `Training`, `Paused`, `Completed`, `Failed`, `Cancelled`). Interactive dual-curve loss chart (`TrainingRunChartEngine`) with fixed Y-axis from initial samples, alternating epoch bands, raw + debiased EMA-smoothed train curve, validation curve with sample dots, exponential 120 ms head &amp; progress easing, pulsing live head dot, empty-chart activity shimmer, pointer/touch/keyboard crosshair scrubbing with smart floating tooltip, and segmented epoch progress bar. 4-cell KPI readout grid (2×2 below 440 px) with rolling tabular digit wheels (`Step`, `Learning rate`, `Elapsed`, `ETA`) that crossfades into completion results without height shift. Newest-3 chronological event &amp; checkpoint log with 0.24 s bounce-free critically damped spring slide. Footer with crossfading dataset/error/deployed-endpoint info, Copy endpoint button, and lifecycle actions (`Pause`, `Resume`, two-step 3 s `Cancel / Confirm cancel`, `Retry from checkpoint`, `Run again`, async `Deploy` with spinner &amp; error recovery).

Use TrainingRun to monitor fine-tuning, RLHF, or embedding jobs in real time. Stream updates with Apply(TrainingRunProgress) or FollowAsync(IAsyncEnumerable<TrainingRunProgress>) without throttling — the retained chart and rolling KPI wheels ease smoothly at 60 fps with zero per-frame DOM rebuilds.

## Accessibility and interaction

- Interactive dual-curve loss chart (`TrainingRunChartEngine`) with fixed Y-axis from initial samples, alternating epoch bands, raw + debiased EMA-smoothed train curve, validation curve with sample dots, exponential 120 ms head &amp; progress easing, pulsing live head dot, empty-chart activity shimmer, pointer/touch/keyboard crosshair scrubbing with smart floating tooltip, and segmented epoch progress bar.

## Motion

- 4-cell KPI readout grid (2×2 below 440 px) with rolling tabular digit wheels (`Step`, `Learning rate`, `Elapsed`, `ETA`) that crossfades into completion results without height shift.
- Newest-3 chronological event &amp; checkpoint log with 0.24 s bounce-free critically damped spring slide.

## Responsive and platform behavior

- Interactive dual-curve loss chart (`TrainingRunChartEngine`) with fixed Y-axis from initial samples, alternating epoch bands, raw + debiased EMA-smoothed train curve, validation curve with sample dots, exponential 120 ms head &amp; progress easing, pulsing live head dot, empty-chart activity shimmer, pointer/touch/keyboard crosshair scrubbing with smart floating tooltip, and segmented epoch progress bar.

## Performance

- Stream updates with Apply(TrainingRunProgress) or FollowAsync(IAsyncEnumerable<TrainingRunProgress>) without throttling — the retained chart and rolling KPI wheels ease smoothly at 60 fps with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### Live fine-tuning dashboard

Ported 1:1 from official TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: spinning status header, dual raw/EMA-smoothed train & validation curves with fixed Y-axis and 120 ms eased head clip, hover/keyboard crosshair with floating tooltip, segmented epoch progress bar, rolling tabular KPI wheels, bounce-free 0.24 s event log, and two-step Confirm cancel.

````csharp
new TrainingRun
{
    Scenario = TrainingRunScenario.Healthy,
    OnStatusChanged = s => Console.WriteLine(s),
};
````

### Interactive OOM recovery, scrubbing & deploy

Jump across the simulated 2,400-step lifecycle to test GPU out-of-memory failure at step 940, Retry from checkpoint rollback to step 800, two-step Confirm cancel, chart hover/arrow scrubbing, and async Deploy with copyable endpoint.

````csharp
new TrainingRun
{
    Scenario = TrainingRunScenario.Oom,
    OnRetryRequested = () => Console.WriteLine("Retrying from checkpoint"),
    OnDeployed = ep => Console.WriteLine($"Deployed: {ep}"),
};
````

### Completed results & deploy flow

When a run completes, the 4 rolling KPI cells crossfade into completion metrics (Train loss with starting loss hint, Validation loss with best step hint, Steps with epoch count, and Duration) at identical reserved height, unlocking Deploy.

````csharp
new TrainingRun
{
    Status = TrainingRunStatus.Completed,
    Step = 2400,
    TotalSteps = 2400,
    Epochs = 3,
    Elapsed = TimeSpan.FromMinutes(17).Add(TimeSpan.FromSeconds(26)),
    Curve = samples,
    Events = events,
    DeployHandler = async ct => { await Task.Delay(1200, ct); return "ft:llama-3.3-8b:org:triage-v3"; },
};
````

### Narrow responsive card (< 440 px)

Below 440 px card width, padding drops from 20 px to 16 px, the validation legend shortens to "Val", stats fold into a 2×2 grid, and the footer stacks actions cleanly beneath the dataset.

````csharp
new TrainingRun
{
    ContainerWidthOverride = 400,
};
````

## Related

- [Agent status](https://awaui.com/arc/components/agent-status.md): Compact live agent activity status pill.
- [Tool call](https://awaui.com/arc/components/tool-call.md): Expandable structured tool invocation arguments & result card.
- [Agent plan](https://awaui.com/arc/components/agent-plan.md): Step-by-step executable agent plan checklist.
- [Agent timeline](https://awaui.com/arc/components/agent-timeline.md): Chronological trace of agent steps, latency and tokens.
- [Context window](https://awaui.com/arc/components/context-window.md): Token budget meter visualizing system, prompt and history usage.

## Source and validation

- `src/AwA.Arc.Special.Ai.Ops/Ai/TrainingRun.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
