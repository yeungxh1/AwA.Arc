using System;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="AskYourData"/> shows or says, in English by default. Replace the whole object to localize or
/// reword; counts and times are format functions.
/// </summary>
public sealed class AskYourDataLabels
{
    /// <summary>The English defaults.</summary>
    public static AskYourDataLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static AskYourDataLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static AskYourDataLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static AskYourDataLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new AskYourDataLabels
        {
            Question = ArcLocalization.Text(localization, "arc.AskYourData.Question", d.Question),
            Ask = ArcLocalization.Text(localization, "arc.AskYourData.Ask", d.Ask),
            Stop = ArcLocalization.Text(localization, "arc.AskYourData.Stop", d.Stop),
            EmptyTitle = source => string.IsNullOrEmpty(source)
                ? ArcLocalization.Text(localization, "arc.AskYourData.EmptyTitle", "Ask a question about your data")
                : ArcLocalization.Text(localization, "arc.AskYourData.EmptyTitleWith", "Ask a question about {0}", source),
            EmptyHint = ArcLocalization.Text(localization, "arc.AskYourData.EmptyHint", d.EmptyHint),
            Suggestions = ArcLocalization.Text(localization, "arc.AskYourData.Suggestions", d.Suggestions),
            GeneratedSql = ArcLocalization.Text(localization, "arc.AskYourData.GeneratedSql", d.GeneratedSql),
            WritingMeta = ArcLocalization.Text(localization, "arc.AskYourData.WritingMeta", d.WritingMeta),
            RunningMeta = ArcLocalization.Text(localization, "arc.AskYourData.RunningMeta", d.RunningMeta),
            CopySql = ArcLocalization.Text(localization, "arc.AskYourData.CopySql", d.CopySql),
            SqlCode = ArcLocalization.Text(localization, "arc.AskYourData.SqlCode", d.SqlCode),
            WritingSql = ArcLocalization.Text(localization, "arc.AskYourData.WritingSql", d.WritingSql),
            RunningQuery = ArcLocalization.Text(localization, "arc.AskYourData.RunningQuery", d.RunningQuery),
            RowsScanned = ArcLocalization.Text(localization, "arc.AskYourData.RowsScanned", d.RowsScanned),
            NoData = ArcLocalization.Text(localization, "arc.AskYourData.NoData", d.NoData),
            NoDataHint = ArcLocalization.Text(localization, "arc.AskYourData.NoDataHint", d.NoDataHint),
            SqlFailed = ArcLocalization.Text(localization, "arc.AskYourData.SqlFailed", d.SqlFailed),
            QueryFailed = ArcLocalization.Text(localization, "arc.AskYourData.QueryFailed", d.QueryFailed),
            Stopped = ArcLocalization.Text(localization, "arc.AskYourData.Stopped", d.Stopped),
            StoppedHint = ArcLocalization.Text(localization, "arc.AskYourData.StoppedHint", d.StoppedHint),
            TryAgain = ArcLocalization.Text(localization, "arc.AskYourData.TryAgain", d.TryAgain),
            ChartView = ArcLocalization.Text(localization, "arc.AskYourData.ChartView", d.ChartView),
            Bar = ArcLocalization.Text(localization, "arc.AskYourData.Bar", d.Bar),
            Line = ArcLocalization.Text(localization, "arc.AskYourData.Line", d.Line),
            RunAgain = ArcLocalization.Text(localization, "arc.AskYourData.RunAgain", d.RunAgain),
            NothingElse = ArcLocalization.Text(localization, "arc.AskYourData.NothingElse", d.NothingElse),
            SqlIncomplete = ArcLocalization.Text(localization, "arc.AskYourData.SqlIncomplete", d.SqlIncomplete),
            QueryStopped = ArcLocalization.Text(localization, "arc.AskYourData.QueryStopped", d.QueryStopped),
            Unmatched = ArcLocalization.Text(localization, "arc.AskYourData.Unmatched", d.Unmatched),
            DifferentQuestion = ArcLocalization.Text(localization, "arc.AskYourData.DifferentQuestion", d.DifferentQuestion),
            RowUnit = ArcLocalization.Text(localization, "arc.AskYourData.RowUnit", d.RowUnit),
            Schema = ArcLocalization.Text(localization, "arc.AskYourData.Schema", d.Schema),
            ReadOnly = ArcLocalization.Text(localization, "arc.AskYourData.ReadOnly", d.ReadOnly),
            LinesCount = ArcLocalization.Text(localization, "arc.AskYourData.LinesCount", d.LinesCount),
            UnknownQuery = ArcLocalization.Text(localization, "arc.AskYourData.UnknownQuery", d.UnknownQuery),
            Bars = ArcLocalization.Text(localization, "arc.AskYourData.Bars", d.Bars),
            Lines = ArcLocalization.Text(localization, "arc.AskYourData.Lines", d.Lines),
            Table = ArcLocalization.Text(localization, "arc.AskYourData.Table", d.Table),
            Total = ArcLocalization.Text(localization, "arc.AskYourData.Total", d.Total),
            Category = ArcLocalization.Text(localization, "arc.AskYourData.Category", d.Category),
            Rows = rows => rows == 1
                ? ArcLocalization.Text(localization, "arc.AskYourData.RowsOne", "1 row")
                : ArcLocalization.Text(localization, "arc.AskYourData.Rows", "{0} rows", AskYourDataFormat.Grouped(rows)),
            Duration = milliseconds =>
            {
                if (milliseconds < 1000.0)
                {
                    string number = Math.Max(0.0, Math.Round(milliseconds)).ToString("0", CultureInfo.InvariantCulture);
                    return ArcLocalization.Text(localization, "arc.AskYourData.DurationMilliseconds", "{0}ms", number);
                }
                string seconds = (milliseconds / 1000.0).ToString("0.0", CultureInfo.InvariantCulture);
                return ArcLocalization.Text(localization, "arc.AskYourData.DurationSeconds", "{0}s", seconds);
            },
            Simulated = ArcLocalization.Text(localization, "arc.AskYourData.Simulated", d.Simulated),
            ChartName = title => ArcLocalization.Text(localization, "arc.AskYourData.ChartName", "{0}, chart", title),
            ChartHint = ArcLocalization.Text(localization, "arc.AskYourData.ChartHint", d.ChartHint),
        };
    }

    /// <summary>The name of the question field.</summary>
    public string Question { get; init; } = "Question";

    /// <summary>The Ask button.</summary>
    public string Ask { get; init; } = "Ask";

    /// <summary>The Ask button while a run is in progress (it stops it).</summary>
    public string Stop { get; init; } = "Stop";

    /// <summary>The empty state's line, from the source name: "Ask a question about analytics".</summary>
    public Func<string, string> EmptyTitle { get; init; } = static source =>
        string.IsNullOrEmpty(source) ? "Ask a question about your data" : "Ask a question about " + source;

    /// <summary>The empty state's quiet line.</summary>
    public string EmptyHint { get; init; } = "Plain words in, a chart out. The SQL stays one click away.";

    /// <summary>The heading over the suggestions.</summary>
    public string Suggestions { get; init; } = "Try";

    /// <summary>The title of the SQL panel's row.</summary>
    public string GeneratedSql { get; init; } = "Generated SQL";

    /// <summary>The SQL meta while the model writes.</summary>
    public string WritingMeta { get; init; } = "writing";

    /// <summary>The SQL meta while the query runs.</summary>
    public string RunningMeta { get; init; } = "running";

    /// <summary>The name of the Copy SQL button.</summary>
    public string CopySql { get; init; } = "Copy SQL";

    /// <summary>The name of the scrollable code well.</summary>
    public string SqlCode { get; init; } = "SQL query";

    /// <summary>The stage header while the model writes.</summary>
    public string WritingSql { get; init; } = "Writing SQL";

    /// <summary>The stage header while the query runs.</summary>
    public string RunningQuery { get; init; } = "Running query";

    /// <summary>The rows scanned after the rolling count: "rows scanned".</summary>
    public string RowsScanned { get; init; } = "rows scanned";

    /// <summary>The stage header when the query matched no rows.</summary>
    public string NoData { get; init; } = "No rows matched";

    /// <summary>The quiet line under <see cref="NoData"/>.</summary>
    public string NoDataHint { get; init; } = "The query ran but returned nothing to chart. Try one of these:";

    /// <summary>The stage header when writing the SQL failed.</summary>
    public string SqlFailed { get; init; } = "Couldn't write the SQL";

    /// <summary>The stage header when running the query failed.</summary>
    public string QueryFailed { get; init; } = "The query failed";

    /// <summary>The stage header after the person stopped the run.</summary>
    public string Stopped { get; init; } = "Stopped";

    /// <summary>The quiet line under <see cref="Stopped"/>.</summary>
    public string StoppedHint { get; init; } = "Nothing was charted. Ask again when you are ready.";

    /// <summary>The Try again button of a failed run.</summary>
    public string TryAgain { get; init; } = "Try again";

    /// <summary>The chart switch's name and its options.</summary>
    public string ChartView { get; init; } = "Chart view";

    public string Bar { get; init; } = "Bar";
    public string Line { get; init; } = "Line";
    public string RunAgain { get; init; } = "Run again";
    public string NothingElse { get; init; } = "Nothing else will run";
    public string SqlIncomplete { get; init; } = "The SQL was not finished, so nothing ran.";
    public string QueryStopped { get; init; } = "The query was stopped before it finished.";
    public string Unmatched { get; init; } = "No matching data";
    public string DifferentQuestion { get; init; } = "Try a different question";
    public string RowUnit { get; init; } = "rows";
    public string Schema { get; init; } = "Reading the {0} schema";
    public string ReadOnly { get; init; } = "Read only on {0}";
    public string LinesCount { get; init; } = "{0} lines";
    public string UnknownQuery { get; init; } = "No table in analytics matches “{0}”. This preview knows signups, revenue and churn.";

    /// <summary>The bar view.</summary>
    public string Bars { get; init; } = "Bars";

    /// <summary>The line view.</summary>
    public string Lines { get; init; } = "Lines";

    /// <summary>The table view.</summary>
    public string Table { get; init; } = "Table";

    /// <summary>The total in the readout and the table's last column.</summary>
    public string Total { get; init; } = "Total";

    /// <summary>The table's first column when the result names none.</summary>
    public string Category { get; init; } = "Category";

    /// <summary>The rows the query returned: "48 rows", "1 row".</summary>
    public Func<long, string> Rows { get; init; } = static rows =>
        rows == 1 ? "1 row" : AskYourDataFormat.Grouped(rows) + " rows";

    /// <summary>The query time from milliseconds: "214ms", "1.2s".</summary>
    public Func<double, string> Duration { get; init; } = AskYourDataFormat.Duration;

    /// <summary>The live region after a simulated run.</summary>
    public string Simulated { get; init; } = "Simulated with sample data, nothing was queried.";

    /// <summary>The name of the chart, from the result title: "Weekly signups by plan, chart".</summary>
    public Func<string, string> ChartName { get; init; } = static title => title + ", chart";

    /// <summary>The hint of the chart group.</summary>
    public string ChartHint { get; init; } = "Use the arrow keys to read each value.";
}
