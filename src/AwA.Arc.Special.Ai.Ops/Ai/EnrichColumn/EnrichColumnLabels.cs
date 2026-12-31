using System;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="EnrichColumn"/> shows or says, in English by default.
/// Matches official <c>TKCode.Arc.EnrichColumnLabels</c> 1:1.
/// </summary>
public sealed class EnrichColumnLabels
{
    private static readonly CultureInfo s_invariant = CultureInfo.InvariantCulture;

    /// <summary>The English defaults.</summary>
    public static EnrichColumnLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static EnrichColumnLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static EnrichColumnLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static EnrichColumnLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new EnrichColumnLabels
        {
            RowHeader = ArcLocalization.Text(localization, "arc.EnrichColumn.RowHeader", d.RowHeader),
            Rows = n => n == 1
                ? ArcLocalization.Text(localization, "arc.EnrichColumn.RowsOne", "{0} row", n)
                : ArcLocalization.Text(localization, "arc.EnrichColumn.Rows", "{0} rows", n),
            SampleNote = ArcLocalization.Text(localization, "arc.EnrichColumn.SampleNote", d.SampleNote),
            RunColumn = ArcLocalization.Text(localization, "arc.EnrichColumn.RunColumn", d.RunColumn),
            Stop = ArcLocalization.Text(localization, "arc.EnrichColumn.Stop", d.Stop),
            Rerun = ArcLocalization.Text(localization, "arc.EnrichColumn.Rerun", d.Rerun),
            Reset = ArcLocalization.Text(localization, "arc.EnrichColumn.Reset", d.Reset),
            RetryFailed = ArcLocalization.Text(localization, "arc.EnrichColumn.RetryFailed", d.RetryFailed),
            EditColumn = ArcLocalization.Text(localization, "arc.EnrichColumn.EditColumn", d.EditColumn),
            ColumnName = ArcLocalization.Text(localization, "arc.EnrichColumn.ColumnName", d.ColumnName),
            Prompt = ArcLocalization.Text(localization, "arc.EnrichColumn.Prompt", d.Prompt),
            SaveHint = OperatingSystem.IsMacOS()
                ? ArcLocalization.Text(localization, "arc.EnrichColumn.SaveHintMac", "⌘ + Enter to save and run")
                : ArcLocalization.Text(localization, "arc.EnrichColumn.SaveHint", "Ctrl + Enter to save and run"),
            SaveAndRun = ArcLocalization.Text(localization, "arc.EnrichColumn.SaveAndRun", d.SaveAndRun),
            Cancel = ArcLocalization.Text(localization, "arc.EnrichColumn.Cancel", d.Cancel),
            RerunColumn = ArcLocalization.Text(localization, "arc.EnrichColumn.RerunColumn", d.RerunColumn),
            NotRunYet = ArcLocalization.Text(localization, "arc.EnrichColumn.NotRunYet", d.NotRunYet),
            Retry = ArcLocalization.Text(localization, "arc.EnrichColumn.Retry", d.Retry),
            SaveAllHint = ArcLocalization.Text(localization, "arc.EnrichColumn.SaveAllHint", d.SaveAllHint),
            DoneCount = (done, total) => ArcLocalization.Text(localization, "arc.EnrichColumn.DoneCount",
                "{0} of {1} done", done, total),
            NotRun = ArcLocalization.Text(localization, "arc.EnrichColumn.NotRun", d.NotRun),
            Queued = ArcLocalization.Text(localization, "arc.EnrichColumn.Queued", d.Queued),
            Working = row => ArcLocalization.Text(localization, "arc.EnrichColumn.Working", "Researching {0}", row.Primary),
            Failed = ArcLocalization.Text(localization, "arc.EnrichColumn.Failed", d.Failed),
            UnknownError = ArcLocalization.Text(localization, "arc.EnrichColumn.UnknownError", d.UnknownError),
            RunRow = name => ArcLocalization.Text(localization, "arc.EnrichColumn.RunRow", "Run {0}", name),
            RetryRow = name => ArcLocalization.Text(localization, "arc.EnrichColumn.RetryRow", "Retry {0}", name),
            OpenSource = label => ArcLocalization.Text(localization, "arc.EnrichColumn.OpenSource",
                "{0}, opens in a new tab", label),
            Progress = (done, total) => ArcLocalization.Text(localization, "arc.EnrichColumn.Progress",
                "{0} of {1} enriched", done, total),
            FailedCount = n => ArcLocalization.Text(localization, "arc.EnrichColumn.FailedCount", "{0} failed", n),
            AnnounceRun = n => n == 1
                ? ArcLocalization.Text(localization, "arc.EnrichColumn.AnnounceRunOne", "Enriching {0} row.", n)
                : ArcLocalization.Text(localization, "arc.EnrichColumn.AnnounceRun", "Enriching {0} rows.", n),
            AnnounceStopped = (done, total) => ArcLocalization.Text(localization, "arc.EnrichColumn.AnnounceStopped",
                "Stopped. {0} of {1} rows enriched.", done, total),
            AnnounceFinished = (done, failed, total) => failed > 0
                ? ArcLocalization.Text(localization, "arc.EnrichColumn.AnnounceFinishedWithFailures",
                    "Done. {0} of {1} rows enriched, {2} failed.", done, total, failed)
                : ArcLocalization.Text(localization, "arc.EnrichColumn.AnnounceFinished",
                    "Done. {0} of {1} rows enriched.", done, total),
            AnnounceSimulated = ArcLocalization.Text(localization, "arc.EnrichColumn.AnnounceSimulated", d.AnnounceSimulated),
        };
    }

    /// <summary>The header of the row column.</summary>
    public string RowHeader { get; init; } = "Company";

    /// <summary>The row count in the top bar: "5 rows".</summary>
    public Func<int, string> Rows { get; init; } = n => string.Create(s_invariant, $"{n} {(n == 1 ? "row" : "rows")}");

    /// <summary>The note after the row count when the column runs its built-in simulation.</summary>
    public string SampleNote { get; init; } = "sample data";

    /// <summary>The column button before anything has run.</summary>
    public string RunColumn { get; init; } = "Run column";

    /// <summary>The column button while it runs.</summary>
    public string Stop { get; init; } = "Stop";

    /// <summary>The column button once cells have values.</summary>
    public string Rerun { get; init; } = "Re-run";

    /// <summary>The reset button label.</summary>
    public string Reset { get; init; } = "Reset";

    /// <summary>The retry-failed action label.</summary>
    public string RetryFailed { get; init; } = "Retry failed";

    /// <summary>The name of the edit control on the column header.</summary>
    public string EditColumn { get; init; } = "Edit column";

    /// <summary>The editor's name field.</summary>
    public string ColumnName { get; init; } = "Column name";

    /// <summary>The editor's prompt field.</summary>
    public string Prompt { get; init; } = "Prompt";

    /// <summary>The editor's hint under the fields ("⌘ + Enter" on macOS).</summary>
    public string SaveHint { get; init; } =
        OperatingSystem.IsMacOS() ? "⌘ + Enter to save and run" : "Ctrl + Enter to save and run";

    /// <summary>The editor's save button.</summary>
    public string SaveAndRun { get; init; } = "Save and run";

    /// <summary>The editor's cancel button.</summary>
    public string Cancel { get; init; } = "Cancel";

    /// <summary>A cell that has not run, for screen readers (the cell shows a dash).</summary>
    public string NotRun { get; init; } = "Not run";

    public string RerunColumn { get; init; } = "Re-run column";
    public string NotRunYet { get; init; } = "Not run yet";
    public string Retry { get; init; } = "Retry";
    public string SaveAllHint { get; init; } = "Saving re-runs every row";
    public Func<int, int, string> DoneCount { get; init; } = static (done, total) =>
        string.Format(s_invariant, "{0} of {1} done", done, total);

    /// <summary>A cell waiting for a worker.</summary>
    public string Queued { get; init; } = "Queued";

    /// <summary>The running label before the enrich delegate sets one: "Researching Linear".</summary>
    public Func<EnrichColumnRow, string> Working { get; init; } = row => "Researching " + row.Primary;

    /// <summary>A failed cell's label.</summary>
    public string Failed { get; init; } = "Failed";

    /// <summary>The reason of a failure that came without a message.</summary>
    public string UnknownError { get; init; } = "Something went wrong";

    /// <summary>The name of a row's run control: "Run Linear".</summary>
    public Func<string, string> RunRow { get; init; } = name => "Run " + name;

    /// <summary>The name of a failed row's retry control: "Retry Stripe".</summary>
    public Func<string, string> RetryRow { get; init; } = name => "Retry " + name;

    /// <summary>The name of a source link: "linear.app/pricing, opens in a new tab".</summary>
    public Func<string, string> OpenSource { get; init; } = label => label + ", opens in a new tab";

    /// <summary>The footer's progress: "4 of 5 enriched".</summary>
    public Func<int, int, string> Progress { get; init; } =
        (done, total) => string.Create(s_invariant, $"{done} of {total} enriched");

    /// <summary>The footer's failure count: "1 failed".</summary>
    public Func<int, string> FailedCount { get; init; } = n => string.Create(s_invariant, $"{n} failed");

    /// <summary>Announced when a run starts: "Enriching 5 rows."</summary>
    public Func<int, string> AnnounceRun { get; init; } =
        n => string.Create(s_invariant, $"Enriching {n} {(n == 1 ? "row" : "rows")}.");

    /// <summary>Announced when the person stops a run: "Stopped. 3 of 5 rows enriched."</summary>
    public Func<int, int, string> AnnounceStopped { get; init; } =
        (done, total) => string.Create(s_invariant, $"Stopped. {done} of {total} rows enriched.");

    /// <summary>Announced when a run finishes: "Done. 4 of 5 rows enriched, 1 failed."</summary>
    public Func<int, int, int, string> AnnounceFinished { get; init; } = (done, failed, total) => failed > 0
        ? string.Create(s_invariant, $"Done. {done} of {total} rows enriched, {failed} failed.")
        : string.Create(s_invariant, $"Done. {done} of {total} rows enriched.");

    /// <summary>Added to the run announcement when the values come from the built-in simulation.</summary>
    public string AnnounceSimulated { get; init; } = "Values are simulated; nothing is sent.";
}
