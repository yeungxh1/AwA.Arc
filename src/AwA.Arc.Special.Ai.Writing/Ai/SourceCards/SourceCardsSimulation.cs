using System;
using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

/// <summary>A one-off a <see cref="SourceCardsSimulation"/> asks its cards to act on.</summary>
internal enum SourceCardsSimulationCue
{
    /// <summary>The story starts over: close the stack and clear the highlight.</summary>
    Reset,

    /// <summary>Highlight a card in the row.</summary>
    FirstTour,

    /// <summary>Highlight a card inside the stack (which opens it).</summary>
    SecondTour,

    /// <summary>Close the stack.</summary>
    Collapse,
}

/// <summary>
/// A simulated search for <see cref="SourceCards"/> (1:1 port of official <c>TKCode.Arc.SourceCardsSimulation</c>),
/// for demos, prototypes, and deterministic tests.
/// <para>
/// In <see cref="SourceCardsScenario.Live"/>, <see cref="Sources"/> stream into reserved slots (first at 0.45s, then
/// every 0.33s), the search finishes at 2.4s, <see cref="Answer"/> streams one word every 70ms with inline <c>[n]</c>
/// citations, the cards tour two citations (one in the row, one inside the stack), close the stack, and loop until
/// someone interacts. In <see cref="SourceCardsScenario.Error"/> the search fails after 2 sources at 2.6s; in
/// <see cref="SourceCardsScenario.Empty"/> it finishes with 0 sources at 1.9s.
/// </para>
/// </summary>
public sealed class SourceCardsSimulation
{
    /// <summary>When the first source arrives, and the step between arrivals (seconds).</summary>
    internal const double FirstArrival = 0.45;
    internal const double ArrivalStep = 0.33;

    /// <summary>The live story beat schedule (seconds).</summary>
    internal const double DoneAt = 2.4;
    internal const double AnswerAt = 2.7;
    internal const double WordStep = 0.07;
    internal const double FirstTourAt = 7.4;
    internal const double SecondTourAt = 10.4;
    internal const double CollapseAt = 13.6;
    internal const double LoopAt = 15.5;

    /// <summary>The failed search: two sources arrive, then it fails at 2.6s.</summary>
    internal const double ErrorAt = 2.6;
    internal const int ErrorArrivals = 2;

    /// <summary>The empty search finishes at 1.9s and reports that time.</summary>
    internal const double EmptyDoneAt = 1.9;

    private readonly List<(double At, Action Run)> _beats = new(64);
    private readonly List<SourceCardsSource> _arrived = new(8);
    private string[] _answer = Array.Empty<string>();
    private int _next;
    private SourceCardsScenario _scenario = SourceCardsScenario.Live;

    /// <summary>Which story to tell: a live search with a cited answer, a failed search, or an empty one.</summary>
    public SourceCardsScenario Scenario
    {
        get => _scenario;
        set
        {
            if (_scenario == value) return;
            _scenario = value;
            if (HasStarted)
            {
                Restart();
            }
        }
    }

    /// <summary>The sources the search finds, in citation order (source 1 is cited as [1]).</summary>
    public IReadOnlyList<SourceCardsSource>? Sources { get; set; }

    /// <summary>The query shown while searching.</summary>
    public string? Query { get; set; }

    /// <summary>The query of the empty scenario, one that finds nothing; <see cref="Query"/> when not set.</summary>
    public string? EmptyQuery { get; set; }

    /// <summary>
    /// The answer the live scenario streams, words separated by spaces; a word written as <c>[n]</c> (optionally followed
    /// by punctuation, as in <c>[3].</c>) becomes a <see cref="SourceCitation"/> of source n.
    /// </summary>
    public string? Answer { get; set; }

    /// <summary>The search time the live scenario reports when it finishes ("6 sources · 2.1s").</summary>
    public TimeSpan? Duration { get; set; }

    /// <summary>The detail the error scenario shows after "Search failed".</summary>
    public string? ErrorText { get; set; }

    /// <summary>Raised when the simulated search changes: a source arrives, status changes, or an answer word streams.</summary>
    public event EventHandler? Changed;

    /// <summary>A one-off for the cards to act on: reset, citation tours, or collapse.</summary>
    internal event Action<SourceCardsSimulationCue>? Cued;

    /// <summary>Whether the story has started since the simulation was made.</summary>
    public bool HasStarted { get; private set; }

    /// <summary>The story time in seconds.</summary>
    public double Time { get; private set; }

    /// <summary>Whether someone has pressed or typed inside the cards: the live story then stops touring and looping.</summary>
    public bool Interacted { get; set; }

    /// <summary>Whether additional scheduled beats remain.</summary>
    internal bool HasMoreBeats => HasStarted && _next < _beats.Count;

    internal SourceCardsStatus Status { get; private set; } = SourceCardsStatus.Done;

    /// <summary>The sources that have arrived so far.</summary>
    internal IReadOnlyList<SourceCardsSource> Arrived => _arrived;

    internal int? Total { get; private set; }
    internal string? ShownQuery { get; private set; }
    internal TimeSpan? ShownDuration { get; private set; }
    internal string? ShownError { get; private set; }

    /// <summary>The words of the answer; the first <see cref="AnswerShown"/> have streamed.</summary>
    internal IReadOnlyList<string> AnswerWords => _answer;

    internal int AnswerShown { get; private set; }

    /// <summary>Creates a curated 6-source webhook verification simulation for demos and prototypes.</summary>
    public static SourceCardsSimulation CreateDefault(SourceCardsScenario scenario = SourceCardsScenario.Live) => new()
    {
        Scenario = scenario,
        Sources = DefaultSampleSources,
        Query = "webhook signature verification",
        EmptyQuery = "webhook retries on the moon",
        Answer = "Read the raw request body before parsing it [1] [2]. Compare the HMAC digest in constant time [3] [6]. " +
                 "Most mismatches come from a framework parsing JSON first [4]; turn that off on the webhook route [5].",
        Duration = TimeSpan.FromMilliseconds(2100),
        ErrorText = "The search provider timed out after 8s.",
    };

    /// <summary>A seven-source webhook answer with timed arrivals, two citations and an expandable stack.</summary>
    public static SourceCardsSimulation CreateWebhook(SourceCardsScenario scenario = SourceCardsScenario.Live) => new()
    {
        Scenario = scenario,
        Sources =
        [
            new("Webhook signatures", "https://docs.stripe.com/webhooks/signature", "Stripe Docs",
                "Use the original request body to verify a Stripe webhook.") { Icon = AiMarks.Stripe, DisplayDomain = "stripe.com" },
            new("Request: text() method", "https://developer.mozilla.org/en-US/docs/Web/API/Request/text", "MDN",
                "The text() method reads the request body and returns a string.") { Icon = AiMarks.Mdn, DisplayDomain = "mozilla.org" },
            new("App Router errors", "https://github.com/vercel/next.js/discussions", "GitHub",
                "Troubleshooting request bodies in App Router route handlers.") { Icon = AiMarks.GitHub },
            new("Signature errors", "https://stackoverflow.com/questions/tagged/stripe-payments", "Stack Overflow",
                "Common causes of webhook signature errors.") { Icon = AiMarks.StackOverflow },
            new("Webhook handlers", "https://vercel.com/guides", "Vercel",
                "Receiving webhook events in a function.") { Icon = AiMarks.Vercel },
            new("HMAC", "https://en.wikipedia.org/wiki/HMAC", "Wikipedia",
                "A message authentication code is computed over the message bytes.") { Icon = AiMarks.Wikipedia, DisplayDomain = "wikipedia.org" },
            new("Receiving events", "https://docs.stripe.com/webhooks", "Stripe Docs",
                "Receive event notifications at the registered endpoint.") { Icon = AiMarks.Stripe, DisplayDomain = "stripe.com" },
        ],
        Query = "stripe webhook signature verification next.js route handler",
        EmptyQuery = "billing-sync service changelog",
        Answer = "Use `request.text()` to read the body before parsing JSON. [2] Changing a single byte can invalidate the signature. [6]",
        Duration = TimeSpan.FromMilliseconds(1600),
        ErrorText = "The search provider timed out after 8s.",
        _timing = new(scenario == SourceCardsScenario.Error ? .35 : .42, .16, 1.56, 1.86, .04, 3.12, 4.66, 6.72, 10.56,
            Error: .90, Empty: .84, Batch: 4),
        SecondCitation = 6,
    };

    private sealed record Timing(double First, double Interval, double Done, double Answer, double Word,
        double FirstTour, double SecondTour, double Collapse, double Loop,
        double Error = ErrorAt, double Empty = EmptyDoneAt, int Batch = 1);

    private Timing _timing = new(FirstArrival, ArrivalStep, DoneAt, AnswerAt, WordStep, FirstTourAt, SecondTourAt, CollapseAt, LoopAt);
    internal int? SecondCitation { get; private init; }

    internal static readonly SourceCardsSource[] DefaultSampleSources =
    [
        new(
            "Verify webhook signatures",
            "https://docs.ledgerpay.dev/webhooks/signatures",
            "Ledgerpay Docs",
            "Compute an HMAC-SHA256 digest over the exact raw request bytes before any middleware parses or normalizes JSON whitespace.",
            "Oct 9, 2026")
        {
            Id = "ledgerpay-webhooks",
            Icon = ArcIcons.ShieldCheck,
            Relevance = 0.98,
        },
        new(
            "Request: text() method — Web APIs",
            "https://webref.dev/api/request/text",
            "WebRef",
            "Calling request.text() reads the stream as UTF-8 without mutating key ordering, making it safe for cryptographic signature checks.",
            "Sep 28, 2026")
        {
            Id = "webref-request-text",
            Icon = ArcIcons.BookOpen,
            Relevance = 0.95,
        },
        new(
            "Constant-time comparison in .NET & JS",
            "https://cryptonotes.io/posts/constant-time-compare",
            "CryptoNotes",
            "Use CryptographicOperations.FixedTimeEquals or timingSafeEqual so response latency never leaks matching prefix bytes.",
            "Sep 14, 2026")
        {
            Id = "cryptonotes-compare",
            Icon = ArcIcons.Lock,
            Relevance = 0.93,
        },
        new(
            "Why does my webhook HMAC never match in production?",
            "https://devanswers.net/q/webhook-hmac-mismatch",
            "DevAnswers",
            "Re-serializing a parsed body alters floating-point formatting and escaped unicode characters, invalidating the upstream digest.",
            "Aug 30, 2026")
        {
            Id = "devanswers-mismatch",
            Relevance = 0.89,
        },
        new(
            "Preserving raw request bodies in edge functions",
            "https://edgehost.app/docs/raw-body",
            "Edgehost Docs",
            "Disable automatic body parsing on the webhook route handler so the worker passes the original byte buffer directly to the verifier.",
            "Oct 2, 2026")
        {
            Id = "edgehost-raw-body",
            Icon = ArcIcons.Zap,
            Relevance = 0.91,
        },
        new(
            "HMAC — Keyed-Hash Message Authentication Code",
            "https://wikiref.org/wiki/HMAC",
            "WikiRef",
            "HMAC combines a cryptographic hash function with a secret key and is resistant to length-extension attacks when verified in constant time.",
            "Jul 19, 2026")
        {
            Id = "wikiref-hmac",
            Relevance = 0.86,
        },
    ];

    /// <summary>Plays the story from the top.</summary>
    public void Restart()
    {
        HasStarted = true;
        Time = 0.0;
        _next = 0;
        BuildBeats();
        RunDueBeats();
    }

    /// <summary>Moves the story on by <paramref name="seconds"/>; returns whether beats are still to come.</summary>
    public bool Advance(double seconds)
    {
        if (!HasStarted)
        {
            return false;
        }
        Time += Math.Max(0.0, seconds);
        RunDueBeats();
        return _next < _beats.Count;
    }

    private void RunDueBeats()
    {
        while (_next < _beats.Count && _beats[_next].At <= Time + 1e-9)
        {
            _beats[_next++].Run();
        }
    }

    private void BuildBeats()
    {
        _beats.Clear();
        var pool = Sources ?? Array.Empty<SourceCardsSource>();
        _answer = string.IsNullOrWhiteSpace(Answer)
            ? Array.Empty<string>()
            : Answer.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        switch (_scenario)
        {
            case SourceCardsScenario.Error:
                Beat(0.0, () => Reset(Query, pool.Count));
                Arrivals(pool, Math.Min(ErrorArrivals, pool.Count));
                Beat(_timing.Error, () =>
                {
                    Status = SourceCardsStatus.Error;
                    ShownError = ErrorText;
                    OnChanged();
                });
                break;

            case SourceCardsScenario.Empty:
                Beat(0.0, () => Reset(EmptyQuery ?? Query, null));
                Beat(_timing.Empty, () =>
                {
                    Status = SourceCardsStatus.Done;
                    ShownDuration = TimeSpan.FromSeconds(_timing.Empty);
                    OnChanged();
                });
                break;

            default:
                Beat(0.0, () => Reset(Query, pool.Count));
                double lastArrival = Arrivals(pool, pool.Count);
                // A longer source list delays completion and the citation tour.
                double shift = Math.Max(0.0, lastArrival + Math.Min(0.3, _timing.Interval) - _timing.Done);
                Beat(_timing.Done + shift, () =>
                {
                    Status = SourceCardsStatus.Done;
                    ShownDuration = Duration;
                    OnChanged();
                });
                int batches = (_answer.Length + _timing.Batch - 1) / _timing.Batch;
                for (int i = 0; i < batches; i++)
                {
                    Beat(_timing.Answer + shift + i * _timing.Word, () =>
                    {
                        AnswerShown = Math.Min(_answer.Length, AnswerShown + _timing.Batch);
                        OnChanged();
                    });
                }
                // A longer answer pushes the tour back so it starts 0.8s after the last word at the earliest.
                double lastWord = _timing.Answer + shift + Math.Max(0, batches - 1) * _timing.Word;
                shift = Math.Max(shift, lastWord + 0.8 - _timing.FirstTour);
                Beat(_timing.FirstTour + shift, () => Cue(SourceCardsSimulationCue.FirstTour));
                Beat(_timing.SecondTour + shift, () => Cue(SourceCardsSimulationCue.SecondTour));
                Beat(_timing.Collapse + shift, () => Cue(SourceCardsSimulationCue.Collapse));
                Beat(_timing.Loop + shift, () =>
                {
                    // The story loops until someone interacts; then it rests on its last state.
                    if (!Interacted)
                    {
                        Time = 0.0;
                        _next = 0;
                    }
                });
                break;
        }
    }

    private void Beat(double at, Action run) => _beats.Add((at, run));

    /// <summary>Schedules the first <paramref name="count"/> arrivals; returns when the last one lands.</summary>
    private double Arrivals(IReadOnlyList<SourceCardsSource> pool, int count)
    {
        double last = 0.0;
        for (int i = 0; i < count; i++)
        {
            var source = pool[i];
            last = _timing.First + i * _timing.Interval;
            Beat(last, () =>
            {
                _arrived.Add(source);
                OnChanged();
            });
        }
        return last;
    }

    private void Reset(string? query, int? total)
    {
        _arrived.Clear();
        Status = SourceCardsStatus.Searching;
        Total = total;
        ShownQuery = query;
        ShownDuration = null;
        ShownError = null;
        AnswerShown = 0;
        Cue(SourceCardsSimulationCue.Reset);
        OnChanged();
    }

    private void Cue(SourceCardsSimulationCue cue)
    {
        if (cue == SourceCardsSimulationCue.Reset || !Interacted)
        {
            Cued?.Invoke(cue);
        }
    }

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
