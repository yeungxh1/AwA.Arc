using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word a <see cref="PiiRedaction"/> shows or announces, in English by default
/// (1:1 port of official <c>TKCode.Arc.PiiRedactionLabels</c>).
/// </summary>
public sealed class PiiRedactionLabels
{
    /// <summary>The English defaults.</summary>
    public static PiiRedactionLabels Default { get; } = new();

    /// <summary>Short English captions for the duplicate-charge example.</summary>
    public static PiiRedactionLabels DuplicateCharge { get; } = new()
    {
        Original = "Original",
        ReplyPlaceholder = "Restored reply",
        Scanning = "Scanning",
        NotChecked = "Not scanned",
        Thinking = static _ => "Waiting for Claude",
        Streaming = static _ => "Receiving the reply",
        Restoring = "Restoring your details",
        ScanStopped = "Scan stopped",
        Stopped = "Stopped. No reply was shown",
        Tokens = static values => "[" + string.Join("] [", values) + "]",
    };

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static PiiRedactionLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static PiiRedactionLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static PiiRedactionLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new PiiRedactionLabels
        {
            Title = ArcLocalization.Text(localization, "arc.PiiRedaction.Title", d.Title),
            CardName = ArcLocalization.Text(localization, "arc.PiiRedaction.CardName", d.CardName),
            Simulated = ArcLocalization.Text(localization, "arc.PiiRedaction.Simulated", d.Simulated),
            SimulatedNotice = ArcLocalization.Text(localization, "arc.PiiRedaction.SimulatedNotice", d.SimulatedNotice),
            Message = ArcLocalization.Text(localization, "arc.PiiRedaction.Message", d.Message),
            SafePrompt = ArcLocalization.Text(localization, "arc.PiiRedaction.SafePrompt", d.SafePrompt),
            Original = ArcLocalization.Text(localization, "arc.PiiRedaction.Original", d.Original),
            Placeholder = ArcLocalization.Text(localization, "arc.PiiRedaction.Placeholder", d.Placeholder),
            ShowOriginal = ArcLocalization.Text(localization, "arc.PiiRedaction.ShowOriginal", d.ShowOriginal),
            Name = ArcLocalization.Text(localization, "arc.PiiRedaction.Name", d.Name),
            Email = ArcLocalization.Text(localization, "arc.PiiRedaction.Email", d.Email),
            Phone = ArcLocalization.Text(localization, "arc.PiiRedaction.Phone", d.Phone),
            Card = ArcLocalization.Text(localization, "arc.PiiRedaction.Card", d.Card),
            Ssn = ArcLocalization.Text(localization, "arc.PiiRedaction.Ssn", d.Ssn),
            ApiKey = ArcLocalization.Text(localization, "arc.PiiRedaction.ApiKey", d.ApiKey),
            IpAddress = ArcLocalization.Text(localization, "arc.PiiRedaction.IpAddress", d.IpAddress),
            NotChecked = ArcLocalization.Text(localization, "arc.PiiRedaction.NotChecked", d.NotChecked),
            Checking = ArcLocalization.Text(localization, "arc.PiiRedaction.Checking", d.Checking),
            NoneFound = ArcLocalization.Text(localization, "arc.PiiRedaction.NoneFound", d.NoneFound),
            FilterOff = ArcLocalization.Text(localization, "arc.PiiRedaction.FilterOff", d.FilterOff),
            Tokens = tokens => tokens.Count switch
            {
                0 => string.Empty,
                1 => ArcLocalization.Text(localization, "arc.PiiRedaction.TokensOne", "{0}", tokens[0]),
                _ => ArcLocalization.Text(
                    localization, "arc.PiiRedaction.Tokens", "{0} +{1}", tokens[0], tokens.Count - 1),
            },
            MaskedBadge = count => count == 1
                ? ArcLocalization.Text(localization, "arc.PiiRedaction.MaskedBadgeOne", "1 masked")
                : ArcLocalization.Text(localization, "arc.PiiRedaction.MaskedBadge", "{0} masked", count),
            MarkName = (type, token) => ArcLocalization.Text(
                localization, "arc.PiiRedaction.MarkName", "{0}, redacted as {1}", type, token),
            You = ArcLocalization.Text(localization, "arc.PiiRedaction.You", d.You),
            Model = ArcLocalization.Text(localization, "arc.PiiRedaction.Model", d.Model),
            ReplyPlaceholder = ArcLocalization.Text(localization, "arc.PiiRedaction.ReplyPlaceholder", d.ReplyPlaceholder),
            Scan = ArcLocalization.Text(localization, "arc.PiiRedaction.Scan", d.Scan),
            Stop = ArcLocalization.Text(localization, "arc.PiiRedaction.Stop", d.Stop),
            Send = ArcLocalization.Text(localization, "arc.PiiRedaction.Send", d.Send),
            RunAgain = ArcLocalization.Text(localization, "arc.PiiRedaction.RunAgain", d.RunAgain),
            Retry = ArcLocalization.Text(localization, "arc.PiiRedaction.Retry", d.Retry),
            Reset = ArcLocalization.Text(localization, "arc.PiiRedaction.Reset", d.Reset),
            Copy = ArcLocalization.Text(localization, "arc.PiiRedaction.Copy", d.Copy),
            Copied = ArcLocalization.Text(localization, "arc.PiiRedaction.Copied", d.Copied),
            Ready = ArcLocalization.Text(localization, "arc.PiiRedaction.Ready", d.Ready),
            Scanning = ArcLocalization.Text(localization, "arc.PiiRedaction.Scanning", d.Scanning),
            Redacted = count => count == 1
                ? ArcLocalization.Text(localization, "arc.PiiRedaction.RedactedOne", "1 item redacted")
                : ArcLocalization.Text(localization, "arc.PiiRedaction.Redacted", "{0} items redacted", count),
            NothingFound = ArcLocalization.Text(localization, "arc.PiiRedaction.NothingFound", d.NothingFound),
            Sending = ArcLocalization.Text(localization, "arc.PiiRedaction.Sending", d.Sending),
            Thinking = model => string.IsNullOrWhiteSpace(model)
                ? ArcLocalization.Text(localization, "arc.PiiRedaction.ThinkingNoModel", "Waiting for the model")
                : ArcLocalization.Text(localization, "arc.PiiRedaction.Thinking", "Waiting for {0}", model),
            Streaming = model => string.IsNullOrWhiteSpace(model)
                ? ArcLocalization.Text(localization, "arc.PiiRedaction.StreamingNoModel", "The model is replying")
                : ArcLocalization.Text(localization, "arc.PiiRedaction.Streaming", "{0} is replying", model),
            Restoring = ArcLocalization.Text(localization, "arc.PiiRedaction.Restoring", d.Restoring),
            Done = ArcLocalization.Text(localization, "arc.PiiRedaction.Done", d.Done),
            Stopped = ArcLocalization.Text(localization, "arc.PiiRedaction.Stopped", d.Stopped),
            Failed = ArcLocalization.Text(localization, "arc.PiiRedaction.Failed", d.Failed),
        };
    }

    /// <summary>The card's title and the guard node of the flow.</summary>
    public string Title { get; init; } = "PII guard";

    /// <summary>The card's accessible name.</summary>
    public string CardName { get; init; } = "PII redaction";

    /// <summary>The tag beside the title while the reply is simulated.</summary>
    public string Simulated { get; init; } = "Simulated";

    /// <summary>Added to the announcement of a simulated reply.</summary>
    public string SimulatedNotice { get; init; } = "Simulated, nothing was sent";

    /// <summary>The message section's label before a scan.</summary>
    public string Message { get; init; } = "Message";

    /// <summary>The message section's label while it shows the safe prompt.</summary>
    public string SafePrompt { get; init; } = "Safe prompt";

    /// <summary>The message section's label while it shows the original message after a scan.</summary>
    public string Original { get; init; } = "Original message";

    /// <summary>The placeholder of the empty message field.</summary>
    public string Placeholder { get; init; } = "Paste a message with names, emails, phone numbers, cards, SSNs, API keys, or IPs";

    /// <summary>The label of the switch that flips between the safe prompt and the original.</summary>
    public string ShowOriginal { get; init; } = "Show original";

    /// <summary>The type cells' names.</summary>
    public string Name { get; init; } = "Name";
    public string Email { get; init; } = "Email";
    public string Phone { get; init; } = "Phone";
    public string Card { get; init; } = "Card";
    public string Ssn { get; init; } = "SSN";
    public string ApiKey { get; init; } = "API Key";
    public string IpAddress { get; init; } = "IP";

    /// <summary>A type cell before a scan.</summary>
    public string NotChecked { get; init; } = "Not checked";

    /// <summary>A type cell while the scan runs.</summary>
    public string Checking { get; init; } = "Checking";

    /// <summary>A type cell with nothing of its type.</summary>
    public string NoneFound { get; init; } = "None found";

    /// <summary>A type cell whose category filter has been disabled.</summary>
    public string FilterOff { get; init; } = "Filter off";

    /// <summary>A type cell's value from its tokens: "EMAIL_1", or "EMAIL_1 +1" when there are more.</summary>
    public Func<IReadOnlyList<string>, string> Tokens { get; init; } =
        static tokens => tokens.Count switch
        {
            0 => string.Empty,
            1 => tokens[0],
            _ => tokens[0] + " +" + (tokens.Count - 1).ToString(CultureInfo.InvariantCulture),
        };

    /// <summary>The rolling badge suffix next to the title.</summary>
    public Func<int, string> MaskedBadge { get; init; } =
        static count => count == 1 ? "1 masked" : count.ToString(CultureInfo.InvariantCulture) + " masked";

    /// <summary>The name of a mark in the original message, from the type's name and its token.</summary>
    public Func<string, string, string> MarkName { get; init; } =
        static (type, token) => type + ", redacted as " + token;

    /// <summary>The person's node of the flow.</summary>
    public string You { get; init; } = "You";

    /// <summary>The model's step on the flow when no model name is given.</summary>
    public string Model { get; init; } = "Model";

    /// <summary>The reply section's text before a reply arrives.</summary>
    public string ReplyPlaceholder { get; init; } = "The reply shows here once the safe prompt is sent.";

    /// <summary>The primary action before a scan.</summary>
    public string Scan { get; init; } = "Scan";

    /// <summary>The primary action while something runs.</summary>
    public string Stop { get; init; } = "Stop";

    /// <summary>The primary action once the message is redacted.</summary>
    public string Send { get; init; } = "Send";

    /// <summary>The primary action once the reply is restored.</summary>
    public string RunAgain { get; init; } = "Run again";

    /// <summary>The primary action after a failure.</summary>
    public string Retry { get; init; } = "Retry";

    /// <summary>The button that returns to the editable message.</summary>
    public string Reset { get; init; } = "Reset";

    /// <summary>Copy redacted prompt button labels.</summary>
    public string Copy { get; init; } = "Copy";
    public string Copied { get; init; } = "Copied";

    /// <summary>The status before a scan.</summary>
    public string Ready { get; init; } = "Ready to scan";

    /// <summary>The status while scanning.</summary>
    public string Scanning { get; init; } = "Scanning for personal data";

    /// <summary>The status once redacted, from the number of entities.</summary>
    public Func<int, string> Redacted { get; init; } =
        static count => count == 1 ? "1 item redacted" : count.ToString(CultureInfo.InvariantCulture) + " items redacted";

    /// <summary>The status once a scan found nothing.</summary>
    public string NothingFound { get; init; } = "No personal data found";

    /// <summary>The status while the safe prompt travels to the model.</summary>
    public string Sending { get; init; } = "Sending the safe prompt";

    /// <summary>The status while the model works, from its name.</summary>
    public Func<string, string> Thinking { get; init; } =
        static model => string.IsNullOrWhiteSpace(model) ? "Waiting for the model" : "Waiting for " + model;

    /// <summary>The status while the reply streams in, from the model's name.</summary>
    public Func<string, string> Streaming { get; init; } =
        static model => string.IsNullOrWhiteSpace(model) ? "The model is replying" : model + " is replying";

    /// <summary>The status while the values are put back.</summary>
    public string Restoring { get; init; } = "Restoring original values";

    /// <summary>The status once the reply is restored.</summary>
    public string Done { get; init; } = "Reply restored";

    /// <summary>Optional status when a scan is cancelled before a safe prompt exists.</summary>
    public string? ScanStopped { get; init; }

    /// <summary>The status after Stop.</summary>
    public string Stopped { get; init; } = "Stopped";

    /// <summary>The status of a failure without a message of its own.</summary>
    public string Failed { get; init; } = "Something went wrong";

    internal string LabelFor(PiiType type) => type switch
    {
        PiiType.Name => Name,
        PiiType.Email => Email,
        PiiType.Phone => Phone,
        PiiType.Card => Card,
        PiiType.Ssn => Ssn,
        PiiType.ApiKey => ApiKey,
        _ => IpAddress,
    };
}
