using System;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every visible word and screen-reader string <see cref="SmartFormFill"/> displays or announces,
/// matching official <c>TKCode.Arc.SmartFormFillLabels</c> 1:1.
/// </summary>
public sealed class SmartFormFillLabels
{
    /// <summary>The English defaults.</summary>
    public static SmartFormFillLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static SmartFormFillLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static SmartFormFillLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static SmartFormFillLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new SmartFormFillLabels
        {
            PasteHeading = ArcLocalization.Text(localization, "arc.SmartFormFill.PasteHeading", d.PasteHeading),
            PastePlaceholder = ArcLocalization.Text(localization, "arc.SmartFormFill.PastePlaceholder", d.PastePlaceholder),
            WithFieldsToReview = (filled, first, second) => ArcLocalization.Text(localization,
                "arc.SmartFormFill.WithFieldsToReview", "Filled {0} fields. Check the {1} and {2}.", filled, first, second),
            ReadingLines = count => count == 1
                ? ArcLocalization.Text(localization, "arc.SmartFormFill.ReadingOneLine", "Reading 1 line")
                : ArcLocalization.Text(localization, "arc.SmartFormFill.ReadingLines", "Reading {0} lines", count),
            FillProgress = (current, total) => ArcLocalization.Text(localization,
                "arc.SmartFormFill.FillProgress", "Filling {0} of {1}", current, total),
            ReadLines = count => ArcLocalization.Text(localization, "arc.SmartFormFill.ReadLines", "to read {0} lines", count),
            PastedText = ArcLocalization.Text(localization, "arc.SmartFormFill.PastedText", d.PastedText),
            ReadBy = model => string.IsNullOrWhiteSpace(model)
                ? string.Empty
                : ArcLocalization.Text(localization, "arc.SmartFormFill.ReadBy", "Read by {0}", model),
            TrySample = ArcLocalization.Text(localization, "arc.SmartFormFill.TrySample", d.TrySample),
            TrySampleNamed = sample => ArcLocalization.Text(localization, "arc.SmartFormFill.TrySampleNamed", "Try sample: {0}", sample),
            Fill = ArcLocalization.Text(localization, "arc.SmartFormFill.Fill", d.Fill),
            Stop = ArcLocalization.Text(localization, "arc.SmartFormFill.Stop", d.Stop),
            EditText = ArcLocalization.Text(localization, "arc.SmartFormFill.EditText", d.EditText),
            Undo = ArcLocalization.Text(localization, "arc.SmartFormFill.Undo", d.Undo),
            Reset = ArcLocalization.Text(localization, "arc.SmartFormFill.Reset", d.Reset),
            Review = ArcLocalization.Text(localization, "arc.SmartFormFill.Review", d.Review),
            Checked = ArcLocalization.Text(localization, "arc.SmartFormFill.Checked", d.Checked),
            Edited = ArcLocalization.Text(localization, "arc.SmartFormFill.Edited", d.Edited),
            Confidence = confidence => ArcLocalization.Text(localization, "arc.SmartFormFill.Confidence", "{0}%",
                Math.Round(Math.Clamp(confidence, 0.0, 1.0) * 100.0).ToString(CultureInfo.InvariantCulture)),
            CheckField = field => ArcLocalization.Text(localization, "arc.SmartFormFill.CheckField", "Mark {0} as correct", field.ToLower(localization.Culture)),
            ClearField = field => ArcLocalization.Text(localization, "arc.SmartFormFill.ClearField", "Clear {0}", field),
            ConfidenceDescription = confidence => ArcLocalization.Text(localization, "arc.SmartFormFill.ConfidenceDescription",
                "Filled by AI, {0}% confident",
                Math.Round(Math.Clamp(confidence, 0.0, 1.0) * 100.0).ToString(CultureInfo.InvariantCulture)),
            ReviewDescription = (confidence, note) =>
            {
                string pct = Math.Round(Math.Clamp(confidence, 0.0, 1.0) * 100.0).ToString(CultureInfo.InvariantCulture);
                return string.IsNullOrEmpty(note)
                    ? ArcLocalization.Text(localization, "arc.SmartFormFill.ReviewDescriptionNoNote",
                        "Needs review, {0}% confident", pct)
                    : ArcLocalization.Text(localization, "arc.SmartFormFill.ReviewDescription",
                        "Needs review, {0}% confident. {1}", pct, note);
            },
            ReviewNote = ArcLocalization.Text(localization, "arc.SmartFormFill.ReviewNote", d.ReviewNote),
            Ready = ArcLocalization.Text(localization, "arc.SmartFormFill.Ready", d.Ready),
            Reading = model => string.IsNullOrWhiteSpace(model)
                ? ArcLocalization.Text(localization, "arc.SmartFormFill.ReadingNoModel", "Reading")
                : ArcLocalization.Text(localization, "arc.SmartFormFill.Reading", "Reading with {0}", model),
            Filling = ArcLocalization.Text(localization, "arc.SmartFormFill.Filling", d.Filling),
            Filled = (filled, review) =>
            {
                string head = filled == 1
                    ? ArcLocalization.Text(localization, "arc.SmartFormFill.FilledOne", "Filled 1 field")
                    : ArcLocalization.Text(localization, "arc.SmartFormFill.Filled", "Filled {0} fields", filled);
                return review > 0
                    ? ArcLocalization.Text(localization, "arc.SmartFormFill.FilledWithReview", "{0}, {1} to review", head, review)
                    : head;
            },
            AllChecked = ArcLocalization.Text(localization, "arc.SmartFormFill.AllChecked", d.AllChecked),
            CheckedField = (field, left) => ArcLocalization.Text(
                localization, "arc.SmartFormFill.CheckedField", "{0} checked. {1} left to review.", field, left),
            NothingFound = ArcLocalization.Text(localization, "arc.SmartFormFill.NothingFound", d.NothingFound),
            Stopped = ArcLocalization.Text(localization, "arc.SmartFormFill.Stopped", d.Stopped),
            ReadFailed = ArcLocalization.Text(localization, "arc.SmartFormFill.ReadFailed", d.ReadFailed),
            Undone = ArcLocalization.Text(localization, "arc.SmartFormFill.Undone", d.Undone),
            SaveBlocked = review => review == 1
                ? ArcLocalization.Text(localization, "arc.SmartFormFill.SaveBlockedOne", "Check {0} field before saving", review)
                : ArcLocalization.Text(localization, "arc.SmartFormFill.SaveBlocked", "Check {0} fields before saving", review),
            Saving = ArcLocalization.Text(localization, "arc.SmartFormFill.Saving", d.Saving),
            Saved = ArcLocalization.Text(localization, "arc.SmartFormFill.Saved", d.Saved),
            SaveFailed = ArcLocalization.Text(localization, "arc.SmartFormFill.SaveFailed", d.SaveFailed),
            Simulated = ArcLocalization.Text(localization, "arc.SmartFormFill.Simulated", d.Simulated),
        };
    }

    /// <summary>The heading of the paste well.</summary>
    public Func<int, string, string, string> WithFieldsToReview { get; init; } =
        (filled, first, second) => $"Filled {filled} fields. Check the {first} and {second}.";
    public Func<int, string> ReadingLines { get; init; } = count => count == 1 ? "Reading 1 line" : $"Reading {count} lines";
    public Func<int, int, string> FillProgress { get; init; } = (current, total) => $"Filling {current} of {total}";
    public Func<int, string> ReadLines { get; init; } = count => $"to read {count} lines";
    public string PasteHeading { get; init; } = "Paste text";

    /// <summary>The hint in the empty paste area.</summary>
    public string PastePlaceholder { get; init; } = "Paste an email signature, a business card or any messy text.";

    /// <summary>The accessible name of the paste area and of the pasted text view.</summary>
    public string PastedText { get; init; } = "Pasted text";

    /// <summary>The model chip beside the paste well: "Read by" and the name (empty without one).</summary>
    public Func<string, string> ReadBy { get; init; } =
        model => string.IsNullOrWhiteSpace(model) ? string.Empty : "Read by " + model;

    /// <summary>The button that pastes the next sample.</summary>
    public string TrySample { get; init; } = "Try sample";

    /// <summary>The accessible name of Try sample, from the sample's label: "Try sample: Email signature".</summary>
    public Func<string, string> TrySampleNamed { get; init; } =
        sample => "Try sample: " + sample;

    /// <summary>The button that reads the text.</summary>
    public string Fill { get; init; } = "Fill";

    /// <summary>The button that stops a read.</summary>
    public string Stop { get; init; } = "Stop";

    /// <summary>The button that returns from the pasted text view to the paste area.</summary>
    public string EditText { get; init; } = "Edit text";

    /// <summary>The Undo button.</summary>
    public string Undo { get; init; } = "Undo";

    /// <summary>The Reset button.</summary>
    public string Reset { get; init; } = "Reset";

    /// <summary>The badge of a field that asks for review.</summary>
    public string Review { get; init; } = "Review";

    /// <summary>The badge of a field the user confirmed.</summary>
    public string Checked { get; init; } = "Checked";

    /// <summary>The badge of a filled field the user changed.</summary>
    public string Edited { get; init; } = "Edited";

    /// <summary>The badge of a confident field, from the confidence 0 to 1: "94%".</summary>
    public Func<double, string> Confidence { get; init; } =
        confidence => Math.Round(Math.Clamp(confidence, 0.0, 1.0) * 100.0).ToString(CultureInfo.InvariantCulture) + "%";

    /// <summary>The accessible name of a field's check button: "Mark phone as correct".</summary>
    public Func<string, string> CheckField { get; init; } =
        field => "Mark " + field.ToLowerInvariant() + " as correct";

    /// <summary>The accessible name of a field's clear button: "Clear Phone".</summary>
    public Func<string, string> ClearField { get; init; } =
        field => "Clear " + field;

    /// <summary>The input's description for a confident field: "Filled by AI, 94% confident".</summary>
    public Func<double, string> ConfidenceDescription { get; init; } =
        confidence => "Filled by AI, " + Math.Round(Math.Clamp(confidence, 0.0, 1.0) * 100.0).ToString(CultureInfo.InvariantCulture) + "% confident";

    /// <summary>The input's description for a field that needs review.</summary>
    public Func<double, string, string> ReviewDescription { get; init; } = (confidence, note) =>
        "Needs review, " + Math.Round(Math.Clamp(confidence, 0.0, 1.0) * 100.0).ToString(CultureInfo.InvariantCulture) + "% confident"
        + (string.IsNullOrEmpty(note) ? string.Empty : ". " + note);

    /// <summary>The note under a field that needs review when the reader gave no reason.</summary>
    public string ReviewNote { get; init; } = "Low confidence. Check this value.";

    /// <summary>The status before anything was read.</summary>
    public string Ready { get; init; } = "Paste text to fill the form";

    /// <summary>The status while reading: "Reading with Claude Sonnet 4", or "Reading" without a model name.</summary>
    public Func<string, string> Reading { get; init; } =
        model => string.IsNullOrWhiteSpace(model) ? "Reading" : "Reading with " + model;

    /// <summary>The status while values flow in.</summary>
    public string Filling { get; init; } = "Filling the form";

    /// <summary>The status after a read: "Filled 6 fields, 1 to review".</summary>
    public Func<int, int, string> Filled { get; init; } = (filled, review) =>
        FormattableString.Invariant($"Filled {filled} {(filled == 1 ? "field" : "fields")}")
        + (review > 0 ? FormattableString.Invariant($", {review} to review") : string.Empty);

    /// <summary>The status once every field that asked for review was checked or edited.</summary>
    public string AllChecked { get; init; } = "All fields checked";

    /// <summary>The status when a field was checked and others still ask for review.</summary>
    public Func<string, int, string> CheckedField { get; init; } = (field, left) =>
        FormattableString.Invariant($"{field} checked. {left} left to review.");

    /// <summary>The status when a read found nothing.</summary>
    public string NothingFound { get; init; } = "No contact details found in the text";

    /// <summary>The status after Stop or Escape during a read.</summary>
    public string Stopped { get; init; } = "Stopped. Nothing changed.";

    /// <summary>The status when the read failed.</summary>
    public string ReadFailed { get; init; } = "Couldn't read the text. Try again.";

    /// <summary>The status after Undo.</summary>
    public string Undone { get; init; } = "Restored the previous values.";

    /// <summary>The status when Save is pressed while fields still need review.</summary>
    public Func<int, string> SaveBlocked { get; init; } = review =>
        FormattableString.Invariant($"Check {review} {(review == 1 ? "field" : "fields")} before saving");

    /// <summary>The status while saving.</summary>
    public string Saving { get; init; } = "Saving";

    /// <summary>The status after a save.</summary>
    public string Saved { get; init; } = "Contact saved";

    /// <summary>The status when the save failed.</summary>
    public string SaveFailed { get; init; } = "Couldn't save. Try again.";

    /// <summary>Appended to the live announcement when the built-in simulated reader ran.</summary>
    public string Simulated { get; init; } = "Simulated";
}
