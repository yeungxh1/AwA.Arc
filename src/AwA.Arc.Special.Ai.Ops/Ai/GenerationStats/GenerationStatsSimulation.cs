using System;
using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// One response a <see cref="GenerationStatsSimulation"/> plays: the model and its prices, the token counts it ends on, how
/// long the first token takes and the peak speed. Give <see cref="FailAtTokens"/> to make it fail once at that output count
/// and succeed when retried.
/// </summary>
public sealed record GenerationStatsRun
{
    /// <summary>The model that answers; the strip is named after it.</summary>
    public GenerationModel? Model { get; init; }

    /// <summary>The prices the run's cost is worked out from; null leaves the Rate and Cost columns empty.</summary>
    public GenerationPricing? Pricing { get; init; }

    /// <summary>Input (prompt) tokens, cached ones included.</summary>
    public long InputTokens { get; init; }

    /// <summary>The part of the input read from the prompt cache.</summary>
    public long CachedTokens { get; init; }

    /// <summary>Output tokens the run ends on, reasoning tokens not included.</summary>
    public long OutputTokens { get; init; }

    /// <summary>Reasoning (thinking) tokens; zero leaves the row out.</summary>
    public long ReasoningTokens { get; init; }

    /// <summary>Time from the request to the first token.</summary>
    public TimeSpan TimeToFirstToken { get; init; }

    /// <summary>The speed the stream ramps up to, in tokens per second.</summary>
    public double PeakTokensPerSecond { get; init; }

    /// <summary>The output count at which the first attempt fails; null never fails.</summary>
    public long? FailAtTokens { get; init; }

    /// <summary>The reason a failed attempt shows; null shows <see cref="GenerationStatsLabels.DefaultError"/>.</summary>
    public string? ErrorText { get; init; }

    // Recorded length of a demonstration. Normal simulations retain their variable rate.
    internal int DurationMs { get; init; }
}

/// <summary>
/// A simulated stream for a <see cref="GenerationStats"/> that has no <see cref="GenerationStats.Status"/>: it plays
/// <see cref="Runs"/> in order on its own virtual clock, which the strip advances in 40ms steps while it is on screen
/// (full motion only), so leaving the screen pauses the run. A run waits for its first token, then streams with a ramp up
/// and a few percent of waver, in chunks of four or more tokens, and settles; a run with
/// <see cref="GenerationStatsRun.FailAtTokens"/> fails there once and succeeds when retried (by Retry, or on its own after a
/// short wait). A settled run stays on screen while the breakdown is open. Nothing is sent anywhere. Create one per strip:
/// it keeps the playback state.
/// </summary>
public sealed class GenerationStatsSimulation
{
    /// <summary>The step of the virtual clock.</summary>
    internal const double TickSeconds = 0.04;

    /// <summary>How long a settled run stays before the next one starts.</summary>
    internal const double SettledSeconds = 3.2;

    /// <summary>How long a failed run waits before it retries on its own.</summary>
    internal const double FailedSeconds = 2.8;

    /// <summary>The pause before the first run starts.</summary>
    internal const double FirstDelaySeconds = 0.6;

    private static readonly GenerationStatsRun s_none = new();

    private enum Phase
    {
        Pausing,
        Waiting,
        Streaming,
        Settled,
        Failed,
    }

    private readonly HashSet<int> _failedOnce = new();
    private IReadOnlyList<GenerationStatsRun> _runs = [];
    private Random _random = new(7);
    private int _index;
    private Phase _phase = Phase.Pausing;
    private double _phaseTime;
    private double _runTime;
    private double _tokens;
    private long _emitted;
    internal bool Tour { get; private init; }
    internal bool ShowDetails => Tour && _phase == Phase.Settled && _phaseTime is >= 0.92 and < 4.0;

    private double _carry;
    private bool _retrying;
    private int _nextChunk = 4;

    /// <summary>Creates a simulation with no runs; set <see cref="Runs"/>.</summary>
    public GenerationStatsSimulation()
    {
        Restart();
    }

    /// <summary>
    /// Creates a deterministic 4-run default simulation showcasing cached prompts, reasoning models, fast mini models,
    /// and a transient provider error that recovers on retry.
    /// </summary>
    public static GenerationStatsSimulation CreateDefault() => new()
    {
        Runs = DefaultRuns,
    };

    /// <summary>Four priced samples with an automatic breakdown and a recoverable overload on the last model.</summary>
    public static GenerationStatsSimulation CreateTour() => new()
    {
        Tour = true,
        Runs =
        [
            new()
            {
                Model = new("Claude Sonnet 5.5", "anthropic", "claude-sonnet-5-5") { Mark = AiMarks.Claude },
                Pricing = new(3, 15, .30), InputTokens = 6214, CachedTokens = 5632, OutputTokens = 284,
                TimeToFirstToken = TimeSpan.FromMilliseconds(420), PeakTokensPerSecond = 101, DurationMs = 3400,
            },
            new()
            {
                Model = new("GPT-6.1 Sol", "openai", "gpt-6.1-sol") { Mark = AiMarks.OpenAi },
                Pricing = new(2.5, 12, .25), InputTokens = 3948, CachedTokens = 2560, OutputTokens = 318, ReasoningTokens = 224,
                TimeToFirstToken = TimeSpan.FromMilliseconds(690), PeakTokensPerSecond = 116, DurationMs = 3600,
            },
            new()
            {
                Model = new("Gemini 3.8 Flash", "google", "gemini-3.8-flash") { Mark = AiMarks.Gemini },
                Pricing = new(.30, 2.50, .03), InputTokens = 8416, CachedTokens = 6144, OutputTokens = 642,
                TimeToFirstToken = TimeSpan.FromMilliseconds(260), PeakTokensPerSecond = 252, DurationMs = 2960,
            },
            new()
            {
                Model = new("Mistral Large 4", "mistral", "mistral-large-4") { Mark = AiMarks.Mistral },
                Pricing = new(2, 6, .20), InputTokens = 4120, OutputTokens = 356,
                TimeToFirstToken = TimeSpan.FromMilliseconds(380), PeakTokensPerSecond = 128, DurationMs = 3320,
                FailAtTokens = 131, ErrorText = "Mistral returned 529 overloaded after 131 tokens.",
            },
        ],
    };

    /// <summary>The default four showcase runs (matching official Arc Generation stats).</summary>
    public static IReadOnlyList<GenerationStatsRun> DefaultRuns { get; } =
    [
        new GenerationStatsRun
        {
            Model = new GenerationModel("Atlas 3 Pro", "anthropic", "atlas-3-pro"),
            Pricing = new GenerationPricing(3.0, 15.0, 0.3),
            InputTokens = 3_682,
            CachedTokens = 2_816,
            OutputTokens = 284,
            ReasoningTokens = 0,
            TimeToFirstToken = TimeSpan.FromMilliseconds(412),
            PeakTokensPerSecond = 96,
        },
        new GenerationStatsRun
        {
            Model = new GenerationModel("Atlas 3", "anthropic", "atlas-3"),
            Pricing = new GenerationPricing(2.5, 10.0, 0.25),
            InputTokens = 5_120,
            CachedTokens = 4_096,
            OutputTokens = 412,
            ReasoningTokens = 768,
            TimeToFirstToken = TimeSpan.FromMilliseconds(1_180),
            PeakTokensPerSecond = 132,
        },
        new GenerationStatsRun
        {
            Model = new GenerationModel("Atlas Mini", null, "atlas-mini"),
            Pricing = new GenerationPricing(0.3, 2.5, 0.075),
            InputTokens = 2_048,
            CachedTokens = 0,
            OutputTokens = 356,
            ReasoningTokens = 0,
            TimeToFirstToken = TimeSpan.FromMilliseconds(286),
            PeakTokensPerSecond = 214,
        },
        new GenerationStatsRun
        {
            Model = new GenerationModel("Atlas Vision", null, "atlas-vision"),
            Pricing = new GenerationPricing(2.0, 6.0, 0.2),
            InputTokens = 1_890,
            CachedTokens = 0,
            OutputTokens = 318,
            ReasoningTokens = 0,
            TimeToFirstToken = TimeSpan.FromMilliseconds(520),
            PeakTokensPerSecond = 72,
            FailAtTokens = 120,
            ErrorText = "The provider closed the stream.",
        },
    ];

    /// <summary>The runs to play, in order. Setting it starts again from the first run.</summary>
    public IReadOnlyList<GenerationStatsRun> Runs
    {
        get => _runs;
        set
        {
            _runs = value ?? [];
            Restart();
        }
    }

    /// <summary>Plays the runs in a loop (true by default); otherwise it stops on the last settled run.</summary>
    public bool Loop { get; set; } = true;

    /// <summary>Keeps a settled (or failed) run on screen instead of moving on; the strip sets it while the breakdown is open.</summary>
    public bool Hold { get; set; }

    /// <summary>The virtual clock.</summary>
    public DateTimeOffset Now { get; private set; } = new(2026, 10, 29, 9, 0, 0, TimeSpan.Zero);

    /// <summary>The run on screen (an empty run while <see cref="Runs"/> is empty).</summary>
    public GenerationStatsRun Run { get; private set; } = s_none;

    /// <summary>The index of the run on screen.</summary>
    public int Index => _index;

    /// <summary>Where the run is.</summary>
    public GenerationStatus Status { get; private set; }

    /// <summary>When the run's request was sent (virtual time).</summary>
    public DateTimeOffset? StartedAt { get; private set; }

    /// <summary>The run's usage so far.</summary>
    public GenerationUsage Usage { get; private set; } = new();

    /// <summary>The reason of a failed run.</summary>
    public string? Error { get; private set; }

    /// <summary>True when the simulation is parked on its last run with <see cref="Loop"/> disabled and cannot advance further.</summary>
    internal bool IsFinished
        => _runs.Count == 0 || (_phase == Phase.Settled && !Loop && _index >= _runs.Count - 1);

    /// <summary>Raised whenever the frame (status, usage, error) changes.</summary>
    public event Action? Changed;

    /// <summary>Starts again from the first run, as on a fresh strip.</summary>
    public void Restart()
    {
        _failedOnce.Clear();
        _random = new Random(7);
        _index = 0;
        _phase = Phase.Pausing;
        _phaseTime = 0.0;
        _runTime = 0.0;
        _tokens = 0.0;
        _emitted = 0;
        _carry = 0.0;
        _retrying = false;
        _nextChunk = 4;
        Run = _runs.Count > 0 ? _runs[0] : s_none;
        Usage = new GenerationUsage();
        StartedAt = null;
        Error = null;
        Status = GenerationStatus.Idle;
        Changed?.Invoke();
    }

    /// <summary>Moves the virtual clock on by <paramref name="seconds"/>, in 40ms steps.</summary>
    public void Advance(double seconds)
    {
        if (_runs.Count == 0)
        {
            return;
        }
        _carry += Math.Max(0.0, seconds);
        while (_carry >= TickSeconds)
        {
            _carry -= TickSeconds;
            Step();
        }
    }

    /// <summary>Retries a failed run at once (the next attempt succeeds).</summary>
    public void Retry()
    {
        if (_phase != Phase.Failed)
        {
            return;
        }
        _retrying = true;
        Start(_index);
    }

    /// <summary>Shows the current run settled (done, with its final numbers) and stops there: reduced motion.</summary>
    public void Settle()
    {
        if (_runs.Count == 0)
        {
            return;
        }
        var run = Run;
        double ttft = run.TimeToFirstToken.TotalMilliseconds;
        double generation = run.PeakTokensPerSecond > 0.0
            ? run.OutputTokens / (run.PeakTokensPerSecond * 0.92) * 1000.0
            : 0.0;
        if (run.DurationMs > 0) generation = run.DurationMs - ttft;
        StartedAt = Now - TimeSpan.FromMilliseconds(ttft + generation);
        Usage = Base(run) with
        {
            OutputTokens = run.OutputTokens,
            ReasoningTokens = run.ReasoningTokens > 0 ? run.ReasoningTokens : null,
            Ttft = TimeSpan.FromMilliseconds(ttft),
            Duration = TimeSpan.FromMilliseconds(Math.Round(ttft + generation)),
        };
        Status = GenerationStatus.Done;
        Error = null;
        _phase = Phase.Settled;
        _phaseTime = 0.0;
        Changed?.Invoke();
    }

    private static GenerationUsage Base(GenerationStatsRun run) => new()
    {
        InputTokens = run.InputTokens,
        CachedTokens = run.DurationMs > 0 || run.CachedTokens > 0 ? run.CachedTokens : null,
        OutputTokens = run.DurationMs > 0 ? 0 : null,
    };

    private void Start(int index)
    {
        _index = index;
        Run = _runs[index];
        _random = new Random(7 + index * 31 + (_retrying ? 5 : 0));
        _phase = Phase.Waiting;
        _phaseTime = 0.0;
        _runTime = 0.0;
        _tokens = 0.0;
        _emitted = 0;
        _nextChunk = 4 + _random.Next(0, 4);
        StartedAt = Now;
        Usage = Base(Run);
        Error = null;
        Status = GenerationStatus.Waiting;
        Changed?.Invoke();
    }

    private void Step()
    {
        Now += TimeSpan.FromSeconds(TickSeconds);
        _phaseTime += TickSeconds;
        _runTime += TickSeconds;
        var run = Run;
        switch (_phase)
        {
            case Phase.Pausing:
                if (_phaseTime >= (Tour ? 0.24 : FirstDelaySeconds))
                {
                    Start(_index);
                }
                break;

            case Phase.Waiting:
                if (_runTime * 1000.0 >= run.TimeToFirstToken.TotalMilliseconds)
                {
                    _phase = Phase.Streaming;
                    _phaseTime = 0.0;
                    Status = GenerationStatus.Streaming;
                    Usage = Usage with
                    {
                        Ttft = Tour ? run.TimeToFirstToken : TimeSpan.FromMilliseconds(Math.Round(_runTime * 1000.0)),
                        OutputTokens = 0,
                        ReasoningTokens = run.ReasoningTokens > 0 ? run.ReasoningTokens : null,
                    };
                    Changed?.Invoke();
                }
                break;

            case Phase.Streaming:
                Stream(run);
                break;

            case Phase.Settled:
                if (!Hold && _phaseTime >= (Tour ? 4.32 : SettledSeconds) && (Loop || _index < _runs.Count - 1))
                {
                    _retrying = false;
                    if (Tour && _index == _runs.Count - 1) _failedOnce.Clear();
                    Start((_index + 1) % _runs.Count);
                }
                break;

            case Phase.Failed:
                if (!Hold && _phaseTime >= (Tour ? 2.4 : FailedSeconds))
                {
                    Retry();
                }
                break;
        }
    }

    private void Stream(GenerationStatsRun run)
    {
        // Ramps up over 0.6s from 45% of the peak, then wavers a few percent.
        double ramp = Math.Min(1.0, 0.45 + 0.55 * _phaseTime / 0.6);
        double waver = 1.0 + 0.04 * Math.Sin(_phaseTime * 7.3) + 0.02 * (_random.NextDouble() - 0.5);
        _tokens += run.PeakTokensPerSecond * ramp * waver * TickSeconds;
        long target = run.OutputTokens;
        if (run.DurationMs > 0)
        {
            // Keep the same ramp and small fluctuations, matching the final token and duration.
            double duration = run.DurationMs / 1000.0 - run.TimeToFirstToken.TotalSeconds;
            double elapsed = _runTime - run.TimeToFirstToken.TotalSeconds;
            double progress = Math.Clamp(elapsed / duration, 0, 1);
            double fraction = progress * (1 - .28 * Math.Exp(-4 * progress));
            _tokens = elapsed >= duration - 1e-6 ? target
                : Math.Min(target - 1, target * fraction / (1 - .28 * Math.Exp(-4)) + .45 * Math.Sin(elapsed * 17));
        }
        long? failAt = run.FailAtTokens is { } f && !_retrying && !_failedOnce.Contains(_index) ? f : null;
        if (_tokens - _emitted < _nextChunk && _tokens < target && !(Tour && failAt is not null && _runTime >= 1.52))
        {
            return;
        }
        long next = Math.Min(target, (long)Math.Floor(_tokens));
        if (failAt is { } fail && (next >= fail || (Tour && _runTime >= 1.52)))
        {
            _failedOnce.Add(_index);
            _emitted = fail;
            Usage = Usage with
            {
                OutputTokens = fail,
                Duration = TimeSpan.FromMilliseconds(Tour ? 1520 : Math.Round(_runTime * 1000.0)),
            };
            Error = run.ErrorText;
            Status = GenerationStatus.Error;
            _phase = Phase.Failed;
            _phaseTime = 0.0;
            Changed?.Invoke();
            return;
        }
        _emitted = next;
        _nextChunk = 4 + _random.Next(0, 4);
        if (next >= target)
        {
            Usage = Usage with
            {
                OutputTokens = target,
                Duration = TimeSpan.FromMilliseconds(Math.Round(_runTime * 1000.0)),
            };
            Status = GenerationStatus.Done;
            _phase = Phase.Settled;
            _phaseTime = 0.0;
        }
        else
        {
            Usage = Usage with { OutputTokens = next };
        }
        Changed?.Invoke();
    }
}
