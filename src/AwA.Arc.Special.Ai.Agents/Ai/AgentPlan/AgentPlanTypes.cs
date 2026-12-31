using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Overall lifecycle status of an <see cref="AgentPlan"/>.</summary>
public enum AgentPlanStatus
{
    /// <summary>The plan is a draft: steps can be renamed, moved, removed and added, then approved.</summary>
    Draft,

    /// <summary>The plan was approved and the agent is working through it.</summary>
    Running,

    /// <summary>The run is paused; Resume continues it.</summary>
    Paused,

    /// <summary>Every step is finished; the footer shows the total time and the summary.</summary>
    Completed,

    /// <summary>The run halted in a failed state.</summary>
    Failed,

    /// <summary>Alias for <see cref="Completed"/> matching official <c>TKCode.Arc.AgentPlanStatus.Done</c>.</summary>
    Done = Completed,
}

/// <summary>Execution state of one step in an <see cref="AgentPlan"/>.</summary>
public enum AgentPlanStepState
{
    /// <summary>Not started yet: an empty ring.</summary>
    Pending,

    /// <summary>The step the agent is working on: a spinning arc, a shimmering title and its activity lines.</summary>
    Running,

    /// <summary>Finished: a disc with a check, the title in secondary text and the time on the right.</summary>
    Done,

    /// <summary>Failed: a disc with an exclamation mark, the reason, and Retry and Skip.</summary>
    Failed,

    /// <summary>Skipped after a failure: a dashed ring, muted title and the word Skipped.</summary>
    Skipped,

    /// <summary>Alias for <see cref="Running"/> matching official <c>TKCode.Arc.AgentPlanStepState.Active</c>.</summary>
    Active = Running,
}

/// <summary>What a step's note says about where the step came from; it decides whether the model's mark leads the note.</summary>
public enum AgentPlanNoteKind
{
    /// <summary>A plain note (<see cref="AgentPlanStep.Note"/>) with no mark, or no note at all.</summary>
    None,

    /// <summary>A step the agent suggested while planning (Keep planning): the mark and "Suggested".</summary>
    Suggested,

    /// <summary>A step the agent inserted while running: the mark and "Added by agent".</summary>
    AddedByAgent,
}

/// <summary>The kind of draft edit an <see cref="AgentPlan.OnChanged"/> callback reports.</summary>
public enum AgentPlanChangeKind
{
    /// <summary>A step title was saved (Enter or leaving the field).</summary>
    Rename,

    /// <summary>A step was moved (dropped after a drag, or moved with the keyboard).</summary>
    Move,

    /// <summary>A step was removed (its remove button, Backspace in an empty title, or an emptied title losing focus).</summary>
    Remove,

    /// <summary>An empty step was added at the end (Add step).</summary>
    Add,

    /// <summary>A suggested step finished streaming in and became editable.</summary>
    SuggestionStreamed,
}

/// <summary>What someone asked for on a failed step.</summary>
public enum AgentPlanStepActionKind
{
    /// <summary>Run the failed step again.</summary>
    Retry,

    /// <summary>Leave the failed step and continue with the next one.</summary>
    Skip,
}

/// <summary>
/// Model or agent identity behind an <see cref="AgentPlan"/>: a display name and an optional 24×24 SVG mark + color.
/// </summary>
public sealed record AgentPlanModel(
    string Name,
    SvgDocument? Mark = null,
    Color? MarkColor = null)
{
    public override string ToString() => Name;
}

/// <summary>
/// One editable, runnable step inside an <see cref="AgentPlan"/>. Preserves 100% positional backward compatibility
/// with <c>new AgentPlanStep(id, title, detail, state, duration)</c> while supporting full <c>TKCode.Arc.AgentPlanStep</c>
/// features (<see cref="Activities"/>, <see cref="Note"/>, <see cref="NoteKind"/>, <see cref="Error"/>, <see cref="Elapsed"/>).
/// </summary>
public sealed record AgentPlanStep(
    string Id,
    string Title,
    string? Detail = null,
    AgentPlanStepState State = AgentPlanStepState.Pending,
    string? Duration = null)
{
    private static long s_nextId;

    /// <summary>Creates a pending step with a generated stable id and an empty title.</summary>
    public AgentPlanStep()
        : this(GenerateId(), string.Empty)
    {
    }

    /// <summary>Generates a unique stable step id.</summary>
    public static string GenerateId()
        => "step-" + Interlocked.Increment(ref s_nextId).ToString(CultureInfo.InvariantCulture);

    /// <summary>Creates a pending step with an optional explicit id (null generates one).</summary>
    public static AgentPlanStep Create(
        string? id,
        string title,
        string? detail = null,
        AgentPlanStepState state = AgentPlanStepState.Pending,
        string? duration = null,
        IReadOnlyList<string>? activities = null,
        string? note = null,
        AgentPlanNoteKind noteKind = AgentPlanNoteKind.None,
        string? error = null,
        TimeSpan? elapsed = null)
        => new(string.IsNullOrEmpty(id) ? GenerateId() : id, title, detail, state, duration)
        {
            Activities = activities,
            Note = note,
            NoteKind = noteKind,
            Error = error,
            Elapsed = elapsed,
        };

    /// <summary>
    /// Short past-tense activity lines the agent reports while working on the step ("Read 5 files", "Ran 9 tests").
    /// Shown under the active and failed step and folded away when the step is done or skipped.
    /// </summary>
    public IReadOnlyList<string>? Activities { get; init; }

    /// <summary>
    /// Optional note under the title. Null falls back to the default text of <see cref="NoteKind"/> ("Suggested",
    /// "Added by agent") or <see cref="Detail"/> when provided.
    /// </summary>
    public string? Note { get; init; }

    /// <summary>Where the step came from: agent-originated notes are led by the model's mark.</summary>
    public AgentPlanNoteKind NoteKind { get; init; } = AgentPlanNoteKind.None;

    /// <summary>Why the step failed, shown after the word "Failed" while <see cref="State"/> is <see cref="AgentPlanStepState.Failed"/>.</summary>
    public string? Error { get; init; }

    /// <summary>Structured duration of a finished step (added to <see cref="AgentPlan.TotalDuration"/> and formatted on the right).</summary>
    public TimeSpan? Elapsed { get; init; }

    /// <summary>A pending copy with the same id, title, detail, and note (no activities, error, or elapsed time).</summary>
    public AgentPlanStep CloneAsPending() => this with
    {
        State = AgentPlanStepState.Pending,
        Activities = null,
        Error = null,
        Elapsed = null,
        Duration = null,
    };

    public override string ToString() => Title;
}

/// <summary>Payload delivered by <see cref="AgentPlan.OnChanged"/> after a draft edit.</summary>
public sealed record AgentPlanChange(
    IReadOnlyList<AgentPlanStep> Steps,
    AgentPlanChangeKind Kind,
    AgentPlanStep? Step);

/// <summary>Payload delivered by <see cref="AgentPlan.OnStepAction"/> when Retry or Skip is clicked on a failed step.</summary>
public sealed record AgentPlanStepAction(
    AgentPlanStepActionKind Kind,
    AgentPlanStep Step);

/// <summary>
/// How an <see cref="AgentPlanSimulation"/> runs one step: the activity lines it reports, the time it took,
/// optional first-attempt failure with retry lines and duration, and an optional step inserted mid-run.
/// </summary>
public sealed class AgentPlanStepScript
{
    public AgentPlanStepScript(IReadOnlyList<string> activities, TimeSpan duration)
    {
        Activities = activities ?? [];
        Duration = duration;
    }

    /// <summary>The activity lines reported in order ("Read 5 files", "Ran 9 tests").</summary>
    public IReadOnlyList<string> Activities { get; }

    /// <summary>The time shown once the step is done.</summary>
    public TimeSpan Duration { get; }

    /// <summary>When set, the step fails once after its last activity line with this reason and waits for Retry or Skip.</summary>
    public string? FailureReason { get; init; }

    /// <summary>The activity lines appended when the failed step is retried.</summary>
    public IReadOnlyList<string> RetryActivities { get; init; } = [];

    /// <summary>The time shown when the step finishes after a retry (null falls back to <see cref="Duration"/>).</summary>
    public TimeSpan? RetryDuration { get; init; }

    /// <summary>A step the agent inserts after this one while running (null for none).</summary>
    public AgentPlanScriptedStep? Inserts { get; init; }

    /// <summary>The 0-based activity line index after which <see cref="Inserts"/> is inserted.</summary>
    public int InsertAfterActivity { get; init; }
}

/// <summary>A step paired with its <see cref="AgentPlanStepScript"/> for <see cref="AgentPlanSimulation"/>.</summary>
public sealed record AgentPlanScriptedStep(string Id, string Title, AgentPlanStepScript Script)
{
    /// <summary>Creates a fresh pending <see cref="AgentPlanStep"/> with this id, title, and note kind.</summary>
    public AgentPlanStep CreateStep(AgentPlanNoteKind noteKind = AgentPlanNoteKind.None)
        => new(Id, Title) { NoteKind = noteKind };
}
