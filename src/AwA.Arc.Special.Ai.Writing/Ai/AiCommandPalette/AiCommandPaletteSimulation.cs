using System;
using System.Collections.Generic;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A simulated follow-up action offered by <see cref="AiCommandPaletteSimulationAnswer"/>:
/// runs for 1.1 s, then resolves with <see cref="Result"/> and <c>"Simulated, nothing was sent"</c>.
/// </summary>
public sealed class AiCommandPaletteSimulationAction
{
    public AiCommandPaletteSimulationAction()
    {
    }

    public AiCommandPaletteSimulationAction(string id, string label, string? meta, SvgDocument? mark, string result)
    {
        Id = id;
        Label = label;
        Meta = meta;
        Mark = mark;
        Result = result;
    }

    /// <summary>Unique identifier within the answer.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Action label (e.g. "Create issue in Linear").</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Quiet meta detail after the label (e.g. "ENG · Billing").</summary>
    public string? Meta { get; set; }

    /// <summary>Optional icon glyph.</summary>
    public SvgDocument? Mark { get; set; }

    /// <summary>Done label reported after the simulated run finishes.</summary>
    public string Result { get; set; } = string.Empty;
}

/// <summary>
/// A canned answer inside <see cref="AiCommandPaletteSimulation"/>: keyword matcher, cited sources,
/// multi-paragraph text with <c>[n]</c> inline citations, and simulated follow-up actions.
/// </summary>
public sealed class AiCommandPaletteSimulationAnswer
{
    /// <summary>Space-separated keyword prefixes that select this answer; null/empty acts as fallback.</summary>
    public string? Keywords { get; set; }

    /// <summary>Sources displayed as numbered chips above the answer.</summary>
    public IReadOnlyList<AiCommandPaletteSource>? Sources { get; set; }

    /// <summary>Plain text with <c>[n]</c> citations, blank lines for paragraphs, and optional <c>{question}</c>.</summary>
    public string? Text { get; set; }

    /// <summary>Simulated follow-up actions offered beneath the answer.</summary>
    public IReadOnlyList<AiCommandPaletteSimulationAction>? Actions { get; set; }
}

/// <summary>
/// Deterministic simulated workspace for <see cref="AiCommandPalette"/> (demos, prototypes, and tests),
/// matching official <c>TKCode.Arc.AiCommandPaletteSimulation</c> 1:1.
/// Searches for 700 ms, lands source chips, pauses 250 ms, streams text chunks every 45 ms, and offers
/// simulated actions that run for 1.1 s and resolve with <c>"Simulated, nothing was sent"</c>.
/// </summary>
public sealed partial class AiCommandPaletteSimulation
{
    /// <summary>Pages and actions to search.</summary>
    public IReadOnlyList<AiCommandPaletteItem>? Items { get; set; }

    /// <summary>Suggested questions offered in Ask AI when empty; the walkthrough asks the first.</summary>
    public IReadOnlyList<string>? Questions { get; set; }

    /// <summary>Canned answers matched by keyword prefixes.</summary>
    public IReadOnlyList<AiCommandPaletteSimulationAnswer>? Answers { get; set; }

    /// <summary>Query typed during the looping walkthrough before switching to Ask AI.</summary>
    public string? SearchQuery { get; set; }

    /// <summary>Picks the answer whose keywords match the most query words, else the fallback answer.</summary>
    internal AiCommandPaletteSimulationAnswer? Pick(string question)
    {
        var words = AiCommandPaletteSearch.Words(question);
        AiCommandPaletteSimulationAnswer? best = null;
        AiCommandPaletteSimulationAnswer? fallback = null;
        int bestScore = 0;

        if (Answers is null) return null;
        for (int a = 0; a < Answers.Count; a++)
        {
            var answer = Answers[a];
            var keys = (answer.Keywords ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (keys.Length == 0)
            {
                fallback ??= answer;
                continue;
            }
            int score = 0;
            for (int k = 0; k < keys.Length; k++)
            {
                string keyLower = keys[k].ToLowerInvariant();
                for (int w = 0; w < words.Length; w++)
                {
                    if (words[w].StartsWith(keyLower, StringComparison.Ordinal))
                    {
                        score++;
                        break;
                    }
                }
            }
            if (score > bestScore)
            {
                best = answer;
                bestScore = score;
            }
        }
        return best ?? fallback;
    }

    private static readonly AiCommandPaletteItem[] s_defaultItems =
    [
        new("billing", "Billing & invoices", "Pages", "Workspace settings", "G B", "payment card receipt invoice") { Icon = ArcIcons.CreditCard, IsSuggested = true },
        new("keys", "API keys & tokens", "Pages", "Security", "G K", "secret oauth webhook signing") { Icon = ArcIcons.Key, IsSuggested = true },
        new("members", "Invite team member", "Actions", "4 seats left", "I M", "user role seat") { Icon = ArcIcons.Users, IsSuggested = true },
        new("deploy", "Trigger staging deploy", "Actions", "main · 2m ago", "D S", "release preview build") { Icon = ArcIcons.Zap, IsSuggested = true },
        new("logs", "Inspect error logs", "Actions", "Last 24 hours", "G L", "traces 500 latency") { Icon = ArcIcons.Terminal, IsSuggested = true },
        new("webhooks", "Webhook endpoints", "Pages", "3 active", "G W", "signing secret rotation events") { Icon = ArcIcons.Link },
        new("audit", "Security audit log", "Pages", "SOC 2 · 90 days", "G A", "compliance events access") { Icon = ArcIcons.Shield },
    ];

    private static readonly string[] s_defaultQuestions =
    [
        "How do I rotate our webhook signing secret?",
        "Why did staging deploy fail last night?",
        "Compare Pro and Enterprise seat limits",
    ];

    private static readonly AiCommandPaletteSimulationAnswer[] s_defaultAnswers =
    [
        new AiCommandPaletteSimulationAnswer
        {
            Keywords = "webhook secret rotate signing",
            Sources =
            [
                new("Webhook security guide", "Docs · Security") { Id = "src-wh-guide", Description = "Security docs — zero-downtime webhook secret rotation", Mark = ArcIcons.Shield },
                new("Zero-downtime secret rotation", "Runbook · #412") { Id = "src-wh-runbook", Description = "Operations runbook — rolling signing secrets across workers", Mark = ArcIcons.FileText },
            ],
            Text = "To rotate your webhook signing secret with zero downtime, generate a secondary secret in Security → Webhooks [1]. Both secrets stay valid for 24 hours so every worker can roll over cleanly before you expire the previous key [2].\n\nVerify incoming signatures against either active secret during the rollover window, then revoke the old key once delivery metrics show 100% traffic on the new secret [1].",
            Actions =
            [
                new("rotate", "Generate secondary secret", "Security · Webhooks", ArcIcons.Key, "Secondary secret generated"),
                new("open-settings", "Open webhook settings", "Workspace · Security", ArcIcons.Settings, "Opened webhook settings"),
            ],
        },
        new AiCommandPaletteSimulationAnswer
        {
            Keywords = "staging deploy fail night build error",
            Sources =
            [
                new("staging-deploy #1893", "CI · main") { Id = "src-ci-1893", Description = "Failed staging deploy run #1893 on branch main", Mark = ArcIcons.Terminal },
                new("billing-api migration 042", "Migrations") { Id = "src-mig-042", Description = "Schema migration 042_invoice_index.sql lock timeout", Mark = ArcIcons.Layers },
            ],
            Text = "Last night's staging deploy (#1893) timed out during migration 042 after waiting 30 s for an exclusive lock on the invoices table [1]. A long-running nightly export job held a read transaction open across the same partition [2].\n\nRe-running with CONCURRENTLY index creation avoids the table lock and clears the deploy queue [2].",
            Actions =
            [
                new("retry-deploy", "Re-run staging deploy", "CI · main", ArcIcons.Zap, "Queued staging deploy #1894"),
                new("create-issue", "Create issue in Linear", "ENG · Billing", ArcIcons.Bug, "Created ENG-2481"),
            ],
        },
        new AiCommandPaletteSimulationAnswer
        {
            Keywords = "pro enterprise seat limit billing plan compare",
            Sources =
            [
                new("Plans & seat limits", "Docs · Billing") { Id = "src-plans", Description = "Workspace plan comparison — Pro vs Enterprise", Mark = ArcIcons.CreditCard },
                new("Workspace usage", "Billing · Current") { Id = "src-usage", Description = "Current workspace seat allocation (16 of 20 used)", Mark = ArcIcons.Users },
            ],
            Text = "Pro workspaces include up to 20 active seats with 90-day audit retention, while Enterprise removes the seat cap and adds SAML SSO, SCIM provisioning, and 1-year audit logs [1].\n\nYour workspace currently uses 16 of 20 Pro seats (4 seats remaining) [2].",
            Actions =
            [
                new("open-billing", "Open Billing & invoices", "Workspace settings", ArcIcons.CreditCard, "Opened Billing & invoices"),
                new("invite-member", "Invite team member", "4 seats left", ArcIcons.Users, "Opened invite dialog"),
            ],
        },
        new AiCommandPaletteSimulationAnswer
        {
            Keywords = null,
            Sources =
            [
                new("Workspace docs", "Docs · Overview") { Id = "src-docs", Description = "Workspace documentation index", Mark = ArcIcons.FileText },
                new("Operations runbook", "Runbook") { Id = "src-ops", Description = "Internal engineering runbook", Mark = ArcIcons.Shield },
            ],
            Text = "Here is what I found across your workspace for “{question}” [1]. You can inspect the cited documentation above or trigger a follow-up action directly from this list [2].",
            Actions =
            [
                new("open-docs", "Open workspace docs", "Docs · Overview", ArcIcons.FileText, "Opened workspace docs"),
                new("create-note", "Save answer to notes", "Workspace · Notes", ArcIcons.Sparkles, "Saved answer to notes"),
            ],
        },
    ];

    /// <summary>Creates a rich default workspace simulation matching the Arc reference demo.</summary>
    public static AiCommandPaletteSimulation CreateDefault() => new()
    {
        SearchQuery = "bill",
        Items = s_defaultItems,
        Questions = s_defaultQuestions,
        Answers = s_defaultAnswers,
    };

    public override bool Equals(object? obj)
    {
        if (ReferenceEquals(this, obj)) return true;
        if (obj is not AiCommandPaletteSimulation other || IsBilling != other.IsBilling || SimulateFailures != other.SimulateFailures) return false;
        if (!string.Equals(SearchQuery, other.SearchQuery, StringComparison.Ordinal)) return false;
        if (!ListEquals(Items, other.Items)) return false;
        if (!ListEquals(Questions, other.Questions)) return false;
        if (!ReferenceEquals(Answers, other.Answers))
        {
            if (Answers is null || other.Answers is null || Answers.Count != other.Answers.Count) return false;
            for (int i = 0; i < Answers.Count; i++)
            {
                var a = Answers[i];
                var b = other.Answers[i];
                if (ReferenceEquals(a, b)) continue;
                if (a is null || b is null) return false;
                if (!string.Equals(a.Keywords, b.Keywords, StringComparison.Ordinal)
                    || !string.Equals(a.Text, b.Text, StringComparison.Ordinal)
                    || !ListEquals(a.Sources, b.Sources))
                {
                    return false;
                }
                if (!ReferenceEquals(a.Actions, b.Actions))
                {
                    if (a.Actions is null || b.Actions is null || a.Actions.Count != b.Actions.Count) return false;
                    for (int j = 0; j < a.Actions.Count; j++)
                    {
                        var aa = a.Actions[j];
                        var ba = b.Actions[j];
                        if (ReferenceEquals(aa, ba)) continue;
                        if (aa is null || ba is null
                            || !string.Equals(aa.Id, ba.Id, StringComparison.Ordinal)
                            || !string.Equals(aa.Label, ba.Label, StringComparison.Ordinal)
                            || !string.Equals(aa.Meta, ba.Meta, StringComparison.Ordinal)
                            || !ReferenceEquals(aa.Mark, ba.Mark)
                            || !string.Equals(aa.Result, ba.Result, StringComparison.Ordinal))
                        {
                            return false;
                        }
                    }
                }
            }
        }
        return true;
    }

    public override int GetHashCode()
    {
        var h = new HashCode();
        h.Add(IsBilling);
        h.Add(SimulateFailures);
        h.Add(SearchQuery, StringComparer.Ordinal);
        h.Add(Items?.Count ?? 0);
        h.Add(Questions?.Count ?? 0);
        h.Add(Answers?.Count ?? 0);
        return h.ToHashCode();
    }

    private static bool ListEquals<T>(IReadOnlyList<T>? a, IReadOnlyList<T>? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (!EqualityComparer<T>.Default.Equals(a[i], b[i])) return false;
        }
        return true;
    }
}
