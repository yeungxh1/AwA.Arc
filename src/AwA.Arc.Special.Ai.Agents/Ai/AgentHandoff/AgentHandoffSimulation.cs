using System;
using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A simulated support chat for <see cref="AgentHandoff"/> (1:1 port of official <c>TKCode.Arc.AgentHandoffSimulation</c>),
/// for demos, prototypes, and deterministic tests: plays the <see cref="Script"/> you pass and exposes the stage,
/// messages, typing state, summary, person, and screen-reader notice, while accepting the same actions as the view
/// (<see cref="RequestHuman"/>, <see cref="CancelTransfer"/>, <see cref="Retry"/>, <see cref="Send"/>).
/// <para>
/// In <see cref="AgentHandoffScenario.Handoff"/>, the assistant streams answers in chunks of 3–8 words every ~34 ms,
/// hands off with a summary, a specialist joins, resolves the issue, and restarts 6 s later (Full motion) or plays once
/// (Reduced/Off motion). In <see cref="AgentHandoffScenario.Unavailable"/>, nobody picks up and it waits for <see cref="Retry"/>.
/// </para>
/// </summary>
public sealed class AgentHandoffSimulation : IDisposable
{
    private const string HandoffCue = "handoff";
    private const string ConnectCue = "connect";

    private static readonly AgentHandoffScript s_silent = new();

    private readonly Random _random = new(4821);
    private readonly List<Cue> _cues = [];
    private readonly List<AgentHandoffMessage> _messages = [];
    private readonly List<AgentHandoffMessage> _agentMessages = [];

    private AgentHandoffScenario _scenario = AgentHandoffScenario.Handoff;
    private AgentHandoffScript? _script;
    private int _index;
    private int _generation;
    private double _wait;
    private bool _running;
    private StreamState? _stream;
    private AgentHandoffStage _stage = AgentHandoffStage.Assistant;
    private AgentHandoffTyping _typing = AgentHandoffTyping.None;
    private AgentHandoffSummary? _summary;
    private AgentHandoffAgent? _agent;
    private string? _notice;

    /// <summary>Creates a simulation; set <see cref="Script"/> and assign it to <see cref="AgentHandoff.Simulation"/>.</summary>
    public AgentHandoffSimulation()
    {
    }

    /// <summary>Creates a configured simulation (tests and factory helpers).</summary>
    public AgentHandoffSimulation(AgentHandoffScenario scenario, bool reduced, AgentHandoffScript? script)
    {
        _scenario = scenario;
        IsReduced = reduced;
        _script = script;
    }

    /// <summary>Creates a ready-to-play simulation loaded with <see cref="AgentHandoffScript.CreateDefault"/>.</summary>
    public static AgentHandoffSimulation CreateDefault(AgentHandoffScenario scenario = AgentHandoffScenario.Handoff)
        => new()
        {
            Scenario = scenario,
            Script = AgentHandoffScript.CreateDefault(),
        };

    internal bool OrderSupport { get; private init; }
    private bool _manualTransfer;
    private bool _refundRequested;

    /// <summary>A desk return with a split refund, or a live request to speak to Jordan before the refund is requested.</summary>
    public static AgentHandoffSimulation CreateOrderSupport(AgentHandoffScenario scenario = AgentHandoffScenario.Handoff)
        => new()
        {
            Scenario = scenario,
            OrderSupport = true,
            Script = new AgentHandoffScript
            {
                CustomerOpening = "My desk arrived with a cracked leg. Order NW-48213.",
                AssistantAnswer = "Sorry, Priya. Would you like a new leg or a return?",
                CustomerRequest = "The top is scratched too. Can you refund my gift card and Visa?",
                AssistantHandoff = "I’ll bring in a specialist to split the refund.",
                Summary = OrderSummary(true),
                Agent = new AgentHandoffAgent("Jordan Reyes", "Support specialist", "14:05"),
                AgentGreeting = "Hi Priya, I’m Jordan. I refunded $150 to your gift card and $499 to your Visa.",
                AgentResolution = "Your courier will collect the desk Thursday between 9 and noon.",
                ResolutionNotice = "Refund issued. Simulated, no money moved.",
                CustomerThanks = "That's perfect, thank you!",
                AssistantCancelled = "No problem, I'm still here. Ask for a person whenever you're ready and I'll pass this along.",
                AssistantReply = "I've added that to the order. I can bring in a specialist if you need help with the refund.",
                AgentReply = "Thanks, Priya. I've added that to your return request.",
            },
        };

    private static AgentHandoffSummary OrderSummary(bool refund) => new(
        refund ? "Cracked leg and scratched top on a Halden desk." : "Cracked leg on a Halden desk.",
        new AgentHandoffSummaryField("Order", "NW-48213 · delivered Oct 27"),
        new AgentHandoffSummaryField("Paid", "$649 · $150 gift card, $499 Visa 4417"),
        new AgentHandoffSummaryField("Asks for", refund ? "Full refund" : "Not decided yet"));

    /// <summary>Raised when stage, messages, typing, summary, agent, or notice changes.</summary>
    public event EventHandler? Changed;

    /// <summary>
    /// Internal fast-path notification raised when an active streaming message appends a chunk in place
    /// (allows <see cref="AgentHandoff"/> to repaint only that bubble with 0 DOM rebuilds).
    /// </summary>
    internal event Action<AgentHandoffMessage, bool>? StreamingChunkEmitted;

    /// <summary>Which story to play: a handoff a person picks up, or one nobody picks up. Changing while playing restarts.</summary>
    public AgentHandoffScenario Scenario
    {
        get => _scenario;
        set
        {
            if (_scenario == value) return;
            _scenario = value;
            if (_running)
            {
                Start();
            }
        }
    }

    /// <summary>The words of the chat; null plays an empty chat that still moves through the stages.</summary>
    public AgentHandoffScript? Script
    {
        get => _script;
        set => _script = value;
    }

    /// <summary>Whether replies appear whole and the story plays once (set from motion level).</summary>
    public bool IsReduced { get; set; }

    /// <summary>Current conversation stage.</summary>
    public AgentHandoffStage Stage => _stage;

    /// <summary>Conversation with the assistant before the handoff.</summary>
    public IReadOnlyList<AgentHandoffMessage> Messages => _messages;

    /// <summary>Notes and conversation after the handoff card.</summary>
    public IReadOnlyList<AgentHandoffMessage> AgentMessages => _agentMessages;

    /// <summary>Who is typing.</summary>
    public AgentHandoffTyping Typing => _typing;

    /// <summary>Summary passed to the team from handoff on.</summary>
    public AgentHandoffSummary? Summary => _summary;

    /// <summary>The specialist once connected.</summary>
    public AgentHandoffAgent? Agent => _agent;

    /// <summary>Latest one-off notice for screen readers.</summary>
    public string? Notice => _notice;

    /// <summary>True while the simulation is playing (false once stopped).</summary>
    public bool IsPlaying => _running;

    /// <summary>True when the simulation is idle waiting for user action (after cancel, unavailable, or reduced-motion finish).</summary>
    public bool IsWaiting => _running && _stream is null && _index >= _cues.Count;

    /// <summary>True when the simulation still needs frame ticks to advance streaming or pending cues.</summary>
    internal bool HasPendingWork => _running && (_stream is not null || _index < _cues.Count);

    /// <summary>Starts the story from the beginning.</summary>
    public void Start()
    {
        Reset();
        _running = true;
        Play(BuildCues(), 0);
    }

    /// <summary>Stops the story where it is.</summary>
    public void Stop()
    {
        _running = false;
    }

    /// <summary>
    /// The customer asks for a person, optionally adding <paramref name="message"/> (e.g. the Talk to a person quick reply):
    /// the assistant hands off. Only while the stage is <see cref="AgentHandoffStage.Assistant"/>.
    /// </summary>
    public void RequestHuman(string? message = null)
    {
        if (!_running || _stage != AgentHandoffStage.Assistant)
        {
            return;
        }
        FinishStream();
        SetTyping(AgentHandoffTyping.None, raise: false);
        if (OrderSupport)
        {
            _manualTransfer = true;
            message ??= "Can I talk to a person?";
        }
        Add(_messages, AgentHandoffSender.Customer, message);
        RaiseChanged();
        Play(BuildCues(), IndexOf(HandoffCue));
    }

    /// <summary>Cancels the transfer and returns to the assistant (only while transferring).</summary>
    public void CancelTransfer()
    {
        if (!_running || _stage != AgentHandoffStage.Transferring)
        {
            return;
        }
        FinishStream();
        _agentMessages.Clear();
        _summary = null;
        _stage = AgentHandoffStage.Assistant;
        _typing = AgentHandoffTyping.None;
        RaiseChanged();
        Play(
        [
            new Cue(0.3, () => SetTyping(AgentHandoffTyping.Assistant)),
            new Cue(0.7, () => StreamAssistant(_messages, Lines.AssistantCancelled)),
        ], 0);
    }

    /// <summary>Retries the transfer after <see cref="AgentHandoffStage.Unavailable"/>.</summary>
    public void Retry()
    {
        if (!_running || _stage != AgentHandoffStage.Unavailable)
        {
            return;
        }
        SetStage(AgentHandoffStage.Transferring);
        Play(BuildCues(), IndexOf(ConnectCue));
    }

    /// <summary>Sends trimmed customer text; whoever is currently in the chat responds.</summary>
    public void Send(string? text)
    {
        string? trimmed = text?.Trim();
        if (!_running || string.IsNullOrEmpty(trimmed))
        {
            return;
        }
        FinishStream();
        var message = new AgentHandoffMessage(AgentHandoffSender.Customer, trimmed);
        switch (_stage)
        {
            case AgentHandoffStage.Assistant:
                SetTyping(AgentHandoffTyping.None, raise: false);
                _messages.Add(message);
                RaiseChanged();
                Play(
                [
                    new Cue(0.4, () => SetTyping(AgentHandoffTyping.Assistant)),
                    new Cue(0.9, () => StreamAssistant(_messages, Lines.AssistantReply)),
                ], 0);
                break;

            case AgentHandoffStage.Transferring:
                _agentMessages.Add(message);
                RaiseChanged();
                break;

            case AgentHandoffStage.Unavailable:
                _agentMessages.Add(message);
                RaiseChanged();
                Play(
                [
                    new Cue(0.4, () => SetTyping(AgentHandoffTyping.Assistant)),
                    new Cue(0.9, () => StreamAssistant(_agentMessages, Lines.AssistantReply)),
                ], 0);
                break;

            default:
                SetTyping(AgentHandoffTyping.None, raise: false);
                _agentMessages.Add(message);
                RaiseChanged();
                Play(
                [
                    new Cue(0.5, () => SetTyping(AgentHandoffTyping.Agent)),
                    new Cue(1.4, () => SayAgent(Lines.AgentReply)),
                ], 0);
                break;
        }
    }

    /// <summary>Advances the simulation by <paramref name="seconds"/> (driven by the host's single <c>UIClock</c> or directly by tests).</summary>
    public void Advance(double seconds)
    {
        if (!_running || seconds <= 0.0)
        {
            return;
        }
        if (_stream is { } stream)
        {
            stream.Elapsed += seconds;
            while (stream.Elapsed >= AgentHandoffMotion.ChunkIntervalSeconds && _stream is not null)
            {
                stream.Elapsed -= AgentHandoffMotion.ChunkIntervalSeconds;
                EmitChunk(stream);
            }
            if (_stream is not null)
            {
                return;
            }
            _wait = _index < _cues.Count ? _cues[_index].Delay : 0.0;
            return;
        }

        _wait -= seconds;
        while (_running && _stream is null && _index < _cues.Count && _wait <= 0.0)
        {
            var cue = _cues[_index++];
            int generation = _generation;
            cue.Act?.Invoke();
            if (generation == _generation && _stream is null && _index < _cues.Count)
            {
                _wait += _cues[_index].Delay;
            }
        }
    }

    public void Dispose()
    {
        Stop();
    }

    private AgentHandoffScript Lines => _script ?? s_silent;

    private void Reset()
    {
        _stream = null;
        _manualTransfer = false;
        _refundRequested = false;
        _messages.Clear();
        _agentMessages.Clear();
        _stage = AgentHandoffStage.Assistant;
        _typing = AgentHandoffTyping.None;
        _summary = null;
        _agent = null;
        _notice = null;
        RaiseChanged();
    }

    private void Play(List<Cue> cues, int from)
    {
        _generation++;
        _cues.Clear();
        _cues.AddRange(cues);
        _index = Math.Clamp(from, 0, _cues.Count);
        _wait = _index < _cues.Count ? _cues[_index].Delay : 0.0;
    }

    private int IndexOf(string label)
    {
        var cues = BuildCues();
        for (int i = 0; i < cues.Count; i++)
        {
            if (string.Equals(cues[i].Label, label, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return 0;
    }

    private List<Cue> BuildCues()
    {
        var lines = Lines;
        if (OrderSupport) return BuildOrderCues(lines);
        var cues = new List<Cue>(20)
        {
            new(0.6, () => AddAndNotify(_messages, AgentHandoffSender.Customer, lines.CustomerOpening)),
            new(0.5, () => SetTyping(AgentHandoffTyping.Assistant)),
            new(1.1, () => StreamAssistant(_messages, lines.AssistantAnswer)),
            new(1.6, () => AddAndNotify(_messages, AgentHandoffSender.Customer, lines.CustomerRequest)),
            new(0.5, () => SetTyping(AgentHandoffTyping.Assistant), HandoffCue),
            new(0.9, () => StreamAssistant(_messages, lines.AssistantHandoff)),
            new(0.5, () =>
            {
                _summary = lines.Summary;
                SetStage(AgentHandoffStage.Transferring);
            }),
            new(2.0, () => AddAndNotify(_agentMessages, AgentHandoffSender.Customer, lines.CustomerNote)),
        };

        if (_scenario == AgentHandoffScenario.Unavailable)
        {
            cues.Add(new Cue(4.0, () => SetStage(AgentHandoffStage.Unavailable)));
            cues.Add(new Cue(0.0, Halt));
        }

        cues.Add(new Cue(2.4, () =>
        {
            _agent = lines.Agent;
            SetStage(AgentHandoffStage.Connected);
        }, ConnectCue));
        cues.Add(new Cue(0.6, () => SetTyping(AgentHandoffTyping.Agent)));
        cues.Add(new Cue(1.8, () => SayAgent(lines.AgentGreeting)));
        cues.Add(new Cue(0.8, () => SetTyping(AgentHandoffTyping.Agent)));
        cues.Add(new Cue(2.0, () =>
        {
            SayAgent(lines.AgentResolution, raise: false);
            _notice = lines.ResolutionNotice;
            RaiseChanged();
        }));
        cues.Add(new Cue(1.6, () => AddAndNotify(_agentMessages, AgentHandoffSender.Customer, lines.CustomerThanks)));
        cues.Add(new Cue(0.6, () => SetTyping(AgentHandoffTyping.Agent)));
        cues.Add(new Cue(1.6, () => SayAgent(lines.AgentClosing)));
        cues.Add(new Cue(1.2, () => SetStage(AgentHandoffStage.Resolved)));
        cues.Add(new Cue(6.0, () =>
        {
            if (!IsReduced)
            {
                Start();
            }
        }));
        return cues;
    }

    private List<Cue> BuildOrderCues(AgentHandoffScript lines)
    {
        // Keep waits on the same clock as the streaming bubbles. A reader can skip directly to either cue.
        var cues = new List<Cue>(20)
        {
            new(.3, () => AddAndNotify(_messages, AgentHandoffSender.Customer, lines.CustomerOpening)),
            new(.4, () => SetTyping(AgentHandoffTyping.Assistant)),
            new(.8, () => StreamAssistant(_messages, lines.AssistantAnswer)),
            new(1.55, () =>
            {
                _refundRequested = true;
                AddAndNotify(_messages, AgentHandoffSender.Customer, lines.CustomerRequest);
            }),
            new(.4, () => SetTyping(AgentHandoffTyping.Assistant), HandoffCue),
            new(.85, () => StreamAssistant(_messages, _manualTransfer
                ? "Of course. I'm passing along everything we covered, so you won't have to repeat yourself."
                : lines.AssistantHandoff)),
            new(.95, () =>
            {
                _summary = _refundRequested ? lines.Summary : OrderSummary(false);
                SetStage(AgentHandoffStage.Transferring);
            }),
        };
        if (_scenario == AgentHandoffScenario.Unavailable)
        {
            cues.Add(new(3.6, () => SetStage(AgentHandoffStage.Unavailable)));
            cues.Add(new(0, Halt));
        }
        cues.Add(new(2.6, () =>
        {
            _agent = lines.Agent;
            SetStage(AgentHandoffStage.Connected);
        }, ConnectCue));
        cues.Add(new(.45, () => SetTyping(AgentHandoffTyping.Agent)));
        cues.Add(new(1.05, () =>
        {
            if (!_refundRequested)
            {
                SayAgent("Hi Priya, I'm Jordan. I read the summary, so no need to repeat anything. Would you like a replacement leg, or a full refund?");
                Halt();
                return;
            }
            _notice = lines.ResolutionNotice;
            SayAgent(lines.AgentGreeting);
        }));
        cues.Add(new(.55, () => SetTyping(AgentHandoffTyping.Agent)));
        cues.Add(new(1.25, () => SayAgent(lines.AgentResolution)));
        cues.Add(new(1.4, () => AddAndNotify(_agentMessages, AgentHandoffSender.Customer, lines.CustomerThanks)));
        cues.Add(new(.75, () => SetStage(AgentHandoffStage.Resolved)));
        cues.Add(new(4.3, () => { if (!IsReduced && !_manualTransfer) Start(); }));
        return cues;
    }

    private void Halt() => _index = _cues.Count;

    private void SetStage(AgentHandoffStage stage)
    {
        _typing = AgentHandoffTyping.None;
        _stage = stage;
        RaiseChanged();
    }

    private void SetTyping(AgentHandoffTyping typing, bool raise = true)
    {
        if (_typing == typing)
        {
            return;
        }
        _typing = typing;
        if (raise)
        {
            RaiseChanged();
        }
    }

    private static bool Add(List<AgentHandoffMessage> list, AgentHandoffSender from, string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }
        list.Add(new AgentHandoffMessage(from, text));
        return true;
    }

    private void AddAndNotify(List<AgentHandoffMessage> list, AgentHandoffSender from, string? text)
    {
        if (Add(list, from, text))
        {
            RaiseChanged();
        }
    }

    private void SayAgent(string? text, bool raise = true)
    {
        SetTyping(AgentHandoffTyping.None, raise: false);
        Add(_agentMessages, AgentHandoffSender.Agent, text);
        if (raise)
        {
            RaiseChanged();
        }
    }

    private void StreamAssistant(List<AgentHandoffMessage> list, string? text)
    {
        SetTyping(AgentHandoffTyping.None, raise: false);
        if (string.IsNullOrEmpty(text))
        {
            RaiseChanged();
            return;
        }
        if (IsReduced)
        {
            list.Add(new AgentHandoffMessage(AgentHandoffSender.Assistant, text));
            RaiseChanged();
            return;
        }
        var words = text.Split(' ');
        string id = ArcSpecialAiParts.NextId("ahm");
        var message = new AgentHandoffMessage(AgentHandoffSender.Assistant, string.Empty, id: id, isStreaming: true);
        int idx = list.Count;
        list.Add(message);
        var stream = new StreamState(list, idx, words);
        _stream = stream;
        EmitChunk(stream, isInitial: true);
        RaiseChanged();
    }

    private void EmitChunk(StreamState stream, bool isInitial = false)
    {
        int count = _random.Next(AgentHandoffMotion.ChunkMinWords, AgentHandoffMotion.ChunkMaxWords + 1);
        int end = Math.Min(stream.Words.Length, stream.Next + count);
        string chunk = string.Join(' ', stream.Words, stream.Next, end - stream.Next);
        var current = stream.List[stream.Index];
        string nextText = string.IsNullOrEmpty(current.Text) ? chunk : current.Text + " " + chunk;
        bool finished = end >= stream.Words.Length;
        var updated = current with { Text = nextText, IsStreaming = !finished };
        stream.List[stream.Index] = updated;
        stream.Next = end;

        if (finished)
        {
            _stream = null;
        }

        if (!isInitial)
        {
            if (StreamingChunkEmitted is not null)
            {
                StreamingChunkEmitted.Invoke(updated, finished);
            }
            else if (finished)
            {
                RaiseChanged();
            }
            else
            {
                RaiseChanged();
            }
        }
    }

    private void FinishStream()
    {
        if (_stream is not { } stream)
        {
            return;
        }
        var current = stream.List[stream.Index];
        var updated = current with { Text = string.Join(' ', stream.Words), IsStreaming = false };
        stream.List[stream.Index] = updated;
        _stream = null;
    }

    private void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);

    private sealed record Cue(double Delay, Action? Act, string? Label = null);

    private sealed class StreamState(List<AgentHandoffMessage> list, int index, string[] words)
    {
        public List<AgentHandoffMessage> List { get; } = list;
        public int Index { get; } = index;
        public string[] Words { get; } = words;
        public int Next { get; set; }
        public double Elapsed { get; set; }
    }
}
