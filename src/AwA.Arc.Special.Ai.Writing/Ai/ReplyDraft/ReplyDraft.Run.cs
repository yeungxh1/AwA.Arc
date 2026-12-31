using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AwA.Arc.Special.Ai;

public sealed partial class ReplyDraft
{
    private readonly StringBuilder _buffer = new();
    private CancellationTokenSource? _runCts;
    private int _runId;
    private bool _started;
    private ReplyDraftMode _lastMode;
    private string? _failure;
    private string? _readyFailure;
    private bool _failedWithDraft;
    private bool _simulateTimeout;
    private string _rewritePreviousText = string.Empty;

    // Deterministic UIClock-driven stream state (used for built-in default / DraftBuilder / ReplyDraftSimulation)
    private bool _clockStreamActive;
    private ReplyDraftRequest? _clockStreamRequest;
    private IReadOnlyList<string>? _clockStreamChunks;
    private int _clockStreamChunkIndex;
    private double _clockStreamDelayRemaining;
    private double _clockStreamChunkAccum;
    private bool _clockStreamWaitReading;

    /// <summary>True while a draft or rewrite request runs.</summary>
    public bool IsRunning => _status is ReplyDraftStatus.Drafting or ReplyDraftStatus.Rewriting;

    /// <summary>How many draft/rewrite requests the card has made.</summary>
    internal int RequestCount { get; private set; }

    /// <summary>The last request made, for tests.</summary>
    internal ReplyDraftRequest? LastRequest { get; private set; }

    /// <summary>The last polite screen-reader announcement.</summary>
    internal string LastAnnouncement => _lastAnnouncement;

    /// <summary>All announcements emitted during this instance's lifetime.</summary>
    internal IReadOnlyList<string> Announcements => _announcements;

    /// <summary>
    /// Writes the first draft now (what Draft reply and auto start do). Does nothing once a draft exists;
    /// use <see cref="Regenerate"/> for a new one.
    /// </summary>
    public void StartDraft()
    {
        if (_started)
        {
            return;
        }
        Begin(ReplyDraftMode.Draft, hold: false);
    }

    /// <summary>
    /// Writes a fresh draft for the current quick reply, tone, and length; the draft box holds its height until done.
    /// </summary>
    public void Regenerate()
    {
        if (_status == ReplyDraftStatus.Inserting)
        {
            return;
        }
        Begin(ReplyDraftMode.Draft, hold: true);
    }

    /// <summary>
    /// Inserts the finished draft, with the reader's edits: invokes <see cref="OnInsertRequested"/> and
    /// <see cref="OnInsert"/>, then awaits <see cref="InsertHandler"/> while status shows Inserting.
    /// Without a handler (or Handled=true) it is simulated and announces so. Does nothing unless a draft is ready.
    /// </summary>
    public async Task Insert()
    {
        if (_status != ReplyDraftStatus.Ready || _failedWithDraft || string.IsNullOrWhiteSpace(_draft))
        {
            return;
        }

        string text = _draft;
        var args = new ReplyDraftEventArgs(text, _tone, _length, EffectiveSuggestion, _lastMode);
        OnInsertRequested?.Invoke(args);
        OnInsert?.Invoke(text);
        _readyFailure = null;

        if (InsertHandler is { } handler)
        {
            SetStatus(ReplyDraftStatus.Inserting);
            try
            {
                await handler(args).ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                _readyFailure = EffectiveLabels.InsertFailed;
                SetStatus(ReplyDraftStatus.Ready);
                Announce(string.IsNullOrWhiteSpace(ex.Message) ? EffectiveLabels.InsertFailed : ex.Message.Trim(), simulated: false);
                return;
            }

            if (_status == ReplyDraftStatus.Inserting)
            {
                SetStatus(ReplyDraftStatus.Inserted);
                Announce(EffectiveLabels.InsertedAnnouncement, simulated: false);
                ScheduleTour();
            }
            return;
        }

        SetStatus(ReplyDraftStatus.Inserted);
        Announce(EffectiveLabels.InsertedAnnouncement, simulated: !args.Handled && OnInsert is null);
        ScheduleTour();
    }

    /// <summary>Copies the current draft text and triggers the Copy → Check spring morph.</summary>
    public void CopyDraft()
    {
        if (string.IsNullOrWhiteSpace(_draft))
        {
            return;
        }
        _copyEngine.TriggerCopied(EffectiveMotionLevel);
        InvalidateSurface(_copySurfaceRef);
        if (Root?.Input.Clipboard is { } clipboard) _ = clipboard.SetTextAsync(_draft);
        OnCopy?.Invoke(_draft);
        UpdateClock();
    }

    /// <summary>Restarts what a tone or length change asks for: a rewrite of a finished draft, or a restart of a running one.</summary>
    private void OnStyleChanged()
    {
        switch (_status)
        {
            case ReplyDraftStatus.Drafting:
            case ReplyDraftStatus.Failed:
                Begin(ReplyDraftMode.Draft, hold: true);
                break;
            case ReplyDraftStatus.Rewriting:
            case ReplyDraftStatus.Ready:
            case ReplyDraftStatus.Inserted:
                Begin(ReplyDraftMode.Rewrite, hold: false);
                break;
        }
    }

    /// <summary>Drops any draft and request and returns to the initial state.</summary>
    private void Reset()
    {
        CancelRun();
        StopTourTimer();
        _started = false;
        _failure = null;
        _readyFailure = null;
        _draft = string.Empty;
        _streamEngine.Hide();
        _copyEngine.Reset();
        SetStatus(ReplyDraftStatus.Idle);
        if (IsMounted)
        {
            SyncDraftVisuals();
            UpdateClock();
        }
    }

    private void CancelRun()
    {
        _runId++;
        _clockStreamActive = false;
        _clockStreamRequest = null;
        _clockStreamChunks = null;
        _clockStreamChunkIndex = 0;
        _clockStreamDelayRemaining = 0.0;
        _clockStreamChunkAccum = 0.0;
        _clockStreamWaitReading = false;

        if (_runCts is not null)
        {
            try
            {
                _runCts.Cancel();
            }
            catch (ObjectDisposedException)
            {
                // Already disposed by completing async run.
            }
            _runCts = null;
        }
    }

    /// <summary>Starts a draft or rewrite request. A rewrite needs a finished draft; otherwise it becomes a fresh draft.</summary>
    internal void Begin(ReplyDraftMode mode, bool hold)
    {
        if (!CanDraft)
        {
            return;
        }

        string? previous = string.IsNullOrWhiteSpace(_draft) ? null : _draft;
        if (mode == ReplyDraftMode.Rewrite && previous is null)
        {
            mode = ReplyDraftMode.Draft;
        }

        CancelRun();
        StopTourTimer();
        _failedWithDraft = false;
        _simulateTimeout = PlayingSimulation?.FailNextRequest == true;
        if (_simulateTimeout && previous is not null) mode = ReplyDraftMode.Rewrite;
        _started = true;
        _failure = null;
        _readyFailure = null;
        _lastMode = mode;
        _buffer.Clear();

        var cts = new CancellationTokenSource();
        _runCts = cts;
        int id = _runId;
        var labels = EffectiveLabels;
        var message = DisplayedMessage;
        var motion = EffectiveMotionLevel;

        if (mode == ReplyDraftMode.Draft)
        {
            _draft = string.Empty;
            _editorHost?.CommitDraft(string.Empty, readOnly: true);
            string reading = labels.Reading(ReplyDraftStreams.FirstName(message.FromName));
            _streamEngine.SetReading(reading, holdHeight: hold);
            SetStatus(ReplyDraftStatus.Drafting);
            Announce(labels.DraftingAnnouncement(DisplayedModel.Name), EffectiveSimulated);
        }
        else
        {
            _rewritePreviousText = previous ?? string.Empty;
            _editorHost?.CommitDraft(_rewritePreviousText, readOnly: true);
            SetStatus(ReplyDraftStatus.Rewriting);
            Announce(labels.RewritingAnnouncement(labels.ToneName(_tone), labels.LengthName(_length)), EffectiveSimulated);
        }

        RequestCount++;
        var request = new ReplyDraftRequest(message, _tone, _length, EffectiveSuggestion, mode, previous, cts.Token);
        LastRequest = request;

        // If an external async Generator is supplied (and no Simulation is active), run it asynchronously.
        if (PlayingSimulation is null && Generator is not null)
        {
            GeneratorCompletion = RunAsyncGenerator(id, cts, request);
            SyncDraftVisuals();
            UpdateClock();
            return;
        }

        // Otherwise drive deterministic chunked streaming on our single UIClock loop (zero background threads).
        string targetText = ResolveBuiltInReply(request);
        if (motion != ArcMotionLevel.Full && SimulateTimeout(request)) return;
        if (motion != ArcMotionLevel.Full)
        {
            // Reduced / Off motion: deliver whole text cleanly with no streaming shimmer.
            _buffer.Append(targetText);
            Finish(request);
            return;
        }

        _clockStreamActive = true;
        _clockStreamRequest = request;
        _clockStreamChunks = ReplyDraftStreams.Split(targetText);
        _clockStreamChunkIndex = 0;
        _clockStreamDelayRemaining = mode == ReplyDraftMode.Rewrite
            ? SimulatedRewriteDelaySeconds
            : SimulatedReadDelaySeconds;
        _clockStreamChunkAccum = 0.0;
        _clockStreamWaitReading = true;

        SyncDraftVisuals();
        UpdateClock();
    }

    private string ResolveBuiltInReply(ReplyDraftRequest request)
    {
        if (PlayingSimulation is { } sim)
        {
            string simReply = sim.Reply(request);
            if (!string.IsNullOrEmpty(simReply)) return simReply;
        }

        string intentId = request.Suggestion?.Id ?? "confirm";
        if (DraftBuilder is not null)
        {
            return DraftBuilder(intentId, request.Tone, request.Length);
        }

        return ReplyDraftSimulation.ComposeDefaultReply(intentId, request.Tone, request.Length, request.Message);
    }

    private void StepClockStream(double dt)
    {
        if (!_clockStreamActive || _clockStreamRequest is not { } request)
        {
            return;
        }

        var motion = EffectiveMotionLevel;
        if (motion != ArcMotionLevel.Full)
        {
            // Motion switched to Reduced/Off mid-stream: flush remaining chunks immediately.
            FlushClockStream(request);
            return;
        }

        if (_clockStreamWaitReading)
        {
            _clockStreamDelayRemaining -= dt;
            if (_clockStreamDelayRemaining > 0.0)
            {
                return;
            }
            _clockStreamWaitReading = false;
            if (SimulateTimeout(request)) return;
            if (request.Mode == ReplyDraftMode.Rewrite)
            {
                FlushClockStream(request);
                return;
            }
            // Start streaming chunks immediately upon finishing reading delay
            EmitNextClockChunk(request);
            return;
        }

        _clockStreamChunkAccum += dt;
        while (_clockStreamActive && _clockStreamChunkAccum >= ReplyDraftToken.ChunkIntervalSeconds)
        {
            _clockStreamChunkAccum -= ReplyDraftToken.ChunkIntervalSeconds;
            EmitNextClockChunk(request);
        }
    }

    private void EmitNextClockChunk(ReplyDraftRequest request)
    {
        if (_clockStreamChunks is null || _clockStreamChunkIndex >= _clockStreamChunks.Count)
        {
            _clockStreamActive = false;
            _clockStreamRequest = null;
            _clockStreamChunks = null;
            Finish(request);
            return;
        }

        string chunk = _clockStreamChunks[_clockStreamChunkIndex++];
        Receive(request, chunk);

        if (_clockStreamChunkIndex >= _clockStreamChunks.Count)
        {
            _clockStreamActive = false;
            _clockStreamRequest = null;
            _clockStreamChunks = null;
            Finish(request);
        }
    }

    private void FlushClockStream(ReplyDraftRequest request)
    {
        if (_clockStreamChunks is not null)
        {
            while (_clockStreamChunkIndex < _clockStreamChunks.Count)
            {
                _buffer.Append(_clockStreamChunks[_clockStreamChunkIndex++]);
            }
        }
        _clockStreamActive = false;
        _clockStreamRequest = null;
        _clockStreamChunks = null;
        Finish(request);
    }

    internal Task GeneratorCompletion { get; private set; } = Task.CompletedTask;

    private async Task RunAsyncGenerator(int id, CancellationTokenSource cts, ReplyDraftRequest request)
    {
        try
        {
            var stream = Generator!(request);
            await foreach (string chunk in stream.WithCancellation(cts.Token).ConfigureAwait(true))
            {
                if (id != _runId) return;
                Receive(request, chunk);
                UpdateClock();
            }

            if (id == _runId)
            {
                Finish(request);
            }
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested || id != _runId)
        {
            // Replaced or unmounted.
        }
        catch (Exception ex)
        {
            if (id == _runId)
            {
                Fail(request, ex.Message);
            }
        }
        finally
        {
            cts.Dispose();
        }
    }

    private void Receive(ReplyDraftRequest request, string? chunk)
    {
        if (string.IsNullOrEmpty(chunk)) return;
        _buffer.Append(chunk);
        if (request.Mode != ReplyDraftMode.Draft || EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            return;
        }

        if (_streamEngine.Mode != ReplyDraftStreamVisualMode.Streaming)
        {
            _streamEngine.BeginStreaming(holdHeight: _streamEngine.CurrentHeight > ReplyDraftToken.DraftMinHeight);
        }
        _streamEngine.AppendChunk(chunk, EffectiveMotionLevel);
        InvalidateSurface(_streamSurfaceRef);
    }

    private void Finish(ReplyDraftRequest request)
    {
        _runCts = null;
        string text = _buffer.ToString().Trim();
        var motion = EffectiveMotionLevel;
        _draft = text;
        _editorHost?.CommitDraft(text, readOnly: false);

        if (request.Mode == ReplyDraftMode.Rewrite && motion == ArcMotionLevel.Full)
        {
            // One crossfade: old dimmed draft fades out in 100ms, new draft fades in over 160ms rising 2px.
            _streamEngine.BeginRewriteCrossfade(_rewritePreviousText, text, motion);
        }
        else
        {
            _streamEngine.Hide();
        }

        SetStatus(ReplyDraftStatus.Ready);
        Announce(EffectiveLabels.ReadyAnnouncement, EffectiveSimulated);
        OnDraftCompleted?.Invoke(new ReplyDraftEventArgs(text, request.Tone, request.Length, request.Suggestion, request.Mode));
        ScheduleTour();
        SyncDraftVisuals();
        UpdateClock();
    }

    private bool SimulateTimeout(ReplyDraftRequest request)
    {
        if (!_simulateTimeout || PlayingSimulation is not { } simulation) return false;
        _clockStreamActive = false;
        _clockStreamRequest = null;
        _clockStreamChunks = null;
        _simulateTimeout = false;
        _failedWithDraft = request.Mode == ReplyDraftMode.Rewrite;
        simulation.FailNextRequest = false;
        StopTour();
        Fail(request, EffectiveLabels.FailedMessage);
        simulation.OnFailure?.Invoke();
        return true;
    }

    private void Fail(ReplyDraftRequest request, string? message)
    {
        _runCts = null;
        string text = string.IsNullOrWhiteSpace(message) ? EffectiveLabels.FailedMessage : message.Trim();
        if (EffectiveSimulated)
        {
            text = text.TrimEnd('.') + ". " + EffectiveLabels.Simulated + ".";
        }
        _failure = text;

        if (request.Mode == ReplyDraftMode.Rewrite && !string.IsNullOrWhiteSpace(_rewritePreviousText))
        {
            // A failed rewrite keeps the draft as it was.
            _draft = _rewritePreviousText;
            _editorHost?.CommitDraft(_draft, readOnly: false);
            _streamEngine.Hide();
            _readyFailure = EffectiveLabels.Failed;
            SetStatus(ReplyDraftStatus.Ready);
        }
        else
        {
            _draft = string.Empty;
            _editorHost?.CommitDraft(string.Empty, readOnly: true);
            _streamEngine.Hide();
            SetStatus(ReplyDraftStatus.Failed);
        }

        Announce(text, simulated: false);
        SyncDraftVisuals();
        UpdateClock();
    }

    private void Announce(string text, bool simulated)
    {
        string said = simulated ? text + ". " + EffectiveLabels.Simulated : text;
        _lastAnnouncement = said;
        _announcements.Add(said);
        if (!EffectiveAutoPlay || _touched)
        {
            if (_announcerRef.Current is { } el)
            {
                el.SetAttributeOverride("data-announcement", said);
            }
        }
    }
}
