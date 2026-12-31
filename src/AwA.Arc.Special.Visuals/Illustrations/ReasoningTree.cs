using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.UI;
using ArcSegmentedControl = AwA.Arc.SegmentedControl;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Interactive Tree-of-Thoughts beam search explainer matching official <c>TKCode.Arc.ReasoningTree</c> 1:1:
/// each depth proposes candidate thoughts as horizontal S-curve cubic-Bézier edges (or indented rounded elbows in
/// narrow columns) draw out of their parents, scores them with bars filling while tabular digits count up, keeps the
/// best <see cref="BeamWidth"/> survivors and prunes the rest (fading to 40% while edges retract), expands survivors up
/// to depth 3, and illuminates the winning path from question to answer with a leading-head sheen, success settlement,
/// and tactile press micro-animation. All 60fps rendering runs via <see cref="DrawingSurface"/> +
/// <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class ReasoningTree : Component
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);
    private static readonly SegmentedOption[] s_beamOptions =
    [
        new("1", "1"),
        new("2", "2"),
        new("3", "3"),
    ];

    private static readonly SvgDocument s_stepForwardIcon = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"M10.029 4.285A2 2 0 0 0 7 6v12a2 2 0 0 0 3.029 1.715l9.997-5.998a2 2 0 0 0 .003-3.432z M3 4v16\"/></svg>");

    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _statusRef = new();
    private readonly State<int> _chromeRev = new(0);

    private readonly ReasoningTreeScene _scene = new();
    private readonly ReasoningTreeScript _script = new();
    private readonly ReasoningTreePainter _painter = new();

    private ReasoningTreeModel? _model;
    private ReasoningTreeResult[] _results = [];
    private ReasoningTreeResult? _result;
    private ReasoningThought? _answer;

    private string? _builtQuestion;
    private string? _builtQuestionDetail;
    private IReadOnlyList<ReasoningThought>? _builtThoughtsRef;
    private int _builtSeed;
    private bool _built;

    private int _activeBeamWidth = 2;
    private bool _userSetBeam;
    private int _activeSeed = 7;
    private bool _userSetSeed;

    private bool _isPlaying;
    private bool _isFinished;
    private bool _canStep = true;
    private bool _storyStarted;
    private double _storyTime;
    private double _wallTime;
    private double _framesUntil;
    private double _loopWait = -1.0;

    private int _hoveredNode = -1;
    private int _focusedNode = -1;
    private int _currentTabStop;
    private bool _stageHasFocus;
    private bool _keyboardFocusVisible;

    private double _measuredStageWidth = 694.0;
    private double _stageHeight = 394.0;
    private bool _resizeScheduled;
    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private IDisposable? _resizeTimer;

    // Chrome snapshot to avoid redundant DOM rebuilds
    private bool _lastChromePlaying;
    private bool _lastChromeFinished;
    private bool _lastChromeCanStep;
    private int _lastChromeBeam;

    // ------------------------------------------------------------------ Public Properties (backwards-compatible + official Arc parity)

    /// <summary>Header title (default "Tree of thoughts"; hidden on compact cards under 520px).</summary>
    public string Title { get; set; } = ReasoningTreeSamples.Title;

    /// <summary>Model name shown beside the sparkle mark in the header (default "Lumen 4").</summary>
    public string ModelName { get; set; } = ReasoningTreeSamples.ModelName;

    /// <summary>Short question on the root node (default photo archive sample question).</summary>
    public string Question { get; set; } = ReasoningTreeSamples.Question;

    /// <summary>Full question shown in the root's hover/focus tag; null uses the sample detail or <see cref="Question"/>.</summary>
    public string? QuestionDetail { get; set; }

    /// <summary>Depth-1 thoughts with nested children up to depth 3. Null or empty plays the built-in 21-thought archive move story.</summary>
    public IReadOnlyList<ReasoningThought>? Thoughts { get; set; }

    /// <summary>How many thoughts survive each depth (1 to 3, default 2).</summary>
    public int BeamWidth { get; set; } = 2;

    /// <summary>Seed for thoughts without an explicit score (default 7).</summary>
    public int Seed { get; set; } = 7;

    /// <summary>Starts playing automatically on mount in Full motion (default true).</summary>
    public bool AutoPlay { get; set; } = true;

    /// <summary>Restarts automatically 4 seconds after finishing (default false, matching official Arc).</summary>
    public bool IsLooping { get; set; }

    /// <summary>Story playback speed multiplier (0 to 4, default 1.0).</summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>Shows the playback and beam width footer (default true).</summary>
    public bool AreControlsVisible { get; set; } = true;

    /// <summary>Optional fixed card width in pixels (e.g. 360 for narrow outline layout). Default responsive up to 744px.</summary>
    public float? Width { get; set; }

    /// <summary>Optional override for the kept-thought / winning-path accent color (default <see cref="ArcDesignTokens.Series1"/>).</summary>
    public Color? AccentColor { get; set; }

    /// <summary>Optional customized or localized copy.</summary>
    private ReasoningTreeLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ReasoningTreeLabels Labels
    {
        get => _labelsOverride ?? ReasoningTreeLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>Optional customized or localized playback button labels.</summary>
    private ReasoningTreePlaybackLabels? _playbacklabelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ReasoningTreePlaybackLabels PlaybackLabels
    {
        get => _playbacklabelsOverride ?? ReasoningTreePlaybackLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _playbacklabelsOverride = value; }
    }

    /// <summary>Optional per-instance motion level override (e.g. <see cref="ArcMotionLevel.Reduced"/>).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Backwards-compatible callback invoked with the winning <see cref="ReasoningThought"/> when the search reaches its answer.</summary>
    public Action<ReasoningThought>? OnAnswered { get; set; }

    /// <summary>Official Arc detailed callback invoked with answer, winning path, beam width, and effective score.</summary>
    public Action<ReasoningTreeAnsweredEventArgs>? OnAnsweredDetail { get; set; }

    /// <summary>Invoked whenever the user or code changes the active beam width (1..3).</summary>
    public Action<int>? OnBeamWidthChanged { get; set; }

    /// <summary>Invoked whenever <see cref="IsPlaying"/> changes.</summary>
    public Action<bool>? OnPlayingChanged { get; set; }

    /// <summary>Invoked on mount with this live <see cref="ReasoningTree"/> instance for imperative control.</summary>
    public Action<ReasoningTree>? OnReady { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Public Live State

    public ReasoningThought? Answer => _answer;
    public bool IsPlaying => _isPlaying;
    public bool IsFinished => _isFinished;
    public bool CanStep => _canStep;
    public int ActiveBeamWidth => _userSetBeam ? _activeBeamWidth : ClampBeam(BeamWidth);
    public int ActiveSeed => _userSetSeed ? _activeSeed : Seed;
    public double StoryTime => _storyTime;
    public int HoveredNodeIndex => _hoveredNode;
    public int FocusedNodeIndex => _focusedNode;
    public int ActiveTagNodeIndex => _hoveredNode >= 0 ? _hoveredNode : _focusedNode;

    internal ReasoningTreeModel? SearchModel => _model;
    internal ReasoningTreeResult? Result => _result;
    internal ReasoningTreeScene Scene => _scene;
    internal ReasoningTreePainter Painter => _painter;

    private ReasoningTreeLabels EffectiveLabels =>
        _labelsOverride ?? ReasoningTreeLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    private ReasoningTreePlaybackLabels EffectivePlaybackLabels =>
        _playbacklabelsOverride ?? ReasoningTreePlaybackLabels.ResolveCached(ArcLocalization.ResolveManager(this));
    private ArcMotionLevel EffectiveMotion => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;
    private bool IsTravelEnabled => EffectiveMotion == ArcMotionLevel.Full;
    private bool Animates => IsTravelEnabled && IsMounted;
    private double EffectiveSpeed => double.IsFinite(Speed) ? Math.Clamp(Speed, 0.0, 4.0) : 1.0;

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        _activeBeamWidth = ClampBeam(BeamWidth);
        _activeSeed = Seed;

        if (Width is { } explicitW && explicitW > 0f)
        {
            double pad = explicitW < ReasoningTreeLayout.CompactCardWidth ? 16.0 : 24.0;
            _measuredStageWidth = Math.Max(160.0, explicitW - 2.0 * pad - 2.0);
        }

        EnsureBuilt();
        _stageHeight = _painter.DesiredHeight(_measuredStageWidth, _wallTime);

        if (_model is { ThoughtCount: > 0 })
        {
            if (!IsTravelEnabled)
            {
                // Reduced / Off motion opens directly on the finished search (official Explainer behavior)
                JumpToEnd();
            }
            else if (AutoPlay)
            {
                SetPlayingCore(true, notify: false);
            }
        }

        UpdateStatusSnapshot(animate: false);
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

    // ------------------------------------------------------------------ Public Imperative API

    public void Play()
    {
        EnsureBuilt();
        if (_model is null || _model.ThoughtCount == 0) return;
        _storyStarted = true;
        if (_isFinished)
        {
            RestartCore(play: true);
            return;
        }
        SetPlayingCore(true, notify: true);
        UpdateStatusSnapshot(animate: Animates);
        SyncChromeIfNeeded();
        UpdateLoop();
    }

    public void Pause()
    {
        if (!_isPlaying) return;
        SetPlayingCore(false, notify: true);
        UpdateStatusSnapshot(animate: Animates);
        SyncChromeIfNeeded();
        UpdateLoop();
    }

    /// <summary>
    /// Advances to the next beat stop immediately and animates that beat's channels from there
    /// (official <c>ReasoningTree.StepsPlayThrough == false</c> behavior).
    /// </summary>
    public void StepForward()
    {
        EnsureBuilt();
        if (_model is null || _model.ThoughtCount == 0 || _isFinished) return;
        _storyStarted = true;
        double target = _script.NextStopTime() ?? _script.Length;
        SetPlayingCore(false, notify: true);
        AdvanceTo(target, animateBeats: Animates);
        CheckFinished();
        UpdateStatusSnapshot(animate: Animates);
        SyncChromeIfNeeded();
        UpdateLoop();
    }

    public void Restart()
    {
        EnsureBuilt();
        _storyStarted = true;
        RestartCore(play: true);
    }

    public void SetBeamWidth(int beamWidth)
    {
        int clamped = ClampBeam(beamWidth);
        bool changed = clamped != ActiveBeamWidth;
        _userSetBeam = true;
        _activeBeamWidth = clamped;
        if (!changed && _built) return;

        OnBeamWidthChanged?.Invoke(clamped);

        if (!_built)
        {
            EnsureBuilt();
            return;
        }

        if (IsTravelEnabled)
        {
            RestartCore(play: true);
        }
        else if (_storyStarted || _isFinished)
        {
            RestartCore(play: false);
            JumpToEnd();
        }
        else
        {
            RestartCore(play: false);
        }
    }

    public void SetSeed(int seed)
    {
        if (_userSetSeed && _activeSeed == seed && _built) return;
        _userSetSeed = true;
        _activeSeed = seed;
        if (!_built)
        {
            EnsureBuilt();
            return;
        }
        bool wasFinished = _isFinished;
        bool wasPlaying = _isPlaying;
        RebuildModel();
        if (wasFinished && !IsTravelEnabled)
        {
            RestartCore(play: false);
            JumpToEnd();
        }
        else
        {
            RestartCore(play: wasPlaying || (AutoPlay && IsTravelEnabled));
        }
    }

    public void JumpToEnd()
    {
        EnsureBuilt();
        if (_model is null || _model.ThoughtCount == 0) return;
        _storyStarted = true;
        SetPlayingCore(false, notify: false);
        AdvanceTo(_script.Length, animateBeats: false);
        CheckFinished();
        UpdateStatusSnapshot(animate: false);
        SyncChromeIfNeeded();
        InvalidateSurfaces();
        UpdateLoop();
    }

    /// <summary>Advances the story clock deterministically by <paramref name="seconds"/> (useful in tests and snapshots).</summary>
    public void AdvanceStory(double seconds, bool animateBeats = true)
    {
        EnsureBuilt();
        if (seconds < 0) return;
        _storyStarted = true;
        AdvanceTo(_storyTime + seconds, animateBeats: animateBeats && IsTravelEnabled);
        CheckFinished();
        UpdateStatusSnapshot(animate: animateBeats && IsTravelEnabled);
        SyncChromeIfNeeded();
        InvalidateSurfaces();
        UpdateLoop();
    }

    /// <summary>Sets the hovered node index (-1 clears hover), triggering the floating inspection tag &amp; border emphasis.</summary>
    public void SetHoveredNode(int index)
    {
        if (index >= 0 && (_model is null || index >= _model.Nodes.Count || (index > 0 && !_scene.Nodes[index].IsShown)))
        {
            index = -1;
        }
        if (index == _hoveredNode) return;
        _hoveredNode = index;
        UpdateActiveTag();
    }

    // ------------------------------------------------------------------ Model, Script & Beats

    private static int ClampBeam(int value) => Math.Clamp(value, ReasoningTreeSearch.MinBeamWidth, ReasoningTreeSearch.MaxBeamWidth);

    private IEnumerable<ReasoningThought> EffectiveThoughts() =>
        Thoughts is { Count: > 0 } t ? t : ReasoningTreeSamples.CreateThoughts();

    private string EffectiveDetail()
    {
        if (!string.IsNullOrWhiteSpace(QuestionDetail))
        {
            return QuestionDetail!;
        }
        return string.Equals(Question, ReasoningTreeSamples.Question, StringComparison.Ordinal)
            ? ReasoningTreeSamples.QuestionDetail
            : Question;
    }

    private void EnsureBuilt()
    {
        int desiredBeam = ActiveBeamWidth;
        int desiredSeed = ActiveSeed;
        bool dataChanged = !_built
            || !string.Equals(_builtQuestion, Question, StringComparison.Ordinal)
            || !string.Equals(_builtQuestionDetail, QuestionDetail, StringComparison.Ordinal)
            || !ReferenceEquals(_builtThoughtsRef, Thoughts)
            || _builtSeed != desiredSeed;

        if (dataChanged)
        {
            RebuildModel();
            RebuildStoryScript(desiredBeam);
            ResetSceneCore(animate: false);
            return;
        }

        if (_result is null || _result.BeamWidth != desiredBeam)
        {
            RebuildStoryScript(desiredBeam);
            ResetSceneCore(animate: false);
        }
    }

    private void RebuildModel()
    {
        _built = true;
        _builtQuestion = Question;
        _builtQuestionDetail = QuestionDetail;
        _builtThoughtsRef = Thoughts;
        _builtSeed = ActiveSeed;

        _model = ReasoningTreeModel.Build(Question ?? string.Empty, EffectiveDetail(), EffectiveThoughts(), _builtSeed);
        _results =
        [
            ReasoningTreeSearch.Run(_model, 1),
            ReasoningTreeSearch.Run(_model, 2),
            ReasoningTreeSearch.Run(_model, 3),
        ];
    }

    private void RebuildStoryScript(int beamWidth)
    {
        _result = _results[ClampBeam(beamWidth) - 1];
        _painter.SetModel(_model!, _results, _result, EffectiveLabels, _wallTime, Animates);
        _script.Clear();
        double t = ReasoningTreeScene.ReadBeat;
        foreach (var depth in _result.Depths)
        {
            var d = depth;
            _script.At(t, () => OnPropose(d), isStop: true);
            t += ReasoningTreeScene.ProposeBeat;
            _script.At(t, () => OnScore(d), isStop: true);
            t += ReasoningTreeScene.ScoreBeat;
            if (d.IsFinal)
            {
                _script.At(t, OnAnswerBeat, isStop: true);
            }
            else
            {
                _script.At(t, () => OnKeep(d), isStop: true);
                t += ReasoningTreeScene.KeepBeat;
            }
        }
    }

    private bool _beatAnimate = true;

    private void ResetSceneCore(bool animate)
    {
        _scene.Reset(_model!.Nodes.Count, _wallTime, animate);
        _answer = null;
        _storyTime = 0.0;
        _loopWait = -1.0;
        _isFinished = false;
        _canStep = !_script.IsFinished;
        if (_hoveredNode > 0) _hoveredNode = -1;
        if (_focusedNode > 0) _focusedNode = -1;
        _currentTabStop = 0;
        _painter.SetActiveTag(ActiveTagNodeIndex, _wallTime);
        _painter.SyncAfterBeat(_scene, _wallTime, animate);
        UpdateStatusSnapshot(animate);
        RequestBusyFrames();
    }

    private void RestartCore(bool play)
    {
        EnsureBuilt();
        RebuildStoryScript(ActiveBeamWidth);
        _script.Rewind();
        ResetSceneCore(animate: Animates);
        SetPlayingCore(play, notify: true);
        UpdateStatusSnapshot(animate: Animates);
        SyncChromeIfNeeded();
        InvalidateSurfaces();
        UpdateLoop();
    }

    private void OnPropose(ReasoningTreeDepth depth)
    {
        _storyStarted = true;
        _scene.Propose(_model!, depth, _wallTime, _beatAnimate, _painter.IsWide);
        AfterBeat();
    }

    private void OnScore(ReasoningTreeDepth depth)
    {
        _storyStarted = true;
        _scene.Score(_model!, depth, _wallTime, _beatAnimate);
        AfterBeat();
    }

    private void OnKeep(ReasoningTreeDepth depth)
    {
        _storyStarted = true;
        _scene.Keep(depth, EffectiveLabels.KeptCount(depth.Kept.Length, depth.Candidates.Length), _wallTime, _beatAnimate);
        AfterBeat();
    }

    private void OnAnswerBeat()
    {
        _storyStarted = true;
        var result = _result!;
        var model = _model!;
        var last = result.Depths[^1];
        _scene.Answer(result, EffectiveLabels.BestOf(last.Candidates.Length), _wallTime, _beatAnimate);
        AfterBeat();

        var answerNode = model.Nodes[result.Answer];
        _answer = answerNode.Thought;
        if (answerNode.Thought is { } thought)
        {
            OnAnswered?.Invoke(thought);
            if (OnAnsweredDetail is not null)
            {
                var path = result.Path.Select(i => model.Nodes[i].Thought).OfType<ReasoningThought>().ToArray();
                OnAnsweredDetail.Invoke(new ReasoningTreeAnsweredEventArgs(thought, path, result.BeamWidth, answerNode.Score));
            }
        }
    }

    private void AfterBeat()
    {
        _painter.SyncAfterBeat(_scene, _wallTime, _beatAnimate);
        UpdateStatusSnapshot(_beatAnimate);
        RequestBusyFrames();
        InvalidateSurfaces();
    }

    private void AdvanceTo(double targetTime, bool animateBeats)
    {
        if (targetTime < _storyTime) return;
        _storyTime = targetTime;
        bool prevAnim = _beatAnimate;
        _beatAnimate = animateBeats;
        try
        {
            _script.RunTo(targetTime);
        }
        finally
        {
            _beatAnimate = prevAnim;
        }
        _canStep = !_script.IsFinished || _storyTime < _script.Length;
    }

    private void CheckFinished()
    {
        if (_isFinished || !_script.IsFinished || _storyTime < _script.Length - 1e-9)
        {
            return;
        }
        _isFinished = true;
        _canStep = false;
        bool loop = IsLooping && _isPlaying;
        if (loop)
        {
            _loopWait = 4.0;
        }
        else
        {
            SetPlayingCore(false, notify: true);
        }
        UpdateStatusSnapshot(animate: Animates);
        SyncChromeIfNeeded();
    }

    private void UpdateStatusSnapshot(bool animate)
    {
        var labels = EffectiveLabels;
        ReasoningTreeStatusSnapshot next;
        if (_model is null || _model.ThoughtCount == 0)
        {
            next = new(labels.NothingToSearch, ReasoningTreeStatusIcon.None, ReasoningTreeStatusTone.Muted, 14f, false);
        }
        else
        {
            var depth = _result?.DepthOf(_scene.BeatDepth);
            int candidates = depth?.Candidates.Length ?? 0;
            int kept = depth?.Kept.Length ?? 0;
            if (_scene.Beat == ReasoningTreeBeat.Answer)
            {
                next = new(labels.AnswerFound, ReasoningTreeStatusIcon.CircleCheck, ReasoningTreeStatusTone.Success, 14f, false);
            }
            else if (_isPlaying)
            {
                string text = _scene.Beat switch
                {
                    ReasoningTreeBeat.Propose => labels.Proposing(candidates),
                    ReasoningTreeBeat.Score => labels.Scoring(candidates),
                    ReasoningTreeBeat.Keep => labels.Keeping(kept),
                    _ => labels.Reading,
                };
                next = new(text, ReasoningTreeStatusIcon.None, ReasoningTreeStatusTone.Neutral, 14f, true);
            }
            else if (_scene.Beat == ReasoningTreeBeat.Ready)
            {
                next = new(labels.Ready, ReasoningTreeStatusIcon.None, ReasoningTreeStatusTone.Neutral, 14f, false);
            }
            else
            {
                string text = _scene.Beat switch
                {
                    ReasoningTreeBeat.Propose => labels.Proposed(candidates),
                    ReasoningTreeBeat.Score => labels.Scored(candidates),
                    _ => labels.KeptBest(kept),
                };
                next = new(text, ReasoningTreeStatusIcon.Pause, ReasoningTreeStatusTone.Muted, 12f, false);
            }
        }
        _painter.SetStatus(next, _wallTime, animate);
        if (animate)
        {
            RequestFrames(0.22);
        }
    }

    // ------------------------------------------------------------------ Animation Loop (Zero DOM Rebuild)

    private void SetPlayingCore(bool playing, bool notify)
    {
        if (_isPlaying == playing) return;
        _isPlaying = playing;
        if (notify)
        {
            OnPlayingChanged?.Invoke(playing);
        }
    }

    private void RequestFrames(double seconds)
    {
        _framesUntil = Math.Max(_framesUntil, _wallTime + seconds);
        UpdateLoop();
    }

    private void RequestBusyFrames()
    {
        double rem = _painter.RemainingAnimationSeconds(_scene, _wallTime, Animates);
        if (rem > 0)
        {
            _framesUntil = Math.Max(_framesUntil, _wallTime + rem + 0.05);
        }
    }

    private bool WantsFrames()
    {
        if (!IsMounted) return false;
        if (_loopWait >= 0.0) return true;
        if (_isPlaying && EffectiveSpeed > 0.0 && !_isFinished) return true;
        if (_wallTime < _framesUntil) return true;
        return false;
    }

    private Action? _onFrameTickAction;
    private Action? _onResizeSyncAction;
    private double _pendingResizeWidth;
    private double _pendingResizeHeight;

    private void UpdateLoop()
    {
        if (WantsFrames())
        {
            if (_timer is null && Root?.Clock is { } clock)
            {
                _onFrameTickAction ??= OnFrameTick;
                _timer = clock.Schedule(s_frameStep, _onFrameTickAction);
            }
        }
        else
        {
            _viewport?.Cancel();
            _timer?.Dispose();
            _timer = null;
        }
    }

    private void OnFrameTick()
    {
        _timer = null;
        if (!IsMounted) return;

        if (DemoViewport.Enabled && (_viewport ??= new(_stageRef, UpdateLoop)).WaitIfHidden(Root))
            return;

        double dt = s_frameStep.TotalSeconds;
        _wallTime += dt;

        if (_loopWait >= 0.0)
        {
            _loopWait -= dt * Math.Max(EffectiveSpeed, 0.25);
            if (_loopWait < 0.0)
            {
                RestartCore(play: true);
                return;
            }
        }
        else if (_isPlaying && EffectiveSpeed > 0.0 && !_isFinished)
        {
            double target = _storyTime + dt * EffectiveSpeed;
            AdvanceTo(target, animateBeats: Animates);
            CheckFinished();
        }

        double rem = _painter.RemainingAnimationSeconds(_scene, _wallTime, Animates);
        if (rem > 0)
        {
            _framesUntil = Math.Max(_framesUntil, _wallTime + rem);
        }

        InvalidateSurfaces();
        SyncChromeIfNeeded();
        UpdateLoop();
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
        _lastChromeBeam = ActiveBeamWidth;
    }

    private void SyncChromeIfNeeded()
    {
        bool playingNow = _isPlaying && !_isFinished;
        if (playingNow != _lastChromePlaying
            || _isFinished != _lastChromeFinished
            || _canStep != _lastChromeCanStep
            || ActiveBeamWidth != _lastChromeBeam)
        {
            SyncChromeSnapshot();
            _chromeRev.Update(static v => v + 1);
        }
    }

    private void ScheduleResizeSync(double actualWidth, double requiredHeight)
    {
        if (Math.Abs(actualWidth - _measuredStageWidth) < 1.0 && Math.Abs(requiredHeight - _stageHeight) < 1.0)
        {
            return;
        }
        if (_resizeScheduled || Root?.Clock is not { } clock) return;
        _resizeScheduled = true;
        _pendingResizeWidth = actualWidth;
        _pendingResizeHeight = requiredHeight;
        _resizeTimer?.Dispose();
        _onResizeSyncAction ??= OnResizeSyncTimer;
        _resizeTimer = clock.Schedule(TimeSpan.FromMilliseconds(1), _onResizeSyncAction);
    }

    private void OnResizeSyncTimer()
    {
        _resizeTimer = null;
        _resizeScheduled = false;
        if (!IsMounted) return;
        _measuredStageWidth = _pendingResizeWidth;
        _stageHeight = _pendingResizeHeight;
        _chromeRev.Update(static v => v + 1);
    }

    // ------------------------------------------------------------------ Pointer & Keyboard Tree Inspection

    private void UpdateActiveTag()
    {
        int next = _hoveredNode >= 0 ? _hoveredNode : _focusedNode;
        int prev = _painter.IsWide || true ? ActiveTagNodeIndex : -1;
        _ = prev;
        if (_model is not null)
        {
            for (int i = 0; i < _scene.Nodes.Length; i++)
            {
                bool emphasized = i == next;
                double target = emphasized ? 1.0 : 0.0;
                if (Math.Abs(_scene.Nodes[i].Hover.Target - target) > 0.01)
                {
                    _scene.SetHover(i, emphasized, _wallTime, Animates);
                }
            }
        }
        _painter.SetActiveTag(next, _wallTime);
        RequestFrames(0.25);
        InvalidateSurfaces();
    }

    private void HandleStagePointerMove(PointerEvent e)
    {
        if (_stageRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        var local = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        int hit = _painter.HitTestNode(local, _scene, _wallTime);
        if (hit != _hoveredNode)
        {
            _hoveredNode = hit;
            UpdateActiveTag();
        }
    }

    private void HandleStagePointerDown(PointerEvent e)
    {
        if (_stageRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        var local = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        int hit = _painter.HitTestNode(local, _scene, _wallTime);
        _keyboardFocusVisible = false;
        if (hit >= 0)
        {
            _focusedNode = hit;
            _currentTabStop = hit;
            UpdateActiveTag();
        }
        else if (_focusedNode >= 0)
        {
            _focusedNode = -1;
            UpdateActiveTag();
        }
    }

    private void HandleStagePointerLeave(PointerEvent _)
    {
        if (_hoveredNode < 0) return;
        _hoveredNode = -1;
        UpdateActiveTag();
    }

    private void HandleStageFocus(FocusEvent _)
    {
        _stageHasFocus = true;
        _keyboardFocusVisible = true;
        if (_focusedNode < 0)
        {
            _focusedNode = IsShownNode(_currentTabStop) ? _currentTabStop : 0;
        }
        UpdateActiveTag();
    }

    private void HandleStageBlur(FocusEvent _)
    {
        _stageHasFocus = false;
        _keyboardFocusVisible = false;
        if (_focusedNode >= 0)
        {
            _focusedNode = -1;
            UpdateActiveTag();
        }
    }

    private void HandleStageKeyDown(KeyEvent e)
    {
        if (_model is null) return;
        int from = _focusedNode >= 0 && IsShownNode(_focusedNode) ? _focusedNode : _currentTabStop;
        if (!IsShownNode(from)) from = 0;

        int target = e.Key switch
        {
            "ArrowUp" => StepNode(from, -1),
            "ArrowDown" => StepNode(from, 1),
            "ArrowRight" => BestChildNode(from),
            "ArrowLeft" => from > 0 ? _model.Nodes[from].Parent : -1,
            "Home" => 0,
            "End" => LastNode(),
            "Escape" => -3,
            _ => -2,
        };

        if (target == -2) return;
        e.PreventDefault();

        if (target == -3)
        {
            _focusedNode = -1;
            _hoveredNode = -1;
            _keyboardFocusVisible = false;
            UpdateActiveTag();
            return;
        }

        if (target >= 0)
        {
            _focusedNode = target;
            _currentTabStop = target;
            _keyboardFocusVisible = true;
            UpdateActiveTag();
        }
    }

    private bool IsShownNode(int index) =>
        index >= 0 && index < _scene.Nodes.Length && (index == 0 || _scene.Nodes[index].IsShown);

    private int StepNode(int from, int direction)
    {
        if (_model is null) return -1;
        List<int> list;
        if (_painter.IsWide)
        {
            int depth = _model.Nodes[from].Depth;
            list = _model.Nodes
                .Where(n => n.Depth == depth && IsShownNode(n.Index))
                .Select(n => n.Index)
                .OrderBy(i => _painter.RectOf(i).Y)
                .ThenBy(i => i)
                .ToList();
        }
        else
        {
            list = _painter.OutlineOrder.Where(IsShownNode).ToList();
        }
        int at = list.IndexOf(from);
        int next = at + direction;
        return at < 0 || next < 0 || next >= list.Count ? -1 : list[next];
    }

    private int BestChildNode(int from)
    {
        if (_model is null) return -1;
        var children = _model.Nodes[from].Children.Where(IsShownNode).ToList();
        if (children.Count == 0) return -1;
        foreach (int child in children)
        {
            if (_scene.Nodes[child].Fate is ReasoningThoughtFate.OnPath or ReasoningThoughtFate.Answer)
            {
                return child;
            }
        }
        var scored = children.Where(c => _scene.Nodes[c].Fate is not ReasoningThoughtFate.Candidate).ToList();
        return scored.Count > 0 ? ReasoningTreeSearch.Best(_model, scored) : children[0];
    }

    private int LastNode()
    {
        if (_model is null) return -1;
        for (int i = 1; i < _scene.Nodes.Length; i++)
        {
            if (_scene.Nodes[i].Fate == ReasoningThoughtFate.Answer)
            {
                return i;
            }
        }
        var shown = _model.Nodes.Where(n => n.Index > 0 && IsShownNode(n.Index)).ToList();
        if (shown.Count == 0) return 0;
        int deepest = shown.Max(n => n.Depth);
        return shown
            .Where(n => n.Depth == deepest)
            .OrderBy(n => _painter.IsWide ? _painter.RectOf(n.Index).Y : Array.IndexOf(_painter.OutlineOrder, n.Index))
            .First().Index;
    }

    // ------------------------------------------------------------------ Build (Official ReasoningTreeTheme 1:1)

    protected override Node Build()
    {
        _ = _chromeRev.Value;
        _ = _labelsOverride is null ? ReasoningTreeLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        EnsureBuilt();
        _ = _playbacklabelsOverride is null ? ReasoningTreePlaybackLabels.ResolveCached(ArcLocalization.ResolveManager(this)) : null;
        _painter.SetLabels(EffectiveLabels);

        var labels = EffectiveLabels;
        var playbackLabels = EffectivePlaybackLabels;
        bool isEmpty = _model is null || _model.ThoughtCount == 0;

        double estimatedCardWidth = Width is { } fw && fw > 0f ? fw : (_measuredStageWidth + 50.0);
        bool isCompact = estimatedCardWidth < ReasoningTreeLayout.CompactCardWidth;
        bool isTiny = estimatedCardWidth < ReasoningTreeLayout.TinyCardWidth;
        double padX = isCompact ? 16.0 : 24.0;
        double padTop = isCompact ? 16.0 : 20.0;
        double padBottom = AreControlsVisible ? 0.0 : padTop;

        // Header: [ModelLabel (Sparkles + ModelName) + Title (hidden < 520px)]   [Right-aligned Status DrawingSurface]
        var leftHeaderChildren = new NodeList(2);
        if (!string.IsNullOrEmpty(ModelName))
        {
            var mark = ArcSpecialParts.Glyph(ArcIcons.Sparkles, "size-4 shrink-0 pointer-events-none");
            var tokens = ArcThemeManager.PeekTokens();
            mark.Style = $"color: {ArcSpecialParts.CssColor(AccentColor ?? tokens.Series1)};";
            leftHeaderChildren.Add(new Div
            {
                Class = "inline-flex items-center shrink-0",
                Style = "gap: 6px;",
                Children =
                [
                    mark,
                    new UIText(ModelName)
                    {
                        Class = "text-sm font-medium text-foreground truncate",
                        Style = "line-height: 20px;",
                    },
                ],
            });
        }
        if (!isCompact && !string.IsNullOrEmpty(Title))
        {
            leftHeaderChildren.Add(new UIText(Title)
            {
                Class = "text-sm text-muted truncate",
                Style = "line-height: 20px;",
            });
        }

        var statusSurface = new DrawingSurface(ctx =>
        {
            _painter.PaintStatus(
                ctx.DrawingContext,
                ctx.ContentBox,
                ctx.TextEngine,
                ArcThemeManager.PeekTokens(),
                _wallTime,
                IsTravelEnabled);
        })
        {
            Ref = _statusRef,
            Width = 176f,
            Height = 24f,
            ClipToBounds = false,
            Style = "width: 176px; height: 24px;",
            Class = "block shrink-0",
        };
        statusSurface.Attributes["data-slot"] = "arc-reasoning-tree-status";

        var header = new Div
        {
            Class = "flex items-center justify-between w-full",
            Style = "height: 24px;",
            Children =
            [
                new Div
                {
                    Class = "flex items-center min-w-0 flex-1 overflow-hidden",
                    Style = "gap: 8px;",
                    Children = leftHeaderChildren,
                },
                new Div
                {
                    Class = "flex items-center justify-end shrink-0",
                    Style = "margin-left: 12px;",
                    Children = [statusSurface],
                },
            ],
        };

        // Main Tree Stage DrawingSurface (zero per-frame DOM rebuilds, ClipToBounds = false for floating inspection tags)
        float stageH = MathF.Max(114f, MathF.Ceiling((float)_stageHeight));
        var stageSurface = new DrawingSurface(ctx =>
        {
            double reqH = _painter.PaintStage(
                ctx.DrawingContext,
                ctx.ContentBox,
                ctx.TextEngine,
                _scene,
                ArcThemeManager.PeekTokens(),
                AccentColor,
                _focusedNode,
                _stageHasFocus && _keyboardFocusVisible,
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
            TabIndex = 0,
            Style = FormattableString.Invariant($"width: 100%; height: {stageH:0.##}px;"),
            Class = "block w-full outline-none",
            OnPointerMove = HandleStagePointerMove,
            OnPointerDown = HandleStagePointerDown,
            OnPointerLeave = HandleStagePointerLeave,
            OnFocus = HandleStageFocus,
            OnBlur = HandleStageBlur,
            OnKeyDown = HandleStageKeyDown,
        };
        stageSurface.Attributes["data-slot"] = "arc-reasoning-tree-stage";
        stageSurface.Attributes["role"] = "tree";
        stageSurface.Attributes["aria-label"] = labels.TreeName(EffectiveDetail());

        var bodyStyle = FormattableString.Invariant($"padding: {padTop:0.##}px {padX:0.##}px {padBottom:0.##}px {padX:0.##}px;");
        var body = new Div
        {
            Class = "flex flex-col w-full",
            Style = bodyStyle,
            Children =
            [
                header,
                new Div
                {
                    Style = "margin: 20px 0; width: 100%;",
                    Children = [stageSurface],
                },
            ],
        };

        var cardChildren = new NodeList(2) { body };

        // Footer: full-bleed 1px top rule, Transport buttons (Play/Pause, Step, Restart) + Beam width SegmentedControl (1 | 2 | 3)
        if (AreControlsVisible)
        {
            bool playingNow = _isPlaying && !_isFinished;
            var playGlyph = playingNow ? ArcIcons.Pause : ArcIcons.Play;
            string playAria = playingNow ? playbackLabels.Pause : (_isFinished ? playbackLabels.Replay : playbackLabels.Play);

            var playBtn = MakeRoundIconButton(playGlyph, playAria, "arc-reasoning-tree-play", disabled: isEmpty, onClick: () =>
            {
                if (_isPlaying && !_isFinished) Pause();
                else Play();
            });
            var stepBtn = MakeRoundIconButton(s_stepForwardIcon, playbackLabels.Step, "arc-reasoning-tree-step", disabled: isEmpty || !_canStep, onClick: StepForward);
            var restartBtn = MakeRoundIconButton(ArcIcons.RotateCcw, playbackLabels.Restart, "arc-reasoning-tree-restart", disabled: isEmpty, onClick: Restart);

            var transportGroup = new Div
            {
                Class = "flex items-center shrink-0",
                Style = "gap: 8px;",
                Children = [playBtn, stepBtn, restartBtn],
            };
            transportGroup.Attributes["role"] = "group";
            transportGroup.Attributes["aria-label"] = labels.PlaybackGroup;

            string beamValue = ActiveBeamWidth.ToString(CultureInfo.InvariantCulture);
            var beamControl = new ArcSegmentedControl
            {
                Options = s_beamOptions,
                Value = beamValue,
                Size = ControlSize.Small,
                Disabled = isEmpty,
                ValueChanged = val =>
                {
                    if (int.TryParse(val, NumberStyles.Integer, CultureInfo.InvariantCulture, out int bw))
                    {
                        SetBeamWidth(bw);
                    }
                },
            };

            var beamGroup = new Div
            {
                Class = "flex items-center shrink-0",
                Style = isTiny ? "gap: 12px; margin-top: 12px;" : "gap: 12px;",
                Children =
                [
                    new UIText(isCompact ? labels.BeamWidthShort : labels.BeamWidth)
                    {
                        Class = "text-sm text-secondary select-none",
                        Style = "line-height: 20px;",
                    },
                    beamControl,
                ],
            };
            beamGroup.Attributes["data-slot"] = "arc-reasoning-tree-beam";

            var footerStyle = FormattableString.Invariant($"padding: 12px {padX:0.##}px;");
            var footer = new Div
            {
                Class = isTiny
                    ? "flex flex-col items-start border-t border-border w-full"
                    : "flex flex-wrap items-center justify-between gap-4 border-t border-border w-full",
                Style = footerStyle,
                Children = [transportGroup, beamGroup],
            };
            footer.Attributes["data-slot"] = "arc-reasoning-tree-footer";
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
            "arc-reasoning-tree",
            "flex flex-col rounded-surface border border-border bg-surface text-foreground",
            Class,
            Rest);
    }

    private static UIButton MakeRoundIconButton(SvgDocument glyph, string ariaLabel, string slot, bool disabled, Action onClick)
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
