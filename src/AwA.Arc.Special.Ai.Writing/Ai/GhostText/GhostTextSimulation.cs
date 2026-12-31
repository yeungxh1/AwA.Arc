using System;
using System.Collections.Generic;
using AwA.Arc;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// One line of a <see cref="GhostTextSimulation"/>: the words it types, and the suggestion that continues them.
/// </summary>
public sealed class GhostTextSimulationLine
{
    public GhostTextSimulationLine()
    {
    }

    public GhostTextSimulationLine(string typed, string reply)
    {
        Typed = typed;
        Reply = reply;
    }

    /// <summary>The words the simulation types (lines after the first follow a space).</summary>
    public string Typed { get; set; } = string.Empty;

    /// <summary>The suggestion streamed for them, usually starting with a space.</summary>
    public string Reply { get; set; } = string.Empty;
}

/// <summary>
/// Deterministic simulated session for <see cref="GhostText"/> (1:1 port of official <c>TKCode.Arc.GhostTextSimulation</c>):
/// types each line of <see cref="Script"/>, pauses, streams the scripted suggestion in 3–6 word chunks after a 520 ms think
/// with 90 ms chunk gaps, and accepts it (even lines via <c>Tab</c>, odd lines word-by-word via <c>Cmd/Ctrl+Right</c>
/// twice then <c>Tab</c>), then rests and loops in Full motion (or stops once in Reduced/Off motion).
/// Driven purely by the owner's <see cref="AwAUI.UIClock"/> with zero background threads or idle timers.
/// </summary>
public sealed class GhostTextSimulation : IDisposable
{
    private enum StepKind
    {
        Type,
        Wait,
        Ask,
        Tab,
        Word,
        Dismiss,
        Reset,
    }

    private readonly record struct Step(StepKind Kind, string Text = "", double Seconds = 0.0);

    /// <summary>Seconds per typed character (with deterministic variation).</summary>
    internal const double CharacterSeconds = 0.045;

    /// <summary>The longest the script waits for a suggestion before moving on.</summary>
    internal const double AskTimeout = 4.0;

    /// <summary>How long the scripted model "thinks" before its first chunk (520 ms).</summary>
    internal static readonly TimeSpan ThinkTime = TimeSpan.FromMilliseconds(520);

    /// <summary>The pause between two streamed chunks (90 ms).</summary>
    internal static readonly TimeSpan ChunkGap = TimeSpan.FromMilliseconds(90);

    private IReadOnlyList<GhostTextSimulationLine>? _script;
    private GhostText? _owner;
    private Step[] _steps = [];
    private Step[]? _tour;
    private int _step;
    private double _elapsed;
    private int _typed;
    private bool _asked;
    private bool _running;

    // Clock-driven deterministic scripted stream state (avoids Task.Delay non-determinism in tests & zero threads)
    private List<string>? _streamChunks;
    private int _streamChunkIndex;
    private double _streamElapsed;
    private int _streamRequestId;
    private bool _streamActive;

    public GhostTextSimulation()
    {
    }

    /// <summary>The lines to type and the suggestions that continue them, in order.</summary>
    public IReadOnlyList<GhostTextSimulationLine>? Script
    {
        get => _script;
        set
        {
            _tour = null;
            _script = value;
            if (_owner is not null)
            {
                _steps = BuildSteps();
                _step = 0;
                _elapsed = 0.0;
                _typed = 0;
                _asked = false;
            }
        }
    }

    /// <summary>
    /// Suggestions for text the script does not cover, such as what the person types after taking the field over;
    /// null suggests nothing there.
    /// </summary>
    public GhostTextSuggest? Suggest { get; set; }

    /// <summary>True while the simulation is playing.</summary>
    public bool IsRunning => _running;

    /// <summary>Raised when the script reached its end and stopped (plays once with reduced/off motion).</summary>
    public event Action? Finished;

    /// <summary>The index of the current step (tests).</summary>
    internal int StepIndex => _step;

    /// <summary>True while a scripted clock-driven chunk stream is in flight.</summary>
    internal bool IsStreamActive => _streamActive;

    private static readonly GhostTextSimulationLine[] s_defaultScript =
    [
        new GhostTextSimulationLine(
            "Thanks for sending",
            " over the Q3 metrics — I've reviewed the funnel and added two comments."),
        new GhostTextSimulationLine(
            "Let's schedule",
            " a 20-minute sync tomorrow afternoon to finalize the rollout checklist."),
    ];

    /// <summary>Types a pull request description, including a partial completion and an Escape dismissal.</summary>
    public static GhostTextSimulation CreatePullRequest()
    {
        GhostTextSimulationLine[] lines =
        [
            new("Mid-cycle upgrades were ", "charged twice."),
            new(" Credits used the invoice date instead of the ", "date the plan changed."),
            new("\n\n## Changes\n- ", "Compute proration from `changed_at` in `invoice.ts`"),
            new(" so upgrades and downgrades share one helper\n- ", "Add a regression test for upgrades on the 31st"),
            new("\n\nTested against ", "1,240 invoices in staging."),
        ];
        static Step Wait(double delay) => new(StepKind.Wait, Seconds: delay);
        static Step Type(string text) => new(StepKind.Type, text, .056);
        Step ask = new(StepKind.Ask), tab = new(StepKind.Tab), word = new(StepKind.Word);
        return new GhostTextSimulation
        {
            Script = lines,
            _tour =
            [
                Wait(1.05), Type(lines[0].Typed), Wait(.38), ask, Wait(.68), tab,
                Wait(.32), Type(lines[1].Typed), Wait(.38), ask, Wait(.24), Type("date the"), Wait(.32), tab,
                Wait(.36), Type(lines[2].Typed), Wait(.38), ask, Wait(.42), word,
                Wait(.24), word, Wait(.24), word, Wait(.24), word, Wait(.44), new(StepKind.Dismiss),
                Wait(.18), Type(lines[3].Typed), Wait(.38), ask, Wait(.62), tab,
                Wait(.36), Type(lines[4].Typed), Wait(.38), ask, Wait(.66), tab,
                Wait(2.85), new(StepKind.Reset),
            ],
        };
    }

    /// <summary>Creates a ready-to-play default simulation matching Arc's demo flow.</summary>
    public static GhostTextSimulation CreateDefault() => new()
    {
        Script = s_defaultScript,
    };

    /// <summary>
    /// Finds a scripted reply when <paramref name="text"/> ends with a line's <see cref="GhostTextSimulationLine.Typed"/>.
    /// </summary>
    internal string? MatchScriptedReply(string text)
    {
        var lines = _script;
        if (lines is null || string.IsNullOrEmpty(text))
        {
            return null;
        }
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            if (line.Typed.Length > 0 && text.EndsWith(line.Typed, StringComparison.Ordinal))
            {
                return line.Reply;
            }
        }
        return null;
    }

    /// <summary>Begins a clock-driven chunk stream for a scripted reply.</summary>
    internal void BeginScriptedStream(int requestId, string reply)
    {
        _streamChunks = Chunks(reply);
        _streamChunkIndex = 0;
        _streamElapsed = 0.0;
        _streamRequestId = requestId;
        _streamActive = true;
    }

    /// <summary>Cancels any active scripted chunk stream.</summary>
    internal void CancelScriptedStream()
    {
        _streamActive = false;
        _streamChunks = null;
        _streamChunkIndex = 0;
        _streamElapsed = 0.0;
    }

    /// <summary>Advances any active scripted chunk stream by <paramref name="dt"/> seconds.</summary>
    internal bool AdvanceStream(double dt)
    {
        if (!_streamActive || _owner is null || _streamChunks is null)
        {
            return false;
        }

        _streamElapsed += Math.Max(0.0, dt);
        double thinkSec = ThinkTime.TotalSeconds;
        double gapSec = ChunkGap.TotalSeconds;

        bool progressed = false;
        while (_streamActive && _streamChunks is not null)
        {
            double due = _streamChunkIndex == 0 ? thinkSec : gapSec;
            if (_streamElapsed < due)
            {
                break;
            }
            _streamElapsed -= due;
            if (_streamChunkIndex < _streamChunks.Count)
            {
                string chunk = _streamChunks[_streamChunkIndex++];
                _owner.ReceiveScriptedChunk(_streamRequestId, chunk);
                progressed = true;
            }
            if (_streamChunks is not null && _streamChunkIndex >= _streamChunks.Count)
            {
                int completedId = _streamRequestId;
                _streamActive = false;
                _streamChunks = null;
                _owner.CompleteScriptedStream(completedId);
                progressed = true;
                break;
            }
        }

        return progressed || _streamActive;
    }

    /// <summary>Attaches this simulation to <paramref name="owner"/>.</summary>
    internal void Attach(GhostText owner)
    {
        Detach();
        _owner = owner;
        _steps = BuildSteps();
        _step = 0;
        _elapsed = 0.0;
        _typed = 0;
        _asked = false;
    }

    /// <summary>Detaches from the owner and stops.</summary>
    internal void Detach()
    {
        Stop();
        CancelScriptedStream();
        _owner = null;
    }

    internal void Start()
    {
        if (_running || _owner is null || _steps.Length == 0)
        {
            return;
        }
        _running = true;
    }

    internal void Stop()
    {
        _running = false;
    }

    /// <summary>Runs <paramref name="seconds"/> of the script deterministically (used by owner clock and tests).</summary>
    public void Tick(double seconds) => Advance(seconds);

    internal bool Advance(double dt)
    {
        bool streamMoved = AdvanceStream(dt);
        if (!_running || _owner is null || _steps.Length == 0)
        {
            return streamMoved;
        }
        _elapsed += Math.Max(0.0, dt);
        for (int guard = 0; guard < 8 && _running; guard++)
        {
            if (!RunStep(_owner))
            {
                break;
            }
        }
        return _running || _streamActive;
    }

    public void Dispose() => Detach();

    /// <summary>Splits <paramref name="text"/> into chunks of 3 to 6 words (each keeps its leading space).</summary>
    internal static List<string> Chunks(string text)
    {
        var chunks = new List<string>();
        int start = 0;
        int words = 0;
        int target = 3;
        int i = 0;
        while (i < text.Length)
        {
            while (i < text.Length && char.IsWhiteSpace(text[i]))
            {
                i++;
            }
            while (i < text.Length && !char.IsWhiteSpace(text[i]))
            {
                i++;
            }
            words++;
            if (words >= target)
            {
                chunks.Add(text[start..i]);
                start = i;
                words = 0;
                target = 3 + chunks.Count * 2 % 4;
            }
        }
        if (start < text.Length)
        {
            chunks.Add(text[start..]);
        }
        return chunks;
    }

    private Step[] BuildSteps()
    {
        if (_tour is not null) return _tour;
        var lines = _script;
        if (lines is null || lines.Count == 0)
        {
            return [];
        }
        var steps = new List<Step> { new(StepKind.Wait, Seconds: 0.6) };
        for (int i = 0; i < lines.Count; i++)
        {
            steps.Add(new Step(StepKind.Type, (i > 0 ? " " : string.Empty) + lines[i].Typed));
            steps.Add(new Step(StepKind.Ask));
            if (i % 2 == 0)
            {
                steps.Add(new Step(StepKind.Wait, Seconds: 1.3));
                steps.Add(new Step(StepKind.Tab));
                if (i < lines.Count - 1)
                {
                    steps.Add(new Step(StepKind.Wait, Seconds: 0.9));
                }
            }
            else
            {
                steps.Add(new Step(StepKind.Wait, Seconds: 0.9));
                steps.Add(new Step(StepKind.Word));
                steps.Add(new Step(StepKind.Wait, Seconds: 0.45));
                steps.Add(new Step(StepKind.Word));
                steps.Add(new Step(StepKind.Wait, Seconds: 0.7));
                steps.Add(new Step(StepKind.Tab));
            }
        }
        steps.Add(new Step(StepKind.Wait, Seconds: 2.8));
        steps.Add(new Step(StepKind.Reset));
        return [.. steps];
    }

    private bool RunStep(GhostText owner)
    {
        var step = _steps[_step];
        switch (step.Kind)
        {
            case StepKind.Wait:
                if (_elapsed < step.Seconds)
                {
                    return false;
                }
                break;

            case StepKind.Type:
            {
                double due = 0.0;
                while (_typed < step.Text.Length)
                {
                    due += (step.Seconds > 0 ? step.Seconds : CharacterSeconds) * (0.7 + (_typed * 7 % 6) * 0.12);
                    if (_elapsed < due)
                    {
                        return false;
                    }
                    _elapsed -= due;
                    due = 0.0;
                    owner.SimulateTyping(step.Text[_typed].ToString());
                    _typed++;
                }
                _typed = 0;
                break;
            }

            case StepKind.Ask:
                if (!_asked)
                {
                    _asked = true;
                    _elapsed = 0.0;
                    if (!owner.Request())
                    {
                        break;
                    }
                    return false;
                }
                if ((owner.Status == GhostTextStatus.Loading || owner.IsStreaming) && _elapsed < AskTimeout)
                {
                    return false;
                }
                break;

            case StepKind.Tab:
                owner.AcceptAll();
                break;

            case StepKind.Word:
                owner.AcceptWord();
                break;

            case StepKind.Dismiss:
                owner.Dismiss();
                break;

            case StepKind.Reset:
                if (owner.EffectiveMotionLevel != ArcMotionLevel.Full)
                {
                    Stop();
                    Finished?.Invoke();
                    return false;
                }
                owner.SimulateReset();
                break;
        }

        _asked = false;
        _elapsed = 0.0;
        _step = (_step + 1) % _steps.Length;
        return true;
    }
}
