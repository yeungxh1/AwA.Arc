using System;
using System.Collections.Generic;
using System.Threading;
using AwAUI;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Visualization mode of an <see cref="AskYourData"/> answer.</summary>
public enum AskYourDataChartKind
{
    /// <summary>Bars: stacked when the result's series add up, side by side when they do not.</summary>
    Bar,

    /// <summary>One line per series.</summary>
    Line,

    /// <summary>A table with a row per category and a column per series.</summary>
    Table,
}

/// <summary>What follows each label in an <see cref="AskYourData"/> legend.</summary>
public enum AskYourDataLegendValue
{
    /// <summary>The series total, for flows such as signups.</summary>
    Sum,

    /// <summary>The latest value, for levels such as MRR.</summary>
    Last,

    /// <summary>Nothing.</summary>
    None,
}

/// <summary>Execution stage of an <see cref="AskYourData"/> query.</summary>
public enum AskYourDataStage
{
    /// <summary>Nothing asked yet: the empty state with the source and the suggestions.</summary>
    Idle,

    /// <summary>The model is writing the SQL, which streams into the Generated SQL panel.</summary>
    Writing,

    /// <summary>The query runs; the rows scanned roll in.</summary>
    Running,

    /// <summary>The answer is charted.</summary>
    Done,

    /// <summary>The query matched no rows: a message and the suggestions.</summary>
    Empty,

    /// <summary>Writing or running failed: the error verbatim and Try again.</summary>
    Error,

    /// <summary>The person stopped the run.</summary>
    Stopped,
}

/// <summary>Which step of an <see cref="AskYourData"/> run failed.</summary>
public enum AskYourDataErrorStage
{
    /// <summary>Writing the SQL.</summary>
    Sql,

    /// <summary>Running the query.</summary>
    Query,
}

/// <summary>The database an <see cref="AskYourData"/> question runs against.</summary>
public sealed class AskYourDataSource
{
    /// <summary>The name shown in the field and the empty state, such as "analytics". Empty shows no name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>The SQL dialect, which leads the SQL meta ("PostgreSQL · 48 rows · 214ms"). Null leaves it out.</summary>
    public string? Dialect { get; init; }

    /// <summary>An optional stroked SVG glyph for the source; a database cylinder when null.</summary>
    public SvgDocument? Mark { get; init; }
}

/// <summary>One data series charted inside <see cref="AskYourData"/>.</summary>
public sealed record AskYourDataSeries(
    string Id,
    string Label,
    IReadOnlyList<double> Values,
    Color? Color = null)
{
    /// <summary>Creates an empty series for object-initializer usage.</summary>
    public AskYourDataSeries()
        : this(string.Empty, string.Empty, Array.Empty<double>(), null)
    {
    }
}

/// <summary>Structured analytics result returned for a natural-language question.</summary>
public sealed record AskYourDataResult(
    string Title,
    string? Subtitle,
    IReadOnlyList<string> Categories,
    IReadOnlyList<AskYourDataSeries> Series,
    string Sql,
    string Insight)
{
    /// <summary>Creates an empty result for object-initializer usage.</summary>
    public AskYourDataResult()
        : this(string.Empty, null, Array.Empty<string>(), Array.Empty<AskYourDataSeries>(), string.Empty, string.Empty)
    {
    }

    /// <summary>
    /// Whether the series add up (default true): bars stack, and the legend, readout and table show totals.
    /// Set false for rates and averages; bars then group side by side.
    /// </summary>
    public bool Stacked { get; init; } = true;

    /// <summary>What follows each legend label; <see cref="AskYourDataLegendValue.Sum"/> when stacked, else none, when null.</summary>
    public AskYourDataLegendValue? LegendValue { get; init; }

    /// <summary>The view this result opens on; the card's <see cref="AskYourData.DefaultChart"/> when null.</summary>
    public AskYourDataChartKind? Chart { get; init; }

    /// <summary>The header of the table's first column, such as "Week"; "Category" when null.</summary>
    public string? CategoryLabel { get; init; }

    /// <summary>Formats axis ticks, legend values, the readout and table cells (such as $258k or 3.9%); en-US grouping when null.</summary>
    public Func<double, string>? FormatValue { get; init; }

    /// <summary>The rows the query returned, shown in the SQL meta as "48 rows".</summary>
    public long? RowCount { get; init; }

    /// <summary>The query time in milliseconds, shown as 214ms or 1.2s.</summary>
    public double? DurationMs { get; init; }

    /// <summary>Whether the result has anything to chart.</summary>
    public bool HasData => Categories.Count > 0 && Series.Count > 0;
}

/// <summary>What <see cref="AskYourData.GenerateSql"/> and <see cref="AskYourData.StreamSql"/> receive.</summary>
public sealed class AskYourDataSqlRequest
{
    /// <summary>Creates the request.</summary>
    public AskYourDataSqlRequest(string question, AskYourDataSource source, CancellationToken cancellationToken)
    {
        Question = question;
        Source = source;
        CancellationToken = cancellationToken;
    }

    /// <summary>The question as asked.</summary>
    public string Question { get; }

    /// <summary>The database it runs against.</summary>
    public AskYourDataSource Source { get; }

    /// <summary>Cancelled when the person presses Stop or asks again. Honour it.</summary>
    public CancellationToken CancellationToken { get; }
}

/// <summary>What <see cref="AskYourData.RunQuery"/> receives.</summary>
public sealed class AskYourDataQueryRequest
{
    private readonly Action<long, long?> _progress;

    /// <summary>Creates the request; <paramref name="progress"/> receives the rows scanned and the total, if known.</summary>
    public AskYourDataQueryRequest(string sql, string question, CancellationToken cancellationToken, Action<long, long?> progress)
    {
        Sql = sql;
        Question = question;
        CancellationToken = cancellationToken;
        _progress = progress;
    }

    /// <summary>The SQL to run (read only).</summary>
    public string Sql { get; }

    /// <summary>The question it answers.</summary>
    public string Question { get; }

    /// <summary>Cancelled when the person presses Stop or asks again. Honour it.</summary>
    public CancellationToken CancellationToken { get; }

    /// <summary>
    /// Rolls the count in the running state: the rows scanned so far and, when known, the total (which reserves its width).
    /// Safe from any thread.
    /// </summary>
    public void ReportProgress(long rowsScanned, long? totalRows = null) => _progress(rowsScanned, totalRows);
}

/// <summary>
/// A model and a database an <see cref="AskYourData"/> plays while the app wires neither: the question it asks on its own,
/// the suggestions, the source, and the answers it knows. A question that contains one of an answer's
/// <see cref="AskYourDataSimulationAnswer.Keywords"/> gets that answer (the first match in order); any other gets
/// <see cref="Fallback"/>.
/// </summary>
public sealed class AskYourDataSimulation
{
    /// <summary>The question the card shows and asks on its own (the card's own <see cref="AskYourData.Question"/> wins).</summary>
    public string? Question { get; set; }

    /// <summary>The questions offered in the empty state and after an empty result (the card's own <see cref="AskYourData.Suggestions"/> win).</summary>
    public IReadOnlyList<string>? Suggestions { get; set; }

    /// <summary>The database the answers come from (the card's own <see cref="AskYourData.Source"/> wins).</summary>
    public AskYourDataSource? Source { get; set; }

    /// <summary>The answers, checked in order against the question.</summary>
    public IList<AskYourDataSimulationAnswer>? Answers { get; set; }

    /// <summary>The answer to a question no other answer matches; null writes no SQL and finds no rows.</summary>
    public AskYourDataSimulationAnswer? Fallback { get; set; }

    internal bool Weekly { get; private init; }

    /// <summary>Weekly analytics example with twelve weeks of signups from four subscription plans.</summary>
    public static AskYourDataSimulation CreateWeeklySignups()
    {
        const string sql = """
            -- Weekly signups by plan, full weeks since August
            select
              date_trunc('week', u.created_at)::date as week,
              p.name as plan,
              count(*) as signups
            from users u
            join subscriptions s on s.user_id = u.id
            join plans p on p.id = s.plan_id
            where u.created_at >= date '2026-08-03'
              and u.created_at < date_trunc('week', now())
            group by 1, 2
            order by 1, 2;
            """;
        const string title = "Weekly signups by plan";
        var weekly = new AskYourDataSimulationAnswer
        {
            Keywords = ["signup", "sign up", "registration", "注册"],
            RowsScanned = 1284,
            Sql = sql,
            Result = new AskYourDataResult(title, "Aug 3 to Oct 25 · 1,284 signups",
                ["Aug 3", "Aug 10", "Aug 17", "Aug 24", "Aug 31", "Sep 7", "Sep 14", "Sep 21", "Sep 28", "Oct 5", "Oct 12", "Oct 19"],
                [
                    new("free", "Free", [58, 61, 55, 63, 45, 60, 64, 59, 62, 57, 61, 56]),
                    new("pro", "Pro", [24, 26, 27, 29, 25, 31, 33, 34, 36, 35, 38, 40]),
                    new("team", "Team", [9, 10, 11, 11, 12, 13, 14, 15, 16, 17, 18, 19]),
                    new("enterprise", "Enterprise", [2, 2, 3, 2, 3, 3, 4, 3, 4, 4, 5, 5]),
                ],
                sql, "Pro signups rose 67% since August.")
            {
                Chart = AskYourDataChartKind.Bar,
                CategoryLabel = "Week",
                RowCount = 48,
                DurationMs = 214,
            },
        };
        return new AskYourDataSimulation
        {
            Weekly = true,
            Question = title,
            Source = new AskYourDataSource { Name = "analytics", Dialect = "PostgreSQL", Mark = AiMarks.Postgres },
            Suggestions = ["Weekly signups by plan since August", "Monthly recurring revenue by region in 2026", "Monthly churn rate by plan since May"],
            Answers = [weekly, Revenue(), Churn()],
        };
    }

    private static AskYourDataSimulationAnswer Revenue()
    {
        const string sql = """
            -- Monthly recurring revenue by region in 2026
            select
              date_trunc('month', i.period_start)::date as month,
              a.region,
              round(sum(i.amount_cents) / 100000.0) as mrr_usd_k
            from invoices i
            join accounts a on a.id = i.account_id
            where i.status = 'paid'
              and i.period_start >= date '2026-01-01'
              and i.period_start < date '2026-10-01'
            group by 1, 2
            order by 1, 2;
            """;
        return new()
        {
            Keywords = ["revenue", "mrr", "营收", "收入"],
            RowsScanned = 18402, Sql = sql,
            Result = new AskYourDataResult("Monthly recurring revenue by region", "Jan to Sep 2026 · $475k in September",
                ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep"],
                [
                    new("na", "North America", [182, 189, 197, 204, 215, 223, 236, 244, 258]),
                    new("eu", "Europe", [96, 101, 104, 111, 117, 124, 129, 138, 146]),
                    new("ap", "Asia Pacific", [31, 34, 38, 41, 47, 52, 58, 63, 71]),
                ], sql, "Asia Pacific revenue more than doubled to $71k.")
            {
                LegendValue = AskYourDataLegendValue.Last, Chart = AskYourDataChartKind.Line, CategoryLabel = "Month",
                FormatValue = static v => "$" + AskYourDataFormat.Value(v) + "k",
                RowCount = 27, DurationMs = 386,
            },
        };
    }

    private static AskYourDataSimulationAnswer Churn()
    {
        const string sql = """
            -- Monthly churn rate on paid plans since May
            select
              m.month,
              p.name as plan,
              round(100.0 * sum(m.churned) / nullif(sum(m.active_at_start), 0), 1) as churn_pct
            from plan_metrics_monthly m
            join plans p on p.id = m.plan_id
            where m.month >= date '2026-05-01'
              and m.month < date '2026-10-01'
              and p.name <> 'Free'
            group by 1, 2
            order by 1, 2;
            """;
        return new()
        {
            Keywords = ["churn", "流失"], RowsScanned = 3912, Sql = sql,
            Result = new AskYourDataResult("Monthly churn rate by plan", "May to Sep 2026 · paid plans",
                ["May", "Jun", "Jul", "Aug", "Sep"],
                [
                    new("pro", "Pro", [4.8, 4.6, 4.9, 4.2, 3.9]),
                    new("team", "Team", [3.1, 2.9, 2.7, 2.6, 2.3]),
                    new("enterprise", "Enterprise", [1.2, .9, 1.1, .8, .7]),
                ], sql, "Churn fell across all paid plans.")
            {
                Stacked = false, LegendValue = AskYourDataLegendValue.Last, Chart = AskYourDataChartKind.Line,
                FormatValue = static v => FormattableString.Invariant($"{v:0.0}%"),
                CategoryLabel = "Month", RowCount = 15, DurationMs = 172,
            },
        };
    }

    /// <summary>Built-in realistic analytics simulation with signups, expansion MRR, and API error rate datasets.</summary>
    public static AskYourDataSimulation CreateDefault() => new()
    {
        Question = "Weekly signups by plan",
        Source = new AskYourDataSource { Name = "analytics", Dialect = "PostgreSQL" },
        Suggestions =
        [
            "Weekly signups by plan",
            "Monthly expansion MRR by region",
            "API error rate over last 6 weeks",
        ],
        Answers =
        [
            new AskYourDataSimulationAnswer
            {
                Keywords = ["signup", "signups", "plan", "workspace"],
                Sql = "SELECT date_trunc('week', created_at) AS week,\n       plan,\n       count(*) AS signups\nFROM workspaces\nWHERE created_at >= now() - interval '6 weeks'\nGROUP BY 1, 2\nORDER BY 1;",
                RowsScanned = 18342,
                Result = new AskYourDataResult(
                    "Weekly signups by plan",
                    "PostgreSQL · 6 weeks · 2,140 total signups · 184ms",
                    ["W1", "W2", "W3", "W4", "W5", "W6"],
                    [
                        new("pro", "Pro", [180, 215, 240, 265, 310, 345]),
                        new("team", "Team", [72, 84, 96, 112, 128, 152]),
                    ],
                    "SELECT date_trunc('week', created_at) AS week,\n       plan,\n       count(*) AS signups\nFROM workspaces\nWHERE created_at >= now() - interval '6 weeks'\nGROUP BY 1, 2\nORDER BY 1;",
                    "Pro signups grew +91% over six weeks while Team conversions accelerated in W5–W6 after the SSO release.")
                {
                    Stacked = true,
                    LegendValue = AskYourDataLegendValue.Sum,
                    Chart = AskYourDataChartKind.Bar,
                    CategoryLabel = "Week",
                    RowCount = 12,
                    DurationMs = 184,
                },
            },
            new AskYourDataSimulationAnswer
            {
                Keywords = ["mrr", "expansion", "region", "revenue"],
                Sql = "SELECT date_trunc('month', billed_at) AS month,\n       region,\n       round(sum(delta_mrr) / 1000.0, 1) AS mrr_k\nFROM billing_events\nWHERE event_type = 'expansion'\nGROUP BY 1, 2\nORDER BY 1;",
                RowsScanned = 42810,
                Result = new AskYourDataResult(
                    "Monthly expansion MRR by region ($k)",
                    "PostgreSQL · 6 months · $415k expansion · 142ms",
                    ["May", "Jun", "Jul", "Aug", "Sep", "Oct"],
                    [
                        new("na", "North America", [28, 34, 38, 44, 52, 61]),
                        new("eu", "Europe", [16, 19, 24, 27, 33, 39]),
                    ],
                    "SELECT date_trunc('month', billed_at) AS month,\n       region,\n       round(sum(delta_mrr) / 1000.0, 1) AS mrr_k\nFROM billing_events\nWHERE event_type = 'expansion'\nGROUP BY 1, 2\nORDER BY 1;",
                    "North America accounts for 62% of expansion MRR, with Europe growing 2.4x since May.")
                {
                    Stacked = true,
                    LegendValue = AskYourDataLegendValue.Last,
                    Chart = AskYourDataChartKind.Bar,
                    CategoryLabel = "Month",
                    FormatValue = static v => "$" + AskYourDataFormat.Value(v) + "k",
                    RowCount = 12,
                    DurationMs = 142,
                },
            },
            new AskYourDataSimulationAnswer
            {
                Keywords = ["error", "api", "latency", "rate"],
                Sql = "SELECT date_trunc('week', ts) AS week,\n       service,\n       round(100.0 * count(*) FILTER (WHERE status >= 500) / count(*), 2) AS error_pct\nFROM api_requests\nWHERE ts >= now() - interval '6 weeks'\nGROUP BY 1, 2\nORDER BY 1;",
                RowsScanned = 128490,
                Result = new AskYourDataResult(
                    "API error rate over last 6 weeks",
                    "PostgreSQL · 6 weeks · p99 5xx rate · 268ms",
                    ["W1", "W2", "W3", "W4", "W5", "W6"],
                    [
                        new("edge", "Edge Gateway", [0.82, 0.76, 0.64, 0.58, 0.42, 0.31]),
                        new("core", "Core API", [1.45, 1.32, 1.18, 0.94, 0.68, 0.52]),
                    ],
                    "SELECT date_trunc('week', ts) AS week,\n       service,\n       round(100.0 * count(*) FILTER (WHERE status >= 500) / count(*), 2) AS error_pct\nFROM api_requests\nWHERE ts >= now() - interval '6 weeks'\nGROUP BY 1, 2\nORDER BY 1;",
                    "Core API 5xx errors fell 64% over six weeks after circuit breakers rolled out in W4.")
                {
                    Stacked = false,
                    LegendValue = AskYourDataLegendValue.Last,
                    Chart = AskYourDataChartKind.Line,
                    CategoryLabel = "Week",
                    FormatValue = static v => AskYourDataFormat.Value(v) + "%",
                    RowCount = 12,
                    DurationMs = 268,
                },
            },
        ],
        Fallback = new AskYourDataSimulationAnswer
        {
            Sql = "SELECT *\nFROM analytics_events\nWHERE event_name ILIKE '%{keyword}%'\nLIMIT 100;",
            RowsScanned = 6420,
            Result = null,
        },
    };

    /// <summary>The answer for <paramref name="question"/>: the first whose keyword it contains, else the fallback.</summary>
    internal AskYourDataSimulationAnswer? Match(string question)
    {
        if (Answers is not null)
        {
            for (int i = 0; i < Answers.Count; i++)
            {
                var answer = Answers[i];
                if (answer?.Keywords is null) continue;
                for (int k = 0; k < answer.Keywords.Count; k++)
                {
                    string kw = answer.Keywords[k];
                    if (!string.IsNullOrEmpty(kw) && question.Contains(kw, StringComparison.OrdinalIgnoreCase))
                    {
                        return answer;
                    }
                }
            }
        }
        return Fallback;
    }

    /// <summary>The SQL the simulated model writes for <paramref name="question"/>.</summary>
    internal string SqlFor(string question)
    {
        var match = Match(question);
        if (match is null || string.IsNullOrEmpty(match.Sql)) return string.Empty;
        return match.Sql.Replace(AskYourDataSimulationAnswer.KeywordToken, LongestWord(question), StringComparison.Ordinal);
    }

    /// <summary>The rows the simulated query scans for <paramref name="question"/>.</summary>
    internal long ScannedFor(string question) => Math.Max(0, Match(question)?.RowsScanned ?? 0);

    /// <summary>The result the simulated database returns for <paramref name="question"/> (empty when it has none).</summary>
    internal AskYourDataResult ResultFor(string question) =>
        Match(question)?.Result ?? new AskYourDataResult { Title = string.Empty, RowCount = 0 };

    /// <summary>The question's longest word in lower case, for <see cref="AskYourDataSimulationAnswer.KeywordToken"/>.</summary>
    internal static string LongestWord(string question)
    {
        if (string.IsNullOrEmpty(question)) return string.Empty;
        string best = string.Empty;
        int i = 0;
        int n = question.Length;
        Span<char> buf = stackalloc char[64];
        while (i < n)
        {
            while (i < n && question[i] == ' ') i++;
            int len = 0;
            while (i < n && question[i] != ' ')
            {
                char ch = question[i++];
                if (char.IsLetterOrDigit(ch) && len < buf.Length)
                {
                    buf[len++] = char.ToLowerInvariant(ch);
                }
            }
            if (len > best.Length)
            {
                best = new string(buf[..len]);
            }
        }
        return best;
    }
}

/// <summary>One answer of an <see cref="AskYourDataSimulation"/>: the words that pick it, the SQL, the rows scanned and the result.</summary>
public sealed class AskYourDataSimulationAnswer
{
    /// <summary>Replaced in <see cref="Sql"/> by the question's longest word, for a fallback that searches for it.</summary>
    public const string KeywordToken = "{keyword}";

    /// <summary>Words that pick this answer when the question contains one (case does not matter).</summary>
    public IList<string> Keywords { get; set; } = [];

    /// <summary>The SQL the simulated model writes. <see cref="KeywordToken"/> becomes the question's longest word.</summary>
    public string Sql { get; set; } = string.Empty;

    /// <summary>The rows the query scans: the running state's count rolls up to it.</summary>
    public long RowsScanned { get; set; }

    /// <summary>The chart ready result; null finds no rows.</summary>
    public AskYourDataResult? Result { get; set; }
}
