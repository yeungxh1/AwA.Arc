using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Lifecycle state of a fine-tuning job in <see cref="TrainingRun"/>.</summary>
public enum TrainingRunStatus
{
    /// <summary>Waiting for hardware: the chart is empty and the ETA reads "About 18m 40s".</summary>
    Queued,

    /// <summary>Training. With no loss samples yet it reads as starting up.</summary>
    Running,

    /// <summary>Held by the person; Resume carries on from the same step.</summary>
    Paused,

    /// <summary>Finished: the results replace the live stats and Deploy is offered.</summary>
    Completed,

    /// <summary>Stopped by an error: the reason shows in the footer and Retry from checkpoint is offered.</summary>
    Failed,

    /// <summary>Cancelled by the person.</summary>
    Cancelled,
}

/// <summary>What a <see cref="TrainingRunEvent"/> reports; picks the row's icon and semantic color.</summary>
public enum TrainingRunEventKind
{
    /// <summary>The run started or resumed.</summary>
    Start,

    /// <summary>A checkpoint was saved.</summary>
    Checkpoint,

    /// <summary>An evaluation finished.</summary>
    Eval,

    /// <summary>An epoch finished.</summary>
    Epoch,

    /// <summary>Neutral information.</summary>
    Info,

    /// <summary>Something worth a look that did not stop the run.</summary>
    Warning,

    /// <summary>An error that stopped the run.</summary>
    Error,

    /// <summary>The run finished.</summary>
    Done,
}

/// <summary>How a <see cref="TrainingRun"/> plays its <see cref="TrainingRunSimulation"/>.</summary>
public enum TrainingRunScenario
{
    /// <summary>A run that trains through its three epochs and completes.</summary>
    Healthy,

    /// <summary>A run that runs out of GPU memory once at step 940, so Retry from checkpoint can be tried.</summary>
    Oom,
}

/// <summary>The action buttons a <see cref="TrainingRun"/> may offer. A button also needs the right status.</summary>
[Flags]
public enum TrainingRunActions
{
    /// <summary>No buttons: a read-only monitor.</summary>
    None = 0,

    /// <summary>Pause while running.</summary>
    Pause = 1,

    /// <summary>Resume while paused.</summary>
    Resume = 2,

    /// <summary>Cancel while queued, running or paused (a second press confirms).</summary>
    Cancel = 4,

    /// <summary>Retry from checkpoint after a failure.</summary>
    Retry = 8,

    /// <summary>Run again after the run completed, failed or was cancelled.</summary>
    Restart = 16,

    /// <summary>Deploy after completion (also needs <see cref="TrainingRun.DeployHandler"/>, <see cref="TrainingRun.OnDeploy"/>, or simulation).</summary>
    Deploy = 32,

    /// <summary>Every button.</summary>
    All = Pause | Resume | Cancel | Retry | Restart | Deploy,
}

/// <summary>Base model identity and optional 24×24 SVG mark shown in the <see cref="TrainingRun"/> header.</summary>
public sealed class TrainingRunModel
{
    public TrainingRunModel() { }

    public TrainingRunModel(string name, SvgDocument? mark = null, Color? markColor = null)
    {
        Name = name ?? string.Empty;
        Mark = mark;
        MarkColor = markColor;
    }

    /// <summary>Display name of the base model (e.g. "Llama 3.3 70B").</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Optional SVG mark drawn at 24px; null draws a rounded monogram badge.</summary>
    public SvgDocument? Mark { get; set; }

    /// <summary>Optional explicit color for <see cref="Mark"/>; null uses the card foreground.</summary>
    public Color? MarkColor { get; set; }

    public override string ToString() => Name;
}

/// <summary>The training dataset of a <see cref="TrainingRun"/>, shown in the footer.</summary>
public sealed class TrainingRunDataset
{
    public TrainingRunDataset() { }

    public TrainingRunDataset(string name, int? examples = null, SvgDocument? mark = null)
    {
        Name = name ?? string.Empty;
        Examples = examples;
        Mark = mark;
    }

    /// <summary>The dataset's name, such as "your-org/support-tickets".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>How many examples it holds; null omits the count.</summary>
    public int? Examples { get; set; }

    /// <summary>Optional SVG glyph drawn at 14px before the name; null draws the database glyph.</summary>
    public SvgDocument? Mark { get; set; }

    public override string ToString() => Name;
}

/// <summary>
/// Single training and optional validation loss sample for <see cref="TrainingRun"/>.
/// Preserves 100% compatibility with both legacy <c>(Step, TrainLoss, ValidationLoss)</c>
/// and TKCode.Arc <c>(Step, Train, Validation)</c> shapes.
/// </summary>
public sealed record TrainingRunLossPoint
{
    public TrainingRunLossPoint() { }

    public TrainingRunLossPoint(int Step, double? TrainLoss, double? ValidationLoss = null)
    {
        this.Step = Step;
        Train = TrainLoss;
        Validation = ValidationLoss;
    }

    /// <summary>The optimizer step.</summary>
    public int Step { get; set; }

    /// <summary>The train loss at the step, or null when this sample only carries validation.</summary>
    public double? Train { get; set; }

    /// <summary>The validation loss at the step, or null when no evaluation ran there.</summary>
    public double? Validation { get; set; }

    /// <summary>Backward-compatible non-nullable alias for <see cref="Train"/>.</summary>
    public double TrainLoss
    {
        get => Train ?? 0.0;
        init => Train = value;
    }

    /// <summary>Backward-compatible alias for <see cref="Validation"/>.</summary>
    public double? ValidationLoss
    {
        get => Validation;
        init => Validation = value;
    }
}

/// <summary>
/// Milestone event emitted during a <see cref="TrainingRun"/>.
/// Preserves 100% compatibility with both legacy <c>(Step, Message, IsWarning)</c>
/// and TKCode.Arc <c>(Id, Kind, Label, Step)</c> shapes.
/// </summary>
public sealed record TrainingRunEvent
{
    public TrainingRunEvent() { }

    /// <summary>Backward-compatible constructor matching legacy <c>TrainingRunEvent(int Step, string Message, bool IsWarning = false)</c>.</summary>
    public TrainingRunEvent(int Step, string Message, bool IsWarning = false)
    {
        string msg = Message ?? string.Empty;
        Id = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"legacy-{Step}-{StringComparer.Ordinal.GetHashCode(msg):x8}");
        Kind = IsWarning ? TrainingRunEventKind.Warning : TrainingRunEventKind.Info;
        Label = msg;
        this.Step = Step;
    }

    /// <summary>TKCode.Arc 1:1 constructor with stable id, semantic kind, label, and optional step.</summary>
    public TrainingRunEvent(string id, TrainingRunEventKind kind, string label, int? step = null)
    {
        Id = id ?? string.Empty;
        Kind = kind;
        Label = label ?? string.Empty;
        Step = step;
    }

    /// <summary>A stable id, unique within the run; a new id at the top of the log slides the list down.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>What the event reports.</summary>
    public TrainingRunEventKind Kind { get; set; } = TrainingRunEventKind.Info;

    /// <summary>The text of the row.</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>The step it happened at, shown at the end of the row; null shows none.</summary>
    public int? Step { get; set; }

    /// <summary>Backward-compatible alias for <see cref="Label"/>.</summary>
    public string Message
    {
        get => Label;
        init => Label = value ?? string.Empty;
    }

    /// <summary>Backward-compatible alias checking <see cref="TrainingRunEventKind.Warning"/>.</summary>
    public bool IsWarning
    {
        get => Kind == TrainingRunEventKind.Warning;
        init => Kind = value ? TrainingRunEventKind.Warning : TrainingRunEventKind.Info;
    }
}

/// <summary>One result a completed <see cref="TrainingRun"/> shows in place of the live stats.</summary>
public sealed class TrainingRunMetric
{
    public TrainingRunMetric() { }

    public TrainingRunMetric(string label, string value, string? hint = null)
    {
        Label = label ?? string.Empty;
        Value = value ?? string.Empty;
        Hint = hint;
    }

    /// <summary>What it measures, such as "Validation loss".</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>The value as shown, such as "0.468".</summary>
    public string Value { get; set; } = string.Empty;

    /// <summary>A short note under the value, or null.</summary>
    public string? Hint { get; set; }
}

/// <summary>
/// One update of a running job for <see cref="TrainingRun.Apply"/> and <see cref="TrainingRun.FollowAsync"/>:
/// every value that is set replaces the card's, a loss sample and an event are appended, and nulls leave the card as it is.
/// </summary>
public sealed class TrainingRunProgress
{
    public TrainingRunStatus? Status { get; init; }
    public int? Step { get; init; }
    public TrainingRunLossPoint? Loss { get; init; }
    public double? LearningRate { get; init; }
    public TimeSpan? Elapsed { get; init; }
    public TimeSpan? Eta { get; init; }
    public TrainingRunEvent? Event { get; init; }
    public string? Activity { get; init; }
    public string? ErrorText { get; init; }
}

/// <summary>
/// The fine-tuning job a <see cref="TrainingRun"/> plays on its own while the app sets no <see cref="TrainingRun.Status"/>:
/// its name, base model, details, dataset, hardware, and the endpoint a simulated deploy returns.
/// </summary>
public sealed class TrainingRunSimulation
{
    /// <summary>The job or output model name (the card's own <see cref="TrainingRun.JobName"/> wins).</summary>
    public string? JobName { get; set; }

    /// <summary>The base model and its mark (the card's own <see cref="TrainingRun.Model"/> / <see cref="TrainingRun.BaseModel"/> wins).</summary>
    public TrainingRunModel? Model { get; set; }

    /// <summary>Short facts after the model, such as the method and hardware (the card's own <see cref="TrainingRun.Details"/> win).</summary>
    public IReadOnlyList<string>? Details { get; set; }

    /// <summary>The training data (the card's own <see cref="TrainingRun.Dataset"/> wins).</summary>
    public TrainingRunDataset? Dataset { get; set; }

    /// <summary>The hardware the job waits for and trains on ("8× H200"), named in the queue and start texts; "GPUs" when null.</summary>
    public string? Hardware { get; set; }

    /// <summary>The address a simulated deploy returns; null deploys without one.</summary>
    public string? Endpoint { get; set; }

    internal bool SupportTriage { get; private init; }

    /// <summary>Offline Qwen training example with evaluations, epoch checkpoints and a simulated endpoint.</summary>
    public static TrainingRunSimulation CreateSupportTriage() => new()
    {
        SupportTriage = true,
        JobName = "support-triage-v3",
        Model = new("Qwen3.8 Max", AiMarks.Qwen),
        Details = ["LoRA r16", "8× H200"],
        Dataset = new("arcwork/support-tickets-oct", 48_210, AiMarks.Dataset),
        Hardware = "8× H200",
        Endpoint = "ft:qwen3.8-max:arcwork:support-triage-v3",
    };

    /// <summary>Creates the default rich fine-tuning simulation used when <see cref="TrainingRun"/> is instantiated with defaults.</summary>
    public static TrainingRunSimulation CreateDefault() => new()
    {
        JobName = "arc-support-triage-v3",
        Model = new TrainingRunModel("Llama 3.3 8B"),
        Details = ["LoRA r16", "8× H200"],
        Dataset = new TrainingRunDataset("org/support-tickets-18k", 18_400),
        Hardware = "8× H200",
        Endpoint = "ft:llama-3.3-8b:org:support-triage-v3",
    };
}
