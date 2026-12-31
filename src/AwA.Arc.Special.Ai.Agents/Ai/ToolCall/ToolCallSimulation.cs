using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>How a scripted call ends in a <see cref="ToolCallSimulation"/> (1:1 with <c>TKCode.Arc.ToolCallSimulationOutcome</c>).</summary>
public enum ToolCallSimulationOutcome
{
    /// <summary>The call runs, then succeeds.</summary>
    Succeeds,

    /// <summary>The call runs, then fails; waits for <see cref="ToolCallSimulation.Retry"/>, then runs again and succeeds.</summary>
    FailsUntilRetried,

    /// <summary>The call appears waiting for approval; Allow runs it to success, Deny marks it denied and continues.</summary>
    NeedsApproval,
}

/// <summary>Where a <see cref="ToolCallSimulation"/> stands.</summary>
public enum ToolCallSimulationState
{
    /// <summary>Not started, or stopped.</summary>
    Idle,

    /// <summary>Calls are being appended and run.</summary>
    Working,

    /// <summary>A failed call waits for Retry.</summary>
    WaitingForRetry,

    /// <summary>A call waits for Approve or Deny.</summary>
    WaitingForApproval,

    /// <summary>Every scripted call has settled.</summary>
    Finished,
}

/// <summary>What just happened in a <see cref="ToolCallSimulation"/>.</summary>
public enum ToolCallSimulationPhase
{
    Started,
    CallAppended,
    CallSucceeded,
    CallFailed,
    WaitingForApproval,
    Retried,
    Allowed,
    Denied,
    Finished,
}

/// <summary>Event data for <see cref="ToolCallSimulation.Changed"/>.</summary>
public sealed class ToolCallSimulationEventArgs : EventArgs
{
    public ToolCallSimulationEventArgs(ToolCallSimulationPhase phase, ToolCallItem? item)
    {
        Phase = phase;
        Item = item;
    }

    /// <summary>What happened.</summary>
    public ToolCallSimulationPhase Phase { get; }

    /// <summary>The call it happened to; null for Started and Finished.</summary>
    public ToolCallItem? Item { get; }
}

/// <summary>One scripted call of a <see cref="ToolCallSimulation"/>.</summary>
public sealed class ToolCallSimulationStep
{
    public ToolCallSimulationStep(ToolCallItem call, ToolCallSimulationOutcome outcome = ToolCallSimulationOutcome.Succeeds)
    {
        Call = call ?? throw new ArgumentNullException(nameof(call));
        Outcome = outcome;
    }

    /// <summary>Template item cloned on each replay.</summary>
    public ToolCallItem Call { get; }

    /// <summary>Scripted outcome.</summary>
    public ToolCallSimulationOutcome Outcome { get; }

    /// <summary>Delay before appending this call (225 ms default, matching TKCode.Arc).</summary>
    public TimeSpan Delay { get; init; } = TimeSpan.FromMilliseconds(225);

    /// <summary>How long the call runs before settling/failing; null uses Call.EffectiveDuration or 1s.</summary>
    public TimeSpan? RunFor { get; init; }

    /// <summary>How long a retried call runs before succeeding (700 ms default).</summary>
    public TimeSpan RetryRunFor { get; init; } = TimeSpan.FromMilliseconds(700);

    internal TimeSpan RunTime => RunFor ?? Call.EffectiveDuration ?? TimeSpan.FromSeconds(1);
}

/// <summary>Deterministic one-shot timer abstraction for <see cref="ToolCallSimulation"/> and <see cref="ToolCallGroup"/>.</summary>
internal interface IToolCallScheduler
{
    IDisposable Schedule(TimeSpan delay, Action callback);
}

/// <summary><see cref="UIClock"/>-backed scheduler (zero background threads, runs directly on the UI frame clock).</summary>
internal sealed class ToolCallUiClockScheduler : IToolCallScheduler
{
    private readonly Func<UIClock?> _clockProvider;

    public ToolCallUiClockScheduler(Func<UIClock?> clockProvider)
    {
        _clockProvider = clockProvider;
    }

    public IDisposable Schedule(TimeSpan delay, Action callback)
    {
        var clock = _clockProvider();
        if (clock is null)
        {
            return NullDisposable.Instance;
        }
        var clamped = delay < TimeSpan.Zero ? TimeSpan.Zero : delay;
        return clock.Schedule(clamped, callback);
    }

    private sealed class NullDisposable : IDisposable
    {
        public static readonly NullDisposable Instance = new();
        public void Dispose() { }
    }
}

/// <summary>Deterministic manual clock for unit/fidelity tests (zero real-time sleeps).</summary>
internal sealed class ToolCallManualScheduler : IToolCallScheduler
{
    private sealed class Entry : IDisposable
    {
        public required TimeSpan DueAt;
        public required long Order;
        public required Action Callback;
        public bool Cancelled;
        public void Dispose() => Cancelled = true;
    }

    private readonly List<Entry> _entries = new();
    private long _nextOrder;

    public TimeSpan Now { get; private set; }

    public int PendingCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < _entries.Count; i++)
            {
                if (!_entries[i].Cancelled) count++;
            }
            return count;
        }
    }

    public IDisposable Schedule(TimeSpan delay, Action callback)
    {
        var clamped = delay < TimeSpan.Zero ? TimeSpan.Zero : delay;
        var entry = new Entry
        {
            DueAt = Now + clamped,
            Order = ++_nextOrder,
            Callback = callback,
        };
        _entries.Add(entry);
        return entry;
    }

    public void Advance(TimeSpan delta)
    {
        if (delta < TimeSpan.Zero) return;
        var target = Now + delta;
        while (true)
        {
            Entry? next = null;
            int nextIndex = -1;
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                if (e.Cancelled) continue;
                if (e.DueAt <= target && (next is null || e.DueAt < next.DueAt || (e.DueAt == next.DueAt && e.Order < next.Order)))
                {
                    next = e;
                    nextIndex = i;
                }
            }
            if (next is null) break;
            _entries.RemoveAt(nextIndex);
            if (next.Cancelled) continue;
            Now = next.DueAt;
            next.Callback();
        }
        Now = target;
    }

    public bool RunNext()
    {
        Entry? next = null;
        int nextIndex = -1;
        for (int i = 0; i < _entries.Count; i++)
        {
            var e = _entries[i];
            if (e.Cancelled) continue;
            if (next is null || e.DueAt < next.DueAt || (e.DueAt == next.DueAt && e.Order < next.Order))
            {
                next = e;
                nextIndex = i;
            }
        }
        if (next is null) return false;
        _entries.RemoveAt(nextIndex);
        Now = next.DueAt;
        next.Callback();
        return true;
    }
}

/// <summary>
/// Scripted agent turn replay engine (1:1 port of <c>TKCode.Arc.ToolCallSimulation</c>):
/// appends calls on exact measured delays, runs each call to success/failure/approval, waits for
/// <see cref="Retry"/> / <see cref="Approve"/> / <see cref="Deny"/>, and exposes live <see cref="Items"/>,
/// <see cref="State"/>, and <see cref="IsWorking"/>.
/// </summary>
public sealed class ToolCallSimulation : IDisposable
{
    private readonly List<ToolCallItem> _items = new(8);
    private List<ToolCallSimulationStep> _script;
    private IToolCallScheduler? _scheduler;
    private IDisposable? _timer;
    private bool _drainingImmediate;
    private Action? _immediate;
    private int _generation;
    private int _next;
    private string? _waitingId;
    private ToolCallSimulationStep? _waitingStep;

    /// <summary>Creates an empty simulation.</summary>
    public ToolCallSimulation() : this([])
    {
    }

    /// <summary>Creates a simulation playing <paramref name="script"/>.</summary>
    public ToolCallSimulation(IEnumerable<ToolCallSimulationStep>? script)
    {
        _script = script is not null ? new List<ToolCallSimulationStep>(script) : new List<ToolCallSimulationStep>();
    }

    internal ToolCallSimulation(IEnumerable<ToolCallSimulationStep>? script, IToolCallScheduler scheduler)
        : this(script)
    {
        _scheduler = scheduler;
    }

    /// <summary>Live calls of the current run in order.</summary>
    public IReadOnlyList<ToolCallItem> Items => _items;

    /// <summary>Scripted steps played in order. Replacing while active restarts from the top.</summary>
    public IReadOnlyList<ToolCallSimulationStep> Script
    {
        get => _script;
        set
        {
            _script = value is not null ? new List<ToolCallSimulationStep>(value) : new List<ToolCallSimulationStep>();
            if (State != ToolCallSimulationState.Idle)
            {
                Start();
            }
        }
    }

    /// <summary>Current playback state.</summary>
    public ToolCallSimulationState State { get; private set; } = ToolCallSimulationState.Idle;

    /// <summary>True while appending or running calls (including the 225 ms gap between calls).</summary>
    public bool IsWorking { get; private set; }

    /// <summary>Whether any call was denied during this run.</summary>
    public bool WasDenied { get; private set; }

    /// <summary>The call currently waiting for Retry or Approve/Deny, if any.</summary>
    public ToolCallItem? WaitingCall => FindById(_waitingId);

    /// <summary>Raised at every beat of the run (Started, CallAppended, CallSucceeded, CallFailed, WaitingForApproval, Retried, Allowed, Denied, Finished).</summary>
    public event EventHandler<ToolCallSimulationEventArgs>? Changed;

    /// <summary>Raised whenever <see cref="Items"/>, <see cref="State"/>, or <see cref="IsWorking"/> mutates.</summary>
    internal event Action? SnapshotChanged;

    internal void AttachScheduler(IToolCallScheduler scheduler)
    {
        _scheduler = scheduler;
    }

    /// <summary>Starts or restarts playback from the top.</summary>
    public void Start()
    {
        Cancel();
        _items.Clear();
        _next = 0;
        _waitingId = null;
        _waitingStep = null;
        WasDenied = false;
        State = ToolCallSimulationState.Working;
        IsWorking = true;
        NotifySnapshot();
        Raise(ToolCallSimulationPhase.Started, null);
        ScheduleNext();
    }

    /// <summary>Stops the clock; calls already appended remain visible.</summary>
    public void Stop()
    {
        Cancel();
        _waitingId = null;
        _waitingStep = null;
        State = ToolCallSimulationState.Idle;
        IsWorking = false;
        NotifySnapshot();
    }

    /// <summary>Retries the failed call the run waits on; returns false if <paramref name="item"/> is not that call.</summary>
    public bool Retry(ToolCallItem item)
    {
        if (State != ToolCallSimulationState.WaitingForRetry || _waitingStep is not { } step || !MatchesWaiting(item))
        {
            return false;
        }
        var stepRef = step;
        string id = _waitingId!;
        Resume();
        var updated = UpdateStatus(id, ToolCallStatus.Running);
        NotifySnapshot();
        Raise(ToolCallSimulationPhase.Retried, updated);
        After(stepRef.RetryRunFor, () => Succeed(id));
        return true;
    }

    /// <summary>Allows the waiting call: runs it to success. Returns false if <paramref name="item"/> is not waiting.</summary>
    public bool Approve(ToolCallItem item)
    {
        if (State != ToolCallSimulationState.WaitingForApproval || _waitingStep is not { } step || !MatchesWaiting(item))
        {
            return false;
        }
        var stepRef = step;
        string id = _waitingId!;
        Resume();
        var updated = UpdateStatus(id, ToolCallStatus.Running);
        NotifySnapshot();
        Raise(ToolCallSimulationPhase.Allowed, updated);
        After(stepRef.RunTime, () => Succeed(id));
        return true;
    }

    /// <summary>Denies the waiting call and continues the run. Returns false if <paramref name="item"/> is not waiting.</summary>
    public bool Deny(ToolCallItem item)
    {
        if (State != ToolCallSimulationState.WaitingForApproval || !MatchesWaiting(item))
        {
            return false;
        }
        string id = _waitingId!;
        Resume();
        WasDenied = true;
        var updated = UpdateStatus(id, ToolCallStatus.Denied);
        NotifySnapshot();
        Raise(ToolCallSimulationPhase.Denied, updated);
        ScheduleNext();
        return true;
    }

    /// <summary>Stops timers and releases resources.</summary>
    public void Dispose() => Stop();

    /// <summary>
    /// Builds a rich 4-step showcase simulation demonstrating all output types (List, Table, JSON, Text),
    /// failure-with-Retry, and Approval gate with Allow/Deny.
    /// </summary>
    public static ToolCallSimulation CreateDefault() => new(CreateDefaultScript());

    internal bool IsReleaseReview { get; private init; }

    /// <summary>Release review with a recoverable migration timeout and an entirely simulated Slack approval.</summary>
    public static ToolCallSimulation CreateRelease()
    {
        var issues = new ToolCallItem("issues", "GitHub", "Searched web issues", ToolCallStatus.Success,
            [new("repo", "arc-ui/web"), new("query", "is:open label:release-blocker milestone:2.8"), new("sort", "updated")],
            DurationMs: 1200)
        {
            ToolMark = AiMarks.GitHub,
            RunningTitle = "Searching web issues",
            StructuredOutput = new ToolCallListOutput(
            [
                new("#1284", "Checkout button stays disabled after a coupon is removed", "checkout"),
                new("#1291", "Webhook retry posts a second charge after a 504", "billing"),
                new("#1302", "Session is lost after SSO sign in on iPad", "auth"),
                new("#1306", "Release notes page returns 404 on docs preview", "docs"),
            ]),
        };
        var project = new ToolCallItem("project", "Linear", "Read Web 2.8 project", ToolCallStatus.Success,
            [new("project", "Web 2.8 release"), new("team", "WEB"), new("include", "issues, milestones")],
            Summary: "2 blocked", DurationMs: 760)
        {
            ToolMark = AiMarks.Linear,
            RunningTitle = "Reading Web 2.8 project",
            StructuredOutput = ToolCallJsonOutput.Parse("""
                {
                  "project": "Web 2.8 release", "lead": "Maya Chen", "target": "2026-10-23",
                  "progress": 0.86, "health": "at risk",
                  "milestones": [
                    { "name": "Code freeze", "date": "2026-10-20", "done": true },
                    { "name": "Release candidate", "date": "2026-10-22", "done": false }
                  ],
                  "blocked": [
                    { "id": "WEB-412", "title": "Ship the coupon fix to checkout", "assignee": "Daniel Okafor", "blockedBy": "arc-ui/web#1284" },
                    { "id": "WEB-418", "title": "Run migration 0047 on production", "assignee": "Priya Raman", "blockedBy": null }
                  ],
                  "openIssues": 7, "doneIssues": 43
                }
                """),
        };
        var query = new ToolCallItem("migrations", "PostgreSQL", "Checked migrations", ToolCallStatus.Error,
            [new("database", "app_production"), new("sql", "select version, name, applied_at from schema_migrations where applied_at is null order by version")],
            Message: "Connection to app_production timed out after 5s", DurationMs: 420)
        {
            ToolMark = AiMarks.Postgres,
            RunningTitle = "Checking migrations",
            ErrorTitle = "Migration query failed",
            StructuredOutput = new ToolCallTableOutput(
                ["version", "name", "applied_at"],
                [["0047", "add_coupon_redemptions_index", null], ["0048", "backfill_invoice_currency", null]]),
        };
        var post = new ToolCallItem("post", "Slack", "Posted to #release", ToolCallStatus.Approval,
            [new("channel", "#release"), new("message", "Checkout bug #1284 and migration 0047 are blocking 2.8.")],
            Summary: "1 message", Message: "Sends as Arc agent to 48 people in #release", DurationMs: 610)
        {
            ToolMark = AiMarks.Slack,
            RunningTitle = "Posting to #release",
            ApprovalTitle = "Post to #release",
            StructuredOutput = new ToolCallTextOutput("Simulated a post to #release."),
        };

        // Open at the decision point. Only the retry and approval run in real time.
        return new ToolCallSimulation(
        [
            new(issues) { Delay = TimeSpan.Zero, RunFor = TimeSpan.Zero },
            new(project) { Delay = TimeSpan.Zero, RunFor = TimeSpan.Zero },
            new(query, ToolCallSimulationOutcome.FailsUntilRetried)
            {
                Delay = TimeSpan.Zero, RunFor = TimeSpan.Zero, RetryRunFor = TimeSpan.FromMilliseconds(420),
            },
            new(post, ToolCallSimulationOutcome.NeedsApproval) { RunFor = TimeSpan.FromMilliseconds(610) },
        ]) { IsReleaseReview = true };
    }

    internal static ToolCallSimulation CreateDefault(IToolCallScheduler scheduler) => new(CreateDefaultScript(), scheduler);

    public static IReadOnlyList<ToolCallSimulationStep> CreateDefaultScript()
    {
        var searchCall = new ToolCallItem(
            "sim-search",
            "Search",
            "Searched tickets in finance/close",
            ToolCallStatus.Success,
            [
                new("project", "finance/close"),
                new("status", "open"),
                new("period", "2026-10"),
            ],
            Summary: null,
            Message: null,
            Output: null,
            DurationMs: 640)
        {
            ToolMark = ArcIcons.Search,
            RunningTitle = "Searching tickets in finance/close",
            StructuredOutput = new ToolCallListOutput(
            [
                new("#482", "Reconcile EMEA VAT accrual delta", "ready"),
                new("#487", "Verify Stripe payout batch #1194", "ready"),
                new("#491", "Confirm AWS reserved instance amortization", "ready"),
                new("#495", "Attach Q3 audit sign-off memo", "review"),
                new("#498", "Cross-check payroll FX conversion", "ready"),
                new("#502", "Archive superseded draft ledger", "low"),
                new("#507", "Validate deferred revenue schedule", "ready"),
            ]),
        };

        var sqlCall = new ToolCallItem(
            "sim-db",
            "Postgres",
            "Queried ledger_deltas for 2026-10",
            ToolCallStatus.Success,
            [
                new("database", "prod_finance_ro"),
                new("query", "SELECT account, booked_usd, settled_usd, delta_usd FROM ledger_deltas WHERE period = '2026-10'"),
            ],
            Summary: null,
            Message: null,
            Output: null,
            DurationMs: 820)
        {
            ToolMark = ArcIcons.Database,
            RunningTitle = "Querying ledger_deltas for 2026-10",
            StructuredOutput = new ToolCallTableOutput(
                ["account", "booked_usd", "settled_usd", "delta_usd"],
                [
                    ["4010-rev", "184,220.00", "184,220.00", "0.00"],
                    ["4020-usage", "42,910.50", "42,910.50", "0.00"],
                    ["5100-cloud", "19,405.12", "19,405.12", "0.00"],
                    ["5200-fx", "3,120.00", "3,120.00", "0.00"],
                    ["6100-vat", "11,840.25", "11,840.25", "0.00"],
                    ["6400-misc", "480.00", "480.00", "0.00"],
                ]),
        };

        var logCall = new ToolCallItem(
            "sim-logs",
            "Export",
            "Fetched close export job snapshot",
            ToolCallStatus.Success,
            [
                new("job_id", "exp_2026_10_final"),
                new("include_checksums", "true"),
            ],
            Summary: null,
            Message: "Upstream export worker timed out after 5s (504 Gateway Timeout).",
            Output: null,
            DurationMs: 510)
        {
            ToolMark = ArcIcons.Terminal,
            RunningTitle = "Fetching close export job snapshot",
            ErrorTitle = "Could not read the export job snapshot",
            StructuredOutput = ToolCallJsonOutput.Parse("""
                {
                  "job_id": "exp_2026_10_final",
                  "status": "verified",
                  "reconciled": true,
                  "items_checked": 4,
                  "delta_usd": 0,
                  "currency": "USD",
                  "signed_by": "close-bot",
                  "artifacts": {
                    "csv": "s3://finance-close/2026-10/summary.csv",
                    "pdf": "s3://finance-close/2026-10/close-pack.pdf"
                  },
                  "checksum_sha256": "9f86d081884c7d659a2feaa0c55ad015",
                  "verified_at": "2026-10-31T21:14:09Z",
                  "warnings": null
                }
                """),
        };

        var postCall = new ToolCallItem(
            "sim-slack",
            "Slack",
            "Posted monthly close summary to #finance-ops",
            ToolCallStatus.Approval,
            [
                new("channel", "#finance-ops"),
                new("period", "2026-10"),
                new("include_deltas", "true"),
            ],
            Summary: "1 message",
            Message: "This tool will post a message visible to 18 workspace members.",
            Output: null,
            DurationMs: 420)
        {
            ToolMark = ArcIcons.Send,
            RunningTitle = "Posting monthly close summary to #finance-ops",
            ApprovalTitle = "Post monthly close summary to #finance-ops",
            StructuredOutput = new ToolCallTextOutput(
                "Posted to #finance-ops (ts: 1761945249.004100):\nMonthly close 2026-10 verified — 4 items reconciled, $0.00 delta."),
        };

        return
        [
            new(searchCall, ToolCallSimulationOutcome.Succeeds) { Delay = TimeSpan.FromMilliseconds(225), RunFor = TimeSpan.FromMilliseconds(640) },
            new(sqlCall, ToolCallSimulationOutcome.Succeeds) { Delay = TimeSpan.FromMilliseconds(225), RunFor = TimeSpan.FromMilliseconds(820) },
            new(logCall, ToolCallSimulationOutcome.FailsUntilRetried) { Delay = TimeSpan.FromMilliseconds(225), RunFor = TimeSpan.FromMilliseconds(510), RetryRunFor = TimeSpan.FromMilliseconds(700) },
            new(postCall, ToolCallSimulationOutcome.NeedsApproval) { Delay = TimeSpan.FromMilliseconds(225), RunFor = TimeSpan.FromMilliseconds(420) },
        ];
    }

    private bool MatchesWaiting(ToolCallItem item)
        => _waitingId is not null && string.Equals(item.Id, _waitingId, StringComparison.Ordinal);

    private ToolCallItem? FindById(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < _items.Count; i++)
        {
            if (string.Equals(_items[i].Id, id, StringComparison.Ordinal))
            {
                return _items[i];
            }
        }
        return null;
    }

    private ToolCallItem? UpdateStatus(string id, ToolCallStatus status)
    {
        for (int i = 0; i < _items.Count; i++)
        {
            if (string.Equals(_items[i].Id, id, StringComparison.Ordinal))
            {
                var next = _items[i] with { Status = status };
                _items[i] = next;
                return next;
            }
        }
        return null;
    }

    private void Resume()
    {
        _waitingId = null;
        _waitingStep = null;
        State = ToolCallSimulationState.Working;
        IsWorking = true;
    }

    private void ScheduleNext()
    {
        if (_next >= _script.Count)
        {
            State = ToolCallSimulationState.Finished;
            IsWorking = false;
            NotifySnapshot();
            Raise(ToolCallSimulationPhase.Finished, null);
            return;
        }
        var step = _script[_next++];
        After(step.Delay, () => Append(step));
    }

    private void Append(ToolCallSimulationStep step)
    {
        if (step.Outcome == ToolCallSimulationOutcome.NeedsApproval)
        {
            var item = step.Call.CopyForSimulation(this, ToolCallStatus.Approval);
            _items.Add(item);
            Wait(item.Id, step, ToolCallSimulationState.WaitingForApproval);
            NotifySnapshot();
            Raise(ToolCallSimulationPhase.CallAppended, item);
            Raise(ToolCallSimulationPhase.WaitingForApproval, item);
            return;
        }

        var running = step.Call.CopyForSimulation(this, ToolCallStatus.Running);
        _items.Add(running);
        NotifySnapshot();
        Raise(ToolCallSimulationPhase.CallAppended, running);

        string id = running.Id;
        if (step.Outcome == ToolCallSimulationOutcome.FailsUntilRetried)
        {
            After(step.RunTime, () =>
            {
                var failed = UpdateStatus(id, ToolCallStatus.Error);
                Wait(id, step, ToolCallSimulationState.WaitingForRetry);
                NotifySnapshot();
                Raise(ToolCallSimulationPhase.CallFailed, failed);
            });
            return;
        }

        After(step.RunTime, () => Succeed(id));
    }

    private void Wait(string id, ToolCallSimulationStep step, ToolCallSimulationState state)
    {
        _waitingId = id;
        _waitingStep = step;
        State = state;
        IsWorking = false;
    }

    private void Succeed(string id)
    {
        var done = UpdateStatus(id, ToolCallStatus.Success);
        NotifySnapshot();
        Raise(ToolCallSimulationPhase.CallSucceeded, done);
        ScheduleNext();
    }

    private void After(TimeSpan delay, Action action)
    {
        Cancel();
        if (_scheduler is null)
        {
            return;
        }
        // A zero-length step describes an already known result. Publish it before
        // the first paint. Drain iteratively so long scripts never recurse.
        if (delay == TimeSpan.Zero && _scheduler is ToolCallUiClockScheduler)
        {
            _immediate = action;
            if (_drainingImmediate) return;
            _drainingImmediate = true;
            try
            {
                while (_immediate is { } next)
                {
                    _immediate = null;
                    next();
                }
            }
            finally
            {
                _drainingImmediate = false;
                _immediate = null;
            }
            return;
        }
        int generation = _generation;
        _timer = _scheduler.Schedule(delay, () =>
        {
            if (generation == _generation)
            {
                _timer = null;
                action();
            }
        });
    }

    private void Cancel()
    {
        _generation++;
        _immediate = null;
        _timer?.Dispose();
        _timer = null;
    }

    private void NotifySnapshot() => SnapshotChanged?.Invoke();

    private void Raise(ToolCallSimulationPhase phase, ToolCallItem? item)
        => Changed?.Invoke(this, new ToolCallSimulationEventArgs(phase, item));
}
