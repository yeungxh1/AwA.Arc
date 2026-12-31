using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A recognizer that never touches the microphone: it speaks <see cref="Scripts"/> as scripted speech with interim
/// guesses, self-corrections, and syllable-like audio levels. Supports both standard async <see cref="StartAsync"/>
/// and deterministic frame-clock stepping when driven by <see cref="DictationButton"/> or <see cref="DictationControl"/>.
/// Matches official <c>TKCode.Arc.SimulatedDictationRecognizer</c> 1:1.
/// </summary>
public sealed class SimulatedDictationRecognizer : IDictationRecognizer
{
    /// <summary>Built-in default scripts used when <see cref="CreateDefault"/> is constructed.</summary>
    public static IReadOnlyList<IReadOnlyList<DictationPhrase>> DefaultScripts { get; } =
    [
        [
            new("Draft a short reply to the design team", "Draft a short reply to the desk team"),
            new("thanking them for the new onboarding screens,"),
            new("and ask if the empty states can ship on Friday.", "and ask if the empty states can ship on fry day"),
        ],
        [
            new("Summarize the last three support tickets about billing", "Summarize the last free support tickets about billing"),
            new("and list anything that still needs a refund."),
        ],
        [
            new("Ship the v2.4 release notes to the changelog", "Ship the too point for release notes"),
            new("and notify the design team before 4 PM.", "and notify design team before four."),
        ],
    ];

    private int _next;
    internal bool IsComposer { get; init; }

    /// <summary>Creates a pre-populated simulated recognizer with <see cref="DefaultScripts"/>.</summary>
    public static SimulatedDictationRecognizer CreateDefault() => new() { Scripts = DefaultScripts };

    /// <summary>Three composer examples with interim recognition errors that correct after each phrase.</summary>
    public static SimulatedDictationRecognizer CreateComposer(bool deny = false) => new()
    {
        IsComposer = true,
        Deny = deny,
        WordInterval = TimeSpan.FromMilliseconds(150),
        StartDelay = TimeSpan.Zero,
        FinalizeDelay = TimeSpan.FromMilliseconds(620),
        Scripts =
        [
            [
                new("Draft a reply to Priya", "Draft a reply to Pria"),
                new("saying the Q4 pricing review moves to Thursday at 2 PM,",
                    "saying the cue for pricing review moves to Thursday at 2 PM"),
                new("and ask her to bring the churn numbers from Stripe."),
            ],
            [
                new("Summarize the open Linear issues tagged billing,", "Summarize the open linear issues tagged billing"),
                new("group them by customer,"),
                new("and flag anything that blocks the October 31 release.",
                    "and flag anything that blocks the October 30 first release"),
            ],
            [
                new("Rewrite this onboarding email so it's shorter and warmer.",
                    "Rewrite this on boarding email so it's shorter and warmer"),
                new("Keep the 14-day trial", "Keep the 14 day trial"),
                new("and the link to the setup guide."),
            ],
        ],
    };

    /// <summary>The scripts, played in turn, one per start. Empty speaks nothing: listening shows only a quiet noise floor.</summary>
    public IReadOnlyList<IReadOnlyList<DictationPhrase>> Scripts { get; set; } = [];

    /// <summary>Rejects every start with <see cref="DictationErrorCode.NotAllowed"/>, like a blocked microphone.</summary>
    public bool Deny { get; set; }

    /// <summary>How long starting takes (asking for the microphone).</summary>
    public TimeSpan StartDelay { get; set; } = TimeSpan.FromMilliseconds(420);

    /// <summary>How long the recognizer takes to settle the last words after listening stops.</summary>
    public TimeSpan FinalizeDelay { get; set; } = TimeSpan.FromMilliseconds(650);

    /// <summary>The base time between spoken words.</summary>
    public TimeSpan WordInterval { get; set; } = TimeSpan.FromMilliseconds(210);

    /// <inheritdoc />
    public bool IsSimulated => true;

    /// <summary>While this returns true the simulation's clock stands still.</summary>
    internal Func<bool>? Paused { get; set; }

    /// <summary>
    /// Optional deterministic clock stepper attached by <see cref="DictationController"/> when hosted inside
    /// an AwAUI <see cref="AwAUI.UIClock"/> component so <c>AdvanceClock</c> / <c>Advance(dt)</c> drives all delays
    /// with zero thread-pool timers.
    /// </summary>
    internal Action<IDeterministicSimulationStep>? AttachStepper { get; set; }

    /// <inheritdoc />
    public async Task<IDictationSession> StartAsync(DictationHandlers handlers, CancellationToken cancellationToken)
    {
        if (AttachStepper is { } attach)
        {
            var startTcs = new TaskCompletionSource<IDictationSession>();
            var stepSession = new DeterministicSession(this, handlers, NextScript(), cancellationToken, startTcs);
            attach(stepSession);
            if (StartDelay <= TimeSpan.Zero)
            {
                stepSession.Step(0.0);
            }
            return await startTcs.Task;
        }

        await DictationSimulationClock.Delay(StartDelay, Paused, cancellationToken);
        if (Deny)
        {
            throw new DictationException(DictationErrorCode.NotAllowed);
        }
        var script = NextScript();
        var session = new AsyncSession(this, handlers, script, cancellationToken);
        session.Begin();
        return session;
    }

    private IReadOnlyList<DictationPhrase> NextScript()
    {
        var scripts = Scripts ?? [];
        IReadOnlyList<DictationPhrase> script = scripts.Count > 0 ? scripts[_next % scripts.Count] : [];
        _next++;
        return script;
    }

    internal interface IDeterministicSimulationStep
    {
        bool IsComplete { get; }
        void Step(double dt);
        void Abort();
    }

    /// <summary>
    /// Zero-timer deterministic simulation session driven directly by the component's <see cref="AwAUI.UIClock"/>
    /// frame step. Produces the exact same interim guesses, corrections, settle pauses, syllable audio levels,
    /// and finalize timing as <see cref="AsyncSession"/> with 100% deterministic reproducibility.
    /// </summary>
    private sealed class DeterministicSession : IDictationSession, IDeterministicSimulationStep
    {
        private enum Stage
        {
            Starting,
            InitialPause,
            WordStream,
            CorrectionPause,
            SettlePause,
            AfterPhrasePause,
            SpeechEnded,
            Finalizing,
            Done,
        }

        private readonly SimulatedDictationRecognizer _owner;
        private readonly DictationHandlers _handlers;
        private readonly IReadOnlyList<DictationPhrase> _script;
        private readonly CancellationToken _token;
        private readonly CancellationTokenRegistration _cancelReg;
        private readonly TaskCompletionSource<IDictationSession> _startTcs;
        private readonly Random _random;
        private readonly List<string> _guessWords = new();
        private readonly List<string> _settledWords = new();

        private TaskCompletionSource<string>? _stopTcs;
        private Stage _stage = Stage.Starting;
        private double _stageWait;
        private double _elapsedSpeech;
        private double _levelAccum;
        private int _phraseIndex;
        private int _wordIndex;
        private string _final = string.Empty;
        private string? _speaking;
        private double _loudness = 0.6;
        private bool _voiced;
        private bool _aborted;

        public DeterministicSession(
            SimulatedDictationRecognizer owner,
            DictationHandlers handlers,
            IReadOnlyList<DictationPhrase> script,
            CancellationToken cancellationToken,
            TaskCompletionSource<IDictationSession> startTcs)
        {
            _owner = owner;
            _handlers = handlers;
            _script = script;
            _token = cancellationToken;
            _startTcs = startTcs;
            _random = new Random(script.Count * 7919 + (script.Count > 0 ? script[0].Text.Length : 0));
            _stageWait = Math.Max(0.0, owner.StartDelay.TotalSeconds);
            _cancelReg = cancellationToken.Register(Abort);
        }

        public bool IsComplete => _stage == Stage.Done || _aborted;

        public void Abort()
        {
            if (_aborted)
            {
                return;
            }
            _aborted = true;
            _voiced = false;
            _stage = Stage.Done;
            _handlers.OnLevel(0.0);
            _startTcs.TrySetCanceled(_token);
            _stopTcs?.TrySetCanceled();
            _cancelReg.Dispose();
        }

        public Task<string> StopAsync()
        {
            if (_stopTcs is not null)
            {
                return _stopTcs.Task;
            }
            _stopTcs = new TaskCompletionSource<string>();
            _voiced = false;
            _handlers.OnLevel(0.0);
            _stage = Stage.Finalizing;
            _stageWait = Math.Max(0.0, _owner.FinalizeDelay.TotalSeconds);
            if (_stageWait <= 0.0)
            {
                CompleteFinalize();
            }
            return _stopTcs.Task;
        }

        public void Step(double dt)
        {
            if (IsComplete)
            {
                return;
            }
            if (_owner.Paused is { } paused && paused())
            {
                return;
            }

            if (_token.IsCancellationRequested && _stage != Stage.Finalizing)
            {
                Abort();
                return;
            }

            double clampedDt = Math.Max(0.0, dt);

            if (_stage == Stage.Starting)
            {
                _stageWait -= clampedDt;
                if (_stageWait > 0.0)
                {
                    return;
                }
                if (_owner.Deny)
                {
                    _stage = Stage.Done;
                    _cancelReg.Dispose();
                    _startTcs.TrySetException(new DictationException(DictationErrorCode.NotAllowed));
                    return;
                }
                _stage = Stage.InitialPause;
                _stageWait = _owner.IsComposer ? .38 : .26;
                _startTcs.TrySetResult(this);
                return;
            }

            if (_stage == Stage.Finalizing)
            {
                _stageWait -= clampedDt;
                if (_stageWait <= 0.0)
                {
                    CompleteFinalize();
                }
                return;
            }

            // Active listening: emit speech-like levels every 40ms
            _elapsedSpeech += clampedDt;
            _levelAccum += clampedDt;
            if (_levelAccum >= 0.04 || clampedDt == 0.0)
            {
                _levelAccum %= 0.04;
                double level;
                if (_voiced)
                {
                    double syllable = Math.Abs(Math.Sin(Math.PI * _elapsedSpeech * 4.6));
                    double wobble = 0.85 + 0.15 * Math.Sin(_elapsedSpeech * 13.1);
                    level = _loudness * (0.35 + 0.65 * syllable) * wobble + _random.NextDouble() * 0.08;
                }
                else
                {
                    level = 0.02 + _random.NextDouble() * 0.04;
                }
                _handlers.OnLevel(level);
            }

            if (_stage == Stage.SpeechEnded)
            {
                return;
            }

            // Advance phrase/word state machine
            double remaining = clampedDt;
            double interval = Math.Max(0.001, _owner.WordInterval.TotalSeconds);
            int guard = 0;
            while (remaining >= 0.0 && guard++ < 16 && _stage is not Stage.SpeechEnded and not Stage.Finalizing and not Stage.Done)
            {
                if (_stageWait > remaining)
                {
                    _stageWait -= remaining;
                    break;
                }
                remaining -= Math.Max(0.0, _stageWait);
                _stageWait = 0.0;

                switch (_stage)
                {
                    case Stage.InitialPause:
                        BeginPhrase();
                        break;

                    case Stage.WordStream:
                        EmitNextWord(interval);
                        break;

                    case Stage.CorrectionPause:
                        if (_phraseIndex < _script.Count)
                        {
                            var phrase = _script[_phraseIndex];
                            _handlers.OnTranscript(_final, phrase.Text);
                            _speaking = phrase.Text;
                        }
                        _voiced = false;
                        _stage = Stage.SettlePause;
                        _stageWait = _owner.IsComposer ? interval : interval * 1.8;
                        break;

                    case Stage.SettlePause:
                        if (_phraseIndex < _script.Count)
                        {
                            var phrase = _script[_phraseIndex];
                            _final = DictationText.Join(_final, phrase.Text);
                            _speaking = null;
                            _handlers.OnTranscript(_final, string.Empty);
                        }
                        _phraseIndex++;
                        _stage = Stage.AfterPhrasePause;
                        _stageWait = _owner.IsComposer ? interval : interval * 1.4;
                        break;

                    case Stage.AfterPhrasePause:
                        BeginPhrase();
                        break;
                }

                if (remaining <= 0.0)
                {
                    break;
                }
            }
        }

        private void BeginPhrase()
        {
            if (_phraseIndex >= _script.Count)
            {
                _voiced = false;
                _stage = Stage.SpeechEnded;
                _handlers.OnSpeechEnd();
                return;
            }
            var phrase = _script[_phraseIndex];
            _guessWords.Clear();
            _settledWords.Clear();
            DictationText.SplitWords(phrase.Guess ?? phrase.Text, _guessWords);
            DictationText.SplitWords(phrase.Text, _settledWords);
            _loudness = 0.5 + _random.NextDouble() * 0.35;
            _wordIndex = 0;
            _stage = Stage.WordStream;
            _stageWait = 0.0;
        }

        private void EmitNextWord(double interval)
        {
            var phrase = _script[_phraseIndex];
            if (_wordIndex < _guessWords.Count)
            {
                // The composer delivers one or two words together, then corrects a phrase in place.
                int batch = _owner.IsComposer && (_wordIndex + _phraseIndex) % 3 == 0 ? 2 : 1;
                _wordIndex = Math.Min(_guessWords.Count, _wordIndex + batch);
                _voiced = true;
                int settledTake = Math.Min(_wordIndex, _settledWords.Count);
                _speaking = string.Join(' ', _settledWords.GetRange(0, settledTake));
                _handlers.OnTranscript(_final, string.Join(' ', _guessWords.GetRange(0, _wordIndex)));
                int wordLen = _guessWords[_wordIndex - 1].Length;
                _stageWait = _owner.IsComposer ? interval : interval * (0.7 + Math.Min(wordLen, 10) * 0.07);
                return;
            }

            if (phrase.Guess is { } guess && !string.Equals(guess, phrase.Text, StringComparison.Ordinal))
            {
                _stage = Stage.CorrectionPause;
                _stageWait = _owner.IsComposer ? 0 : interval;
            }
            else
            {
                _speaking = phrase.Text;
                _voiced = false;
                _stage = Stage.SettlePause;
                _stageWait = _owner.IsComposer ? interval : interval * 1.8;
            }
        }

        private void CompleteFinalize()
        {
            if (_stage == Stage.Done)
            {
                return;
            }
            _stage = Stage.Done;
            if (_speaking is not null)
            {
                _final = DictationText.Join(_final, _speaking);
                _speaking = null;
            }
            _handlers.OnTranscript(_final, string.Empty);
            _cancelReg.Dispose();
            _stopTcs?.TrySetResult(_final);
        }
    }

    /// <summary>Standalone async simulation session (for direct use with <see cref="DictationController"/> without a mounted component).</summary>
    private sealed class AsyncSession : IDictationSession
    {
        private readonly SimulatedDictationRecognizer _owner;
        private readonly DictationHandlers _handlers;
        private readonly IReadOnlyList<DictationPhrase> _script;
        private readonly CancellationTokenSource _speech;
        private readonly Random _random;
        private readonly long _origin = Stopwatch.GetTimestamp();
        private string _final = string.Empty;
        private string? _speaking;
        private double _loudness = 0.6;
        private bool _voiced;

        public AsyncSession(
            SimulatedDictationRecognizer owner,
            DictationHandlers handlers,
            IReadOnlyList<DictationPhrase> script,
            CancellationToken cancellationToken)
        {
            _owner = owner;
            _handlers = handlers;
            _script = script;
            _speech = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _random = new Random(script.Count * 7919 + (script.Count > 0 ? script[0].Text.Length : 0));
        }

        public void Begin()
        {
            _ = SpeakAsync();
            _ = LevelsAsync();
        }

        public async Task<string> StopAsync()
        {
            var spoken = _speaking;
            _speech.Cancel();
            _voiced = false;
            _handlers.OnLevel(0.0);
            await DictationSimulationClock.Delay(_owner.FinalizeDelay, _owner.Paused, CancellationToken.None);
            if (spoken is not null)
            {
                _final = DictationText.Join(_final, spoken);
            }
            _handlers.OnTranscript(_final, string.Empty);
            _speech.Dispose();
            return _final;
        }

        private async Task SpeakAsync()
        {
            var token = _speech.Token;
            var interval = _owner.WordInterval;
            try
            {
                await Wait(TimeSpan.FromMilliseconds(260), token);
                foreach (var phrase in _script)
                {
                    var words = new List<string>();
                    DictationText.SplitWords(phrase.Guess ?? phrase.Text, words);
                    var settled = new List<string>();
                    DictationText.SplitWords(phrase.Text, settled);
                    _loudness = 0.5 + _random.NextDouble() * 0.35;
                    for (var i = 1; i <= words.Count; i++)
                    {
                        _voiced = true;
                        int settledTake = Math.Min(i, settled.Count);
                        _speaking = string.Join(' ', settled.GetRange(0, settledTake));
                        _handlers.OnTranscript(_final, string.Join(' ', words.GetRange(0, i)));
                        var length = words[i - 1].Length;
                        await Wait(TimeSpan.FromMilliseconds(interval.TotalMilliseconds * (0.7 + Math.Min(length, 10) * 0.07)), token);
                    }
                    if (phrase.Guess is { } guess && guess != phrase.Text)
                    {
                        await Wait(interval, token);
                        _handlers.OnTranscript(_final, phrase.Text);
                    }
                    _speaking = phrase.Text;
                    _voiced = false;
                    await Wait(TimeSpan.FromMilliseconds(interval.TotalMilliseconds * 1.8), token);
                    _final = DictationText.Join(_final, phrase.Text);
                    _speaking = null;
                    _handlers.OnTranscript(_final, string.Empty);
                    await Wait(TimeSpan.FromMilliseconds(interval.TotalMilliseconds * 1.4), token);
                }
                _handlers.OnSpeechEnd();
            }
            catch (OperationCanceledException)
            {
            }
        }

        private async Task LevelsAsync()
        {
            var token = _speech.Token;
            try
            {
                while (!token.IsCancellationRequested)
                {
                    var t = Stopwatch.GetElapsedTime(_origin).TotalSeconds;
                    double level;
                    if (_voiced)
                    {
                        var syllable = Math.Abs(Math.Sin(Math.PI * t * 4.6));
                        var wobble = 0.85 + 0.15 * Math.Sin(t * 13.1);
                        level = _loudness * (0.35 + 0.65 * syllable) * wobble + _random.NextDouble() * 0.08;
                    }
                    else
                    {
                        level = 0.02 + _random.NextDouble() * 0.04;
                    }
                    _handlers.OnLevel(level);
                    await Wait(TimeSpan.FromMilliseconds(40), token);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        private Task Wait(TimeSpan span, CancellationToken token) => DictationSimulationClock.Delay(span, _owner.Paused, token);
    }
}

/// <summary>Delays for standalone simulations that stand still while paused.</summary>
internal static class DictationSimulationClock
{
    public static async Task Delay(TimeSpan span, Func<bool>? paused, CancellationToken token)
    {
        if (span <= TimeSpan.Zero)
        {
            token.ThrowIfCancellationRequested();
            return;
        }
        if (paused is null)
        {
            await Task.Delay(span, token);
            return;
        }
        var remaining = span.TotalMilliseconds;
        while (remaining > 0)
        {
            var step = Math.Min(remaining, 50);
            var before = Stopwatch.GetTimestamp();
            await Task.Delay(TimeSpan.FromMilliseconds(step), token);
            if (!paused())
            {
                remaining -= Stopwatch.GetElapsedTime(before).TotalMilliseconds;
            }
        }
    }
}
