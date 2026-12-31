using System;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Plays a reasoning string into a <see cref="ReasoningBlock"/> the way a model streams it, for demos, prototypes,
/// and deterministic tests (1:1 port of <c>TKCode.Arc.ReasoningBlockSimulation</c>):
/// the block thinks, the seconds count, and <see cref="Reasoning"/> arrives three words every 45 ms;
/// then the block finishes with the exact time it took.
/// </summary>
public sealed class ReasoningBlockSimulation
{
    /// <summary>Words that arrive per tick.</summary>
    public const int WordsPerTick = 3;

    /// <summary>Seconds between ticks (45 ms).</summary>
    public const double TickSeconds = 0.045;

    private string[] _words = [];
    private int _shown;
    private double _sinceTick;
    private double _elapsed;
    private string _text = string.Empty;
    private ReasoningStatus _status = ReasoningStatus.Done;
    private bool _started;

    /// <summary>Creates a simulation with no reasoning; set <see cref="Reasoning"/>.</summary>
    public ReasoningBlockSimulation()
    {
    }

    /// <summary>Creates a simulation seeded with <paramref name="reasoning"/>.</summary>
    public ReasoningBlockSimulation(string? reasoning)
    {
        Reasoning = reasoning;
    }

    /// <summary>Creates a simulation pre-loaded with the official 4-step Stripe webhook reasoning.</summary>
    public static ReasoningBlockSimulation CreateDefault(string? reasoning = null)
        => new(reasoning ?? ReasoningBlockText.DefaultReasoning);

    /// <summary>Concise webhook example with four milestones and a three-second live run.</summary>
    public const string WebhookSummary =
        "**Reading the webhook handler**\n\nEach delivery runs the order handler again.\n\n" +
        "**Checking retries**\n\nA slow receipt delays the response and triggers a retry.\n\n" +
        "**Tracing the second charge**\n\nAll 37 duplicate charges followed retries with new keys.\n\n" +
        "**Choosing a fix**\n\nReuse the invoice ID and queue the receipt.";

    /// <summary>Creates a live, completed or interrupted example for the same webhook.</summary>
    public static ReasoningBlock CreateWebhookExample(ReasoningStatus status, Action? retry = null)
    {
        var block = new ReasoningBlock
        {
            Class = "max-w-[460px] rounded-[14px]",
            Mark = AiMarks.Claude,
            ShowStepStatus = true,
            Labels = new ReasoningBlockLabels
            {
                Interrupted = "Interrupted",
                Stopped = "Stopped thinking",
                StoppedStatus = "Stopped before finishing",
                ErrorFallback = "Connection lost. Try again.",
            },
            IsExpanded = status == ReasoningStatus.Done,
            OnRetry = retry,
        };
        if (status == ReasoningStatus.Thinking)
        {
            block.Simulation = new ReasoningBlockSimulation(WebhookSummary) { _example = 0 };
        }
        else
        {
            block.Status = status;
            block.Reasoning = status == ReasoningStatus.Error
                ? WebhookSummary[..WebhookSummary.IndexOf("**Tracing", StringComparison.Ordinal)].TrimEnd()
                : WebhookSummary;
            block.ElapsedSeconds = 7;
        }
        return block;
    }

    /// <summary>
    /// Cycles through three narrated, simulated examples. Opening the panel manually
    /// leaves it under user control for the rest of that run.
    /// </summary>
    public static ReasoningBlock CreateLiveTour()
    {
        var block = CreateWebhookExample(ReasoningStatus.Thinking);
        block.Simulation!.CycleExamples = true;
        return block;
    }

    private static readonly (string Model, string Text)[] s_examples =
    [
        ("Claude Opus 5.5", WebhookSummary),
        ("Claude Sonnet 5.5",
            "**Checking calendars**\n\nEleven of 14 people are free on Nov 12.\n\n" +
            "**Comparing venue options**\n\nKraftwerk can reserve the room until Friday.\n\n" +
            "**Comparing dates**\n\nAll 14 can make Nov 19 and the price stays the same.\n\n" +
            "**Drafting the answer**\n\nConfirm Nov 19 with the guests and venue."),
        ("Claude Fable 5.1",
            "**Splitting churn by plan**\n\nTeam churn grew from 2.1% to 3.4% in September.\n\n" +
            "**Comparing release dates**\n\nPer-seat pricing cost more for 44 of 61 lost accounts.\n\n" +
            "**Reading exit surveys**\n\nEighteen customers cited unused seats.\n\n" +
            "**Forming the answer**\n\nOffer a seat review to all 112 at-risk accounts."),
    ];

    private int _example = -1;
    private (double At, string Text)[] _cues = [];

    internal bool CycleExamples { get; private set; }
    internal string? ExampleModel => _example < 0 ? null : s_examples[_example].Model;
    internal long DisplayedSeconds => _example < 0
        ? ReasoningBlockText.WholeSecondsFloor(Elapsed)
        : Math.Max(0, (_shown - 1) / 2);

    internal void NextExample()
    {
        _example = (_example + 1) % s_examples.Length;
        Reasoning = s_examples[_example].Text;
        Restart();
    }

    // Reveal each heading together with the first phrase. The four short bursts
    // arrive independently of the length of the text or the frame rate.
    private static (double At, string Text)[] BuildCues(string text)
    {
        var steps = ReasoningBlockText.Parse(text);
        var cues = new (double, string)[steps.Count * 2];
        string prefix = string.Empty;
        for (int i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            if (i > 0) prefix += "\n\n";
            if (step.Heading is { Length: > 0 }) prefix += $"**{step.Heading}**\n\n";
            string body = step.Text ?? string.Empty;
            string[] words = body.Split(' ');
            double at = .86 + i * .82;
            cues[2 * i] = (at, prefix + string.Join(' ', words, 0, Math.Min(3, words.Length)));
            prefix += body;
            cues[2 * i + 1] = (at + .065, prefix);
        }
        return cues;
    }

    /// <summary>
    /// The whole reasoning to stream, formatted as <see cref="ReasoningBlock.Reasoning"/> reads it
    /// (blank lines split paragraphs, <c>**Heading**</c> or <c>## Heading</c> starts a step).
    /// Changes take effect the next time <see cref="Restart"/> is called.
    /// </summary>
    public string? Reasoning { get; set; }

    /// <summary>Current simulated status: <see cref="ReasoningStatus.Thinking"/> while streaming, then Done or Stopped.</summary>
    public ReasoningStatus Status => _status;

    /// <summary>The reasoning streamed so far.</summary>
    public string Text => _text;

    /// <summary>How long the simulated model has thought.</summary>
    public TimeSpan Elapsed => TimeSpan.FromSeconds(_elapsed);

    /// <summary>Whether the simulation has started at least once.</summary>
    public bool HasStarted => _started;

    /// <summary>Whether the simulation is actively streaming.</summary>
    public bool IsPlaying => _status == ReasoningStatus.Thinking;

    /// <summary>Raised when the streamed text, status, or whole-second count changes.</summary>
    public event EventHandler? Changed;

    /// <summary>Raised once the last word has arrived and the simulated model finishes thinking.</summary>
    public event EventHandler? Finished;

    /// <summary>Starts over: status becomes Thinking, text clears, and words stream from the beginning.</summary>
    public void Restart()
    {
        if (_example >= 0)
        {
            _cues = BuildCues(Reasoning ?? string.Empty);
        }
        else
        {
            _words = string.IsNullOrEmpty(Reasoning) ? [] : Reasoning.Split(' ');
        }
        _shown = 0;
        _sinceTick = 0.0;
        _elapsed = 0.0;
        _text = string.Empty;
        _status = ReasoningStatus.Thinking;
        _started = true;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Stops in place: status becomes <see cref="ReasoningStatus.Stopped"/> and streamed text is preserved.</summary>
    public void Stop()
    {
        if (_status != ReasoningStatus.Thinking)
        {
            return;
        }
        _status = ReasoningStatus.Stopped;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Advances the simulation by <paramref name="time"/>; returns whether anything on screen changed.
    /// The thinking time stops at the exact tick that finishes, regardless of how much extra time was passed.
    /// </summary>
    public bool Advance(TimeSpan time)
    {
        if (_status != ReasoningStatus.Thinking || time <= TimeSpan.Zero)
        {
            return false;
        }
        if (_example >= 0)
        {
            double finish = _cues.Length == 0 ? 0 : _cues[^1].At + .075;
            _elapsed = Math.Min(finish, _elapsed + time.TotalSeconds);
            int previous = _shown;
            while (_shown < _cues.Length && _elapsed >= _cues[_shown].At)
            {
                _text = _cues[_shown++].Text;
            }
            if (_elapsed >= finish) _status = ReasoningStatus.Done;
            if (previous == _shown && IsPlaying) return false;
            Changed?.Invoke(this, EventArgs.Empty);
            if (!IsPlaying) Finished?.Invoke(this, EventArgs.Empty);
            return true;
        }

        long second = (long)_elapsed;
        double remaining = time.TotalSeconds;
        bool changed = false;

        while (remaining > 0.0 && _status == ReasoningStatus.Thinking)
        {
            double step = Math.Min(remaining, TickSeconds - _sinceTick);
            remaining -= step;
            _elapsed += step;
            _sinceTick += step;
            if (_sinceTick < TickSeconds - 1e-9)
            {
                continue;
            }
            _sinceTick = 0.0;
            changed = true;
            if (_shown >= _words.Length)
            {
                _status = ReasoningStatus.Done;
            }
            else
            {
                _shown = Math.Min(_words.Length, _shown + WordsPerTick);
                _text = string.Join(' ', _words, 0, _shown);
            }
        }

        changed |= (long)_elapsed != second;
        if (changed)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
        if (_status == ReasoningStatus.Done)
        {
            Finished?.Invoke(this, EventArgs.Empty);
        }
        return changed;
    }
}
