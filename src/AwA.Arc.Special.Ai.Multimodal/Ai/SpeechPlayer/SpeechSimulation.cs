using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace AwA.Arc.Special.Ai;

/// <summary>Options of <see cref="SpeechSimulation.SynthesizeAsync"/>.</summary>
public sealed class SpeechSimulationOptions
{
    /// <summary>How long the stand-in request waits before it answers, like a network round trip (640 ms).</summary>
    public TimeSpan Delay { get; init; } = TimeSpan.FromMilliseconds(640);

    /// <summary>Rejects instead of answering, to show the failed state.</summary>
    public bool Fail { get; init; }

    /// <summary>The message the rejection carries.</summary>
    public string FailureMessage { get; init; } = "The voice service is busy. Try again in a moment.";
}

/// <summary>
/// A self-playing reading for <see cref="SpeechPlayer.Simulation"/>, for demos and prototypes: the reply to read,
/// its author, and the voices to offer. A player that has no explicit <see cref="SpeechPlayer.Text"/> reads it once
/// mounted and, under <see cref="ArcMotionLevel.Full"/>, reads it again with the other of the first two voices after
/// a short pause, until someone interacts.
/// <para>
/// Also provides <see cref="SynthesizeAsync"/>, <see cref="EstimateTimings"/>, and <see cref="FitTimings"/>,
/// matching official <c>TKCode.Arc.SpeechSimulation</c> 1:1.
/// </para>
/// </summary>
public sealed class SpeechSimulation
{
    /// <summary>The speaking rate the estimate assumes when none is given (words per minute at 1×).</summary>
    public const double DefaultWordsPerMinute = 170.0;

    /// <summary>The average word length the per-word time is scaled around (characters).</summary>
    private const double AverageWordLength = 4.7;

    /// <summary>Canonical default demo voices (Ava, Leo, Maya, Noah).</summary>
    public static IReadOnlyList<SpeechVoice> DefaultVoices { get; } =
    [
        new("ava", "Ava", "Warm and conversational"),
        new("leo", "Leo", "Calm, lower register"),
        new("maya", "Maya", "Bright and upbeat"),
        new("noah", "Noah", "Clear and steady"),
    ];

    /// <summary>Default two-paragraph sample reply for demos.</summary>
    public const string DefaultSampleReply =
        "Lisbon in early May is a lovely choice. Mornings start near 16°C and afternoons reach the low twenties, so pack light layers and shoes with good grip for the steep, cobbled hills.\n\n" +
        "Spend your first morning in Alfama before the crowds arrive, then ride tram 28 across the old town. On day two, take an early train to Sintra and come back in time for sunset at a miradouro.";

    /// <summary>The reply the simulation reads. Blank lines start new paragraphs.</summary>
    public string? Text { get; set; }

    /// <summary>Who wrote the reply, shown above it while the simulation plays (unless the player has its own <see cref="SpeechPlayer.AuthorName"/>).</summary>
    public string? AuthorName { get; set; }

    /// <summary>The voices the picker offers while the simulation plays (unless the player has its own <see cref="SpeechPlayer.Voices"/>); the loop alternates the first two.</summary>
    public IReadOnlyList<SpeechVoice> Voices { get; set; } = [];

    /// <summary>Fail the next uncached simulated voice request. A retry will then succeed.</summary>
    public bool FailNextRequest { get; set; }

    internal bool FlightExample { get; init; }

    /// <summary>A two-paragraph read-aloud example with flight and calendar details.</summary>
    public static SpeechSimulation CreateFlight() => new()
    {
        FlightExample = true,
        Text = "Your flight to Lisbon leaves Thursday at 7:40 from Zurich, gate A54. Check-in closes at 7:00.\n\n" +
            "I added your flight and hotel confirmation to the calendar.",
        AuthorName = "Claude Sonnet 5.5",
        Voices = [DefaultVoices[0], DefaultVoices[1], new("maya", "Maya", "Bright and quick"), new("noah", "Noah", "Steady narrator")],
    };

    /// <summary>Creates a fresh default Lisbon travel sample simulation.</summary>
    public static SpeechSimulation CreateDefaultSample() => new()
    {
        Text = DefaultSampleReply,
        AuthorName = "Atlas 3 Pro",
        Voices = DefaultVoices,
    };

    /// <summary>
    /// Answers <paramref name="request"/> after <see cref="SpeechSimulationOptions.Delay"/> with estimated timings at the
    /// voice's own pace and no audio, or throws <see cref="InvalidOperationException"/> when
    /// <see cref="SpeechSimulationOptions.Fail"/> is set. Honors the request's cancellation.
    /// </summary>
    public static async Task<SpeechAudio> SynthesizeAsync(SpeechRequest request, SpeechSimulationOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(request);
        options ??= new SpeechSimulationOptions();
        if (options.Delay > TimeSpan.Zero)
        {
            await Task.Delay(options.Delay, request.CancellationToken).ConfigureAwait(false);
        }
        request.CancellationToken.ThrowIfCancellationRequested();
        if (options.Fail)
        {
            throw new InvalidOperationException(options.FailureMessage);
        }
        return new SpeechAudio { Timings = EstimateTimings(request.Text, PaceOf(request.Voice)) };
    }

    /// <summary>
    /// One timing per whitespace-separated word of <paramref name="text"/>: each word takes time by its length around
    /// <paramref name="wordsPerMinute"/>, a comma or colon adds a short pause, a sentence end a longer one, and a blank line
    /// (a new paragraph) the longest.
    /// </summary>
    public static IReadOnlyList<SpeechWordTiming> EstimateTimings(string text, double wordsPerMinute = DefaultWordsPerMinute)
    {
        ArgumentNullException.ThrowIfNull(text);
        double perWord = 60.0 / (double.IsFinite(wordsPerMinute) && wordsPerMinute > 0.0 ? wordsPerMinute : DefaultWordsPerMinute);
        var timings = new List<SpeechWordTiming>();
        double at = 0.0;
        int i = 0;
        while (i < text.Length)
        {
            while (i < text.Length && char.IsWhiteSpace(text[i]))
            {
                i++;
            }
            if (i >= text.Length)
            {
                break;
            }
            int start = i;
            while (i < text.Length && !char.IsWhiteSpace(text[i]))
            {
                i++;
            }
            int length = i - start;
            double seconds = perWord * (0.45 + 0.55 * Math.Clamp(length / AverageWordLength, 0.4, 2.6));
            timings.Add(new SpeechWordTiming(TimeSpan.FromSeconds(at), TimeSpan.FromSeconds(at + seconds)));
            at += seconds + PauseAfter(text, i, perWord);
        }
        return timings;
    }

    /// <summary>
    /// Scales <paramref name="timings"/> so the last word ends at <paramref name="duration"/> (an audio file's length when the
    /// service sent no alignment). Empty timings or a zero length come back unchanged.
    /// </summary>
    public static IReadOnlyList<SpeechWordTiming> FitTimings(IReadOnlyList<SpeechWordTiming> timings, TimeSpan duration)
    {
        ArgumentNullException.ThrowIfNull(timings);
        if (timings.Count == 0 || duration <= TimeSpan.Zero || timings[^1].End <= TimeSpan.Zero)
        {
            return timings;
        }
        double scale = duration.TotalMilliseconds / timings[^1].End.TotalMilliseconds;
        var fitted = new SpeechWordTiming[timings.Count];
        for (int i = 0; i < timings.Count; i++)
        {
            fitted[i] = new SpeechWordTiming(
                TimeSpan.FromMilliseconds(timings[i].Start.TotalMilliseconds * scale),
                TimeSpan.FromMilliseconds(timings[i].End.TotalMilliseconds * scale));
        }
        return fitted;
    }

    /// <summary>Each voice's own pace, 170 ± 8 words per minute by its id, so switching voices is audible in the timing.</summary>
    internal static double PaceOf(SpeechVoice voice) => DefaultWordsPerMinute + (StableHash(voice.Id) % 17) - 8;

    private static int StableHash(string text)
    {
        int hash = 0;
        for (int i = 0; i < text.Length; i++)
        {
            hash = unchecked(hash * 31 + text[i]) & 0x7fffffff;
        }
        return hash;
    }

    private static double PauseAfter(string text, int end, double perWord)
    {
        char last = text[end - 1];
        int newlines = 0;
        for (int j = end; j < text.Length && char.IsWhiteSpace(text[j]); j++)
        {
            if (text[j] == '\n')
            {
                newlines++;
            }
        }
        if (newlines >= 2)
        {
            return perWord * 1.6;
        }
        return last switch
        {
            '.' or '!' or '?' => perWord * 1.1,
            ',' or ';' or ':' => perWord * 0.5,
            '—' or '–' => perWord * 0.4,
            _ => 0.0,
        };
    }
}
