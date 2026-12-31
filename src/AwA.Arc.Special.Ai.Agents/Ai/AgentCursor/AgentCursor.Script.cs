using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>One step of an <see cref="AgentCursor"/> story script.</summary>
internal readonly record struct AgentCursorBeat(double Seconds, Task? Task = null, bool Holds = false);

public sealed partial class AgentCursor
{
    private readonly Random _drift = new(7);
    private List<AgentCursorBlock> _base = [];
    private List<AgentCursorBlock>? _runStart;
    private Point _teammateRest;

    private IEnumerator<AgentCursorBeat>? _script;
    private double _wait;
    private Task? _waitTask;
    private bool _waitHolds;
    private bool _loopAgain;
    private CancellationTokenSource? _cts;

    private AgentCursorTween _barFade = new(0.0);
    private bool _barShown;
    private string? _editStatus;
    private string? _acceptedBy;
    private AgentCursorLiveBlock? _dragBlock;
    private (AgentCursorLiveBlock Block, string Text)? _inFlight;
    private double _driftIn = AgentCursorTokens.DriftIntervalSeconds;
    private bool _documentDirty;

    // Single UIClock frame loop (disposed immediately when idle / paused / settled / unmounted)
    private IDisposable? _frameTimer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasClock;

    /// <summary>When true, tests drive the story clock and animations deterministically via <see cref="Advance"/>.</summary>
    internal bool ManualClock { get; set; }

    private bool IsHeldByPerson => _isPointerOver || _isFocusWithin || _isPaused || _isTakenOver;
    private bool IsFullMotion => EffectiveMotionLevel == ArcMotionLevel.Full;

    // ------------------------------------------------------------------ Public actions

    /// <summary>
    /// Starts a run (Ask, Run again, Retry). Changes still waiting for review are dropped first; the simulation starts
    /// from its original text. Does nothing while a run is playing.
    /// </summary>
    public void Ask()
    {
        if (_phase is AgentCursorPhase.Thinking or AgentCursorPhase.Editing || _script is not null)
        {
            return;
        }
        _isPaused = false;
        _isTakenOver = false;
        _doc.ClearCaret();

        bool simulated = PlayingSimulation is not null;
        if (_pendingChanges > 0
            || _documentDirty
            || (simulated && !AgentCursorText.SameContent(_doc.CurrentDocument(), EffectiveBlocks)))
        {
            LoadDocument(simulated || _documentDirty ? EffectiveBlocks : _base);
        }
        Begin();
    }

    /// <summary>Alias for <see cref="Ask"/> that restarts even after pausing or taking over.</summary>
    public void Replay()
    {
        if (_phase is AgentCursorPhase.Thinking or AgentCursorPhase.Editing || _script is not null)
        {
            EndScript();
            RevertInFlight();
            _phase = AgentCursorPhase.Idle;
        }
        _isPaused = false;
        _isTakenOver = false;
        _doc.ClearCaret();
        LoadDocument(PlayingSimulation is not null || _documentDirty ? EffectiveBlocks : _base);
        Begin();
    }

    /// <summary>Stops the agent: cancels <see cref="Run"/>, puts back an edit in progress and keeps finished edits for review.</summary>
    public void Stop()
    {
        if (_phase is not (AgentCursorPhase.Thinking or AgentCursorPhase.Editing))
        {
            return;
        }
        _isPaused = false;
        _isTakenOver = false;
        _doc.ClearCaret();
        EndScript();
        RevertInFlight();
        ReturnAgent();
        SetPhase(AgentCursorPhase.Stopped);
        if (_pendingChanges > 0)
        {
            ShowReviewBar();
        }
        ApplyPendingDocument();
        UpdateFrameClock();
    }

    /// <summary>Pauses an active agent run (zero idle timers while paused).</summary>
    public void Pause()
    {
        if (_isPaused || _phase is not (AgentCursorPhase.Thinking or AgentCursorPhase.Editing))
        {
            return;
        }
        _isPaused = true;
        RefreshChrome();
        RefreshStatus(animate: true);
        UpdateFrameClock();
    }

    /// <summary>Resumes a paused or taken-over agent run.</summary>
    public void Resume()
    {
        if (_isTakenOver)
        {
            HandBack();
            return;
        }
        if (!_isPaused) return;
        _isPaused = false;
        RefreshChrome();
        RefreshStatus(animate: true);
        UpdateFrameClock();
    }

    /// <summary>Toggles between paused and running.</summary>
    public void TogglePause()
    {
        if (_isPaused) Resume();
        else Pause();
    }

    /// <summary>
    /// Hands interactive editing control to the user: pauses the agent cursor, places an editable caret in the
    /// document (either at the requested block/index or the first paragraph), and accepts direct keyboard input.
    /// </summary>
    public void TakeOver(string? blockId = null, int? caretIndex = null)
    {
        if (_doc.Blocks.Count == 0) return;

        AgentCursorLiveBlock? target = blockId is not null ? _doc.Find(blockId) : null;
        if (target is null)
        {
            target = _inFlight?.Block;
            if (target is null)
            {
                for (int i = 0; i < _doc.Blocks.Count; i++)
                {
                    if (_doc.Blocks[i].Kind == AgentCursorBlockKind.Paragraph)
                    {
                        target = _doc.Blocks[i];
                        break;
                    }
                }
            }
            target ??= _doc.Blocks[0];
        }

        int idx = caretIndex.HasValue ? Math.Clamp(caretIndex.Value, 0, target.Text.Length) : target.Text.Length;
        _isTakenOver = true;
        _isPaused = false;
        _doc.SetCaret(target, idx, visible: true, isUser: true);
        RefreshChrome();
        RefreshStatus(animate: true);
        InvalidateDocPaint();
        UpdateFrameClock();
    }

    /// <summary>Returns control from manual Take-over editing back to the agent.</summary>
    public void HandBack()
    {
        if (!_isTakenOver) return;
        _isTakenOver = false;
        _doc.ClearCaret();
        RefreshChrome();
        RefreshStatus(animate: true);
        InvalidateDocPaint();
        UpdateFrameClock();
    }

    /// <summary>Accepts the changes waiting for review and invokes <see cref="OnAccepted"/> with the edited document.</summary>
    public void Accept()
    {
        if (_pendingChanges == 0 || _phase is AgentCursorPhase.Thinking or AgentCursorPhase.Editing)
        {
            return;
        }
        _isTakenOver = false;
        _doc.ClearCaret();
        EndScript();
        AcceptCore(null);
        UpdateFrameClock();
    }

    /// <summary>Undoes the changes waiting for review and invokes <see cref="OnUndone"/> and <see cref="OnUndoneDocument"/>.</summary>
    public void Undo()
    {
        if (_pendingChanges == 0 || _phase is AgentCursorPhase.Thinking or AgentCursorPhase.Editing)
        {
            return;
        }
        _isTakenOver = false;
        _doc.ClearCaret();
        EndScript();
        UndoCore();
        UpdateFrameClock();
    }

    // ------------------------------------------------------------------ Interactive document pointer & keyboard editing

    private void OnActionClick()
    {
        switch (_phase)
        {
            case AgentCursorPhase.Thinking:
            case AgentCursorPhase.Editing:
                Stop();
                break;
            case AgentCursorPhase.Accepted when LaunchBrief:
                Replay();
                break;
            default:
                Ask();
                break;
        }
    }

    private void OnDocumentPointerDown(PointerEvent e)
    {
        if (_doc.Blocks.Count == 0) return;
        Point local = e.Position;
        if (_docSurfaceRef.Current is { } docEl)
        {
            var rect = docEl.GetBoundingClientRect();
            if (rect.Width > 0f)
            {
                local = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
            }
        }
        var (block, offset) = _doc.HitTest(local);
        if (block is null) return;

        TakeOver(block.Id, offset);
        if (_docSurfaceRef.Current is { } focusEl)
        {
            Root?.FocusManager.Focus(focusEl);
        }
    }

    private void OnDocumentKeyDown(KeyEvent e)
    {
        if (!_isTakenOver || _doc.CaretBlock is not { } block) return;

        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            HandBack();
            e.PreventDefault();
            return;
        }

        int pos = Math.Clamp(_doc.CaretIndex, 0, block.Text.Length);
        bool edited = false;

        if (string.Equals(e.Key, "ArrowLeft", StringComparison.Ordinal))
        {
            pos = Math.Max(0, pos - 1);
            e.PreventDefault();
        }
        else if (string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal))
        {
            pos = Math.Min(block.Text.Length, pos + 1);
            e.PreventDefault();
        }
        else if (string.Equals(e.Key, "Home", StringComparison.Ordinal))
        {
            pos = 0;
            e.PreventDefault();
        }
        else if (string.Equals(e.Key, "End", StringComparison.Ordinal))
        {
            pos = block.Text.Length;
            e.PreventDefault();
        }
        else if (string.Equals(e.Key, "Backspace", StringComparison.Ordinal))
        {
            if (pos > 0)
            {
                block.Text = string.Concat(block.Text.AsSpan(0, pos - 1), block.Text.AsSpan(pos));
                block.View.Text = block.Text;
                pos--;
                edited = true;
            }
            e.PreventDefault();
        }
        else if (string.Equals(e.Key, "Delete", StringComparison.Ordinal))
        {
            if (pos < block.Text.Length)
            {
                block.Text = string.Concat(block.Text.AsSpan(0, pos), block.Text.AsSpan(pos + 1));
                block.View.Text = block.Text;
                edited = true;
            }
            e.PreventDefault();
        }
        else if (!e.HasPrimaryModifier)
        {
            string? insert = !string.IsNullOrEmpty(e.Text) ? e.Text : (e.Key.Length == 1 ? e.Key : null);
            if (!string.IsNullOrEmpty(insert) && !char.IsControl(insert[0]))
            {
                block.Text = string.Concat(block.Text.AsSpan(0, pos), insert, block.Text.AsSpan(pos));
                block.View.Text = block.Text;
                pos += insert.Length;
                edited = true;
                e.PreventDefault();
            }
        }

        _doc.SetCaret(block, pos, visible: true, isUser: true);
        if (edited)
        {
            InvalidateDocLayoutAndPaint();
            OnDocumentEdited?.Invoke(_doc.CurrentDocument());
        }
        else
        {
            InvalidateDocPaint();
        }
    }

    // ------------------------------------------------------------------ Story clock & single UIClock animation loop

    /// <summary>Advances the story clock and all retained visual engines by <paramref name="seconds"/> of wall time.</summary>
    internal void Advance(double seconds)
    {
        double remaining = Math.Max(0.0, seconds);
        if (remaining == 0.0)
        {
            StepAll(0.0);
            return;
        }
        // Step in <= 50ms slices so springs, arc flights and chunk fades remain accurate even for large test jumps.
        while (remaining > 1e-9)
        {
            double slice = Math.Min(remaining, 0.05);
            remaining -= slice;
            StepAll(slice);
        }
    }

    private void StepFrame()
    {
        _frameTimer = null;
        if (_unmounting || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        if (!DemoViewport.Enabled && EffectiveSimulated && AiVisibleTimer.WaitIfHidden(_rootRef, _stepFrameAction, out _frameTimer))
        {
            _hasClock = false;
            return;
        }

        if (DemoViewport.Enabled && _autoPlay && PlayingSimulation is not null && !IsHeldByPerson &&
            (_viewport ??= new(_rootRef, UpdateFrameClock)).WaitIfHidden(Root))
            return;

        TimeSpan now = clock.Now;
        double dt = _hasClock ? Math.Clamp((now - _lastClock).TotalSeconds, 0.0, 0.1) : 0.016;
        _lastClock = now;
        _hasClock = true;

        StepAll(dt);

        if (NeedsAnimationFrame())
        {
            _frameTimer = clock.Schedule(s_frameInterval, _stepFrameAction);
        }
        else
        {
            _hasClock = false;
        }
    }

    private void StepAll(double dt)
    {
        var motion = EffectiveMotionLevel;

        // 1. Advance story script (unless paused or taken over)
        if (_script is not null && !_isPaused && !_isTakenOver)
        {
            AdvanceScript(dt);
        }

        // 2. Step visual engines (zero DOM rebuilds)
        bool headerDirty = _header.Step(dt, motion);
        bool docDirty = _doc.Step(dt, motion, out bool docHeightChanged);
        bool overlayDirty = _overlay.Step(dt, motion);
        bool barDirty = _barFade.Step(dt);

        if (headerDirty) InvalidateHeaderPaint();
        if (docHeightChanged) InvalidateDocLayoutAndPaint();
        else if (docDirty) InvalidateDocPaint();
        if (overlayDirty) InvalidateOverlayPaint();
        if (barDirty) SyncReviewBarStyles();
    }

    private void AdvanceScript(double seconds)
    {
        if (_script is null) return;

        Drift(seconds);

        if (_waitTask is { IsCompleted: false })
        {
            return;
        }
        if (_waitHolds && IsHeldByPerson)
        {
            return;
        }

        _wait -= seconds * _speed;
        int guard = 0;
        while (_script is { } script && _wait <= 0.0 && guard++ < 100_000)
        {
            if (_waitTask is { IsCompleted: false })
            {
                _wait = 0.0;
                break;
            }
            if (!script.MoveNext())
            {
                if (ReferenceEquals(_script, script))
                {
                    _script = null;
                }
                break;
            }
            if (!ReferenceEquals(_script, script))
            {
                break;
            }
            var beat = script.Current;
            _wait += beat.Seconds;
            _waitTask = beat.Task;
            _waitHolds = beat.Holds;
        }

        if (_script is null && _loopAgain)
        {
            _loopAgain = false;
            Begin();
        }
    }

    private bool NeedsAnimationFrame()
    {
        if (_unmounting || !IsMounted || ManualClock)
        {
            return false;
        }
        var motion = EffectiveMotionLevel;
        if (_isPaused)
        {
            // While paused, only finish any in-flight status crossfade; stop timer immediately once settled!
            return _header.IsAnimating(motion) || _barFade.IsAnimating;
        }
        if (_isTakenOver)
        {
            return (_doc.IsCaretVisible && _isFocusWithin && motion == ArcMotionLevel.Full)
                || _header.IsAnimating(motion)
                || _overlay.IsAnimating
                || _barFade.IsAnimating;
        }
        if (_script is not null)
        {
            return true;
        }
        return _header.IsAnimating(motion)
            || _doc.IsAnimating
            || _overlay.IsAnimating
            || _barFade.IsAnimating;
    }

    private void UpdateFrameClock()
    {
        if (NeedsAnimationFrame())
        {
            if (_frameTimer is null && Root?.Clock is { } clock)
            {
                _lastClock = clock.Now;
                _hasClock = true;
                _frameTimer = clock.Schedule(s_frameInterval, _stepFrameAction);
            }
        }
        else
        {
            StopFrameClock();
        }
    }

    private void StopFrameClock()
    {
        _viewport?.Cancel();
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasClock = false;
    }

    private void StartAutoPlay()
    {
        if (_autoPlay && _phase == AgentCursorPhase.Idle && _script is null && IsMounted && EffectiveBlocks.Count > 0)
        {
            Ask();
        }
    }

    private int _finishedEdits;

    private void Begin()
    {
        EndScript();
        _runStart = _doc.CurrentDocument();
        _finishedEdits = 0;
        _acceptedBy = null;
        _editStatus = null;
        _isPaused = false;
        _isTakenOver = false;
        HideReviewBar();
        _script = Script().GetEnumerator();
        _wait = 0.0;
        _waitTask = null;
        _waitHolds = false;
        SetPhase(AgentCursorPhase.Thinking);
        AdvanceScript(0.0);
        UpdateFrameClock();
    }

    private void EndScript()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
        _script = null;
        _waitTask = null;
        _waitHolds = false;
        _loopAgain = false;
        _dragBlock = null;
        _doc.ClearCaret();
    }

    private static AgentCursorBeat Wait(double seconds) => new(seconds);

    // ------------------------------------------------------------------ 1:1 Story Script (TKCode.Arc AgentCursor.Script.cs)

    private IEnumerable<AgentCursorBeat> Script()
    {
        // One beat so the document is laid out before anything is measured.
        yield return Wait(LaunchBrief ? .08 : .25);

        var agent = _overlay.AgentFlight;
        var avatar = AvatarPoint();
        agent.Jump(avatar);
        agent.Anchor = () => AvatarPoint();
        agent.SetShown(true, EffectiveMotionLevel);
        InvalidateOverlayPaint();

        ShowTeammate();

        var reading = FirstParagraphOrBlock();
        if (reading is not null)
        {
            yield return Wait(FlyAgent(() => PointIn(reading, 0), LaunchBrief ? .74 : 1));
            yield return Wait(LaunchBrief ? .08 : .35);
            yield return Wait(FlyAgent(() => PointIn(reading, reading.View.LineEnd(0, _doc.TextEngine, _doc.ContentWidth)), 0.8));
        }

        IReadOnlyList<AgentCursorEdit> edits;
        if (_runProp is { } run)
        {
            var cts = new CancellationTokenSource();
            _cts = cts;
            Task<IReadOnlyList<AgentCursorEdit>> task;
            try
            {
                task = run(cts.Token);
            }
            catch (Exception ex)
            {
                task = Task.FromException<IReadOnlyList<AgentCursorEdit>>(ex);
            }
            yield return new AgentCursorBeat(0.0, task);
            if (cts.IsCancellationRequested)
            {
                yield break;
            }
            if (task.IsFaulted || task.IsCanceled)
            {
                Fail(task.Exception?.GetBaseException());
                yield break;
            }
            edits = task.Result ?? [];
        }
        else
        {
            yield return Wait(LaunchBrief ? .12 : .3);
            if (PlayingSimulation is { ConnectionError: true })
            {
                Fail(null);
                yield break;
            }
            edits = EffectiveEdits;
        }

        if (edits.Count == 0)
        {
            Finish(AgentCursorPhase.Empty);
            yield break;
        }

        int inserted = 0;
        for (int i = 0; i < edits.Count; i++)
        {
            var edit = edits[i];
            IEnumerable<AgentCursorBeat> steps = edit.Kind switch
            {
                AgentCursorEditKind.Rewrite => Rewrite(edit),
                AgentCursorEditKind.Insert => Insert(edit, ++inserted),
                _ => Fix(edit),
            };
            foreach (var step in steps)
            {
                yield return step;
            }
            yield return Wait(LaunchBrief ? edit.Kind switch
            {
                AgentCursorEditKind.Rewrite => .22,
                AgentCursorEditKind.Insert => .65,
                _ => .10,
            } : .35);
        }

        _doc.ClearCaret();
        if (_pendingChanges == 0)
        {
            Finish(AgentCursorPhase.Empty);
            yield break;
        }

        EnterReview();
        if (!EffectiveLoop)
        {
            yield break;
        }

        // Looping sample: teammate accepts after pause (never runs out while hovered/focused/paused)
        yield return new AgentCursorBeat(LaunchBrief ? 2.1 : AgentCursorTokens.LoopReviewSeconds, Holds: true);
        if (!LaunchBrief && TeammateShown)
        {
            yield return Wait(FlyCursor(_overlay.TeammateFlight, () => AcceptPoint()));
            yield return Wait(0.25);
        }
        while (IsHeldByPerson)
        {
            yield return new AgentCursorBeat(0.1, Holds: true);
        }

        AcceptCore(AgentCursorText.FirstName(EffectiveCollaborator.Name));
        yield return Wait(LaunchBrief ? 1.96 : 1.8);
        if (_runStart is { } start)
        {
            LoadDocument(start);
        }
        yield return Wait(LaunchBrief ? .04 : .5);
        _loopAgain = true;
    }

    private void SetEditStatus(string text)
    {
        _editStatus = text;
        if (_phase != AgentCursorPhase.Editing)
        {
            SetPhase(AgentCursorPhase.Editing);
        }
        else
        {
            RefreshStatus();
            Announce(text);
        }
    }

    /// <summary>Rewrite: drag-select line by line, fade old text out (110ms), hold height, stream 3–6 word chunks every 34ms.</summary>
    private IEnumerable<AgentCursorBeat> Rewrite(AgentCursorEdit edit)
    {
        var block = _doc.Find(edit.BlockId);
        if (block is null || edit.NewText is null)
        {
            yield break;
        }
        var view = block.View;
        string text = edit.NewText;
        SetEditStatus(string.IsNullOrEmpty(edit.Description) ? EffectiveLabels.Rewriting : edit.Description);
        yield return Wait(FlyAgent(() => PointIn(block, 0)));
        _inFlight = (block, block.Text);

        // Drag-select line by line
        _dragBlock = block;
        int lines = view.LineCount(_doc.TextEngine, _doc.ContentWidth);
        for (int line = 0; line < lines; line++)
        {
            int l = line;
            yield return Wait(FlyAgent(() => PointIn(block, view.LineEnd(l, _doc.TextEngine, _doc.ContentWidth)), LaunchBrief ? .53 : .7));
            int end = view.LineEnd(l, _doc.TextEngine, _doc.ContentWidth);
            view.SetSelection(0, Math.Max(view.SelectionRange.Length, end));
            InvalidateDocPaint();
        }
        _dragBlock = null;
        view.SetSelection(0, view.Text.Length);
        InvalidateDocPaint();
        yield return Wait(LaunchBrief ? .13 : .28);

        if (IsFullMotion)
        {
            view.FadeText(0.0, AgentCursorTokens.OldTextFadeSeconds, fullMotion: true);
            InvalidateDocPaint();
            yield return Wait(AgentCursorTokens.OldTextFadeSeconds);
        }

        view.IsHeld = true;
        view.SetSelection(0, 0);
        view.TintAll();

        if (IsFullMotion)
        {
            view.Text = string.Empty;
            view.JumpTextOpacity(1.0);
            _doc.SetCaret(block, 0, visible: true);
            InvalidateDocPaint();

            int previous = 0;
            var ends = AgentCursorText.ChunkEnds(text);
            for (int c = 0; c < ends.Count; c++)
            {
                int end = ends[c];
                view.Text = text[..end];
                block.Text = view.Text;
                view.AddChunk(previous, end - previous, animate: true);
                previous = end;
                _doc.SetCaret(block, end, visible: true);
                InvalidateDocLayoutAndPaint();
                FollowAgent(() => PointIn(block, view.Text.Length));
                yield return Wait(AgentCursorTokens.ChunkSeconds);
            }
        }
        else
        {
            view.Text = text;
            view.JumpTextOpacity(1.0);
            _doc.SetCaret(block, text.Length, visible: true);
            InvalidateDocLayoutAndPaint();
            FollowAgent(() => PointIn(block, text.Length));
        }

        block.Text = text;
        view.IsHeld = false;
        _doc.ClearCaret();
        _inFlight = null;
        CountChanges();
        _overlay.AgentFlight.Anchor = () => PointIn(block, block.Text.Length);
        InvalidateDocLayoutAndPaint();
        ReadAlong(block);
    }

    /// <summary>Insert: cursor moves to end of previous block, new block grows from 0 height over 0.24s, text fades in over 160ms.</summary>
    private IEnumerable<AgentCursorBeat> Insert(AgentCursorEdit edit, int ordinal)
    {
        if (edit.NewText is null)
        {
            yield break;
        }
        var after = _doc.Find(edit.BlockId) ?? (_doc.Blocks.Count > 0 ? _doc.Blocks[^1] : null);
        SetEditStatus(!string.IsNullOrEmpty(edit.Description)
            ? edit.Description
            : edit.InsertKind == AgentCursorBlockKind.Paragraph ? EffectiveLabels.AddingParagraph : EffectiveLabels.AddingHeading);

        if (after is not null)
        {
            if (LaunchBrief && _doc.Find("rollout") is { } rollout)
                yield return Wait(FlyAgent(() => PointIn(rollout, 0), 1.3));
            else yield return Wait(FlyAgent(() => PointIn(after, after.Text.Length)));
        }

        int insertIndex = after is null ? _doc.Blocks.Count : IndexOfBlock(after) + 1;
        var source = new AgentCursorBlock(AgentCursorText.NewId(edit, ordinal), edit.InsertKind, edit.NewText);
        var block = _doc.InsertBlock(insertIndex, source, EffectiveMotionLevel);
        _inFlight = (block, block.Text);
        InvalidateDocLayoutAndPaint();

        // One frame at zero height so the block grows smoothly from nothing
        yield return Wait(0.02);
        block.View.IsExpanded = true;
        InvalidateDocLayoutAndPaint();
        yield return Wait(0.24);

        block.View.FadeText(1.0, AgentCursorTokens.InsertFadeSeconds, IsFullMotion);
        InvalidateDocPaint();
        _inFlight = null;
        CountChanges();
        yield return Wait(FlyAgent(() => PointIn(block, block.Text.Length)));
        ReadAlong(block);
    }

    /// <summary>Fix: flies to typo word, wavy-underlines it, drags selection across it, replaces and tints the fixed word.</summary>
    private IEnumerable<AgentCursorBeat> Fix(AgentCursorEdit edit)
    {
        var block = _doc.Find(edit.BlockId);
        if (block is null)
        {
            yield break;
        }

        // Backward compatibility: legacy Fix edits without Word perform a block replacement
        if (string.IsNullOrEmpty(edit.Word))
        {
            foreach (var beat in Rewrite(edit with { Note = string.IsNullOrEmpty(edit.Description) ? EffectiveLabels.FixingTypo : edit.Description }))
            {
                yield return beat;
            }
            yield break;
        }

        string word = edit.Word;
        string replacement = edit.Replacement ?? edit.NewText ?? string.Empty;
        int at = AgentCursorText.FindWord(block.Text, word);
        if (at < 0)
        {
            yield break;
        }

        var view = block.View;
        SetEditStatus(string.IsNullOrEmpty(edit.Description) ? EffectiveLabels.FixingTypo : edit.Description);
        yield return Wait(FlyAgent(() => PointIn(block, at)));
        _inFlight = (block, block.Text);

        view.SetFlag(at, word.Length, EffectiveMotionLevel);
        InvalidateDocPaint();
        yield return Wait(LaunchBrief ? .23 : .55);

        _dragBlock = block;
        view.SetSelection(at, 0);
        yield return Wait(FlyAgent(() => PointIn(block, at + word.Length), 0.6));
        _dragBlock = null;
        view.SetSelection(at, word.Length);
        InvalidateDocPaint();
        yield return Wait(0.2);

        view.ClearFlag();
        view.SetSelection(0, 0);
        view.Replace(at, word.Length, replacement, animateChunk: IsFullMotion);
        block.Text = view.Text;
        _inFlight = null;
        CountChanges();

        int end = at + replacement.Length;
        _doc.SetCaret(block, end, visible: true);
        InvalidateDocLayoutAndPaint();
        FollowAgent(() => PointIn(block, end));
        yield return Wait(0.2);

        _doc.ClearCaret();
        InvalidateDocPaint();
        ReadAlong(block);
    }

    private void CountChanges()
    {
        _pendingChanges++;
        RefreshReviewText();
    }

    private void EnterReview()
    {
        if (LaunchBrief) ReturnAgent();
        _editStatus = null;
        SetPhase(AgentCursorPhase.Review);
        ShowReviewBar();
    }

    private void Finish(AgentCursorPhase phase)
    {
        _editStatus = null;
        ReturnAgent();
        SetPhase(phase);
        ApplyPendingDocument();
    }

    private void Fail(Exception? error)
    {
        _editStatus = null;
        RevertInFlight();
        ReturnAgent();
        SetPhase(AgentCursorPhase.Error);
        if (!string.IsNullOrWhiteSpace(error?.Message))
        {
            Announce(error.Message);
        }
        if (_pendingChanges > 0)
        {
            ShowReviewBar();
        }
    }

    private void AcceptCore(string? by)
    {
        _acceptedBy = by;
        _finishedEdits = _pendingChanges;
        var motion = EffectiveMotionLevel;
        for (int i = 0; i < _doc.Blocks.Count; i++)
        {
            var b = _doc.Blocks[i];
            b.View.ClearTints(fade: true, motion);
            b.Original = b.Text;
        }
        _base = _doc.CurrentDocument();
        _pendingChanges = 0;
        HideReviewBar();
        if (by is null)
        {
            ReturnAgent();
        }
        SetPhase(AgentCursorPhase.Accepted);
        InvalidateDocPaint();
        OnAccepted?.Invoke(AgentCursorText.Copy(_base));
        ApplyPendingDocument();
    }

    private void UndoCore()
    {
        _finishedEdits = _pendingChanges;
        var motion = EffectiveMotionLevel;
        var snapshot = new List<AgentCursorLiveBlock>(_doc.Blocks);
        for (int i = 0; i < snapshot.Count; i++)
        {
            var b = snapshot[i];
            b.View.ClearFlag();
            b.View.SetSelection(0, 0);
            b.View.ClearTints(fade: false, motion);
            if (b.Inserted)
            {
                _doc.RemoveBlockAnimated(b, motion);
            }
            else if (b.Original is { } original && !string.Equals(original, b.Text, StringComparison.Ordinal))
            {
                b.View.FinishFades();
                b.Text = original;
                b.View.Text = original;
                b.View.AddChunk(0, original.Length, animate: IsFullMotion);
            }
        }
        _base = _doc.CurrentDocument();
        _pendingChanges = 0;
        HideReviewBar();
        ReturnAgent();
        SetPhase(AgentCursorPhase.Undone);
        InvalidateDocLayoutAndPaint();
        OnUndone?.Invoke();
        OnUndoneDocument?.Invoke(AgentCursorText.Copy(_base));
        ApplyPendingDocument();
    }

    private void RevertInFlight()
    {
        _dragBlock = null;
        if (_inFlight is not { } flight) return;
        _inFlight = null;

        var (block, text) = flight;
        var motion = EffectiveMotionLevel;
        block.View.FinishFades();
        block.View.ClearFlag();
        block.View.SetSelection(0, 0);
        block.View.IsHeld = false;
        if (block.Inserted)
        {
            _doc.RemoveBlockAnimated(block, motion);
            InvalidateDocLayoutAndPaint();
            return;
        }
        block.Text = text;
        block.View.Text = text;
        if (!block.Changed)
        {
            block.View.ClearTints(fade: false, motion);
        }
        InvalidateDocLayoutAndPaint();
    }

    // ------------------------------------------------------------------ Document sync

    private void LoadDocument(IReadOnlyList<AgentCursorBlock> blocks)
    {
        _documentDirty = false;
        _base = AgentCursorText.Copy(blocks);
        _pendingChanges = 0;
        _inFlight = null;
        _doc.LaunchBrief = LaunchBrief;
        _doc.Load(_base, EffectiveMeta);
        InvalidateDocLayoutAndPaint();
    }

    private void OnDocumentInputChanged()
    {
        if (_phase is AgentCursorPhase.Thinking or AgentCursorPhase.Editing or AgentCursorPhase.Review || _pendingChanges > 0)
        {
            _documentDirty = true;
            return;
        }
        if (!AgentCursorText.SameContent(EffectiveBlocks, _doc.CurrentDocument())
            || !string.Equals(_doc.MetaView?.Text, EffectiveMeta, StringComparison.Ordinal))
        {
            _runStart = null;
            LoadDocument(EffectiveBlocks);
        }
    }

    private void OnSimulationChanged()
    {
        if (_blocksProp is not null || _editsProp is not null || _runProp is not null)
        {
            return;
        }
        EndScript();
        RevertInFlight();
        ReturnAgent();
        HideReviewBar();
        _isPaused = false;
        _isTakenOver = false;
        _runStart = null;
        LoadDocument(EffectiveBlocks);
        SetPhase(AgentCursorPhase.Idle);
        ApplyIdentityAndColors();
        RefreshStatus(animate: false);
        RefreshChrome();
        StartAutoPlay();
        UpdateFrameClock();
    }

    private void ApplyPendingDocument()
    {
        if (!_documentDirty || _pendingChanges > 0) return;
        _documentDirty = false;
        if (!AgentCursorText.SameContent(EffectiveBlocks, _doc.CurrentDocument())
            || !string.Equals(_doc.MetaView?.Text, EffectiveMeta, StringComparison.Ordinal))
        {
            LoadDocument(EffectiveBlocks);
        }
    }

    // ------------------------------------------------------------------ Cursors & stage coordinate mapping

    private void OnAgentMoved(Point overlayPoint)
    {
        if (_dragBlock is not { } block) return;
        Point docOrigin = DocumentOriginInOverlay();
        var local = new Point(
            MathF.Max(0f, overlayPoint.X - docOrigin.X - _doc.PadLeft),
            MathF.Max(0f, overlayPoint.Y - docOrigin.Y - block.View.Top));
        int start = block.View.SelectionRange.Start;
        int index = block.View.IndexAt(local, _doc.TextEngine, _doc.ContentWidth);
        if (index > start)
        {
            block.View.SetSelection(start, Math.Max(block.View.SelectionRange.Length, index - start));
            InvalidateDocPaint();
        }
    }

    private Point DocumentOriginInOverlay()
    {
        if (_rootRef.Current is { } root && _docSurfaceRef.Current is { } docEl)
        {
            var rRoot = root.GetBoundingClientRect();
            var rDoc = docEl.GetBoundingClientRect();
            if (rRoot.Width > 0f && rDoc.Width > 0f)
            {
                return new Point(rDoc.X - rRoot.X, rDoc.Y - rRoot.Y);
            }
        }
        return new Point(0f, 53f);
    }

    private Point AvatarPoint()
    {
        Point localCenter = _header.AgentAvatarCenter;
        if (_rootRef.Current is { } root && _headerSurfaceRef.Current is { } hdrEl)
        {
            var rRoot = root.GetBoundingClientRect();
            var rHdr = hdrEl.GetBoundingClientRect();
            if (rRoot.Width > 0f && rHdr.Width > 0f)
            {
                return new Point(rHdr.X - rRoot.X + localCenter.X, rHdr.Y - rRoot.Y + localCenter.Y);
            }
        }
        return new Point(AgentCursorTokens.HeaderPadLeft + localCenter.X, AgentCursorTokens.HeaderPadTop + localCenter.Y);
    }

    private Point AcceptPoint()
    {
        if (_rootRef.Current is { } root && _acceptBtnRef.Current is { } acceptEl)
        {
            var rRoot = root.GetBoundingClientRect();
            var rAcc = acceptEl.GetBoundingClientRect();
            if (rRoot.Width > 0f && rAcc.Width > 0f)
            {
                return new Point(rAcc.X - rRoot.X + rAcc.Width * 0.45f, rAcc.Y - rRoot.Y + rAcc.Height * 0.55f);
            }
        }
        Point docOrigin = DocumentOriginInOverlay();
        return new Point(_stageWidth * 0.5f + 72f, docOrigin.Y + _doc.LastMeasuredHeight - 38f);
    }

    private Point PointIn(AgentCursorLiveBlock block, int index)
    {
        Point docOrigin = DocumentOriginInOverlay();
        Point docLocal = _doc.PointInDocument(block, index);
        return new Point(docOrigin.X + docLocal.X, docOrigin.Y + docLocal.Y + (LaunchBrief ? 4f : 0f));
    }

    private double FlyAgent(Func<Point?> target, double scale = 1.0)
        => FlyCursor(_overlay.AgentFlight, target, scale);

    private double FlyCursor(AgentCursorFlight flight, Func<Point?> target, double scale = 1.0)
    {
        if (target() is not { } point) return 0.0;
        flight.Anchor = target;
        double seconds = flight.FlyTo(point, _speed / Math.Max(0.1, scale), EffectiveMotionLevel);
        InvalidateOverlayPaint();
        return seconds;
    }

    private void FollowAgent(Func<Point?> target)
    {
        if (target() is not { } point) return;
        _overlay.AgentFlight.Anchor = target;
        _overlay.AgentFlight.Follow(point, EffectiveMotionLevel);
        InvalidateOverlayPaint();
    }

    private void ReturnAgent()
    {
        var agent = _overlay.AgentFlight;
        if (!agent.IsShown) return;
        var avatar = AvatarPoint();
        agent.FlyTo(avatar, _speed, EffectiveMotionLevel);
        agent.Anchor = () => AvatarPoint();
        agent.SetShown(false, EffectiveMotionLevel);
        InvalidateOverlayPaint();
    }

    private void ShowTeammate()
    {
        var teammate = _overlay.TeammateFlight;
        if (!TeammateShown)
        {
            teammate.SetShown(false, EffectiveMotionLevel);
            InvalidateOverlayPaint();
            return;
        }
        if (teammate.IsShown) return;

        var rest = LaunchBrief ? FirstParagraphOrBlock() : LastParagraphOrBlock();
        if (rest is null) return;

        Point? Anchor()
        {
            int end = rest.View.LineEnd(0, _doc.TextEngine, _doc.ContentWidth);
            var target = PointIn(rest, LaunchBrief ? end : (int)(end * .45));
            return LaunchBrief ? new Point(MathF.Min(target.X + 9f, _stageWidth - 18f), target.Y + 2f) : target;
        }
        Func<Point?> anchor = Anchor;
        if (anchor() is { } point)
        {
            teammate.Jump(point);
            teammate.Anchor = anchor;
            _teammateRest = point;
            teammate.SetShown(true, EffectiveMotionLevel);
            InvalidateOverlayPaint();
        }
    }

    private void ReadAlong(AgentCursorLiveBlock block)
    {
        if (!TeammateShown || LaunchBrief) return;
        var teammate = _overlay.TeammateFlight;
        FlyCursor(teammate, () => PointIn(block, Math.Min(block.Text.Length, Math.Max(0, block.View.LineEnd(0, _doc.TextEngine, _doc.ContentWidth) / 3))));
        if (teammate.Anchor?.Invoke() is { } rest)
        {
            _teammateRest = rest;
        }
    }

    private void Drift(double seconds)
    {
        var teammate = _overlay.TeammateFlight;
        if (!teammate.IsShown || !IsFullMotion || teammate.IsFlying) return;
        _driftIn -= seconds;
        if (_driftIn > 0.0) return;
        _driftIn = AgentCursorTokens.DriftIntervalSeconds;
        var anchor = teammate.Anchor?.Invoke() ?? _teammateRest;
        var offset = new Point(
            anchor.X + (float)((_drift.NextDouble() - 0.5) * 18.0),
            anchor.Y + (float)((_drift.NextDouble() - 0.5) * 6.0));
        teammate.Follow(offset, EffectiveMotionLevel, drift: true);
    }

    // ------------------------------------------------------------------ Floating review bar (imperative fade + 8px rise)

    private void ShowReviewBar()
    {
        _shownChanges = _pendingChanges;
        RefreshReviewText();
        if (_barShown) return;
        _barShown = true;
        SyncRootAttributes();
        _barFade.AnimateTo(1.0, AgentCursorTokens.ReviewBarFadeSeconds, AgentCursorEase.Enter, EffectiveMotionLevel != ArcMotionLevel.Off);
        SyncReviewBarStyles();
    }

    private void HideReviewBar()
    {
        if (!_barShown) return;
        _barShown = false;
        SyncRootAttributes();
        _barFade.AnimateTo(0.0, AgentCursorTokens.ReviewBarFadeSeconds, AgentCursorEase.Exit, EffectiveMotionLevel != ArcMotionLevel.Off);
        SyncReviewBarStyles();
    }

    private void SyncReviewBarStyles()
    {
        if (_reviewBarRef.Current is not { } barEl) return;
        double v = Math.Clamp(_barFade.Value, 0.0, 1.0);
        bool visible = _barShown || v > 0.004;
        if (!visible)
        {
            _shownChanges = 0;
            barEl.SetStyleOverride("display", "none");
            barEl.SetStyleOverride("opacity", "0");
            barEl.SetStyleOverride("pointer-events", "none");
            return;
        }
        float rise = IsFullMotion ? (float)((1.0 - v) * AgentCursorTokens.ReviewBarRise) : 0f;
        barEl.SetStyleOverride("display", "inline-flex");
        barEl.SetStyleOverride("opacity", v.ToString("0.###", CultureInfo.InvariantCulture));
        barEl.SetStyleOverride("transform", FormattableString.Invariant($"translateY({rise:0.##}px)"));
        barEl.SetStyleOverride("pointer-events", _barShown ? "auto" : "none");
    }

    private AgentCursorLiveBlock? FirstParagraphOrBlock()
    {
        for (int i = 0; i < _doc.Blocks.Count; i++)
        {
            if (_doc.Blocks[i].Kind == AgentCursorBlockKind.Paragraph) return _doc.Blocks[i];
        }
        return _doc.Blocks.Count > 0 ? _doc.Blocks[0] : null;
    }

    private AgentCursorLiveBlock? LastParagraphOrBlock()
    {
        for (int i = _doc.Blocks.Count - 1; i >= 0; i--)
        {
            if (_doc.Blocks[i].Kind == AgentCursorBlockKind.Paragraph) return _doc.Blocks[i];
        }
        return _doc.Blocks.Count > 0 ? _doc.Blocks[^1] : null;
    }

    private int IndexOfBlock(AgentCursorLiveBlock target)
    {
        for (int i = 0; i < _doc.Blocks.Count; i++)
        {
            if (ReferenceEquals(_doc.Blocks[i], target)) return i;
        }
        return -1;
    }
}
