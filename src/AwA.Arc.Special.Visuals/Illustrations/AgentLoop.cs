using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Localization;
using AwAUI.UI;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Animated explainer of the agent loop matching official <c>TKCode.Arc.AgentLoop</c> 1:1:
/// a luminous head with a gradient comet trail circles a ring past three stations (Gather context,
/// Take action, Verify) around the model. At Gather a context block joins the stack and tokens count up;
/// at Take action tool calls drop out of the ring on a live pin and resolve; at Verify a check passes or
/// sends the loop round again. Continuous 60fps animations paint via <see cref="DrawingSurface"/> +
/// <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class AgentLoop : Component
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);
    private static readonly AgentLoopModel s_sampleModel = AgentLoopDefaults.CreateModel();
    private static readonly IReadOnlyList<AgentLoopIteration> s_sampleRun = AgentLoopDefaults.CreateIterations();
    private static readonly SegmentedOption[] s_speedOptions =
    [
        new("0.5", "0.5×"),
        new("1", "1×"),
        new("2", "2×"),
    ];

    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _statusRef = new();
    private readonly State<int> _chromeRev = new(0);

    private readonly AgentLoopScene _scene = new();
    private readonly AgentLoopStageVisualState _visual = new();
    private readonly AgentLoopScript _script = new();
    private readonly AgentLoopPainter _painter = new();

    private IReadOnlyList<AgentLoopIteration> _run = Array.Empty<AgentLoopIteration>();
    private AgentLoopTimeline _timeline = AgentLoopTimeline.Build(Array.Empty<AgentLoopShape>());
    private bool _isSample;
    private bool _built;
    private bool _isPlaying;
    private bool _isStepping;
    private bool _isFinished;
    private bool _canStep;
    private double _storyTime;
    private double _wallTime;
    private double _framesUntil;
    private double? _stepTarget;
    private double _loopWait = -1.0;
    private double _speed = 1.0;
    private bool _userSetSpeed;
    private double _measuredContentWidth = 694.0;
    private double _stageHeight = 326.0;
    private bool _resizeScheduled;
    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private IDisposable? _resizeTimer;

    // Chrome snapshot to avoid unnecessary DOM updates
    private bool _lastChromePlaying;
    private bool _lastChromeFinished;
    private bool _lastChromeCanStep;
    private string _lastChromeCaption = string.Empty;
    private double _lastChromeSpeed = 1.0;

    /// <summary>Card title (default "Agent loop").</summary>
    public string Title { get; set; } = "Agent loop";

    /// <summary>Model name shown at the center of the ring when <see cref="Model"/> is not set.</summary>
    public string ModelName { get; set; } = AgentLoopDefaults.ModelName;

    /// <summary>Structured model descriptor (name, custom glyph, and optional tint). Overrides <see cref="ModelName"/>.</summary>
    public AgentLoopModel? Model { get; set; }

    /// <summary>When true, hides the model mark and name inside the ring (only the loop counter / status shows).</summary>
    public bool HideModel { get; set; }

    /// <summary>Caption shown while ready, running, or paused. Null shows the sample task for the built-in sample run.</summary>
    public string? Task { get; set; }

    /// <summary>Caption shown once the run ends. Null shows the sample summary or a generated Done/Stopped summary.</summary>
    public string? Summary { get; set; }

    /// <summary>Custom loop iterations. Null plays the built-in 3-loop sample run; an empty list shows an empty resting card.</summary>
    public IReadOnlyList<AgentLoopIteration>? Iterations { get; set; }

    /// <summary>Starts playback automatically on mount in Full motion (default true).</summary>
    public bool AutoPlay { get; set; } = true;

    /// <summary>Restarts automatically 4 seconds after finishing (default false, matching official Arc).</summary>
    public bool IsLooping { get; set; }

    /// <summary>Story playback speed multiplier (0 to 4, default 1.0).</summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>Whether the playback and speed footer is shown (default true).</summary>
    public bool AreControlsVisible { get; set; } = true;

    /// <summary>Optional fixed card width in pixels (e.g., 340 for narrow layout). Default responsive up to 744px.</summary>
    public float? Width { get; set; }

    /// <summary>Optional localized or customized copy.</summary>
    private AgentLoopLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public AgentLoopLabels Labels
    {
        get => _labelsOverride ?? AgentLoopLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Optional localized or customized playback button labels.</summary>
    private AgentLoopPlaybackLabels? _playbacklabelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public AgentLoopPlaybackLabels PlaybackLabels
    {
        get => _playbacklabelsOverride ?? AgentLoopPlaybackLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _playbacklabelsOverride = value; }
    }

    /// <summary>Optional per-instance motion level override (e.g., <see cref="ArcMotionLevel.Reduced"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Invoked whenever the head arrives at a station with (zero-based loop index, station).</summary>
    public Action<int, AgentLoopStation>? OnStationChanged { get; set; }

    /// <summary>Invoked whenever the run reaches its end (Done or Stopped).</summary>
    public Action<AgentLoopPhase>? OnFinished { get; set; }

    /// <summary>Invoked whenever <see cref="IsPlaying"/> changes.</summary>
    public Action<bool>? OnPlayingChanged { get; set; }

    /// <summary>Invoked on mount with this live <see cref="AgentLoop"/> instance for imperative playback control.</summary>
    public Action<AgentLoop>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Public live state

    public AgentLoopPhase Phase => ComputePhase();
    public bool IsPlaying => _isPlaying;
    public bool IsStepping => _isStepping;
    public bool IsFinished => _isFinished;
    public bool CanStep => _canStep;
    public double StoryTime => _storyTime;
    public AgentLoopStation? ActiveStation => _scene.ActiveStation;
    public int CurrentLoop => _scene.Loop;
    public long TotalTokens => _scene.Tokens;
    public AgentLoopStation? HoveredStation => _visual.HoveredStation;

    internal AgentLoopTimeline Timeline => _timeline;
    internal AgentLoopScene Scene => _scene;
    internal AgentLoopGeometry? LastGeometry => _painter.LastGeometry;
    internal AgentLoopArrangement LastArrangement => _painter.LastArrangement;

    private AgentLoopLabels EffectiveLabels => _labelsOverride ?? AgentLoopLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    private void RefreshLabels()
    {
        if (_labelsOverride is null)
        {
            _ = AgentLoopLabels.ResolveCached(ArcLocalization.ResolveManager(this));
        }
    }
    private AgentLoopPlaybackLabels EffectivePlaybackLabels =>
        _playbacklabelsOverride ?? AgentLoopPlaybackLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    private ArcMotionLevel EffectiveMotion => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;
    private bool IsTravelEnabled => EffectiveMotion == ArcMotionLevel.Full;
    private bool Animates => IsTravelEnabled && IsMounted;
    private double EffectiveSpeed => _userSetSpeed ? _speed : ClampSpeed(Speed);
    private double StepSpeed => 2.5 * Math.Max(1.0, EffectiveSpeed);

    private AgentLoopModel? EffectiveModel
    {
        get
        {
            if (HideModel) return null;
            if (Model is not null) return Model;
            if (string.IsNullOrEmpty(ModelName)) return _isSample ? s_sampleModel : null;
            return string.Equals(ModelName, s_sampleModel.Name, StringComparison.Ordinal)
                ? s_sampleModel
                : new AgentLoopModel(ModelName, ArcIcons.Sparkles);
        }
    }

    internal string TaskText => Task ?? (_isSample ? AgentLoopDefaults.Task : string.Empty);

    internal string SummaryText
    {
        get
        {
            if (Summary is not null) return Summary;
            if (_isSample) return AgentLoopDefaults.Summary;
            int calls = 0;
            for (int i = 0; i < _run.Count; i++)
            {
                calls += Math.Min(_run[i].Calls.Count, AgentLoopTimeline.MaxCalls);
            }
            return _timeline.IsStopped
                ? EffectiveLabels.StoppedSummary(_run.Count, calls)
                : EffectiveLabels.DoneSummary(_run.Count, calls);
        }
    }

    internal string CaptionText => _scene.Ending != AgentLoopEnding.None ? SummaryText : TaskText;

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        _speed = ClampSpeed(Speed);
        RefreshLabels();
        if (Width is { } explicitW && explicitW > 0f)
        {
            double pad = AgentLoopGeometry.CardPadding(explicitW);
            _measuredContentWidth = Math.Max(160.0, explicitW - 2.0 * pad - 2.0);
        }

        EnsureBuilt();
        _stageHeight = _painter.MeasureStageHeight(null, _measuredContentWidth, Math.Max(1, _run.Count), EffectiveLabels);

        if (_timeline.Count > 0)
        {
            if (!IsTravelEnabled)
            {
                // Reduced / Off motion opens directly on the finished run (exact official Explainer behavior)
                JumpToEnd();
            }
            else if (AutoPlay)
            {
                SetPlayingCore(true, notify: false);
            }
        }

        SyncChromeSnapshot();
        OnReady?.Invoke(this);
        UpdateLoop();
    }

    protected override void OnUnmount()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        _resizeTimer?.Dispose();
        _resizeTimer = null;
        _resizeScheduled = false;
    }

    // ------------------------------------------------------------------ Public imperative API

    /// <summary>Plays the story from its current time (or restarts from the beginning if finished).</summary>
    public void Play()
    {
        EnsureBuilt();
        if (_timeline.Count == 0) return;
        if (_isFinished)
        {
            RestartCore(play: true);
            return;
        }
        _stepTarget = null;
        _isStepping = false;
        SetPlayingCore(true, notify: true);
        SyncChromeIfNeeded();
        UpdateLoop();
    }

    /// <summary>Freezes the story clock at its current position.</summary>
    public void Pause()
    {
        if (!_isPlaying && !_isStepping) return;
        _stepTarget = null;
        _isStepping = false;
        SetPlayingCore(false, notify: true);
        SyncChromeIfNeeded();
        UpdateLoop();
    }

    /// <summary>Plays smoothly at 2.5× speed to the next stop beat (or applies immediately under Reduced/Off motion).</summary>
    public void StepForward()
    {
        EnsureBuilt();
        if (_timeline.Count == 0 || _isFinished) return;

        double target = _script.NextStopTime() ?? _script.Length;
        SetPlayingCore(false, notify: true);

        if (!IsTravelEnabled)
        {
            AdvanceTo(target);
            _stepTarget = null;
            _isStepping = false;
            CheckFinished();
            SyncVisualStatus();
            InvalidateSurfaces();
            SyncChromeIfNeeded();
            UpdateLoop();
            return;
        }

        _stepTarget = target;
        _isStepping = true;
        SyncVisualStatus();
        InvalidateSurfaces();
        SyncChromeIfNeeded();
        UpdateLoop();
    }

    /// <summary>Rewinds to the start and resumes playing.</summary>
    public void Restart()
    {
        EnsureBuilt();
        if (_timeline.Count == 0) return;
        RestartCore(play: true);
    }

    /// <summary>Updates the playback speed multiplier (0..4).</summary>
    public void SetSpeed(double speed)
    {
        _userSetSpeed = true;
        _speed = ClampSpeed(speed);
        SyncChromeIfNeeded();
        UpdateLoop();
    }

    /// <summary>Jumps immediately to the finished state (used by Reduced motion and visual tests).</summary>
    public void JumpToEnd()
    {
        EnsureBuilt();
        if (_timeline.Count == 0) return;
        SetPlayingCore(false, notify: false);
        _stepTarget = null;
        _isStepping = false;
        AdvanceTo(_script.Length, animateBeats: false);
        _visual.SyncImmediate(_scene, _run, _wallTime);
        CheckFinished(invokeCallback: false);
        SyncVisualStatus(animate: false);
        InvalidateSurfaces();
        SyncChromeIfNeeded();
        UpdateLoop();
    }

    /// <summary>Deterministically advances story &amp; wall time by <paramref name="seconds"/> (useful for tests and snapshots).</summary>
    public void AdvanceStory(double seconds, bool animateBeats = true)
    {
        EnsureBuilt();
        if (_timeline.Count == 0 || seconds < 0) return;
        _wallTime += seconds;
        AdvanceTo(Math.Min(_storyTime + seconds, _script.Length), animateBeats: animateBeats && IsTravelEnabled);
        CheckFinished(invokeCallback: true);
        _visual.Prune(_wallTime);
        SyncVisualStatus(animate: animateBeats && IsTravelEnabled);
        InvalidateSurfaces();
        SyncChromeIfNeeded();
    }

    /// <summary>Programmatically highlights a station node for interactive inspection (or null to clear).</summary>
    public void SetHoveredStation(AgentLoopStation? station)
    {
        _visual.SetHoveredStation(station, _wallTime, Animates);
        RequestFrames(0.25);
        InvalidateSurfaces();
    }

    // ------------------------------------------------------------------ Story script & beats

    private void EnsureBuilt()
    {
        if (_built) return;
        _built = true;
        RebuildStoryCore();
    }

    private void RebuildStoryCore()
    {
        _script.Clear();
        if (Iterations is not null)
        {
            _isSample = false;
            _run = Iterations;
        }
        else
        {
            _isSample = true;
            _run = s_sampleRun;
        }

        var shapes = new AgentLoopShape[_run.Count];
        for (int i = 0; i < _run.Count; i++)
        {
            shapes[i] = new AgentLoopShape(_run[i].Calls.Count, _run[i].CheckPassed);
        }
        _timeline = AgentLoopTimeline.Build(shapes);

        for (int i = 0; i < _timeline.Count; i++)
        {
            int loop = i;
            var times = _timeline.Loops[i];
            _script.At(times.GatherAt, () => ArriveAtGather(loop));
            _script.At(times.BlockAt, () => AddBlock(loop));
            _script.At(times.GatherStop, static () => { }, isStop: true);
            _script.At(times.LeaveGather, () => LeaveStation(AgentLoopStation.Gather));
            _script.At(times.ActAt, () => ArriveStation(AgentLoopStation.Act, loop));
            for (int k = 0; k < times.CallIn.Length; k++)
            {
                int callIdx = k;
                _script.At(times.CallIn[k], () => DropCall(loop, callIdx));
                _script.At(times.Result[k], () => ResolveCall(loop, callIdx));
                _script.At(times.ResultStop(k), static () => { }, isStop: true);
            }
            _script.At(times.LeaveAct, () => LeaveStation(AgentLoopStation.Act));
            _script.At(times.VerifyAt, () => ArriveStation(AgentLoopStation.Verify, loop));
            _script.At(times.CheckIn, () => DropCheck(loop));
            _script.At(times.VerifyStop, static () => { }, isStop: true);
            _script.At(times.LeaveVerify, () => LeaveStation(AgentLoopStation.Verify));
        }

        if (_timeline.Count > 0)
        {
            _script.At(_timeline.End, FinishRun, isStop: true);
            _script.Length = _timeline.End;
        }

        ResetSceneCore(animate: false);
        _storyTime = 0;
        _canStep = _timeline.Count > 0;
    }

    private bool _beatAnimateOverride = true;

    private void ResetSceneCore(bool animate)
    {
        bool hadContent = _scene.HasStarted || _scene.Ending != AgentLoopEnding.None;
        _scene.Reset();
        _visual.Reset(_scene, _wallTime, animate && hadContent);
        if (animate && hadContent)
        {
            RequestFrames(0.6);
        }
    }

    private void RestartCore(bool play)
    {
        bool wasPlaying = _isPlaying;
        _script.Rewind();
        ResetSceneCore(animate: Animates);
        _storyTime = 0;
        _stepTarget = null;
        _loopWait = -1.0;
        _isStepping = false;
        _isFinished = false;
        _canStep = _timeline.Count > 0;
        _isPlaying = play && _timeline.Count > 0;
        if (_isPlaying != wasPlaying)
        {
            OnPlayingChanged?.Invoke(_isPlaying);
        }
        SyncVisualStatus();
        InvalidateSurfaces();
        SyncChromeIfNeeded();
        UpdateLoop();
    }

    private void ArriveAtGather(int loop)
    {
        bool anim = Animates && _beatAnimateOverride;
        _scene.Loop = loop;
        _scene[AgentLoopStation.Gather] = AgentLoopNodeState.Active;
        if (loop > 0)
        {
            _scene[AgentLoopStation.Act] = AgentLoopNodeState.Idle;
            _scene[AgentLoopStation.Verify] = AgentLoopNodeState.Idle;
        }
        _scene.HeadVisible = true;
        _visual.SetNodes(_scene, _wallTime, anim);
        _visual.OnLoop(loop + 1, _wallTime, anim);
        _visual.SetHead(true, _wallTime, anim);
        Beat(anim);
        OnStationChanged?.Invoke(loop, AgentLoopStation.Gather);
    }

    private void AddBlock(int loop)
    {
        if (loop >= _run.Count) return;
        bool anim = Animates && _beatAnimateOverride;
        var ctx = _run[loop].Gather;
        _scene.Blocks = loop + 1;
        _scene.FreshBlock = loop;
        _scene.Tokens += Math.Max(0, ctx.Tokens);
        _visual.AddBlock(loop, ctx, _scene, _wallTime, anim);
        Beat(anim);
    }

    private void ArriveStation(AgentLoopStation station, int loop)
    {
        bool anim = Animates && _beatAnimateOverride;
        _scene[station] = AgentLoopNodeState.Active;
        _visual.SetNodes(_scene, _wallTime, anim);
        Beat(anim);
        OnStationChanged?.Invoke(loop, station);
    }

    private void LeaveStation(AgentLoopStation station)
    {
        bool anim = Animates && _beatAnimateOverride;
        _scene[station] = AgentLoopNodeState.Visited;
        if (station == AgentLoopStation.Gather)
        {
            _scene.FreshBlock = -1;
        }
        _visual.SetNodes(_scene, _wallTime, anim);
        Beat(anim);
    }

    private void DropCall(int loop, int index)
    {
        if (loop >= _run.Count || index >= _run[loop].Calls.Count) return;
        bool anim = Animates && _beatAnimateOverride;
        var call = _run[loop].Calls[index];
        var chip = AgentLoopChipState.ForCall(call, _scene.NextSerial());
        _scene.CallChip = chip;
        _scene.LatestChip = chip;
        _visual.OnChip(chip, _scene, _wallTime, anim);
        Beat(anim);
    }

    private void ResolveCall(int loop, int index)
    {
        if (loop >= _run.Count || index >= _run[loop].Calls.Count) return;
        bool anim = Animates && _beatAnimateOverride;
        var call = _run[loop].Calls[index];
        if (_scene.CallChip is { } chip && ReferenceEquals(chip.Call, call))
        {
            chip.IsResolved = true;
            _visual.OnResolved(chip, _scene, _wallTime, anim);
        }
        Beat(anim);
    }

    private void DropCheck(int loop)
    {
        if (loop >= _run.Count) return;
        bool anim = Animates && _beatAnimateOverride;
        var check = _run[loop].Verify;
        var chip = AgentLoopChipState.ForCheck(check, _scene.NextSerial());
        _scene.CheckChip = chip;
        _scene.LatestChip = chip;
        _visual.OnChip(chip, _scene, _wallTime, anim);
        Beat(anim);
    }

    private void FinishRun()
    {
        bool anim = Animates && _beatAnimateOverride;
        _scene.Ending = _timeline.IsStopped ? AgentLoopEnding.Stopped : AgentLoopEnding.Done;
        _scene.HeadVisible = false;
        _scene.FreshBlock = -1;
        _visual.SetNodes(_scene, _wallTime, anim);
        _visual.SetHead(false, _wallTime, anim);
        _visual.SetDone(_scene.Ending == AgentLoopEnding.Done, _wallTime, anim);
        _visual.OnCenterEnding(_scene.Ending, _wallTime, anim);
        Beat(anim);
    }

    private void Beat(bool anim)
    {
        if (anim)
        {
            RequestFrames(1.0);
        }
    }

    private void RequestFrames(double seconds)
    {
        _framesUntil = Math.Max(_framesUntil, _wallTime + seconds);
        UpdateLoop();
    }

    // ------------------------------------------------------------------ Frame tick loop (ZERO DOM rebuilds)

    private bool WantsFrames()
    {
        if (!IsMounted) return false;
        if (_loopWait >= 0) return true;
        if (_stepTarget is not null) return true;
        if (_wallTime < _framesUntil) return true;
        if (_visual.IsAnimating(_wallTime)) return true;
        return _isPlaying && EffectiveSpeed > 0 && !_isFinished;
    }

    private void UpdateLoop()
    {
        if (WantsFrames())
        {
            ScheduleNextFrame();
        }
        else
        {
            _viewport?.Cancel();
            _timer?.Dispose();
            _timer = null;
        }
    }

    private Action? _onFrameTickAction;
    private Action? _onResizeSyncAction;
    private double _pendingResizeWidth;
    private double _pendingResizeHeight;

    private void ScheduleNextFrame()
    {
        if (_timer is not null || Root?.Clock is null || !IsMounted) return;
        _onFrameTickAction ??= OnFrameTick;
        _timer = Root.Clock.Schedule(s_frameStep, _onFrameTickAction);
    }

    private void OnFrameTick()
    {
        _timer = null;
        if (!IsMounted) return;

        if (DemoViewport.Enabled && _stepTarget is null &&
            (_viewport ??= new(_stageRef, UpdateLoop)).WaitIfHidden(Root))
            return;

        double dt = s_frameStep.TotalSeconds;
        _wallTime += dt;

        if (_loopWait >= 0)
        {
            _loopWait -= dt * Math.Max(EffectiveSpeed, 0.25);
            if (_loopWait < 0)
            {
                RestartCore(play: true);
                return;
            }
        }
        else if (_isPlaying || _stepTarget is not null)
        {
            double pace = _stepTarget is not null ? StepSpeed : EffectiveSpeed;
            double target = _storyTime + dt * pace;
            if (_stepTarget is { } step && target >= step)
            {
                target = step;
            }
            AdvanceTo(target, animateBeats: IsTravelEnabled);
            if (_stepTarget is { } reached && _storyTime >= reached)
            {
                _stepTarget = null;
                _isStepping = false;
            }
            CheckFinished(invokeCallback: true);
        }

        _visual.Prune(_wallTime);
        SyncVisualStatus();
        InvalidateSurfaces();
        SyncChromeIfNeeded();

        if (WantsFrames())
        {
            ScheduleNextFrame();
        }
    }

    private void AdvanceTo(double time, bool animateBeats = true)
    {
        if (time < _storyTime) return;
        _storyTime = time;
        bool prev = _beatAnimateOverride;
        _beatAnimateOverride = animateBeats;
        try
        {
            _script.RunTo(time);
        }
        finally
        {
            _beatAnimateOverride = prev;
        }
        _canStep = !_script.IsFinished || _storyTime < _script.Length;
    }

    private void CheckFinished(bool invokeCallback = true)
    {
        if (_isFinished || !_script.IsFinished || _storyTime < _script.Length || _timeline.Count == 0)
        {
            return;
        }
        _isFinished = true;
        _stepTarget = null;
        _isStepping = false;
        _canStep = false;

        if (IsLooping && _isPlaying)
        {
            _loopWait = 4.0;
        }
        else
        {
            SetPlayingCore(false, notify: invokeCallback);
        }
        SyncVisualStatus();
        if (invokeCallback)
        {
            OnFinished?.Invoke(Phase);
        }
    }

    private void SetPlayingCore(bool playing, bool notify)
    {
        bool next = playing && _timeline.Count > 0;
        if (_isPlaying == next) return;
        _isPlaying = next;
        SyncVisualStatus();
        if (notify)
        {
            OnPlayingChanged?.Invoke(_isPlaying);
        }
    }

    private AgentLoopPhase ComputePhase()
    {
        if (_scene.Ending == AgentLoopEnding.Done) return AgentLoopPhase.Done;
        if (_scene.Ending == AgentLoopEnding.Stopped) return AgentLoopPhase.Stopped;
        if (_timeline.Count > 0 && (_isPlaying || _isStepping)) return AgentLoopPhase.Running;
        return _scene.HasStarted ? AgentLoopPhase.Paused : AgentLoopPhase.Ready;
    }

    private void SyncVisualStatus(bool? animate = null)
    {
        _visual.SetStatusPhase(ComputePhase(), _wallTime, animate ?? Animates);
    }

    private void InvalidateSurfaces()
    {
        (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_statusRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void SyncChromeSnapshot()
    {
        _lastChromePlaying = _isPlaying && !_isFinished;
        _lastChromeFinished = _isFinished;
        _lastChromeCanStep = _canStep;
        _lastChromeCaption = CaptionText;
        _lastChromeSpeed = EffectiveSpeed;
    }

    private void SyncChromeIfNeeded()
    {
        bool curPlaying = _isPlaying && !_isFinished;
        string curCaption = CaptionText;
        double curSpeed = EffectiveSpeed;
        if (curPlaying != _lastChromePlaying
            || _isFinished != _lastChromeFinished
            || _canStep != _lastChromeCanStep
            || !string.Equals(curCaption, _lastChromeCaption, StringComparison.Ordinal)
            || Math.Abs(curSpeed - _lastChromeSpeed) > 0.001)
        {
            SyncChromeSnapshot();
            _chromeRev.Update(static v => v + 1);
        }
    }

    private void ScheduleResizeSync(double actualWidth, double requiredHeight)
    {
        if (_resizeScheduled || Root?.Clock is null || !IsMounted) return;
        if (Math.Abs(actualWidth - _measuredContentWidth) <= 1.5 && Math.Abs(requiredHeight - _stageHeight) <= 1.5)
        {
            return;
        }
        _resizeScheduled = true;
        _pendingResizeWidth = actualWidth;
        _pendingResizeHeight = requiredHeight;
        _onResizeSyncAction ??= OnResizeSyncTimer;
        _resizeTimer = Root.Clock.Schedule(TimeSpan.Zero, _onResizeSyncAction);
    }

    private void OnResizeSyncTimer()
    {
        _resizeTimer = null;
        _resizeScheduled = false;
        if (!IsMounted) return;
        _measuredContentWidth = _pendingResizeWidth;
        _stageHeight = _pendingResizeHeight;
        _chromeRev.Update(static v => v + 1);
    }

    private void HandleStagePointerMove(PointerEvent e)
    {
        if (_stageRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        float lx = e.Position.X - rect.X;
        float ly = e.Position.Y - rect.Y;
        var local = new Point(lx, ly);

        AgentLoopStation? hit = null;
        for (int i = 0; i < 3; i++)
        {
            if (_painter.LastStationHitBoxes[i].Contains(local))
            {
                hit = (AgentLoopStation)i;
                break;
            }
        }
        if (hit != _visual.HoveredStation)
        {
            _visual.SetHoveredStation(hit, _wallTime, Animates);
            RequestFrames(0.25);
            InvalidateSurfaces();
        }
    }

    private void HandleStagePointerLeave(PointerEvent _)
    {
        if (_visual.HoveredStation is null) return;
        _visual.SetHoveredStation(null, _wallTime, Animates);
        RequestFrames(0.25);
        InvalidateSurfaces();
    }

    private static double ClampSpeed(double value) => double.IsFinite(value) ? Math.Clamp(value, 0.0, 4.0) : 1.0;

    // ------------------------------------------------------------------ Build

    protected override Node Build()
    {
        _ = _chromeRev.Value;
        EnsureBuilt();
        RefreshLabels();
        _ = _playbacklabelsOverride is null ? AgentLoopPlaybackLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;

        var labels = EffectiveLabels;
        var playbackLabels = EffectivePlaybackLabels;
        bool isEmpty = _timeline.Count == 0;
        double effectiveCardWidth = Width is { } w && w > 0f ? w : (_measuredContentWidth + 50.0);
        double padding = AgentLoopGeometry.CardPadding(effectiveCardWidth);
        double contentW = Width is { } ew && ew > 0f ? Math.Max(160.0, ew - 2.0 * padding - 2.0) : _measuredContentWidth;
        bool showSpeedLabel = AgentLoopGeometry.ShowsSpeedLabel(contentW);

        // Header: Title + Status DrawingSurface (non-pill) + two-line Caption
        var statusSurface = new DrawingSurface(ctx =>
        {
            _painter.PaintStatus(
                ctx.DrawingContext,
                ctx.ContentBox,
                ctx.TextEngine,
                _visual,
                EffectiveLabels,
                ArcThemeManager.PeekTokens(),
                _wallTime,
                IsTravelEnabled);
        })
        {
            Ref = _statusRef,
            Width = 116f,
            Height = 22.4f,
            ClipToBounds = false,
            Style = "width: 116px; height: 22.4px;",
            Class = "block shrink-0",
        };
        statusSurface.Attributes["data-slot"] = "arc-agent-loop-status";

        var headerTopRow = new Div
        {
            Class = "flex items-center justify-between gap-3",
            Style = "min-height: 22.4px;",
            Children =
            [
                new UIText(Title)
                {
                    Class = "text-base font-medium text-foreground truncate",
                    Style = "line-height: 17.6px; letter-spacing: -0.16px; padding: 2px 0;",
                },
                statusSurface,
            ],
        };

        var caption = new Div
        {
            Class = "text-sm text-secondary",
            Style = "margin-top: 4px; min-height: 39.2px; line-height: 19.6px;",
            Children = [new UIText(CaptionText)],
        };
        caption.Attributes["data-slot"] = "arc-agent-loop-caption";

        // Unified Stage DrawingSurface (zero per-frame DOM rebuilds!)
        float stageH = MathF.Max(220f, MathF.Ceiling((float)_stageHeight));
        var stageSurface = new DrawingSurface(ctx =>
        {
            double reqH = _painter.PaintStage(
                ctx.DrawingContext,
                ctx.ContentBox,
                ctx.TextEngine,
                _scene,
                _visual,
                _timeline,
                _run,
                EffectiveModel,
                EffectiveLabels,
                ArcThemeManager.PeekTokens(),
                _storyTime,
                _wallTime,
                IsTravelEnabled);
            if (ctx.ContentBox.Width > 32f)
            {
                ScheduleResizeSync(ctx.ContentBox.Width, reqH);
            }
        })
        {
            Ref = _stageRef,
            Height = stageH,
            ClipToBounds = false,
            Style = FormattableString.Invariant($"width: 100%; height: {stageH:0.##}px;"),
            Class = "block w-full",
            OnPointerMove = HandleStagePointerMove,
            OnPointerLeave = HandleStagePointerLeave,
        };
        stageSurface.Attributes["data-slot"] = "arc-agent-loop-stage";

        var bodyStyle = FormattableString.Invariant(
            $"padding: {padding:0.##}px {padding:0.##}px {(AreControlsVisible ? 0.0 : padding):0.##}px {padding:0.##}px;");

        var bodyChildren = new NodeList(2)
        {
            new Div
            {
                Class = "flex flex-col",
                Children = [headerTopRow, caption],
            },
            new Div
            {
                Style = "margin-top: 20px; width: 100%;",
                Children = [stageSurface],
            },
        };

        var cardChildren = new NodeList(2)
        {
            new Div
            {
                Class = "flex flex-col w-full",
                Style = bodyStyle,
                Children = bodyChildren,
            },
        };

        // Footer: 3 round 36px icon buttons (Play/Pause, Step, Restart) + Speed SegmentedControl
        if (AreControlsVisible)
        {
            bool playingNow = _isPlaying && !_isFinished;
            var playGlyph = playingNow ? ArcIcons.Pause : ArcIcons.Play;
            string playAria = playingNow ? playbackLabels.Pause : (_isFinished ? playbackLabels.Replay : playbackLabels.Play);

            var playBtn = MakeRoundIconButton(playGlyph, playAria, "arc-agent-loop-play", disabled: isEmpty, onClick: () =>
            {
                if (_isPlaying && !_isFinished) Pause();
                else Play();
            });
            var stepBtn = MakeRoundIconButton(AgentLoopIcons.StepForward, playbackLabels.Step, "arc-agent-loop-step", disabled: isEmpty || !_canStep, onClick: StepForward);
            var restartBtn = MakeRoundIconButton(ArcIcons.RotateCcw, playbackLabels.Restart, "arc-agent-loop-restart", disabled: isEmpty, onClick: Restart);

            var btnGroup = new Div
            {
                Class = "flex items-center shrink-0",
                Style = "gap: 6px;",
                Children = [playBtn, stepBtn, restartBtn],
            };

            string speedVal = Math.Abs(EffectiveSpeed - 0.5) < 0.05
                ? "0.5"
                : Math.Abs(EffectiveSpeed - 2.0) < 0.05
                    ? "2"
                    : Math.Abs(EffectiveSpeed - 1.0) < 0.05 ? "1" : string.Empty;

            var speedControl = new ArcSegmentedControl
            {
                Options = s_speedOptions,
                Value = speedVal,
                Size = ControlSize.Small,
                Disabled = isEmpty,
                ValueChanged = val =>
                {
                    if (double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out double s))
                    {
                        SetSpeed(s);
                    }
                },
            };

            var speedChildren = new NodeList(2);
            if (showSpeedLabel)
            {
                speedChildren.Add(new UIText(labels.Speed)
                {
                    Class = "text-sm text-secondary select-none",
                    Style = "line-height: 19.6px;",
                });
            }
            speedChildren.Add(speedControl);

            var speedGroup = new Div
            {
                Class = "flex items-center shrink-0",
                Style = "gap: 12px;",
                Children = speedChildren,
            };

            var footerStyle = FormattableString.Invariant(
                $"margin-top: 20px; padding: 16px {padding:0.##}px {padding:0.##}px {padding:0.##}px;");

            var footer = new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-3 border-t border-border",
                Style = footerStyle,
                Children = [btnGroup, speedGroup],
            };
            footer.Attributes["data-slot"] = "arc-agent-loop-footer";
            cardChildren.Add(footer);
        }

        string widthStyle = Width is { } fixedW && fixedW > 0f
            ? FormattableString.Invariant($"width: {fixedW:0.##}px; max-width: {fixedW:0.##}px;")
            : "width: 100%; max-width: 744px;";

        var root = new Div
        {
            Style = widthStyle,
            Children = cardChildren,
        };

        return ArcSpecialParts.Style(
            root,
            "arc-agent-loop",
            "flex flex-col rounded-surface border border-border bg-surface text-foreground",
            Class,
            Rest);
    }

    private static UIButton MakeRoundIconButton(AwAUI.Svg.SvgDocument glyph, string ariaLabel, string slot, bool disabled, Action onClick)
    {
        var btn = new UIButton
        {
            AriaLabel = ariaLabel,
            Disabled = disabled,
            Class = ArcSpecialParts.Cn(
                "inline-flex items-center justify-center rounded-pill border border-border bg-surface text-foreground transition-colors outline-none select-none",
                "hover:bg-surface-muted hover:shadow-resting focus-visible:ring-2 focus-visible:ring-focus-ring",
                disabled ? "opacity-45 pointer-events-none" : "cursor-pointer"),
            Style = "width: 36px; height: 36px; min-width: 36px; padding: 0;",
            OnClick = _ =>
            {
                if (!disabled) onClick();
            },
            Children = [ArcSpecialParts.Glyph(glyph, "size-4 shrink-0 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["title"] = ariaLabel;
        btn.Attributes["data-slot"] = slot;
        return btn;
    }
}
