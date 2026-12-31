using System;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="AgentCursor"/> shows or says, in English by default (1:1 port of <c>TKCode.Arc.AgentCursorLabels</c>).
/// Replace the whole object to localize or reword; texts that hold a name or a count are format functions.
/// </summary>
public sealed class AgentCursorLabels
{
    /// <summary>The English defaults.</summary>
    public static AgentCursorLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static AgentCursorLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static AgentCursorLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static AgentCursorLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new AgentCursorLabels
        {
            Agent = ArcLocalization.Text(localization, "arc.AgentCursor.Agent", d.Agent),
            Idle = agent => ArcLocalization.Text(localization, "arc.AgentCursor.Idle", "{0} can edit this doc", agent),
            Reading = agent => ArcLocalization.Text(localization, "arc.AgentCursor.Reading", "{0} is reading", agent),
            Rewriting = ArcLocalization.Text(localization, "arc.AgentCursor.Rewriting", d.Rewriting),
            AddingHeading = ArcLocalization.Text(localization, "arc.AgentCursor.AddingHeading", d.AddingHeading),
            AddingParagraph = ArcLocalization.Text(localization, "arc.AgentCursor.AddingParagraph", d.AddingParagraph),
            FixingTypo = ArcLocalization.Text(localization, "arc.AgentCursor.FixingTypo", d.FixingTypo),
            Ready = count => count == 1
                ? ArcLocalization.Text(localization, "arc.AgentCursor.ReadyOne", "1 edit ready")
                : ArcLocalization.Text(localization, "arc.AgentCursor.Ready", "{0} edits ready", count),
            ReadDoc = ArcLocalization.Text(localization, "arc.AgentCursor.ReadDoc", d.ReadDoc),
            Dropped = ArcLocalization.Text(localization, "arc.AgentCursor.Dropped", d.Dropped),
            BeforeEdits = ArcLocalization.Text(localization, "arc.AgentCursor.BeforeEdits", d.BeforeEdits),
            ReviewReady = ArcLocalization.Text(localization, "arc.AgentCursor.ReviewReady", d.ReviewReady),
            Edits = ArcLocalization.Text(localization, "arc.AgentCursor.Edits", d.Edits),
            AcceptedEdits = ArcLocalization.Text(localization, "arc.AgentCursor.AcceptedEdits", d.AcceptedEdits),
            UndidEdits = ArcLocalization.Text(localization, "arc.AgentCursor.UndidEdits", d.UndidEdits),
            AcceptShort = ArcLocalization.Text(localization, "arc.AgentCursor.AcceptShort", d.AcceptShort),
            Accepted = ArcLocalization.Text(localization, "arc.AgentCursor.Accepted", d.Accepted),
            AcceptedBy = name => ArcLocalization.Text(localization, "arc.AgentCursor.AcceptedBy", "{0} accepted the changes", name),
            Reverted = ArcLocalization.Text(localization, "arc.AgentCursor.Reverted", d.Reverted),
            Stopped = ArcLocalization.Text(localization, "arc.AgentCursor.Stopped", d.Stopped),
            Paused = ArcLocalization.Text(localization, "arc.AgentCursor.Paused", d.Paused),
            TakenOver = ArcLocalization.Text(localization, "arc.AgentCursor.TakenOver", d.TakenOver),
            Empty = ArcLocalization.Text(localization, "arc.AgentCursor.Empty", d.Empty),
            Error = ArcLocalization.Text(localization, "arc.AgentCursor.Error", d.Error),
            Changes = count => count == 1
                ? ArcLocalization.Text(localization, "arc.AgentCursor.ChangesOne", "1 change")
                : ArcLocalization.Text(localization, "arc.AgentCursor.Changes", "{0} changes", count),
            By = agent => ArcLocalization.Text(localization, "arc.AgentCursor.By", "by {0}", agent),
            Undo = ArcLocalization.Text(localization, "arc.AgentCursor.Undo", d.Undo),
            Accept = ArcLocalization.Text(localization, "arc.AgentCursor.Accept", d.Accept),
            Ask = agent => ArcLocalization.Text(localization, "arc.AgentCursor.Ask", "Ask {0}", agent),
            Stop = ArcLocalization.Text(localization, "arc.AgentCursor.Stop", d.Stop),
            Pause = ArcLocalization.Text(localization, "arc.AgentCursor.Pause", d.Pause),
            Resume = ArcLocalization.Text(localization, "arc.AgentCursor.Resume", d.Resume),
            TakeOver = ArcLocalization.Text(localization, "arc.AgentCursor.TakeOver", d.TakeOver),
            RunAgain = ArcLocalization.Text(localization, "arc.AgentCursor.RunAgain", d.RunAgain),
            Retry = ArcLocalization.Text(localization, "arc.AgentCursor.Retry", d.Retry),
            Simulated = ArcLocalization.Text(localization, "arc.AgentCursor.Simulated", d.Simulated),
            Document = ArcLocalization.Text(localization, "arc.AgentCursor.Document", d.Document),
            Review = ArcLocalization.Text(localization, "arc.AgentCursor.Review", d.Review),
        };
    }

    /// <summary>The agent's name when the agent has none (on its cursor and in the statuses).</summary>
    public string Agent { get; init; } = "Agent";

    public string ReadDoc { get; init; } = "Reading the doc";
    public string Dropped { get; init; } = "Connection lost";
    public string BeforeEdits { get; init; } = "Stopped before any edits";
    public string ReviewReady { get; init; } = "{0} edits ready for review";
    public string Edits { get; init; } = "{0} edits";
    public string AcceptedEdits { get; init; } = "Accepted {0} edits";
    public string UndidEdits { get; init; } = "Undid {0} edits";
    public string AcceptShort { get; init; } = "Accept";

    /// <summary>The status before a run, from the agent's name: "Agent can edit this doc".</summary>
    public Func<string, string> Idle { get; init; } = static agent => agent + " can edit this doc";

    /// <summary>The status while the agent reads, from its name: "Agent is reading".</summary>
    public Func<string, string> Reading { get; init; } = static agent => agent + " is reading";

    /// <summary>The status of a rewrite with no description of its own.</summary>
    public string Rewriting { get; init; } = "Rewriting a paragraph";

    /// <summary>The status of an inserted heading with no description of its own.</summary>
    public string AddingHeading { get; init; } = "Adding a heading";

    /// <summary>The status of an inserted paragraph with no description of its own.</summary>
    public string AddingParagraph { get; init; } = "Adding a paragraph";

    /// <summary>The status of a fix with no description of its own.</summary>
    public string FixingTypo { get; init; } = "Fixing a typo";

    /// <summary>The status once the edits are done, from their count: "3 edits ready".</summary>
    public Func<int, string> Ready { get; init; } = static count => count == 1 ? "1 edit ready" : count + " edits ready";

    /// <summary>The status after the changes were accepted.</summary>
    public string Accepted { get; init; } = "Changes accepted";

    /// <summary>The status after the collaborator accepted the changes, from their first name: "Maya accepted the changes".</summary>
    public Func<string, string> AcceptedBy { get; init; } = static name => name + " accepted the changes";

    /// <summary>The status after the changes were undone.</summary>
    public string Reverted { get; init; } = "Changes undone";

    /// <summary>The status after Stop.</summary>
    public string Stopped { get; init; } = "Stopped";

    /// <summary>The status while paused by the user.</summary>
    public string Paused { get; init; } = "Paused";

    /// <summary>The status while the user has taken over live editing.</summary>
    public string TakenOver { get; init; } = "Editing manually";

    /// <summary>The status when the agent had nothing to change.</summary>
    public string Empty { get; init; } = "No changes needed";

    /// <summary>The status when the edits could not be fetched.</summary>
    public string Error { get; init; } = "Couldn't get the edits";

    /// <summary>The review bar's count: "3 changes".</summary>
    public Func<int, string> Changes { get; init; } = static count => count == 1 ? "1 change" : count + " changes";

    /// <summary>What follows the count in the review bar on a wide card, from the agent's name: "by Agent".</summary>
    public Func<string, string> By { get; init; } = static agent => "by " + agent;

    /// <summary>The review bar's Undo button.</summary>
    public string Undo { get; init; } = "Undo";

    /// <summary>The review bar's Accept button.</summary>
    public string Accept { get; init; } = "Accept changes";

    /// <summary>The header's button before a run when it does not start on its own, from the agent's name: "Ask Agent".</summary>
    public Func<string, string> Ask { get; init; } = static agent => "Ask " + agent;

    /// <summary>The header's button while the agent works.</summary>
    public string Stop { get; init; } = "Stop";

    /// <summary>The header's button to pause the active run.</summary>
    public string Pause { get; init; } = "Pause";

    /// <summary>The header's button to resume a paused or taken-over run.</summary>
    public string Resume { get; init; } = "Resume";

    /// <summary>The header's button to take over live editing from the agent.</summary>
    public string TakeOver { get; init; } = "Take over";

    /// <summary>The header's button after a run.</summary>
    public string RunAgain { get; init; } = "Run again";

    /// <summary>The header's button after a failed run.</summary>
    public string Retry { get; init; } = "Retry";

    /// <summary>Added to every announcement of a simulated run.</summary>
    public string Simulated { get; init; } = "Simulated, nothing was saved";

    /// <summary>The accessible name of the document.</summary>
    public string Document { get; init; } = "Document";

    /// <summary>The accessible name of the review bar.</summary>
    public string Review { get; init; } = "Review changes";
}
