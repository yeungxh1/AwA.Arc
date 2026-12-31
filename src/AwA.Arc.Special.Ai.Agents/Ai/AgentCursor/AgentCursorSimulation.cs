using System.Collections.Generic;
using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A document session an <see cref="AgentCursor"/> plays without an agent, from data you give it: the document,
/// the edits the agent makes, the agent and a teammate who reads along, and the muted line under the title
/// (1:1 port of <c>TKCode.Arc.AgentCursorSimulation</c>).
/// </summary>
public sealed class AgentCursorSimulation
{
    /// <summary>Default warm coral cursor tint matching the canonical Arc reference session (<c>#E07A45</c>).</summary>
    public static readonly Color DefaultAgentColor = new(0xE0 / 255f, 0x7A / 255f, 0x45 / 255f, 1f);

    /// <summary>The document as title, heading and paragraph blocks with stable ids.</summary>
    public IReadOnlyList<AgentCursorBlock>? Blocks { get; set; }

    /// <summary>The edits the agent makes, in order (rewrite, insert, fix).</summary>
    public IReadOnlyList<AgentCursorEdit>? Edits { get; set; }

    /// <summary>The agent: its name on the cursor, its mark and its color.</summary>
    public AgentCursorAgent? Agent { get; set; }

    /// <summary>The teammate who reads along and accepts when the session loops.</summary>
    public AgentCursorCollaborator? Collaborator { get; set; }

    /// <summary>A muted line under the title, such as the owner and a target date.</summary>
    public string? Meta { get; set; }

    internal bool LaunchBrief { get; private init; }
    internal bool ConnectionError { get; private init; }

    /// <summary>Collaborative edit of a metered-billing launch brief. The error scenario fails before any edits.</summary>
    public static AgentCursorSimulation CreateBillingLaunch(bool connectionError = false) => new()
    {
        LaunchBrief = true,
        ConnectionError = connectionError,
        Meta = "Emma Collins · Target Nov 18, 2026",
        Agent = new("Claude", AiMarks.Claude, Color.FromRgb(219, 116, 79)),
        Collaborator = new("Emma Collins", Color.FromRgb(13, 100, 221)),
        Blocks =
        [
            new("title", AgentCursorBlockKind.Title, "Usage-based billing launch"),
            new("summary", AgentCursorBlockKind.Paragraph, "Team plans move to metered billing on November 18."),
            new("goals-heading", AgentCursorBlockKind.Heading, "Goals"),
            new("goals", AgentCursorBlockKind.Paragraph,
                "We want to make it easier for customers to see what they owe before the invoice arrives."),
            new("rollout", AgentCursorBlockKind.Paragraph,
                "Start with 5% of workpsaces. Expand to all teams on December 2."),
        ],
        Edits =
        [
            AgentCursorEdit.Rewrite("goals", "Show live usage and send alerts before teams hit their budget.", "Rewriting goals"),
            AgentCursorEdit.Insert("goals", AgentCursorBlockKind.Heading, "Rollout", "rollout-heading", "Adding heading"),
            AgentCursorEdit.Fix("rollout", "workpsaces", "workspaces", "Fixing a typo"),
        ],
    };

    /// <summary>Creates the canonical Arc reference launch brief session (rewrite, insert heading, typo fix).</summary>
    public static AgentCursorSimulation CreateDefault() => new()
    {
        Meta = "Maya Ortiz · Target date Nov 14",
        Agent = new AgentCursorAgent("Claude Opus 5.5", ArcIcons.Sparkles, DefaultAgentColor),
        Collaborator = new AgentCursorCollaborator("Maya Ortiz"),
        Blocks =
        [
            new("title", AgentCursorBlockKind.Title, "Launch brief: Shared inbox"),
            new("summary-heading", AgentCursorBlockKind.Heading, "Summary"),
            new("summary", AgentCursorBlockKind.Paragraph,
                "Shared inbox is a new place where the whole team is able to answer customer email together. In this release we are adding assignment, internal notes and a status for every thread, so that nothing gets lost when somebody happens to be out of the office."),
            new("goals-heading", AgentCursorBlockKind.Heading, "Goals"),
            new("goals", AgentCursorBlockKind.Paragraph,
                "Cut the time to a first reply for teams of five to twenty people, and make it obvious who owns each conversation."),
            new("rollout", AgentCursorBlockKind.Paragraph,
                "Beta workspaces get it on Nov 3 and everyone on Nov 14, with a short in-app tour and a help center artcle."),
        ],
        Edits =
        [
            AgentCursorEdit.Rewrite(
                "summary",
                "Shared inbox lets a team answer customer email together. This release adds assignment, internal notes and a status on every thread, so nothing slips when someone is away.",
                "Tightening the summary"),
            AgentCursorEdit.Insert(
                "goals",
                AgentCursorBlockKind.Heading,
                "Rollout",
                "rollout-heading",
                "Adding a Rollout heading"),
            AgentCursorEdit.Fix(
                "rollout",
                "artcle",
                "article",
                "Fixing a typo"),
        ],
    };
}
