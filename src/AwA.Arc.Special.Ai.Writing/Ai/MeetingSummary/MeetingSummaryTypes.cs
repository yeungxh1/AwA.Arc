using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Processing status of <see cref="MeetingSummary"/>.</summary>
public enum MeetingSummaryStatus
{
    /// <summary>The transcript is being summarized: a shimmering label and skeleton bars in place of the notes.</summary>
    Summarizing = 0,

    /// <summary>The notes are ready (with empty lists the card shows its no-transcript state).</summary>
    Ready = 1,

    /// <summary>Summarizing failed: an error title, the message in <see cref="MeetingSummary.ErrorText"/> and Try again.</summary>
    Error = 2,
}

/// <summary>Lifecycle state of sending an action item to a target.</summary>
public enum MeetingSummarySendState
{
    /// <summary>Not sent: shows the target mark.</summary>
    Idle = 0,

    /// <summary>In flight: shows an animated spinner.</summary>
    Sending = 1,

    /// <summary>Succeeded: shows a chip with the target mark, issue/doc reference, and check mark.</summary>
    Sent = 2,

    /// <summary>Failed: shows an alert glyph and Retry.</summary>
    Failed = 3,
}

/// <summary>Meeting participant displayed as an avatar chip / stack member.</summary>
public sealed record MeetingAttendee(string Id, string Name, string? Role = null)
{
    /// <summary>Optional colour index for a local gradient avatar in samples.</summary>
    public int? AvatarIndex { get; init; }

    /// <summary>Optional avatar image URL; initials are drawn when null.</summary>
    public string? AvatarUrl { get; init; }
}

/// <summary>Transcript quote backing a summary point, decision, or action item.</summary>
public sealed record MeetingSummaryQuote(string SpeakerId, string Timestamp, string Text)
{
    /// <summary>Creates a quote using a <see cref="TimeSpan"/> offset from the start of the recording.</summary>
    public MeetingSummaryQuote(string speakerId, TimeSpan at, string text)
        : this(speakerId, MeetingSummaryFormat.Timestamp(at), text)
    {
        At = at;
    }

    /// <summary>Optional structured recording offset; formatted via <see cref="MeetingSummaryFormat.Timestamp"/> when set.</summary>
    public TimeSpan? At { get; init; }

    /// <summary>Formatted display timestamp ("2:14" / "04:18").</summary>
    public string EffectiveTimestamp =>
        !string.IsNullOrWhiteSpace(Timestamp)
            ? Timestamp
            : (At.HasValue ? MeetingSummaryFormat.Timestamp(At.Value) : "0:00");
}

/// <summary>One bullet in the summary or decisions list.</summary>
public sealed record MeetingSummaryPoint(string Id, string Text, MeetingSummaryQuote? Quote = null);

/// <summary>Action item extracted from the call with owner, due date, and completion flag.</summary>
public sealed record MeetingActionItem(
    string Id,
    string Text,
    string? OwnerId = null,
    string? Due = null,
    bool IsDone = false,
    MeetingSummaryQuote? Quote = null)
{
    /// <summary>Creates an action item using a structured <see cref="DateOnly"/> due date.</summary>
    public MeetingActionItem(
        string id,
        string text,
        string? ownerId,
        DateOnly? dueDate,
        bool isDone = false,
        MeetingSummaryQuote? quote = null)
        : this(id, text, ownerId, dueDate.HasValue ? MeetingSummaryLabels.Default.DueDateOnly(dueDate.Value) : null, isDone, quote)
    {
        DueDate = dueDate;
    }

    /// <summary>Optional structured due date for locale-aware formatting via <see cref="MeetingSummaryLabels"/>.</summary>
    public DateOnly? DueDate { get; init; }
}

/// <summary>Structured summary payload for one meeting.</summary>
public sealed record MeetingSummaryData(
    string Title,
    string DateLabel,
    string DurationLabel,
    IReadOnlyList<MeetingAttendee> Attendees,
    IReadOnlyList<MeetingSummaryPoint> Summary,
    IReadOnlyList<MeetingSummaryPoint> Decisions,
    IReadOnlyList<MeetingActionItem> ActionItems)
{
    /// <summary>The meeting platform name ("Video call", "Google Meet", "Zoom"). Empty hides it.</summary>
    public string Platform { get; init; } = "Video call";

    /// <summary>Custom 24×24 stroked platform mark; null draws the default Lucide video glyph.</summary>
    public SvgDocument? PlatformMark { get; init; }

    /// <summary>Optional structured local start time; falls back to <see cref="DateLabel"/> when null.</summary>
    public DateTime? StartsAt { get; init; }

    /// <summary>Optional structured call length in minutes; falls back to <see cref="DurationLabel"/> when 0.</summary>
    public int DurationMinutes { get; init; }

    /// <summary>Transcript word count shown in the footer ("4,812 words"); 0 hides it.</summary>
    public int TranscriptWords { get; init; }

    /// <summary>True when there are no summary points, decisions, or action items (the no-transcript state).</summary>
    public bool IsEmpty =>
        (Summary is null || Summary.Count == 0) &&
        (Decisions is null || Decisions.Count == 0) &&
        (ActionItems is null || ActionItems.Count == 0);

    /// <summary>Finds the attendee with <paramref name="id"/>, or returns null.</summary>
    public MeetingAttendee? Attendee(string? id)
    {
        if (string.IsNullOrEmpty(id) || Attendees is null)
        {
            return null;
        }
        for (int i = 0; i < Attendees.Count; i++)
        {
            if (string.Equals(Attendees[i].Id, id, StringComparison.Ordinal))
            {
                return Attendees[i];
            }
        }
        return null;
    }
}

/// <summary>
/// Destination where an action item can be sent (an issue tracker or a docs app).
/// Defaults are <see cref="Issues"/> and <see cref="Docs"/>.
/// </summary>
public sealed class MeetingSummarySendTarget
{
    public MeetingSummarySendTarget(string id, string name, SvgDocument? mark = null)
    {
        Id = id;
        Name = name;
        Mark = mark;
    }

    /// <summary>A generic issue tracker (circle-dot glyph).</summary>
    public static MeetingSummarySendTarget Issues { get; } = new("issues", "Issues", ArcIcons.CircleDot);

    /// <summary>A generic notes or docs app (file-text glyph).</summary>
    public static MeetingSummarySendTarget Docs { get; } = new("docs", "Docs", ArcIcons.FileText);

    /// <summary>Stable identifier ("issues", "docs", "linear").</summary>
    public string Id { get; }

    /// <summary>Display name ("Issues", "Docs", "Linear").</summary>
    public string Name { get; }

    /// <summary>Optional 24×24 stroked mark; null draws <see cref="ArcIcons.Send"/>.</summary>
    public SvgDocument? Mark { get; }

    public override string ToString() => Name;
}

/// <summary>Result returned by sending an action item to a target.</summary>
public sealed record MeetingSummarySendResult(string? Reference = null, Uri? Url = null);

/// <summary>
/// Scripted call simulation played when <see cref="MeetingSummary.Meeting"/> and <see cref="MeetingSummary.Summarizer"/>
/// are null. Plays the summarizing pass, streams the notes in, and (unless the user interacts first) checks off the second
/// action item and sends the first one.
/// </summary>
public sealed class MeetingSummarySimulation
{
    /// <summary>Whether auto-play should demonstrate checking and sending after the notes finish.</summary>
    public bool DemonstrateTasks { get; set; } = true;

    /// <summary>Delay before the simulated notes begin to stream.</summary>
    public TimeSpan SummarizingDuration { get; set; } = MeetingSummaryTokens.PassDuration;

    /// <summary>Short billing review with a quote per line and two export destinations.</summary>
    public static MeetingSummarySimulation CreateAnnualReview() => new()
    {
        ModelName = "Claude Sonnet 5.5",
        FirstReferenceNumber = 141,
        DemonstrateTasks = false,
        SummarizingDuration = TimeSpan.FromMilliseconds(240),
        ReferenceFormats = new Dictionary<string, string> { ["linear"] = "PRC-{0}", ["notion"] = "DOC-{0}" },
        Meeting = new MeetingSummaryData(
            "Annual plan review", "Tue, Oct 27  ·  10:00 to 10:42", "42 min",
            [
                new("diane", "Diane Foster") { AvatarIndex = 0 }, new("nathan", "Nathan Cole") { AvatarIndex = 1 },
                new("jasmine", "Jasmine Brooks") { AvatarIndex = 2 }, new("marcus", "Marcus Johnson") { AvatarIndex = 3 },
                new("andre", "Andre Williams") { AvatarIndex = 4 }, new("chloe", "Chloe Nguyen") { AvatarIndex = 5 }, new("ava", "Ava Mitchell"),
            ],
            [
                new("conversion", "Annual plans converted at 31%, monthly at 22%.",
                    new("chloe", "04:12", "Across 11,400 visitors the annual arm converts at 31 percent. Trial starts are flat, so we're not scaring anyone off.")),
            ],
            [
                new("rollout", "Start with half of new visitors.",
                    new("diane", "34:02", "Fifty percent of new traffic first. If refunds look normal for two weeks, we open it up.")),
            ],
            [
                new("label", "Update the savings label", "jasmine", "Oct 29", false,
                    new("jasmine", "32:11", "I'll update the label in the toggle and the mobile sheet today or tomorrow.")),
                new("toggle", "Ship the billing toggle", "marcus", "Nov 4", false,
                    new("marcus", "28:14", "Once I have the IDs it's a day of work. I'll keep it behind pricing-v3 until we flip it.")),
            ])
        {
            Platform = "Google Meet",
            PlatformMark = AiMarks.Meet,
        },
    };

    /// <summary>The notes of the simulated call.</summary>
    public MeetingSummaryData? Meeting { get; set; }

    /// <summary>The model name credited in the footer when <see cref="MeetingSummary.ModelName"/> is not overridden.</summary>
    public string? ModelName { get; set; }

    /// <summary>
    /// Reference format string per <see cref="MeetingSummarySendTarget.Id"/> (e.g. <c>"ARC-{0}"</c> or <c>"ISS-{0}"</c>).
    /// A target without one shows "Sent".
    /// </summary>
    public IReadOnlyDictionary<string, string>? ReferenceFormats { get; set; }

    /// <summary>Number of the first simulated send (default 411).</summary>
    public int FirstReferenceNumber { get; set; } = 411;

    /// <summary>Formats the simulated reference for <paramref name="target"/> and <paramref name="number"/>, or null.</summary>
    internal string? Reference(MeetingSummarySendTarget target, int number) =>
        ReferenceFormats is { } formats && formats.TryGetValue(target.Id, out string? format) && !string.IsNullOrEmpty(format)
            ? string.Format(CultureInfo.InvariantCulture, format, number)
            : null;
}
