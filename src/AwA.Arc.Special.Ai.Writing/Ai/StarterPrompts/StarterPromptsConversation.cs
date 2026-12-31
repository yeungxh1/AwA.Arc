using System;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

public sealed partial class StarterPrompts
{
    private bool _conversation;
    private bool _simulateFailure;
    private double _successRemaining;
    private readonly Ref<Element> _toolbar = new();
    private AppBadge? _badge;

    /// <summary>Conversation starter deck with four categories and an offline, cancellable send.</summary>
    public static StarterPrompts CreateConversation(bool loading = false, bool empty = false, bool failed = false) => new()
    {
        _conversation = true,
        _simulateFailure = failed,
        IsLoading = loading,
        Greeting = "Start a conversation",
        Description = null,
        ModelName = "Claude Sonnet 5.5",
        ModelMark = AiMarks.Claude,
        Placeholder = "Ask anything",
        SimulatedSendDuration = TimeSpan.FromMilliseconds(1100),
        Labels = new StarterPromptsLabels
        {
            Composer = "Message Claude Sonnet 5.5",
            Sending = "Sending to Claude Sonnet 5.5",
            SentSimulated = "Sent. Simulated, nothing was sent.",
            Failed = "Send failed. Try again.",
        },
        Prompts = empty ? [] :
        [
            new("write-1", "write", "Reply to Priya about the launch",
                "Reply to Priya Raman’s latest Gmail thread. Warmly confirm the new Halcyon launch date of Tuesday, November 10. Use fewer than 120 words.",
                "Confirm the new date from her Gmail thread", App: new("Gmail", AiMarks.Gmail)),
            new("write-2", "write", "Write release notes for v2.14",
                "Turn the PRs merged this week in acme/web into v2.14 release notes for customers. Use three headings, New, Improved and Fixed.",
                "Turn this week's merged PRs into a changelog", App: new("GitHub", AiMarks.GitHub)),
            new("write-3", "write", "Announce our Series A",
                "Announce our $18M Series A with Northwind Ventures as lead investor. Give me brief, confident copy for LinkedIn and X without jargon.",
                "Two short versions for LinkedIn and X"),
            new("write-4", "write", "Tighten a paragraph",
                "Trim this paragraph by roughly 30% and make it easier to read. Keep my tone.\n\n",
                "Clearer and shorter, same voice"),
            new("code-1", "code", "Review PR #482 in acme/web",
                "Check acme/web PR #482 for bugs, regression risks and gaps in test coverage. Leave inline review comments with suggested fixes.",
                "Flag bugs, risky changes and missing tests", App: new("GitHub", AiMarks.GitHub)),
            new("code-2", "code", "Write a churn query",
                "Using subscriptions, calculate logo churn for each plan by month for January to October 2026. Write the query for Postgres.",
                "Monthly logo churn by plan in Postgres"),
            new("code-3", "code", "Fix the flaky checkout test",
                "CI fails on checkout.spec.ts roughly 20% of the time in acme/web. Check the 10 most recent failures and suggest how to fix the root cause.",
                "It fails on CI about one run in five", App: new("GitHub", AiMarks.GitHub)),
            new("code-4", "code", "Explain a regex",
                "Walk through each part of this regex. Give me two examples that match and two that don’t.\n\n",
                "Piece by piece, with examples that pass and fail"),
            new("analyze-1", "analyze", "Find themes in user interviews",
                "From all 14 interviews in Notion’s Research hub, identify the five themes mentioned most. Back each up with two verbatim quotes.",
                "Summarize the 14 notes in the Research hub", App: new("Notion", AiMarks.Notion)),
            new("analyze-2", "analyze", "Explain last week's signup drop",
                "Find where we lost signups in the week of October 19, when they fell by 18%. Compare the funnel against the four preceding weeks.",
                "Compare the funnel with the prior four weeks"),
            new("analyze-3", "analyze", "Summarize my unread email",
                "Review unread threads from the past 48 hours in Gmail. Summarize and sort by when I need to respond, today, this week or not at all.",
                "Group threads by who needs a reply", App: new("Gmail", AiMarks.Gmail)),
            new("analyze-4", "analyze", "Compare two vendor quotes",
                "Make a table comparing both attached vendor proposals. Show the 24-month cost, payment schedule, termination clauses and unusual terms.",
                "Cost, terms and the fine print side by side"),
            new("plan-1", "plan", "Plan the next sprint",
                "Choose 34 points of work from our Linear backlog for the next two weeks. Start with P1 bugs and explain which issues didn’t fit.",
                "Fit the backlog into 34 points of capacity", App: new("Linear", AiMarks.LinearMono)),
            new("plan-2", "plan", "Draft the Q1 offsite agenda",
                "Create a page in the Team section of Notion with a two-day Q1 product offsite schedule for our group of 12 in Lisbon.",
                "Two days in Lisbon for 12 people", App: new("Notion", AiMarks.Notion)),
            new("plan-3", "plan", "Find focus time this week",
                "Reserve a two-hour focus block on my Google Calendar every day the week of November 2. Work around my existing meetings.",
                "Two hours a day around existing meetings", App: new("Google Calendar", AiMarks.Calendar)),
            new("plan-4", "plan", "Make a launch checklist",
                "Prepare a checklist for Halcyon’s November 10 launch. Group tasks by engineering, marketing and support, and assign each task an owner.",
                "Everything for the November 10 release"),
        ],
    };

    private sealed partial class AppBadge : Component
    {
        private StarterPromptApp? _app;

        public void Show(StarterPromptApp? app)
        {
            if (_app == app) return;
            _app = app;
            if (IsMounted) Invalidate();
        }

        protected override Node Build()
        {
            if (_app is null) return new Div { Class = "hidden" };
            var badge = new Div
            {
                Class = "ml-0.5 inline-flex h-6 min-w-0 items-center gap-1.5 rounded-pill border border-border px-2 text-xs text-secondary",
            };
            if (_app.Mark is { } mark)
                badge.Children.Add(ArcSpecialAiParts.Glyph(mark, "size-3.5 shrink-0 text-foreground"));
            badge.Children.Add(new UIText("Uses " + _app.Name) { Class = "truncate" });
            badge.Attributes["data-slot"] = "arc-starter-prompts-app";
            return badge;
        }
    }

    private static Div EmptyDeck()
    {
        var message = new Div
        {
            Class = "mt-3 flex h-[204px] flex-col items-center justify-center gap-1 rounded-[14px] border border-dashed border-border text-[13px] leading-5",
            Children =
            [
                new UIText("No starters yet") { Class = "font-medium" },
                new UIText("Write your own below.") { Class = "text-muted" },
            ],
        };
        message.Attributes["data-slot"] = "arc-starter-prompts-empty";
        return message;
    }
}
