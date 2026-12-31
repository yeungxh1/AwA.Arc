using System;
using System.Collections.Generic;
using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Plays a finished <see cref="AgentTimelineRun"/> into an <see cref="AgentTimeline"/> as if it were happening now
/// (1:1 port of official <c>TKCode.Arc.AgentTimelineLiveDriver</c>):
/// hands the timeline a growing copy (<see cref="LiveRun"/>), turns <see cref="AgentTimeline.IsLive"/> on,
/// appends each span open at <c>Start</c>, closes its <c>End</c> when it finishes, and appends each handoff at <c>At</c>.
/// Driven strictly by the timeline's <see cref="UIClock"/> (zero background ThreadPool timers, deterministic under tests).
/// </summary>
public sealed class AgentTimelineLiveDriver : IDisposable
{
    private const double UpdateIntervalSeconds = 0.1;

    private readonly AgentTimelineRun _source;
    private readonly Func<DateTimeOffset> _clock;
    private readonly List<(AgentTimelineSpan Source, string? EmittedId, bool Closed)> _spans;
    private readonly List<AgentTimelineHandoff> _handoffs;
    private readonly double _length;

    private IDisposable? _timer;
    private AgentTimeline? _target;
    private DateTimeOffset _startedAt;
    private int _nextHandoff;
    private int _nextSpanCounter;

    /// <summary>Creates a driver for <paramref name="source"/> (left untouched; the timeline receives a growing copy).</summary>
    public AgentTimelineLiveDriver(AgentTimelineRun source)
        : this(source, null)
    {
    }

    /// <summary>Creates a driver using a custom UTC clock (for deterministic testing).</summary>
    public AgentTimelineLiveDriver(AgentTimelineRun source, Func<DateTimeOffset>? clock)
    {
        ArgumentNullException.ThrowIfNull(source);
        _source = source;
        _clock = clock ?? (() => DateTimeOffset.UtcNow);

        var sortedSpans = new List<AgentTimelineSpan>(source.Spans);
        sortedSpans.Sort(static (a, b) => a.Start.CompareTo(b.Start));
        _spans = new List<(AgentTimelineSpan, string?, bool)>(sortedSpans.Count);
        for (int i = 0; i < sortedSpans.Count; i++)
        {
            _spans.Add((sortedSpans[i], null, false));
        }

        _handoffs = new List<AgentTimelineHandoff>(source.Handoffs);
        _handoffs.Sort(static (a, b) => a.At.CompareTo(b.At));

        double end = 0.0;
        for (int i = 0; i < source.Spans.Count; i++)
        {
            var s = source.Spans[i];
            end = Math.Max(end, double.IsFinite(s.End) ? s.End : s.Start);
        }
        for (int i = 0; i < source.Handoffs.Count; i++)
        {
            end = Math.Max(end, source.Handoffs[i].At);
        }
        _length = source.Duration ?? end;
        LiveRun = NewRun();
    }

    /// <summary>The growing copy shown by the timeline.</summary>
    public AgentTimelineRun LiveRun { get; private set; }

    /// <summary>True between <see cref="Start"/> and the end of the run (or <see cref="Stop"/>).</summary>
    public bool IsRunning => _target is not null;

    /// <summary>Seconds elapsed since <see cref="Start"/>.</summary>
    public double Elapsed => _target is null ? 0.0 : Math.Max(0.0, (_clock() - _startedAt).TotalSeconds);

    /// <summary>Raised when the entire source run has arrived and live mode has been turned off.</summary>
    public event EventHandler? Finished;

    /// <summary>Starts the run from zero in <paramref name="timeline"/> in live mode.</summary>
    public void Start(AgentTimeline timeline)
    {
        ArgumentNullException.ThrowIfNull(timeline);
        Stop();
        _target = timeline;
        _startedAt = _clock();
        _nextHandoff = 0;
        _nextSpanCounter = 0;
        for (int i = 0; i < _spans.Count; i++)
        {
            _spans[i] = (_spans[i].Source, null, false);
        }

        LiveRun = NewRun();
        LiveRun.StartedAt = _startedAt;
        timeline.IsLive = false;
        timeline.Run = LiveRun;
        timeline.IsLive = true;

        Update();
        ScheduleNext();
    }

    /// <summary>Stops feeding events (the timeline remains in its current mode until changed).</summary>
    public void Stop()
    {
        _timer?.Dispose();
        _timer = null;
        _target = null;
    }

    private void ScheduleNext()
    {
        if (_target is not { } target || !target.IsMounted || target.Root?.Clock is not { } uiClock)
        {
            return;
        }
        _timer?.Dispose();
        _timer = uiClock.Schedule(TimeSpan.FromSeconds(UpdateIntervalSeconds), OnTimerTick);
    }

    private void OnTimerTick()
    {
        _timer = null;
        if (_target is null)
        {
            return;
        }
        if (!_target.IsMounted)
        {
            Stop();
            return;
        }
        Update();
        if (_target is not null)
        {
            ScheduleNext();
        }
    }

    /// <summary>Delivers every span start, span end, and handoff up to <see cref="Elapsed"/>; turns live mode off at the end.</summary>
    public void Update()
    {
        if (_target is not { } target)
        {
            return;
        }

        double now = Elapsed;
        bool dirty = false;

        for (int i = 0; i < _spans.Count; i++)
        {
            var (source, emittedId, closed) = _spans[i];
            if (emittedId is null && source.Start <= now)
            {
                string id = string.IsNullOrEmpty(source.Id) ? $"live-{++_nextSpanCounter}" : source.Id;
                var openSpan = AgentTimelineSpan.Open(
                    id,
                    source.AgentId,
                    source.Label,
                    source.Kind,
                    source.Start,
                    source.Tokens,
                    source.Status,
                    source.Detail,
                    source.Tool,
                    source.ToolMark,
                    source.Cost,
                    source.IsRetry);
                LiveRun.Spans.Add(openSpan);
                emittedId = id;
                _spans[i] = (source, emittedId, false);
                dirty = true;
            }
            if (emittedId is not null && !closed && !source.IsOpen && source.End <= now)
            {
                for (int j = 0; j < LiveRun.Spans.Count; j++)
                {
                    if (string.Equals(LiveRun.Spans[j].Id, emittedId, StringComparison.Ordinal))
                    {
                        LiveRun.Spans[j] = LiveRun.Spans[j] with { End = source.End };
                        break;
                    }
                }
                _spans[i] = (source, emittedId, true);
                dirty = true;
            }
        }

        while (_nextHandoff < _handoffs.Count && _handoffs[_nextHandoff].At <= now)
        {
            var h = _handoffs[_nextHandoff++];
            LiveRun.Handoffs.Add(new AgentTimelineHandoff(h.FromSpanId, h.ToSpanId, h.At, h.Label));
            dirty = true;
        }

        if (dirty)
        {
            LiveRun.NotifyChanged();
        }

        if (now >= _length)
        {
            Stop();
            target.IsLive = false;
            Finished?.Invoke(this, EventArgs.Empty);
        }
    }

    private AgentTimelineRun NewRun()
    {
        var run = new AgentTimelineRun { Title = _source.Title, IsSimulatedStream = true };
        for (int i = 0; i < _source.Agents.Count; i++)
        {
            run.Agents.Add(_source.Agents[i]);
        }
        return run;
    }

    /// <inheritdoc />
    public void Dispose() => Stop();
}
