# Model training

> Live loss curve & gradient descent step training diagram.

## Identity

- Kind: `component`
- Section / category: `Special components` / `Illustrations`
- Class: `AwA.Arc.Special.ModelTraining`
- Install package: `AwAUI.Arc.Special`
- Implementation package: `AwAUI.Arc.Special.Visuals`
- Gallery: https://awaui.com/arc/ai/model-training
- Canonical markdown: https://awaui.com/arc/components/model-training.md
- Generated from AwA.Arc `0.3.10`

## Agent selection contract

### Use this when
- Use when you need live loss curve & gradient descent step training diagram.

### Do not use this when
- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Installation and registration

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
// During application initialization, before mounting the root UI.
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();

// After creating or resolving your UIRoot:
ArcTheme.Attach(root);
```

Use the narrow package shown above when trimming/package granularity matters. The umbrella packages (`AwAUI.Arc`, `AwAUI.Arc.Special`, `AwAUI.Arc.Special.Ai`) are acceptable when their scope matches the application.

## Quick start

The following gallery snippet is written for a C# node-producing method. Add the appropriate `using AwA.Arc...` and `using AwAUI.UI` directives for your package.

````csharp
using AwA.Arc.Special;

new ModelTraining();
````

## API reference

| Property | Type | Default | Access | Kind | Description |
| --- | --- | --- | --- | --- | --- |
| `Accent` | `Color?` | `null` | `set` | `configuration` | Optional accent color override for signals, error dashes, learned weights, loss curve, and current step. |
| `Accuracy` | `double` | `94.2` | `set` | `configuration` | The accuracy on the held-out data in percent (default 94.2). |
| `AreControlsVisible` | `bool` | `true` | `set` | `configuration` | Shows the step bar and play/pause button (default true). |
| `AutoPlay` | `bool` | `true` | `set` | `configuration` | Starts the story automatically in full motion (default true). |
| `BatchSize` | `int` | `32` | `set` | `configuration` | The samples per batch, named in the batch caption and training data detail (default 32). |
| `DefaultStep` | `int` | `-1` | `set` | `configuration` | The step (0 to 4) shown before the story plays and where playing starts; -1 (default) shows the finished, evaluated model and plays from the start. |
| `Description` | `string?` | `null` | `set` | `configuration` | Optional custom accessible description; null builds one from the classes and numbers. |
| `Epochs` | `int` | `12` | `set` | `configuration` | The epochs the story trains for (1 to 9999, default 12). |
| `HeldOutSamples` | `int` | `1600` | `set` | `configuration` | The samples in the held-out data (default 1,600). |
| `InputCount` | `int` | `3` | `set` | `configuration` | The units of the input layer, one per feature (2 to 5, default 3). |
| `IsCaptionVisible` | `bool` | `true` | `set` | `configuration` | Shows the sentence under the step bar explaining the current step (default true). |
| `Labels` | `ModelTrainingLabels` | `ModelTrainingLabels` | `set` | `configuration` | Label and localization strings consumed by the component. |
| `LearningRate` | `double` | `0.05` | `set` | `configuration` | How far each update moves the weights toward their trained values (0.0001..1, default 0.05). |
| `LossFrom` | `double` | `0.69` | `set` | `configuration` | The loss after the first batch, where the curve starts (default 0.69). |
| `LossTo` | `double` | `0.08` | `set` | `configuration` | The loss after the last epoch, where the curve ends (default 0.08). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | `set` | `configuration` | Optional motion level override (used by Reduced motion showcase demos and tests). |
| `Samples` | `int` | `12800` | `set` | `configuration` | The samples in the training data, shown under its stack (default 12,800). |
| `Speed` | `double` | `1` | `set` | `configuration` | Story playback speed multiplier (0 holds still, default 1.0). |
| `StepCount` | `int` | `6` | `set` | `configuration` | How many training steps (batches) the story shows (2 to 20, default 6). |
| `Target` | `double` | `90` | `set` | `configuration` | The accuracy the evaluation must reach in percent (default 90). |
| `TargetAccuracy` | `double` | `0.9` | `set` | `configuration` | Backwards-compatible target accuracy (0..1 fraction or 0..100 percent); when explicitly set, overrides Target. |
| `Title` | `string` | `"Model training"` | `set` | `configuration` | Accessible title of the illustration (default "Model training"). |
| `WidthHint` | `float?` | `null` | `set` | `configuration` | Optional initial width hint (e.g., 520 or 380) to render stacked/compact/narrow layouts immediately. |
| `ClassNames` | `IReadOnlyList<string>?` | `null` | `set` | `data` | The two classes the model learns to tell apart, shown beside the output layer (default Cat and Dog). |
| `HiddenUnits` | `IReadOnlyList<int>?` | `null` | `set` | `data` | The units of the two hidden layers, each 2 to 6 (default 4 and 4). |
| `LossValues` | `IReadOnlyList<double>?` | `null` | `set` | `data` | Custom loss curve values spread evenly over training (at least two); null draws the parametric curve from LossFrom to LossTo. |
| `OnFinished` | `Action?` | `null` | `set` | `callback` | Callback raised at the end of every completed training run. |
| `OnIterationCompleted` | `Action<ModelTrainingIterationEventArgs>?` | `null` | `set` | `callback` | Callback raised when a training step's weight update finishes, with step number and resulting loss. |
| `OnPhaseChanged` | `Action<ModelTrainingPhase, int>?` | `null` | `set` | `callback` | Backwards-compatible callback raised when the active phase or epoch changes. |
| `OnReady` | `Action<ModelTraining>?` | `null` | `set` | `callback` | Callback raised once mounted so host demos and tests can inspect or drive the illustration. |
| `Class` | `string?` | `null` | `set` | `shared` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | `set` | `shared` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | `set` | `shared` | Additional inline style declarations applied to the component root. |
| `CaptionText` | `string` | `not extracted` | `get` | `read-only` | Read-only caption text state exposed by the component. |
| `CurrentLoss` | `double` | `not extracted` | `get` | `read-only` | Read-only current loss state exposed by the component. |
| `CurrentStep` | `int` | `not extracted` | `get` | `read-only` | Read-only current step state exposed by the component. |
| `HoveredRegion` | `ModelTrainingRegion` | `not extracted` | `get` | `read-only` | Read-only hovered region state exposed by the component. |
| `IsFinished` | `bool` | `not extracted` | `get` | `read-only` | Read-only is finished state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | `get` | `read-only` | Read-only is playing state exposed by the component. |
| `Iteration` | `int` | `not extracted` | `get` | `read-only` | Read-only iteration state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | `get` | `read-only` | Read-only last announcement state exposed by the component. |
| `LayerSizes` | `int[]` | `not extracted` | `get` | `read-only` | The layer sizes: inputs, the two hidden layers, two outputs. |
| `PaceRate` | `double` | `not extracted` | `get` | `read-only` | Read-only pace rate state exposed by the component. |
| `Phase` | `ModelTrainingPhase` | `not extracted` | `get` | `read-only` | Read-only phase state exposed by the component. |
| `RenderTime` | `double` | `not extracted` | `get` | `read-only` | The run time the diagram shows: the still of the default step before the story has started. |
| `StoryTime` | `double` | `not extracted` | `get` | `read-only` | Read-only story time state exposed by the component. |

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

### `ModelTrainingIterationEventArgs` (class)

Arguments raised when a training step's weight update finishes in ModelTraining.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Iteration` | `int` | `` | The training step whose weight update finished, from 1. |
| `Loss` | `double` | `` | The loss after that update. |

### `ModelTrainingLabels` (class)

Every word a ModelTraining shows or announces, in English by default. Replace the instance to translate or reword; texts with numbers are functions so word order can change. Ported 1:1 from official `TKCode.Arc.ModelTrainingLabels`.

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Steps` | `string[]` | `` | The names of the five steps in the step bar, in order: batch, forward pass, backward pass, epochs, evaluate. |
| `StepsName` | `string` | `` | The step bar's accessible name. |
| `StepName` | `Func<int, int, string, string>` | `` | A step button's accessible name; arguments are the step (from 1), step count, and name. |
| `TrainingSet` | `string` | `` | The training data stack's name. |
| `HeldOutSet` | `string` | `` | The held-out data stack's name. |
| `Unit` | `string` | `` | What one sample is; it follows every sample count ("12,800 photos"). |
| `SampleCount` | `Func<int, string, string>` | `` | A sample count under a stack; arguments are the count and Unit. |
| `Input` | `string` | `` | The input layer's name. |
| `Hidden` | `string` | `` | A hidden layer's name. |
| `Output` | `string` | `` | The output layer's name. |
| `LossCurve` | `string` | `` | The loss readout's label. |
| `Epoch` | `string` | `` | The epoch readout's label. |
| `NoBatch` | `string` | `` | The line under the loss before the first batch has been measured. |
| `StartedAt` | `Func<double, string>` | `` | The line under the loss once training runs; argument is the first loss. |
| `EpochOf` | `Func<int, string>` | `` | The line under the epoch; argument is the number of epochs. |
| `Validation` | `Func<double, string>` | `` | The validation point's label on the loss chart; argument is its loss. |
| `Evaluation` | `string` | `` | The evaluation row's name. |
| `TargetReadout` | `Func<double, string>` | `` | The line under the evaluation; argument is the target accuracy in percent. |
| `Pending` | `string` | `` | The evaluation tag before the held-out data runs. |
| `Scoring` | `string` | `` | The evaluation tag while the held-out data runs. |
| `Passed` | `string` | `` | The evaluation tag when the score reaches the target. |
| `BelowTarget` | `string` | `` | The evaluation tag when the score stays under the target. |
| `TrainingDetail` | `Func<int, string, int, string>` | `` | The hover detail of the training data; arguments are samples, Unit, and batch size. |
| `HeldOutDetail` | `Func<int, string, string>` | `` | The hover detail of the held-out data; arguments are samples and Unit. |
| `InputDetail` | `Func<int, string>` | `` | The hover detail of the input layer; argument is its units. |
| `HiddenDetail` | `Func<int, int, string>` | `` | The hover detail of a hidden layer; arguments are its units and incoming weights. |
| `OutputDetail` | `Func<string, string, string>` | `` | The hover detail of the output layer; arguments are the two classes. |
| `BatchCaption` | `Func<int, string>` | `` | The batch step's caption; argument is the batch size. |
| `ForwardCaption` | `string` | `` | The forward pass caption. |
| `BackwardCaption` | `string` | `` | The backward pass caption. |
| `EpochsCaption` | `Func<int, double, double, string>` | `` | The epochs step's caption; arguments are epoch count, first loss, and last loss. |
| `EvaluateCaption` | `Func<double, double, bool, string>` | `` | The evaluate step's caption; arguments are accuracy, target (percent), and whether target is reached. |
| `PlayLabel` | `string` | `` | The play button accessible label. |
| `PauseLabel` | `string` | `` | The pause button accessible label. |
| `ReplayLabel` | `string` | `` | The replay button accessible label. |

### `ModelTrainingPhase` (enum)

Where a ModelTraining run is (Phase).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `Ready` | `` | `0` | Nothing has happened yet. |
| `Batch` | `` | `1` | A batch leaves the training data for the input layer. |
| `Forward` | `` | `2` | The batch flows forward through the layers to a prediction. |
| `Loss` | `` | `3` | The loss after that update. |
| `Backward` | `` | `4` | The error flows backward, strengthening the connections it passes. |
| `Update` | `` | `5` | The weights take their step and the loss moves along the curve. |
| `Done` | `` | `6` | The run has ended (shown as the finished, evaluated model). |
| `Epochs` | `` | `7` | Batch after batch over the epochs; the loss falls along the curve. |
| `Evaluate` | `` | `8` | The held-out data runs through the trained model once and is scored against the target. |
| `BatchInput` | `` | `1` | Backwards-compatible alias for Batch. |
| `ForwardPass` | `` | `2` | Backwards-compatible alias for Forward. |
| `ComputeLoss` | `` | `3` | Backwards-compatible alias for Loss. |
| `Backprop` | `` | `4` | Backwards-compatible alias for Backward. |

### `ModelTrainingRegion` (enum)

What the pointer rests on in the ModelTraining diagram (each shows a detail tag and slows the run).

| Member | Type | Value | Description |
| --- | --- | --- | --- |
| `None` | `` | `0` |  |
| `TrainingSet` | `` | `1` | The training data stack's name. |
| `HeldOutSet` | `` | `2` | The held-out data stack's name. |
| `Layer0` | `` | `3` |  |
| `Layer1` | `` | `4` |  |
| `Layer2` | `` | `5` |  |
| `Layer3` | `` | `6` |  |
| `Layer4` | `` | `7` |  |

## Implementation notes

An animated illustration of how a model learns, ported 1:1 from official `TKCode.Arc.ModelTraining`, told in five steps that loop seamlessly (about 21.45 s at speed 1). A batch leaves a stack of training data and drops into the input layer of a small network drawn on 2.5D plates; signals ride every S-curved connection forward to a prediction; the error rides them back as a short dash and each connection it passes grows stronger; over the epochs batches stream through, useful connections thicken and take the accent while the rest stay light, the loss curve falls beside the network and the loss, epoch and output readouts count in step; at the end the held-out data runs through once, the score counts up and the evaluation passes (or falls short of) its target. A step bar with play and pause replays the story or jumps to any step; a caption explains the current step; resting a pointer on a data stack or layer shows a detail pill and slows playback via a critically damped spring. Under reduced motion it shows the finished run as a still frame. Rendered natively via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Accessibility and interaction

- No component-specific accessibility notes were extracted. Preserve labels, focus behavior, keyboard access, disabled state semantics, and readable contrast.

## Motion

- An animated illustration of how a model learns, ported 1:1 from official `TKCode.Arc.ModelTraining`, told in five steps that loop seamlessly (about 21.45 s at speed 1).
- A step bar with play and pause replays the story or jumps to any step; a caption explains the current step; resting a pointer on a data stack or layer shows a detail pill and slows playback via a critically damped spring.
- Under reduced motion it shows the finished run as a still frame.

## Responsive and platform behavior

- A step bar with play and pause replays the story or jumps to any step; a caption explains the current step; resting a pointer on a data stack or layer shows a detail pill and slows playback via a critically damped spring.

## Performance

- Rendered natively via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## Notes for AI agents

- Use the exact PascalCase C# component and property names shown in the API table; do not translate them into React JSX, camelCase props, HTML attributes, or npm packages.
- Register Arc styles before mounting UI and compose with AwAUI Node, State<T>, callbacks, and semantic Arc tokens.

## Examples

### ModelTraining

Live loss curve & gradient descent step training diagram.

````csharp
using AwA.Arc.Special;

new ModelTraining();
````

## Related

- [Agent loop](https://awaui.com/arc/components/agent-loop.md): Animated observe-think-act-reflect autonomous agent loop with comet glow trail.
- [Branch graph](https://awaui.com/arc/components/branch-graph.md): Interactive branching execution/commit graph illustration.
- [DNS resolution](https://awaui.com/arc/components/dns-resolution.md): Animated recursive DNS resolver packet flow diagram.
- [Observability trace](https://awaui.com/arc/components/observability-trace.md): Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map.
- [Mixture of experts](https://awaui.com/arc/components/mixture-of-experts.md): Sparse MoE token router with glowing probability ribbons and photon trails.

## Source and validation

- `src/AwA.Arc.Special.Visuals/Illustrations/ModelTraining.cs`
- API names, defaults, and types were extracted from the compiled component assembly; examples and descriptions come from the gallery registry; selection rules marked by inference must not be treated as behavioral guarantees beyond the quoted source notes.

---
Generated machine-readable agent documentation for AwA.Arc 0.3.10. Do not edit this file directly; update the generator or its curated metadata.
