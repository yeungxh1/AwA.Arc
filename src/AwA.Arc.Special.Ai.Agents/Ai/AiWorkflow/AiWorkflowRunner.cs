using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace AwA.Arc.Special.Ai;

/// <summary>What <see cref="AiWorkflowRunner"/> needs from the workflow it runs.</summary>
internal interface IAiWorkflowRunHost
{
    /// <summary>The steps on screen (re-read at every step so steps added during a run are reached).</summary>
    IReadOnlyList<AiWorkflowStep> RunSteps { get; }

    /// <summary>The app's real step runner, or null to simulate.</summary>
    AiWorkflowStepRunner? StepRunner { get; }

    TimeSpan StepGap { get; }

    AiWorkflowLabels Labels { get; }

    /// <summary>The accent dot starts gliding down the connector into <paramref name="step"/>.</summary>
    void OnTravel(AiWorkflowStep step);

    /// <summary>A step's runtime state changed.</summary>
    void OnStepChanged(AiWorkflowStep step);

    /// <summary>A branch picked <paramref name="pathId"/>.</summary>
    void OnRouted(AiWorkflowStep branch, string pathId);

    /// <summary>The run started, stopped, passed, or failed.</summary>
    void OnRunChanged();

    void Announce(string text);

    /// <summary>The run passed or stopped on a failed step.</summary>
    void OnCompleted(
        AiWorkflowRunStatus status,
        TimeSpan duration,
        IReadOnlyDictionary<string, AiWorkflowOutput> outputs,
        string? failedStepId);
}

/// <summary>The runtime state of one step in a test run.</summary>
internal sealed class AiWorkflowStepState
{
    public AiWorkflowStepStatus Status { get; set; }
    public TimeSpan? Duration { get; set; }
    public AiWorkflowOutput? Output { get; set; }
    public string? Error { get; set; }
    public int Attempts { get; set; }
}

/// <summary>
/// Test-run state machine of <see cref="AiWorkflow"/> (1:1 port of <c>TKCode.Arc.AiWorkflowRunner</c>):
/// runs one step at a time, glides the connector dot (<see cref="TravelDuration"/> = 240 ms) after a
/// <see cref="Gap"/> (220 ms) pause, routes branches into one path while marking sibling paths <see cref="AiWorkflowStepStatus.Skipped"/>,
/// stops on failure until <see cref="Retry"/> resumes from that step, and supports cancellation on Stop or unmount.
/// </summary>
internal sealed class AiWorkflowRunner
{
    /// <summary>How long the dot takes down a connector (also the pause before a step starts when motion is reduced).</summary>
    public static readonly TimeSpan TravelDuration = TimeSpan.FromMilliseconds(240);

    /// <summary>The pause after a step finishes, while its output opens, before the dot moves on.</summary>
    public static readonly TimeSpan Gap = TimeSpan.FromMilliseconds(220);

    /// <summary>Default duration of a simulated step without an explicit duration.</summary>
    public static readonly TimeSpan DefaultDuration = TimeSpan.FromMilliseconds(600);

    private readonly IAiWorkflowRunHost _host;
    private readonly Dictionary<string, AiWorkflowStepState> _states = new(StringComparer.Ordinal);
    private readonly Dictionary<string, AiWorkflowOutput> _outputs = new(StringComparer.Ordinal);
    private CancellationTokenSource? _cts;
    private IDisposable? _pending;
    private int _generation;
    private TimeSpan _startedAt;
    private TimeSpan _stepStartedAt;

    public AiWorkflowRunner(IAiWorkflowRunHost host, IAgentPlanScheduler scheduler)
    {
        _host = host;
        Scheduler = scheduler;
    }

    public IAgentPlanScheduler Scheduler { get; set; }

    public bool IsRunning { get; private set; }
    public bool HasRun { get; private set; }
    public string? FailedStepId { get; private set; }
    public AiWorkflowRunStatus? LastStatus { get; private set; }
    public TimeSpan LastDuration { get; private set; }
    public bool WasStopped { get; private set; }
    public string? TravelingTo { get; private set; }
    public string? RoutePathId { get; private set; }
    public IReadOnlyDictionary<string, AiWorkflowOutput> Outputs => _outputs;

    public AiWorkflowStepState State(string id)
    {
        if (!_states.TryGetValue(id, out var state))
        {
            state = new AiWorkflowStepState();
            _states[id] = state;
        }
        return state;
    }

    public AiWorkflowStepState? Peek(string id) => _states.TryGetValue(id, out var s) ? s : null;

    public AiWorkflowStepStatus StatusOf(string id)
        => _states.TryGetValue(id, out var s) ? s.Status : AiWorkflowStepStatus.Idle;

    /// <summary>Seeds initial step statuses from caller-provided step records (e.g., pre-completed/failed snapshots).</summary>
    public void SeedFromSteps(IReadOnlyList<AiWorkflowStep> steps)
    {
        if (IsRunning || HasRun)
        {
            return;
        }
        foreach (var step in AiWorkflowFormat.All(steps))
        {
            if (step.Status == AiWorkflowStepStatus.Idle)
            {
                continue;
            }
            var st = State(step.Id);
            st.Status = step.Status;
            st.Duration = step.ResolveDuration();
            if (step.Status == AiWorkflowStepStatus.Done)
            {
                var outp = step.ResolveOutput();
                st.Output = outp;
                if (outp is not null)
                {
                    _outputs[step.Id] = outp;
                }
            }
            else if (step.Status == AiWorkflowStepStatus.Failed)
            {
                st.Error = step.Error ?? "Step failed";
                FailedStepId = step.Id;
                LastStatus = AiWorkflowRunStatus.Failed;
            }
        }
    }

    /// <summary>Starts a new run from the first step (cancelling any run in progress).</summary>
    public void Start()
    {
        var steps = _host.RunSteps;
        if (steps.Count == 0)
        {
            return;
        }
        Cancel();
        ResetStates();
        HasRun = true;
        IsRunning = true;
        WasStopped = false;
        LastStatus = null;
        FailedStepId = null;
        _startedAt = Scheduler.Now;
        _host.OnRunChanged();
        _host.Announce(_host.Labels.AnnounceStarted);
        Begin(steps[0], _generation);
    }

    /// <summary>Stops the run in progress: returns any running step to Idle and cancels the async runner.</summary>
    public void Stop()
    {
        if (!IsRunning)
        {
            return;
        }
        Cancel();
        IsRunning = false;
        WasStopped = true;
        foreach (var (id, state) in _states)
        {
            if (state.Status == AiWorkflowStepStatus.Running)
            {
                state.Status = AiWorkflowStepStatus.Idle;
                if (Find(id) is { } step)
                {
                    _host.OnStepChanged(step);
                }
            }
        }
        TravelingTo = null;
        _host.OnRunChanged();
        _host.Announce(_host.Labels.AnnounceStopped);
    }

    /// <summary>Runs the failed step again and resumes the flow from it.</summary>
    public void Retry()
    {
        if (IsRunning || FailedStepId is not { } id || Find(id) is not { } step)
        {
            return;
        }
        Cancel();
        IsRunning = true;
        LastStatus = null;
        FailedStepId = null;
        _host.OnRunChanged();
        Begin(step, _generation);
    }

    /// <summary>Forgets the last run (every step idle) and cancels one in progress without announcing.</summary>
    public void Reset()
    {
        Cancel();
        bool wasRunning = IsRunning;
        IsRunning = false;
        HasRun = false;
        WasStopped = false;
        LastStatus = null;
        FailedStepId = null;
        ResetStates();
        if (wasRunning)
        {
            _host.OnRunChanged();
        }
    }

    /// <summary>Drops cached runtime state for a removed step.</summary>
    public void Forget(string id)
    {
        _states.Remove(id);
        _outputs.Remove(id);
        if (string.Equals(FailedStepId, id, StringComparison.Ordinal))
        {
            FailedStepId = null;
        }
    }

    private void Cancel()
    {
        _generation++;
        _pending?.Dispose();
        _pending = null;
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
        TravelingTo = null;
    }

    private void ResetStates()
    {
        var changed = new List<string>(_states.Count);
        foreach (var (id, st) in _states)
        {
            if (st.Status != AiWorkflowStepStatus.Idle || st.Output is not null || st.Error is not null)
            {
                changed.Add(id);
            }
        }
        _states.Clear();
        _outputs.Clear();
        RoutePathId = null;
        for (int i = 0; i < changed.Count; i++)
        {
            if (Find(changed[i]) is { } step)
            {
                _host.OnStepChanged(step);
            }
        }
    }

    private AiWorkflowStep? Find(string id)
    {
        foreach (var step in AiWorkflowFormat.All(_host.RunSteps))
        {
            if (string.Equals(step.Id, id, StringComparison.Ordinal))
            {
                return step;
            }
        }
        return null;
    }

    private void Travel(AiWorkflowStep step, int generation)
    {
        TravelingTo = step.Id;
        _host.OnTravel(step);
        _pending = Scheduler.Schedule(TravelDuration, () =>
        {
            if (generation != _generation)
            {
                return;
            }
            TravelingTo = null;
            Begin(step, generation);
        });
    }

    private void Begin(AiWorkflowStep step, int generation)
    {
        var state = State(step.Id);
        state.Status = AiWorkflowStepStatus.Running;
        state.Error = null;
        state.Output = null;
        state.Duration = null;
        state.Attempts++;
        _stepStartedAt = Scheduler.Now;
        _host.OnStepChanged(step);

        if (_host.StepRunner is { } runner)
        {
            _cts = new CancellationTokenSource();
            var context = new AiWorkflowRunStepContext(
                _cts.Token,
                new Dictionary<string, AiWorkflowOutput>(_outputs, StringComparer.Ordinal),
                state.Attempts);
            _ = RunHostedAsync(runner, step, context, generation);
            return;
        }

        var duration = step.ResolveDuration() ?? DefaultDuration;
        _pending = Scheduler.Schedule(duration, () =>
        {
            if (generation != _generation)
            {
                return;
            }
            if (!string.IsNullOrEmpty(step.Error) && state.Attempts == 1)
            {
                Fail(step, step.Error!, duration);
            }
            else
            {
                Complete(step, step.ResolveOutput(), duration, generation);
            }
        });
    }

    private async Task RunHostedAsync(
        AiWorkflowStepRunner runner,
        AiWorkflowStep step,
        AiWorkflowRunStepContext context,
        int generation)
    {
        AiWorkflowOutput? output;
        try
        {
            output = await runner(step, context);
        }
        catch (OperationCanceledException) when (context.Cancellation.IsCancellationRequested)
        {
            return;
        }
        catch (Exception ex)
        {
            if (generation == _generation)
            {
                string message = string.IsNullOrEmpty(ex.Message) ? ex.GetType().Name : ex.Message;
                Fail(step, message, Scheduler.Now - _stepStartedAt);
            }
            return;
        }
        if (generation == _generation)
        {
            Complete(step, output, Scheduler.Now - _stepStartedAt, generation);
        }
    }

    private void Complete(AiWorkflowStep step, AiWorkflowOutput? output, TimeSpan duration, int generation)
    {
        _pending = null;
        var state = State(step.Id);
        state.Status = AiWorkflowStepStatus.Done;
        state.Duration = duration;
        state.Output = output;
        if (output is not null)
        {
            _outputs[step.Id] = output;
        }
        _host.OnStepChanged(step);

        var labels = _host.Labels;
        string? routeLabel = null;
        if (step.Kind == AiWorkflowStepKind.Branch && step.Paths.Count > 0)
        {
            string picked = output is AiWorkflowRouteOutput r && step.Paths.Any(p => string.Equals(p.Id, r.PathId, StringComparison.Ordinal))
                ? r.PathId
                : step.Paths[0].Id;
            RoutePathId = picked;
            for (int p = 0; p < step.Paths.Count; p++)
            {
                var path = step.Paths[p];
                if (string.Equals(path.Id, picked, StringComparison.Ordinal))
                {
                    routeLabel = path.Label;
                    continue;
                }
                foreach (var skipped in AiWorkflowFormat.All(path.Steps))
                {
                    State(skipped.Id).Status = AiWorkflowStepStatus.Skipped;
                    _host.OnStepChanged(skipped);
                }
            }
            _host.OnRouted(step, picked);
        }

        string? said = routeLabel is not null ? labels.Route(routeLabel) : output?.Summary;
        _host.Announce(labels.AnnounceStepDone(step.Title, duration, said));

        var next = AiWorkflowFormat.Next(_host.RunSteps, step, RoutePathId);
        if (next is null)
        {
            Finish();
            return;
        }

        _pending = Scheduler.Schedule(_host.StepGap, () =>
        {
            if (generation == _generation)
            {
                Travel(next, generation);
            }
        });
    }

    private void Fail(AiWorkflowStep step, string message, TimeSpan duration)
    {
        _pending = null;
        var state = State(step.Id);
        state.Status = AiWorkflowStepStatus.Failed;
        state.Error = message;
        state.Duration = duration;
        IsRunning = false;
        FailedStepId = step.Id;
        LastStatus = AiWorkflowRunStatus.Failed;
        LastDuration = Scheduler.Now - _startedAt;
        _host.OnStepChanged(step);
        _host.OnRunChanged();
        _host.Announce(_host.Labels.AnnounceStepFailed(step.Title, message));
        _host.OnCompleted(
            AiWorkflowRunStatus.Failed,
            LastDuration,
            new Dictionary<string, AiWorkflowOutput>(_outputs, StringComparer.Ordinal),
            step.Id);
    }

    private void Finish()
    {
        IsRunning = false;
        LastStatus = AiWorkflowRunStatus.Passed;
        LastDuration = Scheduler.Now - _startedAt;
        _host.OnRunChanged();
        var labels = _host.Labels;
        string said = labels.AnnouncePassed(LastDuration);
        _host.Announce(_host.StepRunner is null ? said + " " + labels.AnnounceSimulated : said);
        _host.OnCompleted(
            AiWorkflowRunStatus.Passed,
            LastDuration,
            new Dictionary<string, AiWorkflowOutput>(_outputs, StringComparer.Ordinal),
            null);
    }
}
