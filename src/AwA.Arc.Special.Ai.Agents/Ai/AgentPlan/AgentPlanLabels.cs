using System;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word an <see cref="AgentPlan"/> shows or announces, in English by default (1:1 port of <c>TKCode.Arc.AgentPlanLabels</c>).
/// Replace the instance to translate or reword; texts with numbers or names are functions so word order and plurals can vary.
/// </summary>
public sealed class AgentPlanLabels
{
    /// <summary>Shared default English labels instance.</summary>
    public static AgentPlanLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static AgentPlanLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static AgentPlanLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static AgentPlanLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;

        string FormatDuration(TimeSpan duration)
        {
            long total = Math.Max(0L, (long)Math.Floor(duration.TotalMilliseconds / 1000.0 + 0.5));
            if (total < 60)
            {
                return ArcLocalization.Text(localization, "arc.AgentPlan.DurationSeconds", "{0}s", total);
            }
            long minutes = total / 60;
            string seconds = (total % 60).ToString("00", CultureInfo.InvariantCulture);
            return ArcLocalization.Text(localization, "arc.AgentPlan.DurationMinutes", "{0}m {1}s", minutes, seconds);
        }

        return new AgentPlanLabels
        {
            Heading = ArcLocalization.Text(localization, "arc.AgentPlan.Heading", d.Heading),
            HeadingSeparator = ArcLocalization.Text(localization, "arc.AgentPlan.HeadingSeparator", d.HeadingSeparator),
            StepCount = count => count == 1
                ? ArcLocalization.Text(localization, "arc.AgentPlan.StepCountOne", "1 step")
                : ArcLocalization.Text(localization, "arc.AgentPlan.StepCount", "{0} steps", count),
            Position = (current, count) => ArcLocalization.Text(localization, "arc.AgentPlan.Position", "{0} of {1}", current, count),
            PlanName = (model, goal) =>
            {
                bool hasModel = !string.IsNullOrWhiteSpace(model);
                bool hasGoal = !string.IsNullOrWhiteSpace(goal);
                if (!hasModel)
                {
                    return hasGoal
                        ? ArcLocalization.Text(localization, "arc.AgentPlan.PlanNameGoal", "Plan: {0}", goal)
                        : ArcLocalization.Text(localization, "arc.AgentPlan.PlanNameBare", "Plan");
                }
                return hasGoal
                    ? ArcLocalization.Text(localization, "arc.AgentPlan.PlanNameModelGoal", "{0} plan: {1}", model, goal)
                    : ArcLocalization.Text(localization, "arc.AgentPlan.PlanNameModel", "{0} plan", model);
            },
            StepsName = ArcLocalization.Text(localization, "arc.AgentPlan.StepsName", d.StepsName),
            ActivityName = ArcLocalization.Text(localization, "arc.AgentPlan.ActivityName", d.ActivityName),
            TitlePlaceholder = ArcLocalization.Text(localization, "arc.AgentPlan.TitlePlaceholder", d.TitlePlaceholder),
            TitleName = position => ArcLocalization.Text(localization, "arc.AgentPlan.TitleName", "Step {0}", position),
            MoveName = (position, title) => ArcLocalization.Text(localization, "arc.AgentPlan.MoveName", "Move step {0}: {1}", position, title),
            RemoveName = (position, title) => ArcLocalization.Text(localization, "arc.AgentPlan.RemoveName", "Remove step {0}: {1}", position, title),
            EditHint = ArcLocalization.Text(localization, "arc.AgentPlan.EditHint", d.EditHint),
            EmptyPlan = ArcLocalization.Text(localization, "arc.AgentPlan.EmptyPlan", d.EmptyPlan),
            AddStep = ArcLocalization.Text(localization, "arc.AgentPlan.AddStep", d.AddStep),
            KeepPlanning = ArcLocalization.Text(localization, "arc.AgentPlan.KeepPlanning", d.KeepPlanning),
            Approve = ArcLocalization.Text(localization, "arc.AgentPlan.Approve", d.Approve),
            Pause = ArcLocalization.Text(localization, "arc.AgentPlan.Pause", d.Pause),
            Resume = ArcLocalization.Text(localization, "arc.AgentPlan.Resume", d.Resume),
            Retry = ArcLocalization.Text(localization, "arc.AgentPlan.Retry", d.Retry),
            Skip = ArcLocalization.Text(localization, "arc.AgentPlan.Skip", d.Skip),
            StartOver = ArcLocalization.Text(localization, "arc.AgentPlan.StartOver", d.StartOver),
            Suggested = ArcLocalization.Text(localization, "arc.AgentPlan.Suggested", d.Suggested),
            AddedByAgent = ArcLocalization.Text(localization, "arc.AgentPlan.AddedByAgent", d.AddedByAgent),
            FailedPrefix = ArcLocalization.Text(localization, "arc.AgentPlan.FailedPrefix", d.FailedPrefix),
            SkippedTag = ArcLocalization.Text(localization, "arc.AgentPlan.SkippedTag", d.SkippedTag),
            StatePending = ArcLocalization.Text(localization, "arc.AgentPlan.StatePending", d.StatePending),
            StateActive = ArcLocalization.Text(localization, "arc.AgentPlan.StateActive", d.StateActive),
            StateDone = ArcLocalization.Text(localization, "arc.AgentPlan.StateDone", d.StateDone),
            StateFailed = ArcLocalization.Text(localization, "arc.AgentPlan.StateFailed", d.StateFailed),
            StateSkipped = ArcLocalization.Text(localization, "arc.AgentPlan.StateSkipped", d.StateSkipped),
            Working = position => ArcLocalization.Text(localization, "arc.AgentPlan.Working", "Working on step {0}", position),
            Paused = position => ArcLocalization.Text(localization, "arc.AgentPlan.Paused", "Paused at step {0}", position),
            Failed = position => ArcLocalization.Text(localization, "arc.AgentPlan.Failed", "Step {0} failed", position),
            DoneIn = total => ArcLocalization.Text(localization, "arc.AgentPlan.DoneIn", "Done in {0}.", total),
            ProgressName = ArcLocalization.Text(localization, "arc.AgentPlan.ProgressName", d.ProgressName),
            ProgressValue = (finished, count) => ArcLocalization.Text(localization, "arc.AgentPlan.ProgressValue", "{0} of {1} steps finished", finished, count),
            Duration = FormatDuration,
            AnnounceRenamed = title => ArcLocalization.Text(localization, "arc.AgentPlan.AnnounceRenamed", "Step renamed to {0}", title),
            AnnounceMoved = (position, count) => ArcLocalization.Text(localization, "arc.AgentPlan.AnnounceMoved", "Step moved to position {0} of {1}", position, count),
            AnnounceRemoved = title => ArcLocalization.Text(localization, "arc.AgentPlan.AnnounceRemoved", "Removed: {0}", title),
            AnnounceRemovedEmpty = ArcLocalization.Text(localization, "arc.AgentPlan.AnnounceRemovedEmpty", d.AnnounceRemovedEmpty),
            AnnounceAdded = ArcLocalization.Text(localization, "arc.AgentPlan.AnnounceAdded", d.AnnounceAdded),
            AnnouncePlanning = ArcLocalization.Text(localization, "arc.AgentPlan.AnnouncePlanning", d.AnnouncePlanning),
            AnnounceSuggested = title => ArcLocalization.Text(localization, "arc.AgentPlan.AnnounceSuggested",
                "The agent suggested a step: {0}. You can edit, move or remove it before you approve.", title),
            AnnounceApproved = count => count == 1
                ? ArcLocalization.Text(localization, "arc.AgentPlan.AnnounceApprovedOne", "Plan approved. Running 1 step.")
                : ArcLocalization.Text(localization, "arc.AgentPlan.AnnounceApproved", "Plan approved. Running {0} steps.", count),
            AnnounceSimulated = ArcLocalization.Text(localization, "arc.AgentPlan.AnnounceSimulated", d.AnnounceSimulated),
            AnnounceDone = title => ArcLocalization.Text(localization, "arc.AgentPlan.AnnounceDone", "Step done: {0}", title),
            AnnounceInserted = title => ArcLocalization.Text(localization, "arc.AgentPlan.AnnounceInserted", "New step from the agent: {0}", title),
            AnnounceFailed = (position, error) => string.IsNullOrWhiteSpace(error)
                ? ArcLocalization.Text(localization, "arc.AgentPlan.AnnounceFailedEmpty", "Step {0} failed. Retry it or skip it.", position)
                : ArcLocalization.Text(localization, "arc.AgentPlan.AnnounceFailed", "Step {0} failed: {1}. Retry it or skip it.", position, error),
            AnnounceRetrying = title => ArcLocalization.Text(localization, "arc.AgentPlan.AnnounceRetrying", "Retrying: {0}", title),
            AnnounceSkipped = title => ArcLocalization.Text(localization, "arc.AgentPlan.AnnounceSkipped", "Skipped: {0}", title),
            AnnouncePaused = ArcLocalization.Text(localization, "arc.AgentPlan.AnnouncePaused", d.AnnouncePaused),
            AnnounceResumed = ArcLocalization.Text(localization, "arc.AgentPlan.AnnounceResumed", d.AnnounceResumed),
            AnnounceFinished = (total, summary) => string.IsNullOrWhiteSpace(summary)
                ? ArcLocalization.Text(localization, "arc.AgentPlan.AnnounceFinishedNoSummary", "Plan finished in {0}.", total)
                : ArcLocalization.Text(localization, "arc.AgentPlan.AnnounceFinished", "Plan finished in {0}. {1}", total, summary),
            AnnounceBackToDraft = ArcLocalization.Text(localization, "arc.AgentPlan.AnnounceBackToDraft", d.AnnounceBackToDraft),
        };
    }

    /// <summary>The bold word that starts the header ("Plan").</summary>
    public string Heading { get; init; } = "Plan";

    /// <summary>What separates <see cref="Heading"/> from the step count.</summary>
    public string HeadingSeparator { get; init; } = " · ";

    /// <summary>The step count after the heading; the argument is the number of steps ("6 steps", "1 step").</summary>
    public Func<int, string> StepCount { get; init; } =
        count => count == 1
            ? string.Create(CultureInfo.CurrentCulture, $"{count} step")
            : string.Create(CultureInfo.CurrentCulture, $"{count} steps");

    /// <summary>The run position on the right of the header; arguments are current step (1-based) and count.</summary>
    public Func<int, int, string> Position { get; init; } =
        (current, count) => string.Create(CultureInfo.CurrentCulture, $"{current} of {count}");

    /// <summary>The plan's accessible name; arguments are the model's name (null without a model) and the goal.</summary>
    public Func<string?, string?, string> PlanName { get; init; } = (model, goal) =>
    {
        string who = string.IsNullOrWhiteSpace(model) ? "Plan" : model + " plan";
        return string.IsNullOrWhiteSpace(goal) ? who : who + ": " + goal;
    };

    /// <summary>The accessible name of the list of steps.</summary>
    public string StepsName { get; init; } = "Plan steps";

    /// <summary>The accessible name of a step's activity lines.</summary>
    public string ActivityName { get; init; } = "Activity";

    /// <summary>The placeholder of an empty step title.</summary>
    public string TitlePlaceholder { get; init; } = "Describe the step";

    /// <summary>The accessible name of a step's title field; argument is the 1-based position.</summary>
    public Func<int, string> TitleName { get; init; } =
        position => string.Create(CultureInfo.CurrentCulture, $"Step {position}");

    /// <summary>The accessible name of a step's drag handle; arguments are its 1-based position and title.</summary>
    public Func<int, string, string> MoveName { get; init; } =
        (position, title) => string.Create(CultureInfo.CurrentCulture, $"Move step {position}: {title}");

    /// <summary>The accessible name of a step's remove button; arguments are its 1-based position and title.</summary>
    public Func<int, string, string> RemoveName { get; init; } =
        (position, title) => string.Create(CultureInfo.CurrentCulture, $"Remove step {position}: {title}");

    /// <summary>The hidden hint that describes every title field, drag handle and remove button.</summary>
    public string EditHint { get; init; } =
        "Hold Alt and press the up or down arrow to move a step, or use the arrows on its handle. Escape undoes a rename.";

    /// <summary>The sentence shown while the draft has no steps.</summary>
    public string EmptyPlan { get; init; } = "Nothing is planned yet. Add a step, or let the agent keep planning.";

    /// <summary>The button under the steps that adds an empty one.</summary>
    public string AddStep { get; init; } = "Add step";

    /// <summary>The button that asks the agent for one more step.</summary>
    public string KeepPlanning { get; init; } = "Keep planning";

    /// <summary>The button that approves the draft and starts the run.</summary>
    public string Approve { get; init; } = "Approve plan";

    /// <summary>The button that pauses the run.</summary>
    public string Pause { get; init; } = "Pause";

    /// <summary>The button that resumes a paused run.</summary>
    public string Resume { get; init; } = "Resume";

    /// <summary>The button that runs a failed step again.</summary>
    public string Retry { get; init; } = "Retry";

    /// <summary>The button that leaves a failed step.</summary>
    public string Skip { get; init; } = "Skip";

    /// <summary>The button that goes back to the draft once the plan is done.</summary>
    public string StartOver { get; init; } = "Start over";

    /// <summary>The note of a suggested step (<see cref="AgentPlanNoteKind.Suggested"/>).</summary>
    public string Suggested { get; init; } = "Suggested";

    /// <summary>The note of a step the agent inserted while running (<see cref="AgentPlanNoteKind.AddedByAgent"/>).</summary>
    public string AddedByAgent { get; init; } = "Added by agent";

    /// <summary>The word before a failed step's reason.</summary>
    public string FailedPrefix { get; init; } = "Failed";

    /// <summary>The word on the right of a skipped step.</summary>
    public string SkippedTag { get; init; } = "Skipped";

    /// <summary>The state words read before each title while the plan runs.</summary>
    public string StatePending { get; init; } = "Pending";
    public string StateActive { get; init; } = "In progress";
    public string StateDone { get; init; } = "Done";
    public string StateFailed { get; init; } = "Failed";
    public string StateSkipped { get; init; } = "Skipped";

    /// <summary>The footer while a step runs; argument is the current step's 1-based position.</summary>
    public Func<int, string> Working { get; init; } =
        position => string.Create(CultureInfo.CurrentCulture, $"Working on step {position}");

    /// <summary>The footer while paused; argument is the 1-based position of the paused step.</summary>
    public Func<int, string> Paused { get; init; } =
        position => string.Create(CultureInfo.CurrentCulture, $"Paused at step {position}");

    /// <summary>The footer while a failed step waits for Retry or Skip; argument is its 1-based position.</summary>
    public Func<int, string> Failed { get; init; } =
        position => string.Create(CultureInfo.CurrentCulture, $"Step {position} failed");

    /// <summary>The bold start of the done line; argument is the formatted total time.</summary>
    public Func<string, string> DoneIn { get; init; } = total => $"Done in {total}.";

    /// <summary>The accessible name of the progress line.</summary>
    public string ProgressName { get; init; } = "Plan progress";

    /// <summary>The progress line's value text; arguments are finished steps (done or skipped) and total count.</summary>
    public Func<int, int, string> ProgressValue { get; init; } =
        (finished, count) => string.Create(CultureInfo.CurrentCulture, $"{finished} of {count} steps finished");

    /// <summary>Formats a step or total duration ("23s", "1m 07s").</summary>
    public Func<TimeSpan, string> Duration { get; init; } = AgentPlanFormat.Duration;

    // Announcements (one polite live region) ------------------------------------------------------------------------

    public Func<string, string> AnnounceRenamed { get; init; } = title => $"Step renamed to {title}";

    public Func<int, int, string> AnnounceMoved { get; init; } =
        (position, count) => string.Create(CultureInfo.CurrentCulture, $"Step moved to position {position} of {count}");

    public Func<string, string> AnnounceRemoved { get; init; } = title => $"Removed: {title}";

    public string AnnounceRemovedEmpty { get; init; } = "Removed an empty step";

    public string AnnounceAdded { get; init; } = "Added a new step";

    public string AnnouncePlanning { get; init; } = "Asking the agent for one more step";

    public Func<string, string> AnnounceSuggested { get; init; } =
        title => $"The agent suggested a step: {title}. You can edit, move or remove it before you approve.";

    public Func<int, string> AnnounceApproved { get; init; } = count => count == 1
        ? "Plan approved. Running 1 step."
        : string.Create(CultureInfo.CurrentCulture, $"Plan approved. Running {count} steps.");

    public string AnnounceSimulated { get; init; } = "This run is simulated.";

    public Func<string, string> AnnounceDone { get; init; } = title => $"Step done: {title}";

    public Func<string, string> AnnounceInserted { get; init; } = title => $"New step from the agent: {title}";

    public Func<int, string, string> AnnounceFailed { get; init; } = (position, error) => string.IsNullOrWhiteSpace(error)
        ? string.Create(CultureInfo.CurrentCulture, $"Step {position} failed. Retry it or skip it.")
        : string.Create(CultureInfo.CurrentCulture, $"Step {position} failed: {error}. Retry it or skip it.");

    public Func<string, string> AnnounceRetrying { get; init; } = title => $"Retrying: {title}";

    public Func<string, string> AnnounceSkipped { get; init; } = title => $"Skipped: {title}";

    public string AnnouncePaused { get; init; } = "Plan paused";

    public string AnnounceResumed { get; init; } = "Plan resumed";

    public Func<string, string?, string> AnnounceFinished { get; init; } = (total, summary) => string.IsNullOrWhiteSpace(summary)
        ? $"Plan finished in {total}."
        : $"Plan finished in {total}. {summary}";

    public string AnnounceBackToDraft { get; init; } = "Plan reset to the draft";

    /// <summary>The state word of <paramref name="state"/>.</summary>
    public string StateWord(AgentPlanStepState state) => state switch
    {
        AgentPlanStepState.Running => StateActive,
        AgentPlanStepState.Done => StateDone,
        AgentPlanStepState.Failed => StateFailed,
        AgentPlanStepState.Skipped => StateSkipped,
        _ => StatePending,
    };
}
