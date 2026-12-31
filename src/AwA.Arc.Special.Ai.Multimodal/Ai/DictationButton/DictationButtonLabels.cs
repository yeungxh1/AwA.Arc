using System;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="DictationButton"/> and <see cref="DictationControl"/> show or announce, in English by default.
/// Replace the whole object to localize or reword; counts, times, and errors are format functions.
/// Matches official <c>TKCode.Arc.DictationButtonLabels</c> 1:1.
/// </summary>
public sealed class DictationButtonLabels
{
    /// <summary>The English defaults.</summary>
    public static DictationButtonLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static DictationButtonLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static DictationButtonLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static DictationButtonLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new DictationButtonLabels
        {
            Dictate = ArcLocalization.Text(localization, "arc.DictationButton.Dictate", d.Dictate),
            Cancel = ArcLocalization.Text(localization, "arc.DictationButton.Cancel", d.Cancel),
            Insert = ArcLocalization.Text(localization, "arc.DictationButton.Insert", d.Insert),
            SpeakNow = ArcLocalization.Text(localization, "arc.DictationButton.SpeakNow", d.SpeakNow),
            Transcribing = ArcLocalization.Text(localization, "arc.DictationButton.Transcribing", d.Transcribing),
            TryAgain = ArcLocalization.Text(localization, "arc.DictationButton.TryAgain", d.TryAgain),
            Send = ArcLocalization.Text(localization, "arc.DictationButton.Send", d.Send),
            Field = ArcLocalization.Text(localization, "arc.DictationButton.Field", d.Field),
            Elapsed = ArcLocalization.Text(localization, "arc.DictationButton.Elapsed", d.Elapsed),
            InsertKey = ArcLocalization.Text(localization, "arc.DictationButton.InsertKey", d.InsertKey),
            InsertHint = ArcLocalization.Text(localization, "arc.DictationButton.InsertHint", d.InsertHint),
            CancelKey = ArcLocalization.Text(localization, "arc.DictationButton.CancelKey", d.CancelKey),
            CancelHint = ArcLocalization.Text(localization, "arc.DictationButton.CancelHint", d.CancelHint),
            Time = span =>
            {
                var seconds = Math.Max(0, (long)Math.Floor(span.TotalSeconds));
                return ArcLocalization.Text(localization, "arc.DictationButton.Time", "{0}:{1}",
                    seconds / 60, (seconds % 60).ToString("00", CultureInfo.InvariantCulture));
            },
            Error = code => ArcLocalization.Text(localization, ErrorKey(code), ErrorDefault(code)),
            ErrorShort = code => ArcLocalization.Text(localization, ErrorKey(code) + "Short", ErrorShortDefault(code)),
            ListeningAnnouncement = ArcLocalization.Text(localization, "arc.DictationButton.ListeningAnnouncement", d.ListeningAnnouncement),
            SimulatedAnnouncement = ArcLocalization.Text(localization, "arc.DictationButton.SimulatedAnnouncement", d.SimulatedAnnouncement),
            TranscribingAnnouncement = ArcLocalization.Text(localization, "arc.DictationButton.TranscribingAnnouncement", d.TranscribingAnnouncement),
            InsertedAnnouncement = words => words == 1
                ? ArcLocalization.Text(localization, "arc.DictationButton.InsertedOne", "Inserted 1 word")
                : ArcLocalization.Text(localization, "arc.DictationButton.InsertedMany", "Inserted {0} words", words),
            CancelledAnnouncement = ArcLocalization.Text(localization, "arc.DictationButton.CancelledAnnouncement", d.CancelledAnnouncement),
            SimulatedSent = ArcLocalization.Text(localization, "arc.DictationButton.SimulatedSent", d.SimulatedSent),
            SentAnnouncement = ArcLocalization.Text(localization, "arc.DictationButton.SentAnnouncement", d.SentAnnouncement),
            ErrorAnnouncement = code => ArcLocalization.Text(localization, ErrorKey(code) + "Announcement", ErrorAnnouncementDefault(code)),
        };
    }

    static string ErrorKey(DictationErrorCode code) => code switch
    {
        DictationErrorCode.NotAllowed => "arc.DictationButton.ErrorNotAllowed",
        DictationErrorCode.Unsupported => "arc.DictationButton.ErrorUnsupported",
        DictationErrorCode.NoSpeech => "arc.DictationButton.ErrorNoSpeech",
        DictationErrorCode.AudioCapture => "arc.DictationButton.ErrorAudioCapture",
        DictationErrorCode.Network => "arc.DictationButton.ErrorNetwork",
        _ => "arc.DictationButton.ErrorUnknown",
    };

    static string ErrorDefault(DictationErrorCode code) => code switch
    {
        DictationErrorCode.NotAllowed => "Microphone blocked in system settings",
        DictationErrorCode.Unsupported => "Dictation isn't available here",
        DictationErrorCode.NoSpeech => "No speech heard, try again closer to the mic",
        DictationErrorCode.AudioCapture => "No microphone found",
        DictationErrorCode.Network => "Speech service unreachable, check your connection",
        _ => "Dictation stopped unexpectedly",
    };

    static string ErrorShortDefault(DictationErrorCode code) => code switch
    {
        DictationErrorCode.NotAllowed => "Mic blocked",
        DictationErrorCode.Unsupported => "Unavailable",
        DictationErrorCode.NoSpeech => "No speech heard",
        DictationErrorCode.AudioCapture => "No microphone",
        DictationErrorCode.Network => "Offline",
        _ => "Dictation failed",
    };

    static string ErrorAnnouncementDefault(DictationErrorCode code) => code switch
    {
        DictationErrorCode.NotAllowed => "Microphone blocked. Allow microphone access in system settings, then try again.",
        DictationErrorCode.Unsupported => "Dictation isn't available on this device.",
        DictationErrorCode.NoSpeech => "No speech heard. Move closer to the microphone and try again.",
        DictationErrorCode.AudioCapture => "No microphone found. Connect one and try again.",
        DictationErrorCode.Network => "The speech service is unreachable. Check your connection and try again.",
        _ => "Dictation stopped unexpectedly. Try again.",
    };

    /// <summary>Accessible name and tooltip of the mic.</summary>
    public string Dictate { get; init; } = "Dictate";

    /// <summary>Accessible name and tooltip of the pill's cancel button.</summary>
    public string Cancel { get; init; } = "Cancel";

    /// <summary>Accessible name and tooltip of the pill's insert button.</summary>
    public string Insert { get; init; } = "Insert";

    /// <summary>Shown before the first words arrive in the composer.</summary>
    public string SpeakNow { get; init; } = "Speak now";

    /// <summary>Accessible name and tooltip of the insert button while the last words settle.</summary>
    public string Transcribing { get; init; } = "Transcribing";

    /// <summary>The button that retries after a denied or failed start.</summary>
    public string TryAgain { get; init; } = "Try again";

    /// <summary>Accessible name and tooltip of the send button.</summary>
    public string Send { get; init; } = "Send";

    /// <summary>Accessible name of the composer's field.</summary>
    public string Field { get; init; } = "Message";

    /// <summary>Accessible name of the elapsed time.</summary>
    public string Elapsed { get; init; } = "Recording time";

    /// <summary>The key cap of the insert hint.</summary>
    public string InsertKey { get; init; } = "Enter";

    /// <summary>The words after the insert key cap.</summary>
    public string InsertHint { get; init; } = "to insert";

    /// <summary>The key cap of the cancel hint.</summary>
    public string CancelKey { get; init; } = "Esc";

    /// <summary>The words after the cancel key cap.</summary>
    public string CancelHint { get; init; } = "to cancel";

    /// <summary>The elapsed time in the pill: "0:07", "1:05".</summary>
    public Func<TimeSpan, string> Time { get; init; } = static span =>
    {
        var seconds = Math.Max(0, (long)Math.Floor(span.TotalSeconds));
        return string.Create(CultureInfo.InvariantCulture, $"{seconds / 60}:{seconds % 60:00}");
    };

    /// <summary>What an error says in the toolbar, with where to fix it.</summary>
    public Func<DictationErrorCode, string> Error { get; init; } = static code => code switch
    {
        DictationErrorCode.NotAllowed => "Microphone blocked in system settings",
        DictationErrorCode.Unsupported => "Dictation isn't available here",
        DictationErrorCode.NoSpeech => "No speech heard, try again closer to the mic",
        DictationErrorCode.AudioCapture => "No microphone found",
        DictationErrorCode.Network => "Speech service unreachable, check your connection",
        _ => "Dictation stopped unexpectedly",
    };

    /// <summary>The short form of an error, for a narrow composer (under 400px).</summary>
    public Func<DictationErrorCode, string> ErrorShort { get; init; } = static code => code switch
    {
        DictationErrorCode.NotAllowed => "Mic blocked",
        DictationErrorCode.Unsupported => "Unavailable",
        DictationErrorCode.NoSpeech => "No speech heard",
        DictationErrorCode.AudioCapture => "No microphone",
        DictationErrorCode.Network => "Offline",
        _ => "Dictation failed",
    };

    /// <summary>Announced when listening starts.</summary>
    public string ListeningAnnouncement { get; init; } = "Listening. Press Enter to insert, Escape to cancel.";

    /// <summary>Announced when listening starts with the simulated recognizer.</summary>
    public string SimulatedAnnouncement { get; init; } = "Listening to a simulated voice, nothing is recorded. Press Enter to insert, Escape to cancel.";

    /// <summary>Announced while the last words settle.</summary>
    public string TranscribingAnnouncement { get; init; } = "Transcribing";

    /// <summary>Announced after an insert, from the word count.</summary>
    public Func<int, string> InsertedAnnouncement { get; init; } = static words =>
        words == 1 ? "Inserted 1 word" : string.Create(CultureInfo.InvariantCulture, $"Inserted {words} words");

    /// <summary>Announced when the dictation is cancelled.</summary>
    public string CancelledAnnouncement { get; init; } = "Dictation cancelled";

    /// <summary>Announced when a message has been sent.</summary>
    public string SimulatedSent { get; init; } = "Sent, simulated";

    /// <summary>The announcement after sending a message.</summary>
    public string SentAnnouncement { get; init; } = "Message sent";

    /// <summary>Announced for an error, with how to fix it.</summary>
    public Func<DictationErrorCode, string> ErrorAnnouncement { get; init; } = static code => code switch
    {
        DictationErrorCode.NotAllowed => "Microphone blocked. Allow microphone access in system settings, then try again.",
        DictationErrorCode.Unsupported => "Dictation isn't available on this device.",
        DictationErrorCode.NoSpeech => "No speech heard. Move closer to the microphone and try again.",
        DictationErrorCode.AudioCapture => "No microphone found. Connect one and try again.",
        DictationErrorCode.Network => "The speech service is unreachable. Check your connection and try again.",
        _ => "Dictation stopped unexpectedly. Try again.",
    };
}
