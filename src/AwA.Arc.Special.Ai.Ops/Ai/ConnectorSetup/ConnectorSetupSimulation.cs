using System;
using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// The apps a <see cref="ConnectorSetup"/> lists and optionally plays on its own while the caller sets no
/// <see cref="ConnectorSetup.Connectors"/>: the assistant's name, the apps, the ones already connected, and a scripted run
/// of connects (one of them can fail first, then succeed on retry).
/// </summary>
public sealed class ConnectorSetupSimulation
{
    internal bool Workspace { get; private init; }

    /// <summary>Eight offline workspace connectors. GitHub and Google Drive start connected.</summary>
    public static ConnectorSetupSimulation CreateWorkspace() => new()
    {
        Workspace = true,
        AssistantName = "Claude",
        Connected = ["github", "drive"],
        Apps =
        [
            new("slack", "Slack", "Search threads", ConnectorMarkKind.Chat, "northwind.slack.com",
                ["Read messages in public channels", "Search message history", "Post replies as Claude"])
            {
                Glyph = AiMarks.Slack, Host = "slack.com", SyncCount = 1204, SyncNoun = "messages",
                Keywords = ["channels", "chat", "messages"],
            },
            new("github", "GitHub", "Read code", ConnectorMarkKind.Code, "northwind-labs",
                ["Read code in 12 repositories", "Read and write issues", "Comment on pull requests"])
            {
                Glyph = AiMarks.GitHub, Host = "github.com", SyncCount = 342, SyncNoun = "pull requests",
                Keywords = ["git", "repositories", "code", "pull requests"],
            },
            new("notion", "Notion", "Find pages", ConnectorMarkKind.Docs, "Northwind HQ",
                ["Read pages shared with Claude", "Search workspace content", "Create pages in Drafts"])
            {
                Glyph = AiMarks.Notion, Host = "notion.so", SyncCount = 2318, SyncNoun = "pages",
                Keywords = ["docs", "wiki", "notes"],
            },
            new("drive", "Google Drive", "Find docs", ConnectorMarkKind.Drive, "maya@northwind.co",
                ["View files you open or share", "Search file names and content", "Export files to PDF"])
            {
                Glyph = AiMarks.Drive, Host = "accounts.google.com", SyncCount = 5612, SyncNoun = "files",
                Keywords = ["docs", "sheets", "slides", "storage", "files"],
            },
            new("linear", "Linear", "Manage issues", ConnectorMarkKind.Issues, "Northwind · NOR",
                ["Read issues and projects", "Create and update issues", "Comment on issues"])
            {
                Glyph = AiMarks.LinearMono, Host = "linear.app", SyncCount = 864, SyncNoun = "issues",
                Keywords = ["projects", "tasks", "tickets"],
            },
            new("jira", "Jira", "Track tickets", ConnectorMarkKind.Issues, "northwind.atlassian.net",
                ["Read issues in 4 projects", "Transition issue status", "Add comments and worklogs"])
            {
                Glyph = AiMarks.Jira, Host = "atlassian.com", SyncCount = 1977, SyncNoun = "issues",
                Keywords = ["atlassian", "issues", "tasks"],
            },
            new("salesforce", "Salesforce", "Find accounts", ConnectorMarkKind.Crm, "Northwind Traders",
                ["Read accounts and contacts", "Read opportunities", "Log activity on records"])
            {
                Glyph = AiMarks.Salesforce, Host = "salesforce.com", SyncCount = 428, SyncNoun = "opportunities",
                Keywords = ["crm", "contacts", "opportunities"],
            },
            new("hubspot", "HubSpot", "View contacts", ConnectorMarkKind.Crm, "Portal 24019837",
                ["Read contacts and companies", "Read deals and pipelines", "Create notes on records"])
            {
                Glyph = AiMarks.HubSpot, Host = "hubspot.com", SyncCount = 3140, SyncNoun = "contacts",
                Keywords = ["crm", "deals", "sales"],
            },
        ],
    };

    /// <summary>The assistant's name in the texts (the card's own <see cref="ConnectorSetup.AssistantName"/> wins).</summary>
    public string? AssistantName { get; set; }

    /// <summary>The apps, in order.</summary>
    public IReadOnlyList<ConnectorApp>? Apps { get; set; }

    /// <summary>The ids connected when the card first shows (the card's own <see cref="ConnectorSetup.ConnectedIds"/> wins).</summary>
    public IReadOnlyList<string>? Connected { get; set; }

    /// <summary>The scripted run, in order: each step waits its pause, then connects its app if it is idle or failed.</summary>
    public IList<ConnectorSetupSimulationStep>? Steps { get; set; }

    /// <summary>
    /// Creates the canonical 8-app Atlas showcase simulation matching official <c>TKCode.Arc</c>:
    /// <c>code</c> and <c>drive</c> start connected, and the scripted run connects <c>chat</c>, fails <c>crm</c> with
    /// "Needs admin approval", then retries <c>crm</c> to completion.
    /// </summary>
    public static ConnectorSetupSimulation CreateDefault() => new()
    {
        AssistantName = "Atlas",
        Apps =
        [
            new("chat", "Chat", "Channels, threads and direct messages", ConnectorMarkKind.Chat, "tailspin.chat",
                ["Read channels and threads you belong to", "Post replies as Atlas when asked"])
            {
                Host = "chat.tailspin.dev",
                SyncCount = 1240,
                SyncNoun = "messages",
                Keywords = ["slack", "messages", "team", "dm"],
            },
            new("code", "Code Host", "Repositories, pull requests and release tags", ConnectorMarkKind.Code, "tailspin-toys",
                ["Read repositories, commits and diffs", "Open draft pull requests for review"])
            {
                Host = "git.tailspin.dev",
                SyncCount = 86,
                SyncNoun = "repositories",
                Keywords = ["github", "git", "pr", "repos"],
            },
            new("docs", "Docs & Wiki", "Specs, meeting notes and team handbooks", ConnectorMarkKind.Docs, "tailspin-wiki",
                ["Search pages and linked notes", "Draft new docs in shared spaces"])
            {
                Host = "docs.tailspin.dev",
                SyncCount = 312,
                SyncNoun = "pages",
                Keywords = ["notion", "wiki", "notes"],
            },
            new("drive", "File Drive", "Shared folders, PDFs and spreadsheets", ConnectorMarkKind.Drive, "maya@tailspin.dev",
                ["Read files shared with your account", "Summarize PDFs and spreadsheets"])
            {
                Host = "drive.tailspin.dev",
                SyncCount = 540,
                SyncNoun = "files",
                Keywords = ["files", "storage", "pdf", "sheets"],
            },
            new("issues", "Issue Tracker", "Project sprints, bugs and triage queues", ConnectorMarkKind.Issues, "tailspin-eng",
                ["Read issues, sprints and comments", "Create and label triage tickets"])
            {
                Host = "issues.tailspin.dev",
                SyncCount = 418,
                SyncNoun = "tickets",
                Keywords = ["linear", "jira", "tickets", "bugs"],
            },
            new("calendar", "Calendar", "Events, availability and meeting invites", ConnectorMarkKind.Calendar, "maya@tailspin.dev",
                ["Check free/busy availability", "Draft meeting invites for approval"])
            {
                Host = "cal.tailspin.dev",
                SyncCount = 94,
                SyncNoun = "events",
                Keywords = ["schedule", "meetings", "invites"],
            },
            new("mail", "Mail", "Inbox threads, drafts and attachments", ConnectorMarkKind.Mail, "maya@tailspin.dev",
                ["Search inbox threads you can see", "Save reply drafts without sending"])
            {
                Host = "mail.tailspin.dev",
                SyncCount = 1860,
                SyncNoun = "threads",
                Keywords = ["email", "inbox", "gmail"],
            },
            new("crm", "CRM", "Accounts, deals and customer activity", ConnectorMarkKind.Crm, "tailspin-sales",
                ["Read account timelines and notes", "Log call summaries to open deals"])
            {
                Host = "crm.tailspin.dev",
                SyncCount = 620,
                SyncNoun = "accounts",
                Keywords = ["sales", "customers", "deals"],
            },
        ],
        Connected = ["code", "drive"],
        Steps =
        [
            new("chat", TimeSpan.FromMilliseconds(900)),
            new("crm", TimeSpan.FromMilliseconds(1100), failure: "Needs admin approval"),
            new("crm", TimeSpan.FromMilliseconds(1400)),
        ],
    };
}

/// <summary>One step of the scripted run of a <see cref="ConnectorSetupSimulation"/>.</summary>
public sealed class ConnectorSetupSimulationStep
{
    /// <summary>Creates an empty step.</summary>
    public ConnectorSetupSimulationStep()
    {
    }

    /// <summary>Creates a step.</summary>
    /// <param name="appId">The <see cref="ConnectorApp.Id"/> it connects.</param>
    /// <param name="pause">The wait before it.</param>
    /// <param name="failure">The reason this attempt fails after approval, or null to succeed.</param>
    public ConnectorSetupSimulationStep(string appId, TimeSpan pause, string? failure = null)
    {
        AppId = appId;
        Pause = pause;
        Failure = failure;
    }

    /// <summary>The <see cref="ConnectorApp.Id"/> it connects; a step whose app is connecting or connected is skipped.</summary>
    public string AppId { get; set; } = string.Empty;

    /// <summary>The wait before the step.</summary>
    public TimeSpan Pause { get; set; } = TimeSpan.FromMilliseconds(1200);

    /// <summary>The reason this attempt fails after approval ("Needs admin approval"), or null to succeed.</summary>
    public string? Failure { get; set; }
}

/// <summary>Pacing constants for the simulated OAuth flow matching official <c>TKCode.Arc.ConnectorSetupSimulatedFlow</c>.</summary>
internal static class ConnectorSetupSimulatedFlow
{
    public static readonly TimeSpan RedirectTime = TimeSpan.FromMilliseconds(700);
    public static readonly TimeSpan AuthorizeTime = TimeSpan.FromMilliseconds(900);
    public static readonly TimeSpan SyncTick = TimeSpan.FromMilliseconds(40);
    public const int SyncTicks = 36;
    public static readonly TimeSpan DisconnectTime = TimeSpan.FromMilliseconds(600);
}
