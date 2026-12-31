using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Localization;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc.Special;

/// <summary>
/// An animated illustration of how a model learns, ported 1:1 from official <c>TKCode.Arc.ModelTraining</c>, told in
/// five steps that loop seamlessly (about 21.45 s at speed 1). A batch leaves a stack of training data and drops into
/// the input layer of a small network drawn on 2.5D plates; signals ride every S-curved connection forward to a
/// prediction; the error rides them back as a short dash and each connection it passes grows stronger; over the epochs
/// batches stream through, useful connections thicken and take the accent while the rest stay light, the loss curve
/// falls beside the network and the loss, epoch and output readouts count in step; at the end the held-out data runs
/// through once, the score counts up and the evaluation passes (or falls short of) its target. A step bar with play
/// and pause replays the story or jumps to any step; a caption explains the current step; resting a pointer on a data
/// stack or layer shows a detail pill and slows playback via a critically damped spring. Under reduced motion it shows
/// the finished run as a still frame. Rendered natively via <see cref="DrawingSurface"/> +
/// <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class ModelTraining : Component
{
    /// <summary>The number of steps in the step bar.</summary>
    public const int StepTotal = 5;

    /// <summary>The pace a resting pointer slows the story to.</summary>
    public const double HoverRate = 0.6;

    /// <summary>From this width the readout panel stands beside the diagram.</summary>
    public const double WideWidth = 720.0;

    /// <summary>Under this width the step bar shows numbers only and the caption names the step.</summary>
    public const double CompactWidth = 600.0;

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly IReadOnlyList<string> s_sampleClasses = ["Cat", "Dog"];
    private static readonly IReadOnlyList<int> s_sampleHidden = [4, 4];
    private ModelTrainingLabels? _appliedLabels;
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _panelRef = new();
    private readonly Ref<Element> _stepsRef = new();
    private readonly Ref<Element> _captionRef = new();

    private readonly ModelTrainingTimeline _timeline = new();
    private readonly ModelTrainingRenderer _renderer = new();
    private readonly string?[] _epochTexts = new string?[64];

    // Discrete UI chrome states (never mutated on per-frame ticks!)
    private readonly State<bool> _playIconPlaying = new(false);
    private readonly State<bool?> _wideOverride = new((bool?)null);
    private readonly State<bool?> _compactOverride = new((bool?)null);
    private readonly State<float?> _stageHeightOverride = new((float?)null);
    private readonly State<float?> _panelHeightOverride = new((float?)null);
    private readonly State<float?> _captionHeightOverride = new((float?)null);

    // Configuration tracking
    private bool _initialized;
    private int _timelineSignature;
    private int _networkSignature;
    private int _timelineVersion;
    private double? _targetAccuracy;

    // Clocks & playback state
    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClockNow;
    private bool _hasClockNow;
    private double _wallTime;
    private double _storyTime;
    private bool _isPlaying;
    private bool _isStepping;
    private double _stepTarget;
    private bool _isFinished;
    private bool _moved;
    private bool _defaultApplied;
    private int _stillStep = -1;
    private int _completedIterations;
    private bool _firstMeasureFired;
    private bool _readyFired;
    private bool _sizeSyncQueued;

    // Hover & spring-damped rate state
    private ModelTrainingRegion _hoveredRegion;
    private int _hoveredStep = -1;
    private bool _hovered;
    private double _rate = 1.0;
    private double _rateVelocity;

    // Observable progress state
    private ModelTrainingPhase _phase = ModelTrainingPhase.Ready;
    private int _iteration;
    private double _currentLoss = double.NaN;
    private int _currentStep = StepTotal - 1;
    private int _lastEmittedPhaseKey = -1;

    // ------------------------------------------------------------------ Public Properties (Backwards-Compatible + Official 1:1)

    /// <summary>Accessible title of the illustration (default "Model training").</summary>
    public string Title { get; set; } = "Model training";

    /// <summary>How many training steps (batches) the story shows (2 to 20, default 6).</summary>
    public int StepCount { get; set; } = 6;

    /// <summary>The samples per batch, named in the batch caption and training data detail (default 32).</summary>
    public int BatchSize { get; set; } = 32;

    /// <summary>How far each update moves the weights toward their trained values (0.0001..1, default 0.05).</summary>
    public double LearningRate { get; set; } = 0.05;

    /// <summary>
    /// Custom loss curve values spread evenly over training (at least two); null draws the parametric curve from
    /// <see cref="LossFrom"/> to <see cref="LossTo"/>.
    /// </summary>
    public IReadOnlyList<double>? LossValues { get; set; }

    /// <summary>Custom or localized labels; null uses English defaults.</summary>
    private ModelTrainingLabels? _labelsOverride;
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public ModelTrainingLabels Labels
    {
        get => _labelsOverride ?? ModelTrainingLabels.FromLocalization(ArcLocalization.ResolveManager(this));
        set { _labelsOverride = value; }
    }

    /// <summary>The two classes the model learns to tell apart, shown beside the output layer (default Cat and Dog).</summary>
    public IReadOnlyList<string>? ClassNames { get; set; }

    /// <summary>The units of the input layer, one per feature (2 to 5, default 3).</summary>
    public int InputCount { get; set; } = 3;

    /// <summary>The units of the two hidden layers, each 2 to 6 (default 4 and 4).</summary>
    public IReadOnlyList<int>? HiddenUnits { get; set; }

    /// <summary>The samples in the training data, shown under its stack (default 12,800).</summary>
    public int Samples { get; set; } = 12800;

    /// <summary>The samples in the held-out data (default 1,600).</summary>
    public int HeldOutSamples { get; set; } = 1600;

    /// <summary>The epochs the story trains for (1 to 9999, default 12).</summary>
    public int Epochs { get; set; } = 12;

    /// <summary>The loss after the first batch, where the curve starts (default 0.69).</summary>
    public double LossFrom { get; set; } = 0.69;

    /// <summary>The loss after the last epoch, where the curve ends (default 0.08).</summary>
    public double LossTo { get; set; } = 0.08;

    /// <summary>The accuracy on the held-out data in percent (default 94.2).</summary>
    public double Accuracy { get; set; } = 94.2;

    /// <summary>The accuracy the evaluation must reach in percent (default 90).</summary>
    public double Target { get; set; } = 90.0;

    /// <summary>
    /// Backwards-compatible target accuracy (0..1 fraction or 0..100 percent); when explicitly set, overrides <see cref="Target"/>.
    /// </summary>
    public double TargetAccuracy
    {
        get => _targetAccuracy ?? (Target / 100.0);
        set => _targetAccuracy = value;
    }

    private double EffectiveTarget => _targetAccuracy is { } ta && double.IsFinite(ta)
        ? (ta <= 1.0 ? ta * 100.0 : ta)
        : Target;

    /// <summary>
    /// The step (0 to 4) shown before the story plays and where playing starts; -1 (default) shows the finished,
    /// evaluated model and plays from the start.
    /// </summary>
    public int DefaultStep { get; set; } = -1;

    /// <summary>Shows the sentence under the step bar explaining the current step (default true).</summary>
    public bool IsCaptionVisible { get; set; } = true;

    /// <summary>Shows the step bar and play/pause button (default true).</summary>
    public bool AreControlsVisible { get; set; } = true;

    /// <summary>Optional accent color override for signals, error dashes, learned weights, loss curve, and current step.</summary>
    public Color? Accent { get; set; }

    /// <summary>Optional custom accessible description; null builds one from the classes and numbers.</summary>
    public string? Description { get; set; }

    /// <summary>Starts the story automatically in full motion (default true).</summary>
    public bool AutoPlay { get; set; } = true;

    /// <summary>Story playback speed multiplier (0 holds still, default 1.0).</summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>Optional motion level override (used by Reduced motion showcase demos and tests).</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Optional initial width hint (e.g., 520 or 380) to render stacked/compact/narrow layouts immediately.</summary>
    public float? WidthHint { get; set; }

    /// <summary>Backwards-compatible callback raised when the active phase or epoch changes.</summary>
    public Action<ModelTrainingPhase, int>? OnPhaseChanged { get; set; }

    /// <summary>Callback raised when a training step's weight update finishes, with step number and resulting loss.</summary>
    public Action<ModelTrainingIterationEventArgs>? OnIterationCompleted { get; set; }

    /// <summary>Event raised when a training step's weight update finishes.</summary>
    public event EventHandler<ModelTrainingIterationEventArgs>? IterationCompleted;

    /// <summary>Callback raised at the end of every completed training run.</summary>
    public Action? OnFinished { get; set; }

    /// <summary>Callback raised once mounted so host demos and tests can inspect or drive the illustration.</summary>
    public Action<ModelTraining>? OnReady { get; set; }

    public string? Class { get; set; }

    public string? Style { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ------------------------------------------------------------------ Public Read-Only State & Commands

    public ModelTrainingPhase Phase => _phase;
    public int Iteration => _iteration;
    public double CurrentLoss => _currentLoss;
    public int CurrentStep => _currentStep;
    public bool IsPlaying => _isPlaying;
    public bool IsFinished => _isFinished;
    public double StoryTime => _storyTime;
    public double PaceRate => _rate;
    public ModelTrainingRegion HoveredRegion => _hoveredRegion;
    public string CaptionText => CaptionFor(CurrentStep);
    public string LastAnnouncement { get; private set; } = "";

    internal ModelTrainingTimeline Timeline => _timeline;
    internal ModelTrainingLayout Layout => _renderer.Layout;
    internal ModelTrainingLabels EffectiveLabels =>
        _labelsOverride ?? ModelTrainingLabels.ResolveCached(ArcLocalization.ResolveManager(this));

    private void RefreshLabels()
    {
        if (_labelsOverride is null)
        {
            _ = ModelTrainingLabels.ResolveCached(ArcLocalization.ResolveManager(this));
        }
    }
    internal int TimelineVersion => _timelineVersion;
    internal int WeightSeed => 1;
    internal double WallTime => _wallTime;
    internal int HoveredStep => _hoveredStep;
    internal bool IsCompact => CurrentCompact();
    internal bool IsFullMotion => EffectiveMotionLevel == ArcMotionLevel.Full;
    internal int TextMisses => _renderer.TextMisses;
    internal ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    /// <summary>True before the story has first played, stepped, or jumped (the illustration then shows its still).</summary>
    private bool IsAtStart => !_moved && _storyTime <= 0 && !_isPlaying && !_isStepping;

    internal bool IsStillFrame => IsAtStart || _stillStep >= 0 || _isFinished;

    /// <summary>The run time the diagram shows: the still of the default step before the story has started.</summary>
    public double RenderTime
    {
        get
        {
            if (IsAtStart)
            {
                int def = Math.Clamp(DefaultStep, -1, StepTotal - 1);
                return _timeline.StillTime(def >= 0 ? def : StepTotal - 1);
            }
            return Math.Min(_storyTime, _timeline.Length);
        }
    }

    /// <summary>The layer sizes: inputs, the two hidden layers, two outputs.</summary>
    public int[] LayerSizes
    {
        get
        {
            int inputs = Math.Clamp(InputCount, 2, 5);
            var hidden = HiddenUnits ?? s_sampleHidden;
            int first = hidden.Count > 0 ? Math.Clamp(hidden[0], 2, 6) : 4;
            int second = hidden.Count > 1 ? Math.Clamp(hidden[1], 2, 6) : first;
            return [inputs, first, second, 2];
        }
    }

    /// <summary>The name of class <paramref name="index"/> (0 or 1).</summary>
    public string ClassAt(int index)
    {
        var classes = ClassNames;
        if (classes is not null && index >= 0 && index < classes.Count && !string.IsNullOrEmpty(classes[index]))
        {
            return classes[index];
        }
        return s_sampleClasses[Math.Clamp(index, 0, 1)];
    }

    internal string EpochText(int epoch)
    {
        if (epoch >= 0 && epoch < _epochTexts.Length)
        {
            return _epochTexts[epoch] ??= epoch.ToString(CultureInfo.InvariantCulture);
        }
        return epoch.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>The detail a pointer resting on <paramref name="region"/> shows.</summary>
    public string? DetailOf(ModelTrainingRegion region)
    {
        var labels = EffectiveLabels;
        var sizes = LayerSizes;
        return region switch
        {
            ModelTrainingRegion.TrainingSet => labels.TrainingDetail(Math.Max(0, Samples), labels.Unit, Math.Max(1, BatchSize)),
            ModelTrainingRegion.HeldOutSet => labels.HeldOutDetail(Math.Max(0, HeldOutSamples), labels.Unit),
            ModelTrainingRegion.Layer0 => labels.InputDetail(sizes[0]),
            ModelTrainingRegion.Layer1 => labels.HiddenDetail(sizes[1], sizes[0] * sizes[1]),
            ModelTrainingRegion.Layer2 => labels.HiddenDetail(sizes[2], sizes[1] * sizes[2]),
            ModelTrainingRegion.Layer3 => labels.OutputDetail(ClassAt(0), ClassAt(1)),
            _ => null,
        };
    }

    /// <summary>Builds the accessible description from the classes and numbers.</summary>
    public string BuildDescription()
    {
        var timeline = _timeline;
        var sizes = LayerSizes;
        var unit = EffectiveLabels.Unit;
        var verdict = timeline.PassesTarget ? "so it passes" : "so it falls short";
        return string.Create(CultureInfo.InvariantCulture,
            $"{Title}: a network with {sizes[0]} inputs, hidden layers of {sizes[1]} and {sizes[2]} units and two outputs, " +
            $"{ClassAt(0)} and {ClassAt(1)}, learns from batches of {Math.Max(1, BatchSize)} {unit}. Forward passes give predictions, the " +
            $"error flows back and strengthens the useful connections, and over {timeline.Epochs} epochs the loss drops from " +
            $"{timeline.LossFrom:0.00} to {timeline.LossTo:0.00}. On held-out data it scores {timeline.Accuracy:0.0}% against " +
            $"a target of {timeline.Target:0.#}%, {verdict}.");
    }

    internal string CaptionFor(int step)
    {
        var labels = EffectiveLabels;
        var timeline = _timeline;
        return step switch
        {
            0 => labels.BatchCaption(Math.Max(1, BatchSize)),
            1 => labels.ForwardCaption,
            2 => labels.BackwardCaption,
            3 => labels.EpochsCaption(timeline.Epochs, timeline.LossFrom, timeline.LossTo),
            _ => labels.EvaluateCaption(timeline.Accuracy, timeline.Target, timeline.PassesTarget),
        };
    }

    // ------------------------------------------------------------------ Playback & Inspection Commands

    /// <summary>Starts or resumes playback in full motion.</summary>
    public void Play()
    {
        if (!IsFullMotion)
        {
            return;
        }
        _moved = true;
        _isStepping = false;
        _stillStep = -1;
        if (_isFinished)
        {
            Restart();
            return;
        }
        if (!_defaultApplied && _storyTime <= 0 && DefaultStep > 0)
        {
            _defaultApplied = true;
            SeekQuietly(_timeline.StageStart(Math.Clamp(DefaultStep, 0, StepTotal - 1)));
        }
        _isPlaying = true;
        SyncPlayIconState();
        EnsureTickScheduled();
        InvalidateAllSurfaces();
    }

    /// <summary>Pauses playback at the current story time.</summary>
    public void Pause()
    {
        _isPlaying = false;
        _isStepping = false;
        SyncPlayIconState();
        InvalidateAllSurfaces();
    }

    /// <summary>Toggles between playing and paused.</summary>
    public void TogglePlay()
    {
        if (_isPlaying)
        {
            Pause();
        }
        else if (_isFinished)
        {
            Restart();
        }
        else
        {
            Play();
        }
    }

    /// <summary>Restarts the story from t = 0.</summary>
    public void Restart()
    {
        _moved = true;
        _defaultApplied = true;
        _isFinished = false;
        _isStepping = false;
        _stillStep = -1;
        _storyTime = 0.0;
        _completedIterations = 0;
        _firstMeasureFired = false;
        _phase = ModelTrainingPhase.Batch;
        _iteration = 1;
        _currentLoss = double.NaN;
        _currentStep = 0;
        _renderer.SnapTransitions(this, _wallTime);
        if (IsFullMotion)
        {
            _isPlaying = true;
            SyncPlayIconState();
            EnsureTickScheduled();
        }
        else
        {
            _isPlaying = false;
            _stillStep = 0;
            _storyTime = _timeline.StillTime(0);
            SyncReadoutStateFromTime(_storyTime, emitEvents: false);
            SyncPlayIconState();
        }
        InvalidateAllSurfaces();
    }

    /// <summary>Plays to the next step stop (or jumps to the next step's still frame under reduced motion).</summary>
    public void StepForward()
    {
        int next = (_currentStep + 1) % StepTotal;
        if (!IsFullMotion)
        {
            GoToStep(next);
            return;
        }
        _moved = true;
        _defaultApplied = true;
        _isPlaying = false;
        _stillStep = -1;
        double now = RenderTime;
        double target;
        if (now < ModelTrainingTimeline.ForwardStart - 0.01) target = ModelTrainingTimeline.ForwardStart;
        else if (now < ModelTrainingTimeline.BackwardStart - 0.01) target = ModelTrainingTimeline.BackwardStart;
        else if (now < ModelTrainingTimeline.EpochsStart - 0.01) target = ModelTrainingTimeline.EpochsStart;
        else if (now < _timeline.EvaluateStart - 0.01) target = _timeline.EvaluateStart;
        else if (now < _timeline.Length - 0.01) target = _timeline.Length;
        else
        {
            _storyTime = 0.0;
            _completedIterations = 0;
            _firstMeasureFired = false;
            _isFinished = false;
            target = ModelTrainingTimeline.ForwardStart;
        }
        _isStepping = true;
        _stepTarget = target;
        SyncPlayIconState();
        EnsureTickScheduled();
        InvalidateAllSurfaces();
    }

    /// <summary>
    /// Jumps to step <paramref name="step"/> (0 batch … 4 evaluate): while the story plays in full motion it
    /// continues from that step's start; otherwise it shows that step's still frame.
    /// </summary>
    public void GoToStep(int step)
    {
        step = Math.Clamp(step, 0, StepTotal - 1);
        _defaultApplied = true;
        _isStepping = false;
        if (_isPlaying && IsFullMotion)
        {
            _stillStep = -1;
            SeekQuietly(_timeline.StageStart(step));
        }
        else
        {
            if (_isPlaying)
            {
                Pause();
            }
            _stillStep = step;
            SeekQuietly(_timeline.StillTime(step));
        }
        LastAnnouncement = CaptionFor(step);
        InvalidateAllSurfaces();
    }

    /// <summary>Directly seeks to an arbitrary story time in seconds (useful for deterministic inspection and visual tests).</summary>
    public void SeekStoryTime(double time)
    {
        _defaultApplied = true;
        _stillStep = -1;
        _isStepping = false;
        SeekQuietly(Math.Clamp(time, 0.0, _timeline.Length));
        InvalidateAllSurfaces();
    }

    /// <summary>Sets the hovered diagram region programmatically (shows its detail pill and slows playback).</summary>
    public void SetHoveredRegion(ModelTrainingRegion region)
    {
        if (_hoveredRegion == region) return;
        _hoveredRegion = region;
        bool nowHovered = region != ModelTrainingRegion.None;
        if (_hovered != nowHovered)
        {
            _hovered = nowHovered;
            if (_isPlaying || Math.Abs(_rate - (nowHovered ? HoverRate : 1.0)) > 0.001)
            {
                EnsureTickScheduled();
            }
        }
        (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ------------------------------------------------------------------ Lifecycle

    protected override void OnMount()
    {
        SyncConfiguration();
        _hasClockNow = false;
        _wallTime = 0.0;

        if (AutoPlay && IsFullMotion && Speed > 0)
        {
            int def = Math.Clamp(DefaultStep, -1, StepTotal - 1);
            _moved = true;
            _defaultApplied = true;
            _stillStep = -1;
            _isPlaying = true;
            _storyTime = def > 0 ? _timeline.StageStart(def) : 0.0;
            SyncReadoutStateFromTime(_storyTime, emitEvents: false);
            SyncPlayIconState();
            EnsureTickScheduled();
        }
        else
        {
            _isPlaying = false;
            int def = Math.Clamp(DefaultStep, -1, StepTotal - 1);
            int targetStep = def >= 0 ? def : StepTotal - 1;
            _storyTime = _timeline.StillTime(targetStep);
            _stillStep = targetStep;
            SyncReadoutStateFromTime(_storyTime, emitEvents: false);
            SyncPlayIconState();
        }

        if (!_readyFired)
        {
            _readyFired = true;
            OnReady?.Invoke(this);
        }
        InvalidateAllSurfaces();
    }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    // ------------------------------------------------------------------ Clock & Frame Loop

    private Action? _onTickAction;

    private void EnsureTickScheduled()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is null)
        {
            return;
        }
        _onTickAction ??= OnTick;
        _timer = Root.Clock.Schedule(s_frameInterval, _onTickAction);
    }

    private void StopTimer()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted) return;

        if (DemoViewport.Enabled && AutoPlay && _isPlaying && !_isStepping &&
            (_viewport ??= new(_rootRef, EnsureTickScheduled)).WaitIfHidden(Root))
        {
            _hasClockNow = false;
            return;
        }

        double dtWall = 0.016;
        if (Root?.Clock is { } clock)
        {
            TimeSpan now = clock.Now;
            if (_hasClockNow)
            {
                double delta = (now - _lastClockNow).TotalSeconds;
                if (delta > 0)
                {
                    dtWall = Math.Clamp(delta, 0.001, 0.1);
                }
            }
            _lastClockNow = now;
            _hasClockNow = true;
        }

        _wallTime += dtWall;
        StepRate(dtWall);

        bool needsMoreTicks = false;
        if (_isStepping)
        {
            double stepSpeed = 2.0 * Math.Max(1.0, Math.Clamp(Speed, 0.0, 4.0));
            AdvanceStoryTo(_storyTime + dtWall * stepSpeed, emitEvents: true);
            if (_storyTime >= _stepTarget - 1e-6)
            {
                _storyTime = _stepTarget;
                _isStepping = false;
                if (_storyTime >= _timeline.Length - 1e-6)
                {
                    _isFinished = true;
                    _phase = ModelTrainingPhase.Done;
                    OnFinished?.Invoke();
                }
                SyncReadoutStateFromTime(_storyTime, emitEvents: false);
            }
            else
            {
                needsMoreTicks = true;
            }
        }
        else if (_isPlaying && IsFullMotion)
        {
            double spd = Math.Clamp(Speed, 0.0, 4.0);
            if (spd > 0)
            {
                double next = _storyTime + dtWall * spd * _rate;
                if (next >= _timeline.Length)
                {
                    AdvanceStoryTo(_timeline.Length, emitEvents: true);
                    _isFinished = true;
                    _phase = ModelTrainingPhase.Done;
                    OnFinished?.Invoke();
                    // Seamless loop: next run's 0..0.8s relax smoothly resets weights & step bars
                    double overflow = Math.Min(next - _timeline.Length, 0.05);
                    _isFinished = false;
                    _completedIterations = 0;
                    _firstMeasureFired = false;
                    _storyTime = overflow;
                    SyncReadoutStateFromTime(_storyTime, emitEvents: false);
                }
                else
                {
                    AdvanceStoryTo(next, emitEvents: true);
                }
                needsMoreTicks = true;
            }
        }

        double targetRate = _hovered ? HoverRate : 1.0;
        if (Math.Abs(_rate - targetRate) >= 0.0005 || Math.Abs(_rateVelocity) >= 0.0005)
        {
            needsMoreTicks = true;
        }
        if (_renderer.HasActivePanelTransitions(_wallTime, IsFullMotion))
        {
            needsMoreTicks = true;
        }

        InvalidateTickSurfaces();
        if (needsMoreTicks)
        {
            EnsureTickScheduled();
        }
    }

    private int _lastPaintedCaptionStep = -1;

    private void InvalidateTickSurfaces()
    {
        (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_panelRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_stepsRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (_currentStep != _lastPaintedCaptionStep)
        {
            _lastPaintedCaptionStep = _currentStep;
            (_captionRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private void AdvanceStoryTo(double nextTime, bool emitEvents)
    {
        double prev = _storyTime;
        _storyTime = Math.Clamp(nextTime, 0.0, _timeline.Length);
        if (_storyTime > 0)
        {
            _moved = true;
        }

        if (emitEvents)
        {
            if (!_firstMeasureFired && prev < _timeline.FirstMeasure && _storyTime >= _timeline.FirstMeasure)
            {
                _firstMeasureFired = true;
                _currentLoss = _timeline.LossAt(0);
            }
            int steps = _timeline.Steps;
            for (int k = _completedIterations + 1; k <= steps; k++)
            {
                if (_storyTime >= _timeline.UpdateEnd(k))
                {
                    _completedIterations = k;
                    double loss = _timeline.LossAt(k / (double)steps);
                    _currentLoss = loss;
                    var args = new ModelTrainingIterationEventArgs(k, loss);
                    OnIterationCompleted?.Invoke(args);
                    IterationCompleted?.Invoke(this, args);
                }
                else
                {
                    break;
                }
            }
        }

        SyncReadoutStateFromTime(_storyTime, emitEvents);
    }

    private void SeekQuietly(double time)
    {
        _moved = true;
        _storyTime = Math.Clamp(time, 0.0, _timeline.Length);
        _isFinished = _storyTime >= _timeline.Length - 1e-6;
        _firstMeasureFired = _storyTime >= _timeline.FirstMeasure;
        _completedIterations = 0;
        for (int k = 1; k <= _timeline.Steps; k++)
        {
            if (_storyTime >= _timeline.UpdateEnd(k))
            {
                _completedIterations = k;
            }
            else
            {
                break;
            }
        }
        SyncReadoutStateFromTime(_storyTime, emitEvents: false);
        _renderer.SnapTransitions(this, _wallTime);
    }

    private void SyncReadoutStateFromTime(double t, bool emitEvents)
    {
        double rt = RenderTime;
        _currentStep = _timeline.StageAt(rt);
        var (phase, iter) = _timeline.PhaseAt(rt);
        _phase = phase;
        _iteration = iter;
        _currentLoss = _timeline.IsMeasured(rt)
            ? _timeline.LossAt(_timeline.HeadAt(rt))
            : double.NaN;

        int epoch = _timeline.EpochAt(rt);
        int key = ((int)_phase) * 10000 + epoch;
        if (key != _lastEmittedPhaseKey)
        {
            _lastEmittedPhaseKey = key;
            if (emitEvents && _phase is ModelTrainingPhase.Batch or ModelTrainingPhase.Forward or ModelTrainingPhase.Backward or ModelTrainingPhase.Epochs or ModelTrainingPhase.Evaluate)
            {
                LastAnnouncement = CaptionFor(_currentStep);
            }
            OnPhaseChanged?.Invoke(_phase, epoch);
        }
    }

    /// <summary>Moves the hover pace toward its target on a critically damped spring (exact official omega = 9).</summary>
    private void StepRate(double dt)
    {
        double target = _hovered ? HoverRate : 1.0;
        if (dt <= 0 || (Math.Abs(_rate - target) < 0.0005 && Math.Abs(_rateVelocity) < 0.0005))
        {
            _rate = dt <= 0 ? _rate : target;
            _rateVelocity = dt <= 0 ? _rateVelocity : 0.0;
            return;
        }
        const double omega = 9.0;
        int steps = Math.Max(1, (int)Math.Ceiling(dt / 0.008));
        double h = dt / steps;
        for (int i = 0; i < steps; i++)
        {
            double a = omega * omega * (target - _rate) - 2.0 * omega * _rateVelocity;
            _rateVelocity += a * h;
            _rate += _rateVelocity * h;
        }
    }

    // ------------------------------------------------------------------ Configuration & Layout Sync

    private void SyncConfiguration()
    {
        int tSig = ComputeTimelineSignature();
        if (!_initialized || tSig != _timelineSignature)
        {
            _timelineSignature = tSig;
            _timeline.Build(StepCount, Epochs, LossFrom, LossTo, LossValues, Accuracy, EffectiveTarget, LearningRate);
            _timelineVersion++;
            _renderer.InvalidateCurve();
        }

        int nSig = ComputeNetworkSignature();
        if (!_initialized || nSig != _networkSignature)
        {
            _networkSignature = nSig;
            _renderer.SetNetwork(LayerSizes, WeightSeed);
        }

        _initialized = true;
    }

    private int ComputeTimelineSignature()
    {
        var hc = new HashCode();
        hc.Add(StepCount);
        hc.Add(Epochs);
        hc.Add(LossFrom);
        hc.Add(LossTo);
        hc.Add(Accuracy);
        hc.Add(EffectiveTarget);
        hc.Add(LearningRate);
        if (LossValues is { } list)
        {
            hc.Add(list.Count);
            for (int i = 0; i < list.Count; i++)
            {
                hc.Add(list[i]);
            }
        }
        return hc.ToHashCode();
    }

    private int ComputeNetworkSignature()
    {
        var sizes = LayerSizes;
        var hc = new HashCode();
        for (int i = 0; i < sizes.Length; i++)
        {
            hc.Add(sizes[i]);
        }
        return hc.ToHashCode();
    }

    private bool CurrentWide()
    {
        if (_wideOverride.Peek() is { } v) return v;
        if (WidthHint is { } hint) return hint >= WideWidth;
        return true;
    }

    private bool CurrentCompact()
    {
        if (_compactOverride.Peek() is { } v) return v;
        if (WidthHint is { } hint) return hint < CompactWidth;
        return false;
    }

    private float CurrentStageHeight()
    {
        if (_stageHeightOverride.Peek() is { } h) return h;
        if (WidthHint is { } hint)
        {
            double stageW = hint >= WideWidth ? hint - 232.0 - 32.0 : hint;
            return stageW < ModelTrainingLayout.NarrowWidth ? 301f : 316f;
        }
        return 316f;
    }

    private float CurrentPanelHeight() => _panelHeightOverride.Peek() ?? 248f;

    private float CurrentCaptionHeight() => _captionHeightOverride.Peek() ?? (CurrentCompact() ? 34f : 38f);

    private void SyncPlayIconState()
    {
        if (_playIconPlaying.Peek() != _isPlaying)
        {
            _playIconPlaying.Value = _isPlaying;
        }
    }

    private void InvalidateAllSurfaces()
    {
        _lastPaintedCaptionStep = _currentStep;
        (_stageRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_panelRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_stepsRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_captionRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void QueueSizeSync()
    {
        if (_sizeSyncQueued || Root is not { } root) return;
        float rootW = _rootRef.Current is { IsAttached: true } rEl && rEl.BoundingRect.IsFinite
            ? rEl.BoundingRect.Width
            : 0f;
        float stageW = _stageRef.Current is { IsAttached: true } sEl && sEl.BoundingRect.IsFinite
            ? sEl.BoundingRect.Width
            : 0f;

        bool nextWide = rootW > 4f ? rootW >= WideWidth : CurrentWide();
        bool nextCompact = rootW > 4f ? rootW < CompactWidth : CurrentCompact();
        float nextStageH = stageW > 4f
            ? (stageW < ModelTrainingLayout.NarrowWidth ? 301f : 316f)
            : CurrentStageHeight();
        float nextPanelH = MathF.Max(228f, MathF.Ceiling(_renderer.PanelMeasuredHeight));
        float nextCaptionH = MathF.Max(nextCompact ? 34f : 38f, MathF.Ceiling(_renderer.CaptionMeasuredHeight));

        bool changed = nextWide != CurrentWide()
            || nextCompact != CurrentCompact()
            || MathF.Abs(nextStageH - CurrentStageHeight()) > 1.5f
            || MathF.Abs(nextPanelH - CurrentPanelHeight()) > 2f
            || MathF.Abs(nextCaptionH - CurrentCaptionHeight()) > 2f;

        if (!changed) return;

        _sizeSyncQueued = true;
        root.RequestAfterLayout(() =>
        {
            _sizeSyncQueued = false;
            if (!IsMounted) return;
            float rw = _rootRef.Current is { IsAttached: true } rel && rel.BoundingRect.IsFinite ? rel.BoundingRect.Width : 0f;
            float sw = _stageRef.Current is { IsAttached: true } sel && sel.BoundingRect.IsFinite ? sel.BoundingRect.Width : 0f;

            if (rw > 4f)
            {
                bool w = rw >= WideWidth;
                bool c = rw < CompactWidth;
                if (w != CurrentWide()) _wideOverride.Value = w;
                if (c != CurrentCompact()) _compactOverride.Value = c;
            }
            if (sw > 4f)
            {
                float sh = sw < ModelTrainingLayout.NarrowWidth ? 301f : 316f;
                if (MathF.Abs(sh - CurrentStageHeight()) > 1.5f) _stageHeightOverride.Value = sh;
            }
            float ph = MathF.Max(228f, MathF.Ceiling(_renderer.PanelMeasuredHeight));
            if (MathF.Abs(ph - CurrentPanelHeight()) > 2f) _panelHeightOverride.Value = ph;

            float ch = MathF.Max(CurrentCompact() ? 34f : 38f, MathF.Ceiling(_renderer.CaptionMeasuredHeight));
            if (MathF.Abs(ch - CurrentCaptionHeight()) > 2f) _captionHeightOverride.Value = ch;
        });
    }

    // ------------------------------------------------------------------ Pointer Handlers

    private void OnStagePointerMove(PointerEvent e)
    {
        if (_stageRef.Current is not { } el) return;
        var rect = el.GetBoundingClientRect();
        var local = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        SetHoveredRegion(_renderer.Layout.HitTestRegion(local));
    }

    private void OnStagePointerLeave()
    {
        SetHoveredRegion(ModelTrainingRegion.None);
    }

    private void SetHoveredStep(int step)
    {
        if (_hoveredStep == step) return;
        _hoveredStep = step;
        (_stepsRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void ClearHoveredStep(int step)
    {
        if (_hoveredStep != step) return;
        _hoveredStep = -1;
        (_stepsRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ------------------------------------------------------------------ Build (Zero Per-Frame DOM Rebuilds)

    protected override Node Build()
    {
        // Subscribe to theme changes so Light/Dark switches repaint all surfaces immediately
        _ = ArcThemeManager.Tokens;
        RefreshLabels();
        ModelTrainingLabels currentLabels = EffectiveLabels;
        bool labelsChanged = !ReferenceEquals(_appliedLabels, currentLabels);
        _appliedLabels = currentLabels;
        if (labelsChanged)
        {
            InvalidateAllSurfaces();
        }
        SyncConfiguration();

        bool isPlaying = _playIconPlaying.Value;
        bool isWide = _wideOverride.Value ?? (WidthHint is { } wh ? wh >= WideWidth : true);
        bool isCompact = _compactOverride.Value ?? (WidthHint is { } wh2 && wh2 < CompactWidth);
        float stageH = _stageHeightOverride.Value ?? CurrentStageHeight();
        float panelH = _panelHeightOverride.Value ?? 248f;
        float captionH = _captionHeightOverride.Value ?? (isCompact ? 34f : 38f);
        bool fullMotion = IsFullMotion;
        var labels = EffectiveLabels;

        // 1. Stage surface (2.5D plates, data stacks, S-curve connections, pulses, outputs, hover pill)
        var stageSurface = new DrawingSurface(ctx =>
        {
            _renderer.PaintStage(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens(), this);
            QueueSizeSync();
        })
        {
            Ref = _stageRef,
            ClipToBounds = false,
            Height = stageH,
            Style = FormattableString.Invariant($"width: 100%; height: {stageH:0.##}px;"),
            Class = "block",
            OnPointerMove = OnStagePointerMove,
            OnPointerLeave = _ => OnStagePointerLeave(),
        };
        stageSurface.Attributes["data-slot"] = "arc-model-training-stage";
        stageSurface.Attributes["role"] = "img";
        stageSurface.Attributes["aria-label"] = Description ?? BuildDescription();

        var stageWrap = new Div
        {
            Class = isWide ? "min-w-0 flex-1" : "w-full",
            Children = [stageSurface],
        };

        // 2. Readout panel surface (Stats + 72-sample Loss Chart + Evaluation row with EvalMark & pill)
        var panelSurface = new DrawingSurface(ctx =>
        {
            _renderer.PaintPanel(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens(), this);
            QueueSizeSync();
        })
        {
            Ref = _panelRef,
            ClipToBounds = false,
            Height = panelH,
            Style = FormattableString.Invariant($"width: 100%; height: {panelH:0.##}px;"),
            Class = "block",
        };
        panelSurface.Attributes["data-slot"] = "arc-model-training-panel";

        var panelWrap = new Div
        {
            Class = isWide ? "shrink-0" : "w-full",
            Style = isWide ? "width: 232px;" : "width: 100%;",
            Children = [panelSurface],
        };

        // Body container: wide (>= 720px) side-by-side 32px gap centered; stacked below (20/24px gap)
        var body = new Div
        {
            Class = isWide ? "flex w-full flex-row items-center" : "flex w-full flex-col",
            Style = isWide
                ? "gap: 32px;"
                : FormattableString.Invariant($"gap: {(isCompact ? 20 : 24)}px;"),
            Children = [stageWrap, panelWrap],
        };
        body.Attributes["data-slot"] = "arc-model-training-body";

        var sections = new NodeList(3) { body };

        // 3. Step bar (Play/Pause button + 5-step progress track surface with accessible click targets)
        if (AreControlsVisible)
        {
            var controlsChildren = new NodeList(2);

            if (fullMotion)
            {
                var playBtn = new UIButton
                {
                    AriaLabel = isPlaying ? labels.PauseLabel : _isFinished ? labels.ReplayLabel : labels.PlayLabel,
                    Class = "inline-flex shrink-0 items-center justify-center rounded-pill border border-border bg-surface-raised text-foreground hover:bg-surface-muted transition-colors cursor-pointer select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    Style = "width: 32px; height: 32px;",
                    OnClick = _ => TogglePlay(),
                    Children = [ArcSpecialParts.Glyph(isPlaying ? ArcIcons.Pause : ArcIcons.Play, "size-3.5")],
                };
                playBtn.Attributes["type"] = "button";
                playBtn.Attributes["data-slot"] = "arc-model-training-play";
                controlsChildren.Add(playBtn);
            }

            var stepsSurface = new DrawingSurface(ctx =>
            {
                _renderer.PaintSteps(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens(), this);
            })
            {
                Ref = _stepsRef,
                ClipToBounds = false,
                Height = 44f,
                Style = "width: 100%; height: 44px;",
                Class = "block pointer-events-none",
            };
            stepsSurface.Attributes["data-slot"] = "arc-model-training-steps-surface";

            var stepButtons = new NodeList(StepTotal);
            for (int i = 0; i < StepTotal; i++)
            {
                int idx = i;
                var stepBtn = new UIButton
                {
                    AriaLabel = labels.StepName(i + 1, StepTotal, labels.StepAt(i)),
                    Class = "h-full w-full bg-transparent border-0 p-0 cursor-pointer outline-none rounded-control focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnClick = _ => GoToStep(idx),
                    OnPointerEnter = _ => SetHoveredStep(idx),
                    OnPointerLeave = _ => ClearHoveredStep(idx),
                };
                stepBtn.Attributes["type"] = "button";
                stepBtn.Attributes["data-slot"] = FormattableString.Invariant($"arc-model-training-step-{i}");
                stepButtons.Add(stepBtn);
            }

            var stepOverlay = new Div
            {
                Class = "absolute inset-0 grid grid-cols-5",
                Style = "gap: 8px;",
                Children = stepButtons,
            };

            var stepsWrap = new Div
            {
                Class = "relative min-w-0 flex-1",
                Style = "height: 44px;",
                Children = [stepsSurface, stepOverlay],
            };
            stepsWrap.Attributes["data-slot"] = "arc-model-training-steps";
            stepsWrap.Attributes["role"] = "group";
            stepsWrap.Attributes["aria-label"] = labels.StepsName;
            controlsChildren.Add(stepsWrap);

            var controls = new Div
            {
                Class = "flex w-full items-center",
                Style = fullMotion ? "gap: 16px;" : "gap: 0px;",
                Children = controlsChildren,
            };
            controls.Attributes["data-slot"] = "arc-model-training-controls";
            sections.Add(controls);
        }

        // 4. Centered wrapped caption surface
        if (IsCaptionVisible)
        {
            var captionSurface = new DrawingSurface(ctx =>
            {
                _renderer.PaintCaption(ctx.DrawingContext, ctx.ContentBox, ctx.TextEngine, ArcThemeManager.PeekTokens(), this);
                QueueSizeSync();
            })
            {
                Ref = _captionRef,
                ClipToBounds = false,
                Height = captionH,
                Style = FormattableString.Invariant($"width: 100%; height: {captionH:0.##}px;"),
                Class = "block",
            };
            captionSurface.Attributes["data-slot"] = "arc-model-training-caption";
            sections.Add(captionSurface);
        }

        var rootStyle = "max-width: 904px; gap: 20px;";
        if (!string.IsNullOrWhiteSpace(Style))
        {
            rootStyle = rootStyle + " " + Style;
        }

        var root = new Div
        {
            Ref = _rootRef,
            Style = rootStyle,
            Children = sections,
        };
        root.Attributes["role"] = "group";
        root.Attributes["aria-label"] = Title;

        return ArcSpecialParts.Style(
            root,
            "arc-model-training",
            "flex w-full flex-col bg-transparent",
            Class,
            Rest);
    }
}
