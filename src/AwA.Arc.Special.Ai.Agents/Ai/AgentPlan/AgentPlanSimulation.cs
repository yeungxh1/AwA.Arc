using System;
using System.Collections.Generic;
using System.Linq;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// One-shot timer scheduler for <see cref="AgentPlanSimulation"/>: wraps <see cref="UIClock"/> in live UI
/// or <see cref="AgentPlanManualScheduler"/> in deterministic unit tests.
/// </summary>
internal interface IAgentPlanScheduler
{
    TimeSpan Now { get; }
    IDisposable Schedule(TimeSpan delay, Action action);
}

/// <summary>Adapter bridging AwAUI's <see cref="UIClock"/> to <see cref="IAgentPlanScheduler"/>.</summary>
internal sealed class AgentPlanUiClockScheduler : IAgentPlanScheduler
{
    private readonly Func<UIClock?> _clockProvider;

    public AgentPlanUiClockScheduler(Func<UIClock?> clockProvider)
    {
        _clockProvider = clockProvider;
    }

    public TimeSpan Now => _clockProvider()?.Now ?? TimeSpan.Zero;

    public IDisposable Schedule(TimeSpan delay, Action action)
    {
        if (_clockProvider() is not { } clock)
        {
            return NullHandle.Instance;
        }
        return clock.Schedule(delay < TimeSpan.Zero ? TimeSpan.Zero : delay, action);
    }

    private sealed class NullHandle : IDisposable
    {
        public static readonly NullHandle Instance = new();
        public void Dispose() { }
    }
}

/// <summary>Deterministic manual scheduler for unit testing <see cref="AgentPlanSimulation"/>.</summary>
internal sealed class AgentPlanManualScheduler : IAgentPlanScheduler
{
    private readonly List<Entry> _entries = new();
    private long _sequence;

    public TimeSpan Now { get; private set; }

    public int PendingCount => _entries.Count(e => !e.Cancelled);

    public TimeSpan? NextDue => _entries.Where(e => !e.Cancelled).Select(e => (TimeSpan?)e.Due).Min();

    public IDisposable Schedule(TimeSpan delay, Action action)
    {
        var entry = new Entry(Now + (delay < TimeSpan.Zero ? TimeSpan.Zero : delay), _sequence++, action);
        _entries.Add(entry);
        return entry;
    }

    public void Advance(TimeSpan duration)
    {
        var end = Now + duration;
        while (true)
        {
            Entry? next = null;
            for (int i = 0; i < _entries.Count; i++)
            {
                var entry = _entries[i];
                if (!entry.Cancelled && entry.Due <= end
                    && (next is null || entry.Due < next.Due || (entry.Due == next.Due && entry.Sequence < next.Sequence)))
                {
                    next = entry;
                }
            }
            if (next is null)
            {
                break;
            }
            _entries.Remove(next);
            Now = next.Due;
            next.Action();
        }
        _entries.RemoveAll(e => e.Cancelled);
        Now = end;
    }

    public bool RunNext()
    {
        if (NextDue is not { } due)
        {
            return false;
        }
        Advance(due - Now);
        return true;
    }

    private sealed class Entry(TimeSpan due, long sequence, Action action) : IDisposable
    {
        public TimeSpan Due { get; } = due;
        public long Sequence { get; } = sequence;
        public Action Action { get; } = action;
        public bool Cancelled { get; private set; }
        public void Dispose() => Cancelled = true;
    }
}

/// <summary>Host interface driven by <see cref="AgentPlanSimulation"/>.</summary>
internal interface IAgentPlanSimulationHost
{
    IReadOnlyList<AgentPlanStep> Steps { get; }
    void ReplaceSteps(IReadOnlyList<AgentPlanStep> steps);
    void UpdateStep(string stepId, Func<AgentPlanStep, AgentPlanStep> updater);
    void InsertStep(int index, AgentPlanStep step, bool streamSuggestion);
    void SetSimulatedStatus(AgentPlanStatus status);
    void SetPlanning(bool busy, bool canKeepPlanning);
    IAgentPlanScheduler Scheduler { get; }
}

/// <summary>
/// Event-driven simulated agent for <see cref="AgentPlan"/> (1:1 port of official <c>TKCode.Arc.AgentPlanSimulation</c>).
/// Plays a scripted run with exact measured beats: 280 ms approve-to-first, 372 ms active-to-first-line, 540 ms line interval,
/// 470 ms last-line-to-done, 290 ms done-to-next, mid-run agent step insertion (417 ms / 578 ms), failure-once waiting for
/// Retry/Skip (500 ms), Pause preserving exact remaining timer duration, and 720 ms Keep planning suggestion streaming.
/// Zero idle timers when Draft, Paused, waiting on Failed, Done, or Suspended/Detached.
/// </summary>
public sealed class AgentPlanSimulation
{
    // Exact measured beats (ms) from official TKCode.Arc.AgentPlanSimulation
    internal static readonly TimeSpan ApproveToFirst = TimeSpan.FromMilliseconds(280);
    internal static readonly TimeSpan ActiveToFirstLine = TimeSpan.FromMilliseconds(372);
    internal static readonly TimeSpan LineInterval = TimeSpan.FromMilliseconds(540);
    internal static readonly TimeSpan LastLineToDone = TimeSpan.FromMilliseconds(470);
    internal static readonly TimeSpan DoneToNext = TimeSpan.FromMilliseconds(290);
    internal static readonly TimeSpan LineToInsert = TimeSpan.FromMilliseconds(417);
    internal static readonly TimeSpan InsertToNextLine = TimeSpan.FromMilliseconds(578);
    internal static readonly TimeSpan LastLineToFailure = TimeSpan.FromMilliseconds(500);
    internal static readonly TimeSpan LastDoneToFinish = TimeSpan.FromMilliseconds(420);
    internal static readonly TimeSpan RetryToFirstLine = TimeSpan.FromMilliseconds(555);
    internal static readonly TimeSpan RetryLineInterval = TimeSpan.FromMilliseconds(577);
    internal static readonly TimeSpan RetryLastLineToDone = TimeSpan.FromMilliseconds(465);
    internal static readonly TimeSpan SkipToNext = TimeSpan.FromMilliseconds(277);
    internal static readonly TimeSpan PlanningWait = TimeSpan.FromMilliseconds(720);

    private static readonly AgentPlanStepScript s_noScript = new([], TimeSpan.Zero);

    private readonly IAgentPlanScheduler? _explicitScheduler;
    private readonly Dictionary<string, AgentPlanStepScript> _scripts = new(StringComparer.Ordinal);
    private readonly HashSet<string> _failedOnce = new(StringComparer.Ordinal);
    private readonly HashSet<string> _inserted = new(StringComparer.Ordinal);
    private readonly List<AgentPlanStep> _initial = new();

    private IAgentPlanSimulationHost? _host;
    private WeakReference<IAgentPlanSimulationHost>? _heldHost;
    private IDisposable? _timer;
    private Action? _pending;
    private TimeSpan _due;
    private TimeSpan _remaining;
    private bool _suspended;
    private int _nextSuggestion;
    private bool _planning;

    /// <summary>Creates an empty simulation (assign <see cref="Steps"/>, <see cref="Suggestions"/>, etc. before attaching).</summary>
    public AgentPlanSimulation()
    {
    }

    internal AgentPlanSimulation(IAgentPlanScheduler scheduler)
    {
        _explicitScheduler = scheduler;
    }

    /// <summary>
    /// Creates the flagship 6-step full-text search simulation matching the official Arc AgentPlan reference:
    /// 6 draft steps, 3 Keep planning suggestions, 1 mid-run agent-inserted step (<c>fallback</c>), and 1 first-attempt
    /// failure (<c>tests</c>) with Retry/Skip handling.
    /// </summary>
    public static AgentPlanSimulation CreateDefault() => CreateDefault(null);

    internal static AgentPlanSimulation CreateDefault(IAgentPlanScheduler? scheduler)
    {
        var sim = scheduler is null ? new AgentPlanSimulation() : new AgentPlanSimulation(scheduler);
        sim.Goal = "Add full-text search to the help center";
        sim.Model = new AgentPlanModel("Lumen 2 Pro", ArcIcons.Sparkles);
        sim.Summary = "Search now covers all 31 article fields, with a disk fallback and 14 passing tests.";
        sim.Steps =
        [
            new("inventory", "Inventory the article fields the help center stores",
                new(["Read 5 files", "Searched for articleSchema and draftSchema", "Found 31 article fields"], TimeSpan.FromSeconds(23))),
            new("index", "Build a search index from every published article",
                new(["Read jobs/publish.ts", "Created search/build-index.ts", "Edited 3 files"], TimeSpan.FromSeconds(46))),
            new("cache", "Cache the index in object storage for ten minutes",
                new(["Read lib/storage.ts", "Edited search/build-index.ts", "Ran 7 tests"], TimeSpan.FromSeconds(35))
                {
                    Inserts = new("fallback", "Rebuild the index from disk when the cache is empty",
                        new(["Edited lib/storage.ts", "Ran 5 tests"], TimeSpan.FromSeconds(31))),
                    InsertAfterActivity = 1,
                }),
            new("rank", "Rank results by title match, then by freshness",
                new(["Edited search/rank.ts", "Ran 9 tests"], TimeSpan.FromSeconds(26))),
            new("tests", "Write tests for typos, stop words and empty queries",
                new(["Created search.test.ts", "Ran 14 tests"], TimeSpan.FromSeconds(67))
                {
                    FailureReason = "3 of 14 tests failed: typo matching skips two-letter words",
                    RetryActivities = ["Edited search/rank.ts", "Ran 14 tests, all passed"],
                    RetryDuration = TimeSpan.FromSeconds(67),
                }),
            new("docs", "Describe the search syntax in the help center guide",
                new(["Read guide/overview.md", "Edited guide/search.md"], TimeSpan.FromSeconds(18))),
        ];
        sim.Suggestions =
        [
            new("highlight", "Highlight matched words in the result snippets",
                new(["Read search/snippet.ts", "Edited search/snippet.ts", "Ran 4 tests"], TimeSpan.FromSeconds(33))),
            new("zero-results", "Log searches that return no results",
                new(["Read lib/telemetry.ts", "Edited search/handler.ts"], TimeSpan.FromSeconds(21))),
            new("benchmark", "Benchmark search at 500 queries per second",
                new(["Ran a load script against staging for 60 seconds", "Measured 38 ms p99 at 500 queries per second"], TimeSpan.FromSeconds(69))),
        ];
        sim.GenericScript = new(["Read 2 files", "Edited 3 files", "Ran 5 tests"], TimeSpan.FromSeconds(30));
        return sim;
    }

    /// <summary>A draft for the rate-limiting walkthrough, including the inserted fallback and a retryable test.</summary>
    public static AgentPlanSimulation CreateRateLimit() => new()
    {
        IsRateLimit = true,
        Goal = "Add rate limiting to the public API",
        Model = new AgentPlanModel("Claude Opus 5.5", AiMarks.Claude),
        Summary = "Rate limiting is on for all 23 public routes, with an in-memory fallback and 12 passing tests.",
        Steps =
        [
            new("routes", "Map public API routes",
                new(["Read 4 files", "Searched for router.get and router.post", "Found 23 public routes"], TimeSpan.FromSeconds(21))),
            new("limiter", "Add a sliding window limiter",
                new(["Read middleware/index.ts", "Created middleware/rate-limit.ts", "Edited 2 files"], TimeSpan.FromSeconds(48))),
            new("redis", "Store counts in Redis",
                new(["Read lib/redis.ts", "Edited middleware/rate-limit.ts", "Ran 6 tests"], TimeSpan.FromSeconds(37))
                {
                    Inserts = new("fallback", "Fall back to in-memory counters when Redis is down",
                        new(["Edited lib/redis.ts", "Ran 8 tests"], TimeSpan.FromSeconds(29))),
                    InsertAfterActivity = 1,
                }),
            new("headers", "Set retry headers on 429s",
                new(["Edited middleware/rate-limit.ts", "Ran 4 tests"], TimeSpan.FromSeconds(24))),
            new("tests", "Test bursts and resets",
                new(["Created rate-limit.test.ts", "Ran 12 tests"], TimeSpan.FromSeconds(63))
                {
                    FailureReason = "2 of 12 tests failed: the window resets one second late",
                    RetryActivities = ["Edited middleware/rate-limit.ts", "Ran 12 tests, all passed"],
                    RetryDuration = TimeSpan.FromSeconds(63),
                }),
            new("docs", "Update the API reference",
                new(["Read docs/api.md", "Edited docs/api.md"], TimeSpan.FromSeconds(19))),
        ],
        Suggestions =
        [
            new("enterprise", "Allow higher limits for enterprise API keys",
                new(["Read lib/plans.ts", "Edited middleware/rate-limit.ts", "Ran 4 tests"], TimeSpan.FromSeconds(33))),
            new("metric", "Emit a metric for every blocked request",
                new(["Read lib/metrics.ts", "Edited middleware/rate-limit.ts"], TimeSpan.FromSeconds(21))),
            new("benchmark", "Load test the limiter at 2,000 requests per second",
                new(["Ran a load test", "Measured 38 ms p99"], TimeSpan.FromSeconds(69))),
        ],
        GenericScript = new(["Read 2 files", "Edited 3 files", "Ran 5 tests"], TimeSpan.FromSeconds(30)),
    };

    internal bool IsRateLimit { get; init; }
    public IReadOnlyList<AgentPlanScriptedStep> Steps { get; set; } = [];
    public IReadOnlyList<AgentPlanScriptedStep> Suggestions { get; set; } = [];
    public AgentPlanStepScript? GenericScript { get; set; }
    public string? Goal { get; set; }
    public AgentPlanModel? Model { get; set; }
    public string? Summary { get; set; }

    public AgentPlanStatus Status { get; private set; } = AgentPlanStatus.Draft;
    public bool IsAttached => Host is not null;
    public bool CanKeepPlanning => _nextSuggestion < Suggestions.Count;
    public bool IsWaiting => _pending is not null;
    internal TimeSpan RemainingWhilePaused => _remaining;

    private IAgentPlanSimulationHost? Host => _host ?? (_heldHost is { } held && held.TryGetTarget(out var h) ? h : null);
    private IAgentPlanScheduler? Scheduler => _explicitScheduler ?? Host?.Scheduler;

    internal bool Attach(IAgentPlanSimulationHost host)
    {
        Detach();
        _host = host;
        IndexScripts();
        bool filled = false;
        if (host.Steps.Count == 0 && Steps.Count > 0)
        {
            var initial = new List<AgentPlanStep>(Steps.Count);
            for (int i = 0; i < Steps.Count; i++)
            {
                initial.Add(Steps[i].CreateStep());
            }
            host.ReplaceSteps(initial);
            filled = true;
        }
        _initial.Clear();
        for (int i = 0; i < host.Steps.Count; i++)
        {
            _initial.Add(host.Steps[i].CloneAsPending());
        }
        Status = AgentPlanStatus.Draft;
        _nextSuggestion = 0;
        _planning = false;
        host.SetSimulatedStatus(Status);
        host.SetPlanning(false, CanKeepPlanning);
        return filled;
    }

    internal void Detach()
    {
        Cancel();
        _host = null;
        _heldHost = null;
        _suspended = false;
    }

    internal void Suspend()
    {
        if (_host is not null)
        {
            _heldHost = new WeakReference<IAgentPlanSimulationHost>(_host);
            _host = null;
        }
        if (_suspended || _pending is null || _timer is null)
        {
            _suspended = true;
            return;
        }
        _suspended = true;
        var now = Scheduler?.Now ?? _due;
        _remaining = Max(TimeSpan.Zero, _due - now);
        _timer.Dispose();
        _timer = null;
    }

    internal void Wake()
    {
        if (_heldHost is not null)
        {
            _host = Host;
            _heldHost = null;
        }
        if (!_suspended)
        {
            return;
        }
        _suspended = false;
        if (_pending is { } action && _timer is null && Status != AgentPlanStatus.Paused)
        {
            Schedule(_remaining, action);
        }
    }

    private void IndexScripts()
    {
        _scripts.Clear();
        for (int i = 0; i < Steps.Count; i++)
        {
            Index(Steps[i]);
        }
        for (int i = 0; i < Suggestions.Count; i++)
        {
            Index(Suggestions[i]);
        }
    }

    private void Index(AgentPlanScriptedStep step)
    {
        _scripts[step.Id] = step.Script;
        if (step.Script.Inserts is { } inserted)
        {
            Index(inserted);
        }
    }

    private AgentPlanStepScript ScriptOf(AgentPlanStep step)
        => _scripts.TryGetValue(step.Id, out var script) ? script : GenericScript ?? s_noScript;

    // Plan buttons -----------------------------------------------------------------------------------------------

    internal void OnApproved()
    {
        if (Host is not { } host || Status != AgentPlanStatus.Draft)
        {
            return;
        }
        Cancel();
        _planning = false;
        host.SetPlanning(false, CanKeepPlanning);
        _failedOnce.Clear();
        _inserted.Clear();

        var reset = new List<AgentPlanStep>(host.Steps.Count);
        for (int i = 0; i < host.Steps.Count; i++)
        {
            reset.Add(host.Steps[i].CloneAsPending());
        }
        host.ReplaceSteps(reset);
        SetStatus(AgentPlanStatus.Running);
        Schedule(ApproveToFirst, ActivateNext);
    }

    internal void OnPauseChanged(bool paused)
    {
        if (Host is null)
        {
            return;
        }
        if (paused && Status == AgentPlanStatus.Running)
        {
            if (_pending is not null && _timer is not null)
            {
                var now = Scheduler?.Now ?? _due;
                _remaining = Max(TimeSpan.Zero, _due - now);
                _timer.Dispose();
                _timer = null;
            }
            SetStatus(AgentPlanStatus.Paused);
        }
        else if (!paused && Status == AgentPlanStatus.Paused)
        {
            SetStatus(AgentPlanStatus.Running);
            if (_pending is { } action && !_suspended)
            {
                Schedule(_remaining, action);
            }
        }
    }

    internal void OnStepAction(AgentPlanStepActionKind kind, AgentPlanStep step)
    {
        if (Host is not { } host || step.State != AgentPlanStepState.Failed || Status is AgentPlanStatus.Draft or AgentPlanStatus.Completed)
        {
            return;
        }
        Cancel();
        if (Status == AgentPlanStatus.Paused)
        {
            SetStatus(AgentPlanStatus.Running);
        }
        string stepId = step.Id;
        if (kind == AgentPlanStepActionKind.Retry)
        {
            host.UpdateStep(stepId, s => s with { Error = null, State = AgentPlanStepState.Running });
            var script = ScriptOf(step);
            Schedule(
                script.RetryActivities.Count > 0 ? RetryToFirstLine : RetryLastLineToDone,
                () => RetryLine(stepId, script, 0));
            return;
        }
        host.UpdateStep(stepId, s => s with { State = AgentPlanStepState.Skipped });
        Schedule(HasPending() ? SkipToNext : LastDoneToFinish, ActivateNextOrFinish);
    }

    internal void OnKeepPlanning()
    {
        if (Host is not { } host || Status != AgentPlanStatus.Draft || _planning || !CanKeepPlanning)
        {
            return;
        }
        _planning = true;
        host.SetPlanning(true, CanKeepPlanning);
        Schedule(PlanningWait, () =>
        {
            _planning = false;
            if (Host is not { } plan || _nextSuggestion >= Suggestions.Count)
            {
                return;
            }
            var suggestion = Suggestions[_nextSuggestion++];
            int index = Math.Max(0, plan.Steps.Count - 1);
            plan.InsertStep(index, suggestion.CreateStep(AgentPlanNoteKind.Suggested), streamSuggestion: true);
            plan.SetPlanning(false, CanKeepPlanning);
        });
    }

    internal void OnStartOver()
    {
        if (Host is not { } host)
        {
            return;
        }
        Cancel();
        _planning = false;
        _nextSuggestion = 0;
        _failedOnce.Clear();
        _inserted.Clear();
        var fresh = new List<AgentPlanStep>(_initial.Count);
        for (int i = 0; i < _initial.Count; i++)
        {
            fresh.Add(_initial[i].CloneAsPending());
        }
        host.ReplaceSteps(fresh);
        SetStatus(AgentPlanStatus.Draft);
        host.SetPlanning(false, CanKeepPlanning);
    }

    // Run progression --------------------------------------------------------------------------------------------

    private bool HasPending()
    {
        if (Host is not { } host) return false;
        for (int i = 0; i < host.Steps.Count; i++)
        {
            if (host.Steps[i].State == AgentPlanStepState.Pending)
            {
                return true;
            }
        }
        return false;
    }

    private void ActivateNextOrFinish()
    {
        if (HasPending())
        {
            ActivateNext();
        }
        else
        {
            Finish();
        }
    }

    private void ActivateNext()
    {
        if (Host is not { } host) return;
        AgentPlanStep? next = null;
        for (int i = 0; i < host.Steps.Count; i++)
        {
            if (host.Steps[i].State == AgentPlanStepState.Pending)
            {
                next = host.Steps[i];
                break;
            }
        }
        if (next is null)
        {
            Finish();
            return;
        }
        string stepId = next.Id;
        host.UpdateStep(stepId, s => s with { State = AgentPlanStepState.Running });
        var script = ScriptOf(next);
        if (script.Activities.Count == 0)
        {
            Schedule(LastLineToDone, () => AfterLastLine(stepId, script));
            return;
        }
        Schedule(ActiveToFirstLine, () => Line(stepId, script, 0));
    }

    private void Line(string stepId, AgentPlanStepScript script, int index)
    {
        if (Host is not { } host) return;
        string text = script.Activities[index];
        host.UpdateStep(stepId, s => AppendActivity(s, text));

        if (script.Inserts is { } inserted && script.InsertAfterActivity == index && !_inserted.Contains(inserted.Id))
        {
            Schedule(LineToInsert, () =>
            {
                InsertAfter(stepId, inserted);
                if (index + 1 < script.Activities.Count)
                {
                    Schedule(InsertToNextLine, () => Line(stepId, script, index + 1));
                }
                else
                {
                    Schedule(LastLineToDone, () => AfterLastLine(stepId, script));
                }
            });
            return;
        }

        if (index + 1 < script.Activities.Count)
        {
            Schedule(LineInterval, () => Line(stepId, script, index + 1));
            return;
        }

        bool fails = script.FailureReason is not null && !_failedOnce.Contains(stepId);
        Schedule(fails ? LastLineToFailure : LastLineToDone, () => AfterLastLine(stepId, script));
    }

    private void InsertAfter(string afterStepId, AgentPlanScriptedStep inserted)
    {
        if (Host is not { } host) return;
        _inserted.Add(inserted.Id);
        int at = -1;
        for (int i = 0; i < host.Steps.Count; i++)
        {
            if (string.Equals(host.Steps[i].Id, afterStepId, StringComparison.Ordinal))
            {
                at = i;
                break;
            }
        }
        var step = inserted.CreateStep(AgentPlanNoteKind.AddedByAgent);
        host.InsertStep(at < 0 ? host.Steps.Count : at + 1, step, streamSuggestion: false);
    }

    private void AfterLastLine(string stepId, AgentPlanStepScript script)
    {
        if (Host is not { } host) return;
        if (script.FailureReason is { } reason && !_failedOnce.Contains(stepId))
        {
            _failedOnce.Add(stepId);
            host.UpdateStep(stepId, s => s with { Error = reason, State = AgentPlanStepState.Failed });
            // Waits for Retry or Skip: zero timer!
            return;
        }
        Complete(stepId, ReferenceEquals(script, s_noScript) ? null : script.Duration);
    }

    private void RetryLine(string stepId, AgentPlanStepScript script, int index)
    {
        if (Host is not { } host) return;
        if (index < script.RetryActivities.Count)
        {
            string text = script.RetryActivities[index];
            host.UpdateStep(stepId, s => AppendActivity(s, text));
            Schedule(
                index + 1 < script.RetryActivities.Count ? RetryLineInterval : RetryLastLineToDone,
                () => RetryLine(stepId, script, index + 1));
            return;
        }
        Complete(stepId, script.RetryDuration ?? script.Duration);
    }

    private void Complete(string stepId, TimeSpan? duration)
    {
        if (Host is not { } host) return;
        host.UpdateStep(stepId, s => s with
        {
            Elapsed = duration,
            Duration = duration is { } d ? AgentPlanFormat.Duration(d) : s.Duration,
            State = AgentPlanStepState.Done,
        });
        Schedule(HasPending() ? DoneToNext : LastDoneToFinish, ActivateNextOrFinish);
    }

    private void Finish()
    {
        _pending = null;
        SetStatus(AgentPlanStatus.Completed);
    }

    private static AgentPlanStep AppendActivity(AgentPlanStep step, string line)
    {
        var prev = step.Activities;
        var next = prev is { Count: > 0 }
            ? new List<string>(prev.Count + 1)
            : new List<string>(1);
        if (prev is not null)
        {
            for (int i = 0; i < prev.Count; i++) next.Add(prev[i]);
        }
        next.Add(line);
        return step with { Activities = next };
    }

    // Timer management -------------------------------------------------------------------------------------------

    private void SetStatus(AgentPlanStatus status)
    {
        Status = status;
        Host?.SetSimulatedStatus(status);
    }

    private void Schedule(TimeSpan delay, Action action)
    {
        _timer?.Dispose();
        _pending = action;
        var scheduler = Scheduler;
        _due = (scheduler?.Now ?? TimeSpan.Zero) + delay;
        _remaining = delay;
        if (_suspended || Status == AgentPlanStatus.Paused || scheduler is null)
        {
            _timer = null;
            return;
        }
        _timer = scheduler.Schedule(delay, () =>
        {
            _timer = null;
            if (!ReferenceEquals(_pending, action))
            {
                return;
            }
            _pending = null;
            action();
        });
    }

    private void Cancel()
    {
        _timer?.Dispose();
        _timer = null;
        _pending = null;
        _remaining = TimeSpan.Zero;
    }

    private static TimeSpan Max(TimeSpan a, TimeSpan b) => a > b ? a : b;
}
