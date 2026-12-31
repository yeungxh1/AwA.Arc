using System;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="SpeechPlayer"/> shows or says, in English by default. Replace the whole object to localize or
/// reword; sentences that carry a value are format functions. Mirrors official <c>TKCode.Arc.SpeechPlayerLabels</c> 1:1.
/// </summary>
public sealed class SpeechPlayerLabels
{
    /// <summary>The English defaults.</summary>
    public static SpeechPlayerLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static SpeechPlayerLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static SpeechPlayerLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static SpeechPlayerLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new SpeechPlayerLabels
        {
            ReadAloud = ArcLocalization.Text(localization, "arc.SpeechPlayer.ReadAloud", d.ReadAloud),
            Player = ArcLocalization.Text(localization, "arc.SpeechPlayer.Player", d.Player),
            Play = ArcLocalization.Text(localization, "arc.SpeechPlayer.Play", d.Play),
            Pause = ArcLocalization.Text(localization, "arc.SpeechPlayer.Pause", d.Pause),
            PlayAgain = ArcLocalization.Text(localization, "arc.SpeechPlayer.PlayAgain", d.PlayAgain),
            Retry = ArcLocalization.Text(localization, "arc.SpeechPlayer.Retry", d.Retry),
            PreparingAudio = ArcLocalization.Text(localization, "arc.SpeechPlayer.PreparingAudio", d.PreparingAudio),
            PreparingVoice = voice => ArcLocalization.Text(localization, "arc.SpeechPlayer.PreparingVoice", "Preparing {0}'s voice", voice),
            SkipBack = ArcLocalization.Text(localization, "arc.SpeechPlayer.SkipBack", d.SkipBack),
            SkipForward = ArcLocalization.Text(localization, "arc.SpeechPlayer.SkipForward", d.SkipForward),
            Progress = ArcLocalization.Text(localization, "arc.SpeechPlayer.Progress", d.Progress),
            PositionOf = (time, total) => ArcLocalization.Text(localization, "arc.SpeechPlayer.PositionOf", "{0} of {1}", time, total),
            SpeedButton = speed => ArcLocalization.Text(localization, "arc.SpeechPlayer.SpeedButton", "Playback speed, {0}", speed),
            VoiceButton = voice => ArcLocalization.Text(localization, "arc.SpeechPlayer.VoiceButton", "Voice: {0}", voice),
            DefaultVoice = ArcLocalization.Text(localization, "arc.SpeechPlayer.DefaultVoice", d.DefaultVoice),
            SimulatedNote = ArcLocalization.Text(localization, "arc.SpeechPlayer.SimulatedNote", d.SimulatedNote),
            StopReading = ArcLocalization.Text(localization, "arc.SpeechPlayer.StopReading", d.StopReading),
            Timeout = voice => ArcLocalization.Text(localization, "arc.SpeechPlayer.Timeout", "{0} timed out. Simulated, nothing was sent.", voice),
            Failed = ArcLocalization.Text(localization, "arc.SpeechPlayer.Failed", d.Failed),
            Copy = ArcLocalization.Text(localization, "arc.SpeechPlayer.Copy", d.Copy),
            Copied = ArcLocalization.Text(localization, "arc.SpeechPlayer.Copied", d.Copied),
            GoodResponse = ArcLocalization.Text(localization, "arc.SpeechPlayer.GoodResponse", d.GoodResponse),
            BadResponse = ArcLocalization.Text(localization, "arc.SpeechPlayer.BadResponse", d.BadResponse),
            Reading = (voice, speed, simulated) => simulated
                ? ArcLocalization.Text(localization, "arc.SpeechPlayer.ReadingSimulated", "Reading with {0} at {1} (simulated, no audio plays)", voice, speed)
                : ArcLocalization.Text(localization, "arc.SpeechPlayer.Reading", "Reading with {0} at {1}", voice, speed),
            PausedAt = time => ArcLocalization.Text(localization, "arc.SpeechPlayer.PausedAt", "Paused at {0}", time),
            SwitchingTo = voice => ArcLocalization.Text(localization, "arc.SpeechPlayer.SwitchingTo", "Switching to {0}", voice),
            FinishedReading = ArcLocalization.Text(localization, "arc.SpeechPlayer.FinishedReading", d.FinishedReading),
            SpeedIs = speed => ArcLocalization.Text(localization, "arc.SpeechPlayer.SpeedIs", "Speed {0}", speed),
            Stopped = ArcLocalization.Text(localization, "arc.SpeechPlayer.Stopped", d.Stopped),
            FeedbackGiven = good => good
                ? ArcLocalization.Text(localization, "arc.SpeechPlayer.FeedbackGood", "Marked as a good response (simulated)")
                : ArcLocalization.Text(localization, "arc.SpeechPlayer.FeedbackBad", "Marked as a bad response (simulated)"),
            FeedbackCleared = ArcLocalization.Text(localization, "arc.SpeechPlayer.FeedbackCleared", d.FeedbackCleared),
            SpeedText = speed => speed switch
            {
                SpeechSpeed.ThreeQuarter => ArcLocalization.Text(localization, "arc.SpeechPlayer.SpeedTextThreeQuarter", "0.75×"),
                SpeechSpeed.OneAndQuarter => ArcLocalization.Text(localization, "arc.SpeechPlayer.SpeedTextOneAndQuarter", "1.25×"),
                SpeechSpeed.OneAndHalf => ArcLocalization.Text(localization, "arc.SpeechPlayer.SpeedTextOneAndHalf", "1.5×"),
                SpeechSpeed.Twice => ArcLocalization.Text(localization, "arc.SpeechPlayer.SpeedTextTwice", "2×"),
                _ => ArcLocalization.Text(localization, "arc.SpeechPlayer.SpeedTextNormal", "1×"),
            },
        };
    }

    /// <summary>The Read aloud button in the action row.</summary>
    public string ReadAloud { get; init; } = "Read aloud";

    /// <summary>The name of the player group.</summary>
    public string Player { get; init; } = "Read aloud player";

    /// <summary>The play button while paused or ready.</summary>
    public string Play { get; init; } = "Play";

    /// <summary>The play button while playing.</summary>
    public string Pause { get; init; } = "Pause";

    /// <summary>The play button once the reply has been read.</summary>
    public string PlayAgain { get; init; } = "Play again";

    /// <summary>The play button after a failure.</summary>
    public string Retry { get; init; } = "Retry";

    /// <summary>The play button while speech is being prepared.</summary>
    public string PreparingAudio { get; init; } = "Preparing audio";

    /// <summary>The shimmering label while a voice is prepared: "Preparing Ava's voice".</summary>
    public Func<string, string> PreparingVoice { get; init; } = voice => $"Preparing {voice}'s voice";

    /// <summary>The skip backward button accessible name.</summary>
    public string SkipBack { get; init; } = "Skip back 5 seconds";

    /// <summary>The skip forward button accessible name.</summary>
    public string SkipForward { get; init; } = "Skip forward 5 seconds";

    /// <summary>The name of the progress bar.</summary>
    public string Progress { get; init; } = "Playback position";

    /// <summary>The progress bar's value text: "0:04 of 0:22".</summary>
    public Func<string, string, string> PositionOf { get; init; } = (time, total) => $"{time} of {total}";

    /// <summary>The speed button's name: "Playback speed, 1×".</summary>
    public Func<string, string> SpeedButton { get; init; } = speed => $"Playback speed, {speed}";

    /// <summary>The voice button's name: "Voice: Ava".</summary>
    public Func<string, string> VoiceButton { get; init; } = voice => $"Voice: {voice}";

    /// <summary>The name of the one voice offered when the player has no voices (your service's default voice).</summary>
    public string DefaultVoice { get; init; } = "Default voice";

    /// <summary>The note in the voice menu when no audio plays.</summary>
    public string SimulatedNote { get; init; } = "Simulated voices, no audio plays.";

    /// <summary>The Stop reading button.</summary>
    public string StopReading { get; init; } = "Stop reading";

    /// <summary>The headline of a failure, shown with an alert icon and the reason.</summary>
    public Func<string, string> Timeout { get; init; } = voice => voice + " timed out. Simulated, nothing was sent.";

    /// <summary>Message shown after a failed synthesis.</summary>
    public string Failed { get; init; } = "Couldn't generate audio";

    /// <summary>The default action buttons: Copy, Good response, and Bad response.</summary>
    public string Copy { get; init; } = "Copy";

    /// <summary>Announced when copy succeeds.</summary>
    public string Copied { get; init; } = "Copied reply";

    /// <inheritdoc cref="Copy"/>
    public string GoodResponse { get; init; } = "Good response";

    /// <inheritdoc cref="Copy"/>
    public string BadResponse { get; init; } = "Bad response";

    /// <summary>Announced when reading starts: voice, speed, and whether audio really plays.</summary>
    public Func<string, string, bool, string> Reading { get; init; } = (voice, speed, simulated) =>
        simulated ? $"Reading with {voice} at {speed} (simulated, no audio plays)" : $"Reading with {voice} at {speed}";

    /// <summary>Announced on pause: "Paused at 0:12".</summary>
    public Func<string, string> PausedAt { get; init; } = time => $"Paused at {time}";

    /// <summary>Announced when the voice changes while reading: "Switching to Leo".</summary>
    public Func<string, string> SwitchingTo { get; init; } = voice => $"Switching to {voice}";

    /// <summary>Announced when the last word was read.</summary>
    public string FinishedReading { get; init; } = "Finished reading";

    /// <summary>Announced when the speed changes: "Speed 1.5×".</summary>
    public Func<string, string> SpeedIs { get; init; } = speed => $"Speed {speed}";

    /// <summary>Announced when the player closes.</summary>
    public string Stopped { get; init; } = "Stopped reading";

    /// <summary>Announced when a default feedback button is pressed (local only, nothing is sent).</summary>
    public Func<bool, string> FeedbackGiven { get; init; } = good =>
        good ? "Marked as a good response (simulated)" : "Marked as a bad response (simulated)";

    /// <summary>Announced when feedback is taken back.</summary>
    public string FeedbackCleared { get; init; } = "Feedback removed";

    /// <summary>The speed labels: "0.75×", "1×", "1.25×", "1.5×", "2×".</summary>
    public Func<SpeechSpeed, string> SpeedText { get; init; } = speed => speed switch
    {
        SpeechSpeed.ThreeQuarter => "0.75×",
        SpeechSpeed.OneAndQuarter => "1.25×",
        SpeechSpeed.OneAndHalf => "1.5×",
        SpeechSpeed.Twice => "2×",
        _ => "1×",
    };
}
