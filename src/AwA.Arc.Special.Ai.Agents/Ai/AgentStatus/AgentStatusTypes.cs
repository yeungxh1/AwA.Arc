using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Live run state displayed by <see cref="AgentStatus"/>.</summary>
public enum AgentStatusRunState
{
    /// <summary>Nothing runs: the pill reads "Ready" and shows only the agent's mark.</summary>
    Idle = 0,

    /// <summary>The agent works: the ring spins, the activity shimmers and the timer counts.</summary>
    Running = 1,

    /// <summary>Alias for <see cref="Running"/> matching official <c>TKCode.Arc.AgentStatusRunState.Working</c>.</summary>
    Working = Running,

    /// <summary>The run is paused: the ring and the timer freeze and the label reads "Paused".</summary>
    Paused = 2,

    /// <summary>The agent waits for a person: an accent dot, the request as the label, and Approve and Deny.</summary>
    WaitingApproval = 3,

    /// <summary>Alias for <see cref="WaitingApproval"/> matching official <c>TKCode.Arc.AgentStatusRunState.NeedsInput</c>.</summary>
    NeedsInput = WaitingApproval,

    /// <summary>The run finished: the ring closes around a check and the label reads "Done in …".</summary>
    Completed = 4,

    /// <summary>Alias for <see cref="Completed"/> matching official <c>TKCode.Arc.AgentStatusRunState.Done</c>.</summary>
    Done = Completed,

    /// <summary>The run failed: the ring closes around a cross, the label is the failure, and Retry shows.</summary>
    Failed = 5,

    /// <summary>The run was stopped: a small square and "Stopped after …".</summary>
    Stopped = 6,
}

/// <summary>State of one step row inside the expanded <see cref="AgentStatus"/> drawer.</summary>
public enum AgentStatusStepState
{
    /// <summary>Not started; counts in the progress bar but is not listed.</summary>
    Pending,

    /// <summary>Running now; its label shimmers and its time counts in whole seconds.</summary>
    Active,

    /// <summary>Finished; listed with its duration ("1.9s").</summary>
    Done,

    /// <summary>Waiting for a person (an approval); its icon takes the accent color and its time counts.</summary>
    Waiting,

    /// <summary>Failed; its icon and segment take the danger color.</summary>
    Failed,

    /// <summary>Skipped or cancelled; listed in the muted color without a duration.</summary>
    Skipped,
}

/// <summary>
/// The actions an <see cref="AgentStatus"/> may offer. A button appears only while its action is allowed here and fits
/// the run's state (Pause while working, Resume while paused, Stop while working or paused, Approve and Deny while input
/// is needed, Retry after a failure, Open run always).
/// </summary>
[Flags]
public enum AgentStatusActions
{
    /// <summary>No action buttons.</summary>
    None = 0,

    /// <summary>Pause in the panel while working.</summary>
    Pause = 1,

    /// <summary>Resume in the panel while paused.</summary>
    Resume = 2,

    /// <summary>Stop in the panel while working or paused.</summary>
    Stop = 4,

    /// <summary>Approve, inline and in the panel, while input is needed.</summary>
    Approve = 8,

    /// <summary>Deny, inline and in the panel, while input is needed.</summary>
    Deny = 16,

    /// <summary>Retry, inline and in the panel, after a failure.</summary>
    Retry = 32,

    /// <summary>Open run in the panel, for a full log or trace view.</summary>
    OpenRun = 64,

    /// <summary>Every action.</summary>
    All = Pause | Resume | Stop | Approve | Deny | Retry | OpenRun,
}

/// <summary>Which edge of the pill the panel grows from.</summary>
public enum AgentStatusPanelAlignment
{
    /// <summary>The panel's left edge stays on the pill's left edge.</summary>
    Start,

    /// <summary>The panel grows evenly to both sides of the pill's center.</summary>
    Center,

    /// <summary>The panel's right edge stays on the pill's right edge.</summary>
    End,
}

/// <summary>
/// Model or agent identity behind an <see cref="AgentStatus"/> run: display name, optional 24×24 SVG mark, and optional
/// mark tint color (null follows theme Foreground).
/// </summary>
public sealed record AgentStatusModel(
    string Name = "",
    SvgDocument? Mark = null,
    Color? MarkColor = null)
{
    public override string ToString() => Name;
}

/// <summary>
/// What an agent is doing now: a short present-tense label ("Reading 12 files"), an optional 24×24 stroked SVG icon, and
/// an optional count that ticks in place ("8 of 12"). While input is needed the label is the request, when done it is the
/// outcome that follows "Done in …", and after a failure it is the failure. Immutable: set a new instance to change it;
/// a new label or icon rolls in, a changed count only changes its digits.
/// </summary>
public sealed record AgentStatusActivity(
    string Label = "",
    SvgDocument? Icon = null,
    int? ProgressValue = null,
    int? ProgressTotal = null)
{
    /// <summary>True when both parts of the count are set.</summary>
    public bool HasProgress => ProgressValue is not null && ProgressTotal is not null;

    /// <summary>A copy with another count value (the label and icon stay, so the pill only changes digits).</summary>
    public AgentStatusActivity WithProgress(int value) => new(Label, Icon, value, ProgressTotal);

    /// <summary>True when <paramref name="other"/> shows the same label and icon, whatever its count.</summary>
    public bool IsSameActivity(AgentStatusActivity? other) =>
        other is not null && string.Equals(other.Label, Label, StringComparison.Ordinal) && ReferenceEquals(other.Icon, Icon);

    public override string ToString() => Label;
}

/// <summary>
/// One activity step shown inside <see cref="AgentStatus"/>. Preserves 100% positional backward compatibility with
/// <c>new AgentStatusStep(id, label, state, detail)</c> while supporting full <c>TKCode.Arc.AgentStatusStep</c>
/// metadata (<see cref="Icon"/>, <see cref="StartedAt"/>, <see cref="Duration"/>).
/// </summary>
public sealed record AgentStatusStep(
    string Id,
    string Label,
    AgentStatusStepState State,
    string? Detail = null)
{
    /// <summary>Optional 24×24 stroked SVG icon drawn at 16px before the label.</summary>
    public SvgDocument? Icon { get; init; }

    /// <summary>When an active or waiting step started; its time counts in whole seconds from here, leaving out paused/failed time.</summary>
    public DateTimeOffset? StartedAt { get; init; }

    /// <summary>How long a finished step took; shown with one decimal ("1.9s").</summary>
    public TimeSpan? Duration { get; init; }

    public override string ToString() => $"{State}: {Label}";
}

/// <summary>Payload delivered by <see cref="AgentStatus.OnAction"/> when any action button is activated.</summary>
public readonly record struct AgentStatusActionEvent(
    AgentStatusActions Action,
    AgentStatusRunState State);

/// <summary>
/// A scripted agent run for <see cref="AgentRunSimulation"/>: the agent, its steps with their timing, the outcome, and
/// the notices the simulation announces for each action.
/// </summary>
public sealed class AgentRunScenario
{
    /// <summary>A short id such as "coding".</summary>
    public string Id { get; init; } = string.Empty;

    internal bool IsExample { get; init; }

    /// <summary>The agent that runs.</summary>
    public AgentStatusModel Agent { get; init; } = new();

    /// <summary>The steps, in order.</summary>
    public IReadOnlyList<AgentRunScenarioStep> Steps { get; init; } = [];

    /// <summary>The outcome shown after "Done in …" ("5 files touched").</summary>
    public string Outcome { get; init; } = string.Empty;

    /// <summary>The outcome when an approval was denied; null uses <see cref="Outcome"/>.</summary>
    public string? DeniedOutcome { get; init; }

    /// <summary>The label the running step takes when the run is stopped.</summary>
    public string StoppedStepLabel { get; init; } = "Cancelled at your request";

    /// <summary>Announced after an approval.</summary>
    public string ApprovedNotice { get; init; } = "Approved. The action is only simulated here.";

    /// <summary>Announced after a denial.</summary>
    public string DeniedNotice { get; init; } = "Denied. Nothing else was run.";

    /// <summary>Announced after a pause.</summary>
    public string PausedNotice { get; init; } = "Paused. The run holds where it is.";

    /// <summary>Announced after a resume.</summary>
    public string ResumedNotice { get; init; } = "Resumed.";

    /// <summary>Announced after a retry.</summary>
    public string RetryNotice { get; init; } = "Trying the failed step again.";

    /// <summary>Announced after a stop.</summary>
    public string StoppedNotice { get; init; } = "Run stopped. Nothing else happens in this preview.";

    /// <summary>Announced after Open run.</summary>
    public string OpenRunNotice { get; init; } = "The run log would open here; this preview only simulates it.";

    public override string ToString() => Id;

    /// <summary>
    /// Gallery coding run with a live 12-test counter and approval for a simulated push
    /// in the interactive preview.
    /// </summary>
    public static AgentRunScenario CreateBilling() => new()
    {
        Id = "billing",
        IsExample = true,
        Agent = new AgentStatusModel("Claude Sonnet 5.5", AiMarks.Claude),
        Outcome = "6 files changed",
        DeniedOutcome = "6 files changed, push skipped",
        ApprovedNotice = "Approved. This push is simulated.",
        DeniedNotice = "Denied. Nothing was pushed.",
        Steps =
        [
            new() { Id = "scan", ActiveLabel = "Reading 12 files", DoneLabel = "Read 12 files", Icon = AgentStatusIcons.ReadFile, Duration = TimeSpan.FromMilliseconds(1917) },
            new() { Id = "lookup", ActiveLabel = "Searching for prorateInvoice", DoneLabel = "Found 4 call sites", Icon = ArcIcons.Search, Duration = TimeSpan.FromMilliseconds(1499) },
            new() { Id = "patch", ActiveLabel = "Editing src/billing/invoice.ts", DoneLabel = "Edited src/billing/invoice.ts", Icon = AgentStatusIcons.EditFile, Duration = TimeSpan.FromMilliseconds(2533) },
            new() { Id = "tests", ActiveLabel = "Updating 5 test files", DoneLabel = "Updated 5 test files", Icon = AgentStatusIcons.Files, Duration = TimeSpan.FromMilliseconds(1917) },
            new()
            {
                Id = "specs",
                ActiveLabel = "Running tests",
                DoneLabel = "Passed 12 of 12 tests",
                Icon = AgentStatusIcons.Tests,
                Duration = TimeSpan.FromMilliseconds(3316),
                ProgressTotal = 12,
                ProgressInterval = TimeSpan.FromMilliseconds(279),
            },
            new()
            {
                Id = "push",
                ActiveLabel = "Running git push",
                DoneLabel = "Pushed fix/proration-rounding",
                Icon = AgentStatusIcons.Command,
                Duration = TimeSpan.FromMilliseconds(1440),
                Request = "Needs your approval to run git push",
                WaitingLabel = "Waiting for approval to run git push",
                SkippedLabel = "Skipped git push",
            },
        ],
    };

    /// <summary>
    /// Gallery 5-step research run whose 3rd step fails once at 5 of 9 pages and completes on Retry
    /// in the interactive preview.
    /// </summary>
    public static AgentRunScenario CreateResearchBrief() => new()
    {
        Id = "brief",
        IsExample = true,
        Agent = new AgentStatusModel("Gemini 4 Argon", AiMarks.Gemini),
        Outcome = "9 sources cited",
        RetryNotice = "Trying the sources that did not load again.",
        Steps =
        [
            new() { Id = "plan", ActiveLabel = "Planning 4 research questions", DoneLabel = "Planned 4 questions", Icon = ArcIcons.ListChecks, Duration = TimeSpan.FromMilliseconds(1433) },
            new() { Id = "search", ActiveLabel = "Searching the web", DoneLabel = "Found 18 results", Icon = ArcIcons.Globe, Duration = TimeSpan.FromMilliseconds(1917) },
            new()
            {
                Id = "read",
                ActiveLabel = "Reading sources",
                DoneLabel = "Read 9 sources",
                Icon = ArcIcons.BookOpen,
                Duration = TimeSpan.FromMilliseconds(3273),
                ProgressTotal = 9,
                ProgressInterval = TimeSpan.FromMilliseconds(363),
                FailAtProgress = 5,
                Failure = "Fetch failed · 2 sources timed out",
                FailedLabel = "2 sources timed out",
                RetryDuration = TimeSpan.FromMilliseconds(1456),
            },
            new() { Id = "compare", ActiveLabel = "Comparing pricing across 5 vendors", DoneLabel = "Compared 5 vendors", Icon = ArcIcons.Search, Duration = TimeSpan.FromMilliseconds(2217) },
            new() { Id = "write", ActiveLabel = "Writing the brief", DoneLabel = "Wrote a 640 word brief", Icon = ArcIcons.SquarePen, Duration = TimeSpan.FromMilliseconds(2350) },
        ],
    };

    /// <summary>
    /// Canonical 6-step coding run with live 12-spec counter and a staging deploy approval gate
    /// (exact measured timings from official <c>TKCode.Arc</c>).
    /// </summary>
    public static AgentRunScenario CreateCoding() => new()
    {
        Id = "coding",
        Agent = new AgentStatusModel("Juniper Code 3", ArcIcons.Sparkles),
        Outcome = "5 files touched",
        DeniedOutcome = "5 files touched, not deployed",
        ApprovedNotice = "Approved. The deploy is only simulated here.",
        DeniedNotice = "Denied. Nothing was deployed.",
        Steps =
        [
            new() { Id = "scan", ActiveLabel = "Scanning 9 modules", DoneLabel = "Scanned 9 modules", Icon = ArcIcons.Search, Duration = TimeSpan.FromMilliseconds(1917) },
            new() { Id = "lookup", ActiveLabel = "Looking up parseDueDate", DoneLabel = "Located 3 usages", Icon = ArcIcons.FileText, Duration = TimeSpan.FromMilliseconds(1499) },
            new() { Id = "patch", ActiveLabel = "Patching lib/dates/parse-due.ts", DoneLabel = "Patched lib/dates/parse-due.ts", Icon = ArcIcons.FileCode, Duration = TimeSpan.FromMilliseconds(2533) },
            new() { Id = "tests", ActiveLabel = "Adjusting 4 test suites", DoneLabel = "Adjusted 4 test suites", Icon = ArcIcons.Terminal, Duration = TimeSpan.FromMilliseconds(1917) },
            new()
            {
                Id = "specs",
                ActiveLabel = "Checking specs",
                DoneLabel = "12 of 12 specs green",
                Icon = ArcIcons.ListChecks,
                Duration = TimeSpan.FromMilliseconds(3316),
                ProgressTotal = 12,
                ProgressInterval = TimeSpan.FromMilliseconds(279),
            },
            new()
            {
                Id = "deploy",
                ActiveLabel = "Deploying build 2.4.1",
                DoneLabel = "Deployed build 2.4.1",
                Icon = ArcIcons.CloudUpload,
                Duration = TimeSpan.FromMilliseconds(1440),
                Request = "Waiting on you to deploy to staging",
                WaitingLabel = "Approval needed to deploy to staging",
                SkippedLabel = "Deploy skipped",
            },
        ],
    };

    /// <summary>
    /// Canonical 5-step research run whose 3rd step fails once at 5 of 9 pages and completes on Retry
    /// (exact measured timings from official <c>TKCode.Arc</c>).
    /// </summary>
    public static AgentRunScenario CreateResearch() => new()
    {
        Id = "research",
        Agent = new AgentStatusModel("Atlas Scout 2", ArcIcons.Globe),
        Outcome = "8 pages cited",
        RetryNotice = "Trying the pages that did not load again.",
        Steps =
        [
            new() { Id = "plan", ActiveLabel = "Drafting 3 sub-questions", DoneLabel = "Drafted 3 sub-questions", Icon = ArcIcons.ListChecks, Duration = TimeSpan.FromMilliseconds(1433) },
            new() { Id = "search", ActiveLabel = "Querying 2 search engines", DoneLabel = "Collected 21 links", Icon = ArcIcons.Globe, Duration = TimeSpan.FromMilliseconds(1917) },
            new()
            {
                Id = "read",
                ActiveLabel = "Opening pages",
                DoneLabel = "Opened 9 pages",
                Icon = ArcIcons.FileText,
                Duration = TimeSpan.FromMilliseconds(3273),
                ProgressTotal = 9,
                ProgressInterval = TimeSpan.FromMilliseconds(363),
                FailAtProgress = 5,
                Failure = "Fetch failed · 2 pages did not load",
                FailedLabel = "2 pages did not load",
                RetryDuration = TimeSpan.FromMilliseconds(1456),
            },
            new() { Id = "compare", ActiveLabel = "Weighing warranty terms across 4 shops", DoneLabel = "Weighed 4 shops", Icon = ArcIcons.Search, Duration = TimeSpan.FromMilliseconds(2217) },
            new() { Id = "write", ActiveLabel = "Drafting the summary", DoneLabel = "Wrote a 520 word summary", Icon = ArcIcons.SquarePen, Duration = TimeSpan.FromMilliseconds(2350) },
        ],
    };
}

/// <summary>
/// One step of an <see cref="AgentRunScenario"/>: present- and past-tense labels, icon and active duration, optional
/// count that ticks in place, optional approval gate before it runs, and optional failure on its first attempt.
/// </summary>
public sealed class AgentRunScenarioStep
{
    /// <summary>A stable id.</summary>
    public string Id { get; init; } = string.Empty;

    internal bool IsExample { get; init; }

    /// <summary>The label while it runs, in the present tense ("Scanning 9 modules"); the count follows it.</summary>
    public string ActiveLabel { get; init; } = string.Empty;

    /// <summary>The label once done, in the past tense ("Scanned 9 modules").</summary>
    public string DoneLabel { get; init; } = string.Empty;

    /// <summary>A 24×24 stroked SVG glyph.</summary>
    public SvgDocument? Icon { get; init; }

    /// <summary>How long it runs (active time, pauses left out); after an approval, how long it runs once approved.</summary>
    public TimeSpan Duration { get; init; }

    /// <summary>A count shown as "k of total" that starts at 1 and ticks up every <see cref="ProgressInterval"/>; null for none.</summary>
    public int? ProgressTotal { get; init; }

    /// <summary>The time between two ticks of the count.</summary>
    public TimeSpan ProgressInterval { get; init; }

    /// <summary>The pill's request when the step waits for an approval before it runs; null for no gate.</summary>
    public string? Request { get; init; }

    /// <summary>The step's label while it waits for the approval.</summary>
    public string? WaitingLabel { get; init; }

    /// <summary>The step's label when the approval was denied.</summary>
    public string? SkippedLabel { get; init; }

    /// <summary>The count at which the first attempt fails; null for a step that never fails.</summary>
    public int? FailAtProgress { get; init; }

    /// <summary>The pill's label after the failure ("Fetch failed · 2 pages did not load").</summary>
    public string? Failure { get; init; }

    /// <summary>The step's label after the failure ("2 pages did not load").</summary>
    public string? FailedLabel { get; init; }

    /// <summary>How long the retried attempt runs.</summary>
    public TimeSpan RetryDuration { get; init; }

    public override string ToString() => Id;
}
