using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A table an <see cref="EnrichColumn"/> plays on its own while no custom <see cref="EnrichColumn.Rows"/>
/// and enrich delegate are provided. Matches official <c>TKCode.Arc.EnrichColumnSimulation</c> 1:1.
/// </summary>
public sealed class EnrichColumnSimulation
{
    /// <summary>The table's name in the top bar (the column's own <see cref="EnrichColumn.Title"/> wins when set).</summary>
    public string? Title { get; set; }

    /// <summary>The AI column's name and prompt (the column's own <see cref="EnrichColumn.Column"/> wins when set).</summary>
    public EnrichColumnDefinition? Column { get; set; }

    /// <summary>The model named in the footer (the column's own <see cref="EnrichColumn.Model"/> wins when set).</summary>
    public EnrichColumnModel? Model { get; set; }

    /// <summary>The rows, in order.</summary>
    public IList<EnrichColumnRow>? Rows { get; set; }

    /// <summary>What each row settles into, matched by <see cref="EnrichColumnSimulationAnswer.RowId"/>.</summary>
    public IList<EnrichColumnSimulationAnswer>? Answers { get; set; }

    /// <summary>
    /// Default 5-row SaaS pricing simulation (backward-compatible with original AwA.Arc Prospects rows:
    /// Linear, Vercel, Stripe [fails on attempt 1 with Rate limit (429)], Raycast, Supabase).
    /// </summary>
    public static EnrichColumnSimulation CreateDefault() => new()
    {
        Title = "Prospects",
        Column = new EnrichColumnDefinition("Pricing model", "Find starting price and whether a free tier exists"),
        Model = new EnrichColumnModel("Claude Sonnet 4", "web search"),
        Rows =
        [
            new EnrichColumnRow("linear", "Linear", "linear.app"),
            new EnrichColumnRow("vercel", "Vercel", "vercel.com"),
            new EnrichColumnRow("stripe", "Stripe", "stripe.com"),
            new EnrichColumnRow("raycast", "Raycast", "raycast.com"),
            new EnrichColumnRow("supabase", "Supabase", "supabase.com"),
        ],
        Answers =
        [
            new EnrichColumnSimulationAnswer("linear", "Free · $8/seat", new EnrichColumnSource("linear.app/pricing", "https://linear.app/pricing"))
            {
                Steps =
                [
                    new EnrichColumnSimulationStep("Fetching pricing page...", TimeSpan.FromMilliseconds(220)),
                    new EnrichColumnSimulationStep("Extracting plan tiers...", TimeSpan.FromMilliseconds(200)),
                ],
            },
            new EnrichColumnSimulationAnswer("vercel", "Hobby · $20/mo Pro", new EnrichColumnSource("vercel.com/pricing", "https://vercel.com/pricing"))
            {
                Steps =
                [
                    new EnrichColumnSimulationStep("Reading vercel.com/pricing...", TimeSpan.FromMilliseconds(240)),
                    new EnrichColumnSimulationStep("Verifying citation...", TimeSpan.FromMilliseconds(180)),
                ],
            },
            new EnrichColumnSimulationAnswer("stripe", "2.9% + 30¢ / txn", new EnrichColumnSource("stripe.com/pricing", "https://stripe.com/pricing"))
            {
                Error = "Rate limit (429)",
                Steps =
                [
                    new EnrichColumnSimulationStep("Fetching stripe.com/pricing...", TimeSpan.FromMilliseconds(260)),
                    new EnrichColumnSimulationStep("Checking card rates...", TimeSpan.FromMilliseconds(180)),
                ],
            },
            new EnrichColumnSimulationAnswer("raycast", "Free · $8/mo Pro", new EnrichColumnSource("raycast.com/pricing", "https://raycast.com/pricing"))
            {
                Steps =
                [
                    new EnrichColumnSimulationStep("Scanning raycast.com...", TimeSpan.FromMilliseconds(220)),
                    new EnrichColumnSimulationStep("Extracting plan tiers...", TimeSpan.FromMilliseconds(180)),
                ],
            },
            new EnrichColumnSimulationAnswer("supabase", "Free · $25/mo Pro", new EnrichColumnSource("supabase.com/pricing", "https://supabase.com/pricing"))
            {
                Steps =
                [
                    new EnrichColumnSimulationStep("Fetching supabase.com/pricing...", TimeSpan.FromMilliseconds(240)),
                    new EnrichColumnSimulationStep("Verifying citation...", TimeSpan.FromMilliseconds(200)),
                ],
            },
        ],
    };

    /// <summary>7-row enterprise leads preset for Gallery showcase (matches official TKCode.Arc 7-row table feel).</summary>
    public static EnrichColumnSimulation CreateEnterpriseLeads() => new()
    {
        Title = "Series B Accounts",
        Column = new EnrichColumnDefinition("SOC 2 & Compliance", "Check SOC 2 Type II certification and trust center URL"),
        Model = new EnrichColumnModel("Claude Sonnet 4", "web search"),
        Rows =
        [
            new EnrichColumnRow("lumen", "Lumen Freight", "lumenfreight.example"),
            new EnrichColumnRow("kestrel", "Kestrel Bio", "kestrelbio.example"),
            new EnrichColumnRow("northstar", "Northstar Grid", "northstargrid.example"),
            new EnrichColumnRow("veridian", "Veridian Cloud", "veridiancloud.example"),
            new EnrichColumnRow("halcyon", "Halcyon Robotics", "halcyonrobotics.example"),
            new EnrichColumnRow("meridian", "Meridian Pay", "meridianpay.example"),
            new EnrichColumnRow("solstice", "Solstice Labs", "solsticelabs.example"),
        ],
        Answers =
        [
            new EnrichColumnSimulationAnswer("lumen", "SOC 2 Type II · ISO 27001", new EnrichColumnSource("trust.lumenfreight.example", "https://trust.lumenfreight.example"))
            {
                Steps =
                [
                    new EnrichColumnSimulationStep("Searching trust center...", TimeSpan.FromMilliseconds(220)),
                    new EnrichColumnSimulationStep("Verifying SOC 2 attestation...", TimeSpan.FromMilliseconds(220)),
                ],
            },
            new EnrichColumnSimulationAnswer("kestrel", "SOC 2 Type II · HIPAA", new EnrichColumnSource("kestrelbio.example/security", "https://kestrelbio.example/security"))
            {
                Steps =
                [
                    new EnrichColumnSimulationStep("Reading security page...", TimeSpan.FromMilliseconds(260)),
                    new EnrichColumnSimulationStep("Confirming HIPAA BAA...", TimeSpan.FromMilliseconds(200)),
                ],
            },
            new EnrichColumnSimulationAnswer("northstar", "SOC 2 Type I (Type II in progress)", new EnrichColumnSource("northstargrid.example/trust", "https://northstargrid.example/trust"))
            {
                Steps =
                [
                    new EnrichColumnSimulationStep("Checking northstargrid.example...", TimeSpan.FromMilliseconds(240)),
                ],
            },
            new EnrichColumnSimulationAnswer("veridian", "SOC 2 Type II · GDPR", new EnrichColumnSource("trust.veridiancloud.example", "https://trust.veridiancloud.example"))
            {
                Error = "Trust portal timed out",
                Steps =
                [
                    new EnrichColumnSimulationStep("Connecting to trust portal...", TimeSpan.FromMilliseconds(280)),
                    new EnrichColumnSimulationStep("Retrying TLS handshake...", TimeSpan.FromMilliseconds(180)),
                ],
            },
            new EnrichColumnSimulationAnswer("halcyon", "ISO 27001 · SOC 2 Type II", new EnrichColumnSource("halcyonrobotics.example/security", "https://halcyonrobotics.example/security"))
            {
                Steps =
                [
                    new EnrichColumnSimulationStep("Scanning compliance docs...", TimeSpan.FromMilliseconds(220)),
                    new EnrichColumnSimulationStep("Verifying certificate...", TimeSpan.FromMilliseconds(200)),
                ],
            },
            new EnrichColumnSimulationAnswer("meridian", "PCI-DSS L1 · SOC 2 Type II", new EnrichColumnSource("trust.meridianpay.example", "https://trust.meridianpay.example"))
            {
                Steps =
                [
                    new EnrichColumnSimulationStep("Reading PCI attestation...", TimeSpan.FromMilliseconds(240)),
                ],
            },
            new EnrichColumnSimulationAnswer("solstice", "SOC 2 Type II · FedRAMP Ready", new EnrichColumnSource("solsticelabs.example/trust", "https://solsticelabs.example/trust"))
            {
                Steps =
                [
                    new EnrichColumnSimulationStep("Checking FedRAMP marketplace...", TimeSpan.FromMilliseconds(220)),
                    new EnrichColumnSimulationStep("Verifying citation...", TimeSpan.FromMilliseconds(180)),
                ],
            },
        ],
    };

    internal bool IsAccounts { get; private init; }

    /// <summary>Five sample accounts with a dated web citation and a recoverable first-attempt failure.</summary>
    public static EnrichColumnSimulation CreateAccounts() => new()
    {
        IsAccounts = true,
        Title = "Accounts",
        Column = new("Headcount and funding", "Find the headcount and latest funding round"),
        Model = new("Claude Haiku 5.5", "Web search", AiMarks.Claude),
        Rows =
        [
            new("linear", "Linear", "linear.app") { Logo = AiMarks.Linear },
            new("vercel", "Vercel", "vercel.com") { Logo = AiMarks.Vercel },
            new("notion", "Notion", "notion.com") { Logo = AiMarks.Notion },
            new("figma", "Figma", "figma.com") { Logo = AiMarks.Figma },
            new("retool", "Retool", "retool.com") { Logo = AiMarks.Retool },
        ],
        Answers =
        [
            Account("linear", "180 people · Series C, $82M (Jun 2025)", "linear.app/now", 480),
            Account("vercel", "820 people · Series F, $300M (Sep 2025)", "vercel.com/blog", 520),
            Account("notion", "1,100 people · Series C, $275M (Oct 2021)", "crunchbase.com", 610),
            Account("figma", "1,700 people · IPO on the NYSE (Jul 2025)", "sec.gov", 490),
            Account("retool", "460 people · Series C, $45M (Jul 2022)", "techcrunch.com", 550, "No dated source found"),
        ],
    };

    private static EnrichColumnSimulationAnswer Account(string id, string text, string domain, int readingMs, string? error = null) =>
        new(id, text, new EnrichColumnSource(domain, domain switch
        {
            "crunchbase.com" => "https://www.crunchbase.com/",
            "sec.gov" => "https://www.sec.gov/",
            _ => "https://" + domain,
        }))
        {
            Steps =
            [
                new("Searching the web", TimeSpan.FromMilliseconds(430)),
                new("Reading " + domain, TimeSpan.FromMilliseconds(readingMs)),
                new("Checking dates", TimeSpan.FromMilliseconds(340)),
            ],
            Error = error,
        };

    /// <summary>Plays one cell: the answer's activities with their pauses, then its value, or its error on attempt 1.</summary>
    internal async Task<EnrichColumnResult> RunAsync(EnrichColumnRow row, EnrichColumnContext context, IEnrichColumnClock clock)
    {
        var token = context.CancellationToken;
        EnrichColumnSimulationAnswer? answer = null;
        if (Answers is not null)
        {
            for (int i = 0; i < Answers.Count; i++)
            {
                var candidate = Answers[i];
                if (candidate is not null && string.Equals(candidate.RowId, row.Id, StringComparison.Ordinal))
                {
                    answer = candidate;
                    break;
                }
            }
        }

        if (answer is null)
        {
            throw new InvalidOperationException(string.Empty);
        }

        for (int i = 0; i < answer.Steps.Count; i++)
        {
            var step = answer.Steps[i];
            if (!string.IsNullOrEmpty(step.Activity))
            {
                context.SetActivity(step.Activity);
            }
            await clock.Delay(step.Duration, token);
        }

        if (!string.IsNullOrEmpty(answer.Error) && context.Attempt == 1)
        {
            throw new InvalidOperationException(answer.Error);
        }

        return EnrichColumnResult.FromSource(answer.Value, answer.Source);
    }

    internal static bool ContentEquals(EnrichColumnSimulation? a, EnrichColumnSimulation? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        if (a.IsAccounts != b.IsAccounts) return false;
        if (!string.Equals(a.Title, b.Title, StringComparison.Ordinal)) return false;
        if (!Equals(a.Column, b.Column)) return false;
        if (!ModelEquals(a.Model, b.Model)) return false;
        if (!ListEquals(a.Rows, b.Rows)) return false;
        var aa = a.Answers;
        var ab = b.Answers;
        if (ReferenceEquals(aa, ab)) return true;
        if (aa is null || ab is null || aa.Count != ab.Count) return false;
        for (int i = 0; i < aa.Count; i++)
        {
            var x = aa[i];
            var y = ab[i];
            if (ReferenceEquals(x, y)) continue;
            if (x is null || y is null) return false;
            if (!string.Equals(x.RowId, y.RowId, StringComparison.Ordinal)
                || !string.Equals(x.Value, y.Value, StringComparison.Ordinal)
                || !Equals(x.Source, y.Source)
                || !string.Equals(x.Error, y.Error, StringComparison.Ordinal))
            {
                return false;
            }
            if (x.Steps.Count != y.Steps.Count) return false;
            for (int j = 0; j < x.Steps.Count; j++)
            {
                if (!string.Equals(x.Steps[j].Activity, y.Steps[j].Activity, StringComparison.Ordinal)
                    || x.Steps[j].Duration != y.Steps[j].Duration)
                {
                    return false;
                }
            }
        }
        return true;
    }

    private static bool ModelEquals(EnrichColumnModel? a, EnrichColumnModel? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        return string.Equals(a.Name, b.Name, StringComparison.Ordinal)
            && string.Equals(a.Detail, b.Detail, StringComparison.Ordinal)
            && ReferenceEquals(a.Mark, b.Mark)
            && a.MarkColor == b.MarkColor;
    }

    private static bool ListEquals<T>(IList<T>? a, IList<T>? b)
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

/// <summary>What one row of an <see cref="EnrichColumnSimulation"/> settles into, and how it gets there.</summary>
public sealed class EnrichColumnSimulationAnswer
{
    public EnrichColumnSimulationAnswer() { }

    public EnrichColumnSimulationAnswer(string rowId, string value, EnrichColumnSource? source = null)
    {
        RowId = rowId;
        Value = value;
        Source = source;
    }

    public string RowId { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public EnrichColumnSource? Source { get; set; }
    public IList<EnrichColumnSimulationStep> Steps { get; set; } = [];
    public string? Error { get; set; }
}

/// <summary>One stage of a simulated cell of an <see cref="EnrichColumn"/>: the shimmering activity and how long it lasts.</summary>
public sealed class EnrichColumnSimulationStep
{
    public EnrichColumnSimulationStep() { }

    public EnrichColumnSimulationStep(string activity, TimeSpan duration)
    {
        Activity = activity;
        Duration = duration;
    }

    public string Activity { get; set; } = string.Empty;
    public TimeSpan Duration { get; set; }
}
