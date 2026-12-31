using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>One code snapshot step inside <see cref="CodeMagicMove"/>.</summary>
public sealed record CodeMagicMoveStep(
    string Title,
    string FileName,
    string Code,
    string? Caption = null)
{
    /// <summary>Creates a step inheriting <see cref="CodeMagicMove.FileName"/> unless <paramref name="fileName"/> is provided.</summary>
    public static CodeMagicMoveStep From(string title, string code, string? description = null, string? fileName = null)
        => new(title, fileName ?? string.Empty, code, description);

    /// <summary>Alias for <see cref="Caption"/> matching <c>TKCode.Arc.CodeMagicMoveStep.Description</c>.</summary>
    public string? Description => Caption;
}

/// <summary>
/// A code block that moves between versions of a snippet: words that stay glide to their new line and column, removed
/// words fade and lift out, and new code types in behind an accent caret while the block grows or shrinks to the new
/// line count. Step dots, arrow keys, and a sideways drag walk through each change, rendered via
/// <see cref="DrawingSurface"/> + <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class CodeMagicMove : Component
{
    /// <summary>A drag commits past this share of the move.</summary>
    internal const double CommitShare = 1.0 / 3.0;

    /// <summary>A release faster than this (px/s) toward the next step commits too.</summary>
    internal const double FlickSpeed = 500.0;

    /// <summary>A full move takes this share of the code area's width of drag.</summary>
    internal const double DragSpan = 0.6;

    /// <summary>Rewinding a drag that did not commit runs this much faster than the move.</summary>
    internal const double RewindRate = 1.5;

    /// <summary>The rubber band gives this many pixels of drag before it starts to pull.</summary>
    internal const double RubberDeadZone = 20.0;

    /// <summary>Half the rubber band's limit is reached this far past the dead zone (px).</summary>
    internal const double RubberHalf = 84.0;

    private const double DragSlopPx = 6.0;
    private static readonly TimeSpan FrameStep = TimeSpan.FromMilliseconds(16);
    private static readonly SpringSpec RubberSpring = SpringSpec.FromPhysical(625.0, 50.0);

    private static readonly IReadOnlyList<CodeMagicMoveStep> s_defaultSteps =
    [
        new(
            "1. Naive fetch",
            "WeatherService.cs",
            "public async Task<string> LoadAsync(string city)\n{\n    var raw = await http.GetStringAsync(city);\n    return raw;\n}",
            "Direct call with no caching or cancellation."),
        new(
            "2. Add cache lookup",
            "WeatherService.cs",
            "public async Task<string> LoadAsync(string city, CancellationToken ct)\n{\n    if (cache.TryGetValue(city, out var hit)) return hit;\n    var raw = await http.GetStringAsync(city, ct);\n    cache[city] = raw;\n    return raw;\n}",
            "Fast-path memory cache with cooperative cancellation."),
        new(
            "3. Guard & telemetry",
            "WeatherService.cs",
            "public async Task<string> LoadAsync(string city, CancellationToken ct)\n{\n    ArgumentException.ThrowIfNullOrWhiteSpace(city);\n    if (cache.TryGetValue(city, out var hit)) return hit;\n    using var span = meter.StartFetch(city);\n    var raw = await http.GetStringAsync(city, ct);\n    cache[city] = raw;\n    return raw;\n}",
            "Production-ready validation and tracing span."),
    ];

    private sealed class DotAnimState
    {
        public readonly Ref<Element> SurfaceRef = new();
        public double CurrentWidth = CodeMagicMovePainter.PipSize;
        public double FromWidth = CodeMagicMovePainter.PipSize;
        public double TargetWidth = CodeMagicMovePainter.PipSize;
        public double ElapsedMs;
        public bool Animating;
        public bool Initialized;
    }

    // Reactive discrete state (mutated ONLY on step/pause/compact transitions — NEVER per animation frame!)
    private readonly State<int> _index = new(0);
    private readonly State<bool> _paused = new(false);
    private readonly State<bool> _compact = new(false);
    private readonly State<bool> _surfaceFocused = new(false);

    // Imperative retained refs & painter
    private readonly Ref<Element> _surfaceRef = new();
    private readonly CodeMagicMovePainter _painter = new();
    private readonly List<DotAnimState> _dotStates = new();

    // Parsed step corpus cache
    private IReadOnlyList<CodeMagicMoveStep>? _cachedStepsRef;
    private int _cachedStepsCount = -1;
    private string? _cachedLanguage;
    private string? _cachedFileName;
    private CodeMagicMoveSource[] _sources = [];
    private CodeMagicMoveBand[][] _bands = [];
    private (int Added, int Removed)[] _counts = [];
    private int _maxColumns;
    private int _maxLineCount = 1;
    private int _lastSyncedIndex = -1;
    private bool _autoPlayEnabledLocally;

    // Unified motion & frame loop state
    private IDisposable? _frameTimer;
    private DemoViewport? _viewport;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private Action? _onFrameTickDelegate;
    private readonly Dictionary<(int From, int To), CodeMagicMovePlan> _restPlanCache = new();
    private CodeMagicMovePlan? _plan;
    private double _time;
    private double _direction = 1.0;
    private double _rate = 1.0;
    private int _planFrom = -1;
    private int _planTo = -1;
    private double _rest;
    private bool _hovered;
    private bool _dragging;
    private bool _pointerHeld;
    private long _activePointerId = -1;
    private Point _pointerDownPos;
    private double _lastDragOffset;
    private int _dragTarget = -1;
    private bool _committingDrag;
    private double _rubber;
    private double _rubberFrom;
    private double _rubberClock = -1.0;
    private double _lastMeasuredLines = 1.0;

    // Velocity tracking ring buffer for flick detection
    private const int VelocityWindowCount = 6;
    private readonly (double X, double TimeSec)[] _velSamples = new (double, double)[VelocityWindowCount];
    private int _velHead;
    private int _velCount;

    // --- Public Properties (backwards compatible + full TKCode.Arc surface) -------------------------------------------

    /// <summary>The accessible name of the walkthrough.</summary>
    public string Label { get; set; } = "Code Magic Move";

    /// <summary>Language used to highlight the code (e.g. <c>tsx</c>, <c>csharp</c>, <c>json</c>).</summary>
    public string Language { get; set; } = "csharp";

    /// <summary>Default file name shown in the header when a step's own <see cref="CodeMagicMoveStep.FileName"/> is empty.</summary>
    public string? FileName { get; set; }

    /// <summary>The ordered code versions to walk through.</summary>
    public IReadOnlyList<CodeMagicMoveStep>? Steps { get; set; }

    /// <summary>Optional controlled step index. When null, the component manages its own index.</summary>
    public int? Value { get; set; }

    /// <summary>Whether the walkthrough automatically advances through steps, looping from last back to first.</summary>
    public bool AutoPlay { get; set; } = true;

    /// <summary>How long autoplay rests on a step before moving on; the active dot fills meanwhile.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(3.2);

    /// <summary>Multiplies the pace of every move (must be finite and positive; defaults to 1).</summary>
    public double Speed { get; set; } = 1.0;

    /// <summary>Optional controlled pause flag. Stepping, dragging, or clicking pause sets local pause.</summary>
    public bool? IsPaused { get; set; }

    /// <summary>Optional accent override for the caret, changed-line bands, and active dot fill.</summary>
    public Color? AccentColor { get; set; }

    /// <summary>Raised when a move starts toward a different step or when a drag commits to one.</summary>
    public Action<int, CodeMagicMoveStep>? OnValueChanged { get; set; }

    /// <summary>Raised when the pause state changes.</summary>
    public Action<bool>? OnPausedChanged { get; set; }

    /// <summary>Optional custom CSS classes appended to the outer card.</summary>
    public string? Class { get; set; }

    /// <summary>Optional controller callback invoked with this instance once mounted (for imperative control in demos/tests).</summary>
    public Action<CodeMagicMove>? ControllerRef { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // --- Inspectable State & Imperative API ---------------------------------------------------------------------------

    /// <summary>The currently active step index.</summary>
    public int CurrentIndex
    {
        get
        {
            IReadOnlyList<CodeMagicMoveStep> steps = ActiveSteps;
            if (steps.Count == 0) return 0;
            return Math.Clamp(Value ?? _index.Peek(), 0, steps.Count - 1);
        }
    }

    /// <summary>The step currently shown.</summary>
    public CodeMagicMoveStep? CurrentStep
    {
        get
        {
            IReadOnlyList<CodeMagicMoveStep> steps = ActiveSteps;
            int idx = CurrentIndex;
            return idx >= 0 && idx < steps.Count ? steps[idx] : null;
        }
    }

    /// <summary>The resolved file name shown in the header.</summary>
    public string CurrentFileName => ResolveStepFileName(CurrentStep);

    /// <summary>Lines added in the current step relative to the previous step (0 on step 0).</summary>
    public int AddedLines
    {
        get
        {
            EnsureSteps();
            int idx = CurrentIndex;
            return idx >= 0 && idx < _counts.Length ? _counts[idx].Added : 0;
        }
    }

    /// <summary>Lines removed in the current step relative to the previous step (0 on step 0).</summary>
    public int RemovedLines
    {
        get
        {
            EnsureSteps();
            int idx = CurrentIndex;
            return idx >= 0 && idx < _counts.Length ? _counts[idx].Removed : 0;
        }
    }

    /// <summary>Whether a move animation or drag scrub is currently under way.</summary>
    public bool IsMoving => _plan is not null || _dragging;

    /// <summary>Whether autoplay is actively running.</summary>
    public bool IsPlaying => EffectiveAutoPlay && !EffectivePaused && ActiveSteps.Count > 1 && IsFullMotion;

    /// <summary>Moves to the next step (no-op at the last step).</summary>
    public void Next() => GoTo(CurrentIndex + 1);

    /// <summary>Moves to the previous step (no-op at the first step).</summary>
    public void Previous() => GoTo(CurrentIndex - 1);

    /// <summary>Programmatically moves to <paramref name="index"/> (clamped to valid steps).</summary>
    public void GoTo(int index)
    {
        IReadOnlyList<CodeMagicMoveStep> steps = ActiveSteps;
        if (steps.Count == 0) return;
        int target = Math.Clamp(index, 0, steps.Count - 1);
        ApplyStepTransition(target, userInitiated: false);
    }

    /// <summary>Resumes autoplay and immediately advances if idle.</summary>
    public void Play()
    {
        SetPaused(false);
        _autoPlayEnabledLocally = true;
        if (IsPlaying && _plan is null && ActiveSteps.Count > 1)
        {
            ApplyStepTransition((CurrentIndex + 1) % ActiveSteps.Count, userInitiated: false);
        }
        else
        {
            EnsureLoopState();
        }
    }

    /// <summary>Pauses autoplay.</summary>
    public void Pause()
    {
        SetPaused(true);
        EnsureLoopState();
    }

    /// <summary>Toggles between playing and paused.</summary>
    public void TogglePlay()
    {
        if (IsPlaying) Pause();
        else Play();
    }

    // Internal hooks for fidelity tests
    internal CodeMagicMovePlan? ActivePlan => _plan;
    internal double MoveTime => _time;
    internal double RestTime => _rest;
    internal double RubberOffset => _rubber;
    internal double DisplayedLines => _plan?.Lines ?? RestSource.LineCount;
    internal CodeMagicMoveSource RestSource
    {
        get
        {
            EnsureSteps();
            int idx = CurrentIndex;
            return idx >= 0 && idx < _sources.Length ? _sources[idx] : CodeMagicMoveSource.Empty;
        }
    }
    internal CodeMagicMoveBand[] RestBands
    {
        get
        {
            EnsureSteps();
            int idx = CurrentIndex;
            return idx >= 0 && idx < _bands.Length ? _bands[idx] : [];
        }
    }
    internal CodeMagicMoveSource SourceOf(int index)
    {
        EnsureSteps();
        return _sources[index];
    }
    internal CodeMagicMoveBand[] BandsOf(int index)
    {
        EnsureSteps();
        return _bands[index];
    }

    private IReadOnlyList<CodeMagicMoveStep> ActiveSteps => Steps is { Count: > 0 } ? Steps : s_defaultSteps;
    private bool EffectiveAutoPlay => AutoPlay || _autoPlayEnabledLocally;
    private bool EffectivePaused => IsPaused ?? _paused.Peek();
    private double EffectiveSpeed => double.IsFinite(Speed) && Speed > 0.0 ? Speed : 1.0;
    private double EffectiveIntervalMs => Interval.TotalMilliseconds >= 200.0 ? Interval.TotalMilliseconds : 3200.0;
    private bool IsFullMotion => ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
    private bool CanAnimate => IsFullMotion && IsMounted;

    private string ResolveStepFileName(CodeMagicMoveStep? step)
    {
        if (step is not null && !string.IsNullOrWhiteSpace(step.FileName))
        {
            return step.FileName;
        }
        return FileName ?? string.Empty;
    }

    protected override void OnMount()
    {
        ControllerRef?.Invoke(this);
        EnsureSteps();
        SyncDotTargets(CurrentIndex, animate: false);
        EnsureLoopState();
    }

    protected override void OnUnmount()
    {
        StopLoop();
        CancelMotion();
        _painter.ClearCache();
    }

    // --- Step Corpus & Highlighting -----------------------------------------------------------------------------------

    private void EnsureSteps()
    {
        IReadOnlyList<CodeMagicMoveStep> steps = ActiveSteps;
        bool stepsChanged = !ReferenceEquals(_cachedStepsRef, steps) || _cachedStepsCount != steps.Count;
        bool langChanged = !string.Equals(_cachedLanguage, Language, StringComparison.Ordinal)
            || !string.Equals(_cachedFileName, FileName, StringComparison.Ordinal);

        if (!stepsChanged && !langChanged && _sources.Length == steps.Count)
        {
            return;
        }

        _cachedStepsRef = steps;
        _cachedStepsCount = steps.Count;
        _cachedLanguage = Language;
        _cachedFileName = FileName;
        _restPlanCache.Clear();

        int count = steps.Count;
        if (stepsChanged || _sources.Length != count)
        {
            _sources = new CodeMagicMoveSource[count];
            _bands = new CodeMagicMoveBand[count][];
            _counts = new (int, int)[count];
            int cols = 0;
            int lines = 1;
            for (int i = 0; i < count; i++)
            {
                _sources[i] = CodeMagicMoveSource.Parse(steps[i].Code);
                cols = Math.Max(cols, _sources[i].MaxColumns);
                lines = Math.Max(lines, _sources[i].LineCount);
                if (i == 0)
                {
                    _bands[i] = [];
                    _counts[i] = (0, 0);
                }
                else
                {
                    int[] match = CodeMagicMoveDiff.Match(_sources[i - 1], _sources[i]);
                    _bands[i] = CodeMagicMoveDiff.Bands(_sources[i], match);
                    _counts[i] = CodeMagicMoveDiff.LineCounts(_sources[i - 1], _sources[i]);
                }
            }
            _maxColumns = cols;
            _maxLineCount = lines;

            while (_dotStates.Count < count) _dotStates.Add(new DotAnimState());
            if (_dotStates.Count > count) _dotStates.RemoveRange(count, _dotStates.Count - count);
        }

        // Classify syntax tokens for every step.
        for (int i = 0; i < count; i++)
        {
            string stepFile = ResolveStepFileName(steps[i]);
            _sources[i].Kinds = CodeMagicMoveHighlighter.Classify(_sources[i], Language, stepFile);
        }
    }

    // --- Transitions & Pure-Function Move Timeline --------------------------------------------------------------------

    private void UserGoTo(int index)
    {
        IReadOnlyList<CodeMagicMoveStep> steps = ActiveSteps;
        if (steps.Count == 0) return;
        int target = Math.Clamp(index, 0, steps.Count - 1);
        SetPaused(true);
        if (target == CurrentIndex && _plan is null)
        {
            EnsureLoopState();
            return;
        }
        ApplyStepTransition(target, userInitiated: true);
    }

    private void SetPaused(bool paused)
    {
        if (_paused.Peek() != paused)
        {
            _paused.Value = paused;
            OnPausedChanged?.Invoke(paused);
        }
    }

    private void ApplyStepTransition(int target, bool userInitiated)
    {
        EnsureSteps();
        IReadOnlyList<CodeMagicMoveStep> steps = ActiveSteps;
        int clamped = Math.Clamp(target, 0, steps.Count - 1);
        int oldIndex = _lastSyncedIndex >= 0 && _lastSyncedIndex < steps.Count ? _lastSyncedIndex : CurrentIndex;

        if (_committingDrag)
        {
            _direction = 1.0;
            _rate = 1.0;
        }
        else
        {
            StartMove(oldIndex, clamped);
        }

        _rest = 0.0;
        _lastSyncedIndex = clamped;
        SyncDotTargets(clamped, animate: CanAnimate);

        if (!Value.HasValue)
        {
            _index.Value = clamped;
        }

        if (clamped != oldIndex || userInitiated)
        {
            OnValueChanged?.Invoke(clamped, steps[clamped]);
        }

        EnsureLoopState();
        InvalidateSurface(layoutChanged: true);
        InvalidateDots();
    }

    private void StartMove(int from, int to)
    {
        EnsureSteps();
        if (to < 0 || to >= _sources.Length || !CanAnimate)
        {
            Settle();
            return;
        }
        if (_plan is { } plan)
        {
            if (_planTo == to)
            {
                _direction = 1.0;
                _rate = 1.0;
                return;
            }
            if (_planFrom == to)
            {
                // Back where it came from: the same timeline runs in reverse.
                _direction = -1.0;
                _rate = 1.0;
                return;
            }
            // Somewhere else: rebase smoothly from where every word currently is.
            plan.Evaluate(_time);
            BeginPlan(new CodeMagicMovePlan(plan.Snapshot(), _sources[to], _bands[to]), -1, to);
            return;
        }
        if (from < 0 || from >= _sources.Length || from == to)
        {
            Settle();
            return;
        }
        var planKey = (from, to);
        if (!_restPlanCache.TryGetValue(planKey, out CodeMagicMovePlan? cachedPlan))
        {
            cachedPlan = new CodeMagicMovePlan(new CodeMagicMoveScene(_sources[from], _bands[from]), _sources[to], _bands[to]);
            _restPlanCache[planKey] = cachedPlan;
        }
        else
        {
            cachedPlan.Evaluate(0.0);
        }
        BeginPlan(cachedPlan, from, to);
    }

    private void BeginPlan(CodeMagicMovePlan plan, int from, int to)
    {
        _plan = plan;
        _planFrom = from;
        _planTo = to;
        _time = 0.0;
        _direction = 1.0;
        _rate = 1.0;
        InvalidateSurface(layoutChanged: true);
    }

    private void Settle()
    {
        _plan = null;
        _planFrom = -1;
        _planTo = -1;
        _time = 0.0;
        InvalidateSurface(layoutChanged: true);
    }

    private void CancelMotion()
    {
        _dragging = false;
        _pointerHeld = false;
        _activePointerId = -1;
        _dragTarget = -1;
        _rubber = 0.0;
        _rubberClock = -1.0;
        Settle();
    }

    private void SyncDotTargets(int currentIndex, bool animate)
    {
        for (int i = 0; i < _dotStates.Count; i++)
        {
            DotAnimState dot = _dotStates[i];
            double target = i == currentIndex ? CodeMagicMovePainter.ActivePipWidth : CodeMagicMovePainter.PipSize;
            if (!dot.Initialized || !animate)
            {
                dot.Initialized = true;
                dot.CurrentWidth = target;
                dot.FromWidth = target;
                dot.TargetWidth = target;
                dot.ElapsedMs = 0.0;
                dot.Animating = false;
            }
            else if (Math.Abs(dot.TargetWidth - target) > 0.01)
            {
                dot.FromWidth = dot.CurrentWidth;
                dot.TargetWidth = target;
                dot.ElapsedMs = 0.0;
                dot.Animating = true;
            }
        }
    }

    private bool HasAnimatingDots()
    {
        for (int i = 0; i < _dotStates.Count; i++)
        {
            if (_dotStates[i].Animating) return true;
        }
        return false;
    }

    // --- Single Unified 60fps Frame Loop (Zero DOM Rebuilds) ----------------------------------------------------------

    private bool NeedsFrameLoop()
        => _plan is not null || IsPlaying || _rubberClock >= 0.0 || HasAnimatingDots();

    private void EnsureLoopState()
    {
        if (!IsMounted)
        {
            StopLoop();
            return;
        }
        if (NeedsFrameLoop())
        {
            StartLoop();
        }
        else
        {
            StopLoop();
        }
    }

    private void StartLoop()
    {
        if (_frameTimer is not null || Root?.Clock is not { } clock) return;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        ScheduleNextFrame(clock);
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _frameTimer?.Dispose();
        _frameTimer = null;
        _hasLastTickTime = false;
    }

    private void ScheduleNextFrame(UIClock clock)
    {
        _onFrameTickDelegate ??= OnFrameTick;
        _frameTimer = clock.Schedule(FrameStep, _onFrameTickDelegate);
    }

    private void OnFrameTick()
    {
        _frameTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        if (DemoViewport.Enabled && !_dragging && IsPlaying &&
            (_viewport ??= new(_surfaceRef, EnsureLoopState)).WaitIfHidden(Root))
            return;

        TimeSpan now = clock.Now;
        double dt = _hasLastTickTime ? (now - _lastTickTime).TotalSeconds : 0.016;
        _lastTickTime = now;
        _hasLastTickTime = true;

        // Clamp huge pauses (e.g. tab switch) but allow reasonable manual test advances.
        if (dt <= 0.0) dt = 0.016;
        if (dt > 0.25) dt = 0.25;

        bool keepRunning = StepFrame(dt);
        if (keepRunning && IsMounted)
        {
            ScheduleNextFrame(clock);
        }
    }

    /// <summary>Advances move, autoplay dwell, rubber band spring, and dot pill springs by <paramref name="seconds"/>.</summary>
    internal bool StepFrame(double seconds)
    {
        double ms = seconds * 1000.0;
        bool surfaceChanged = false;
        bool dotsChanged = false;
        bool wasMoving = _plan is not null || _dragging;

        // 1. Rubber-band settle spring
        if (_rubberClock >= 0.0)
        {
            _rubberClock += seconds;
            var (displacement, velocity) = SpringSolver.Evaluate(RubberSpring, _rubberFrom, 0.0, _rubberClock);
            _rubber = displacement;
            if (Math.Abs(displacement) < 0.05 && Math.Abs(velocity) < 0.5)
            {
                _rubber = 0.0;
                _rubberClock = -1.0;
            }
            surfaceChanged = true;
        }

        // 2. Active Magic Move timeline
        if (_plan is { } plan && !_dragging)
        {
            _time += ms * EffectiveSpeed * _rate * _direction;
            if (_direction > 0.0 && _time >= plan.Duration)
            {
                Settle();
            }
            else if (_direction < 0.0 && _time <= 0.0)
            {
                Settle();
            }
            else
            {
                plan.Evaluate(_time);
            }
            surfaceChanged = true;
        }

        // 3. Dot pill width spring (CssSpring over 440ms)
        for (int i = 0; i < _dotStates.Count; i++)
        {
            DotAnimState dot = _dotStates[i];
            if (!dot.Animating) continue;
            dot.ElapsedMs += ms;
            double p = Math.Clamp(dot.ElapsedMs / CodeMagicMovePainter.DotWidthAnimMs, 0.0, 1.0);
            double eased = CodeMagicMoveEasing.CssSpring(p);
            dot.CurrentWidth = dot.FromWidth + (dot.TargetWidth - dot.FromWidth) * eased;
            if (p >= 1.0)
            {
                dot.CurrentWidth = dot.TargetWidth;
                dot.Animating = false;
            }
            dotsChanged = true;
            if (dot.SurfaceRef.Current is DrawingSurfaceElement dotEl)
            {
                dotEl.InvalidateLayout();
                dotEl.InvalidatePaint();
            }
        }

        // 4. Autoplay rest dwell timer (starts from the frame after a move lands; pauses on hover)
        if (IsPlaying && !wasMoving && _plan is null && !_dragging && !_hovered)
        {
            _rest += ms;
            dotsChanged = true;
            if (_rest >= EffectiveIntervalMs)
            {
                _rest = 0.0;
                int count = ActiveSteps.Count;
                if (count > 1)
                {
                    ApplyStepTransition((CurrentIndex + 1) % count, userInitiated: false);
                }
            }
        }

        if (surfaceChanged)
        {
            double curLines = DisplayedLines;
            bool layoutChanged = Math.Abs(curLines - _lastMeasuredLines) > 0.0005;
            _lastMeasuredLines = curLines;
            InvalidateSurface(layoutChanged);
        }

        if (dotsChanged)
        {
            int idx = CurrentIndex;
            if (idx >= 0 && idx < _dotStates.Count && _dotStates[idx].SurfaceRef.Current is DrawingSurfaceElement activeDot)
            {
                activeDot.InvalidatePaint();
            }
        }

        return NeedsFrameLoop() || _dragging;
    }

    private void InvalidateSurface(bool layoutChanged)
    {
        if (_surfaceRef.Current is DrawingSurfaceElement el)
        {
            if (layoutChanged)
            {
                el.InvalidateLayout();
            }
            else
            {
                el.InvalidatePaint();
            }
        }
    }

    private void InvalidateDots()
    {
        for (int i = 0; i < _dotStates.Count; i++)
        {
            if (_dotStates[i].SurfaceRef.Current is DrawingSurfaceElement el)
            {
                el.InvalidateLayout();
                el.InvalidatePaint();
            }
        }
    }

    // --- Horizontal Drag Scrubbing & Rubber Band ----------------------------------------------------------------------

    internal void BeginDrag()
    {
        if (ActiveSteps.Count == 0) return;
        Settle();
        SetPaused(true);
        _dragging = true;
        _dragTarget = -1;
        _rubberClock = -1.0;
        EnsureLoopState();
    }

    internal void DragTo(double offset)
    {
        if (!_dragging) return;
        _lastDragOffset = offset;
        int cur = CurrentIndex;
        int target = offset < 0.0 ? cur + 1 : offset > 0.0 ? cur - 1 : -1;
        int count = ActiveSteps.Count;

        if (target < 0 || target >= count || !CanAnimate)
        {
            if (_plan is not null)
            {
                Settle();
                _dragTarget = -1;
            }
            double d = Math.Max(0.0, Math.Abs(offset) - RubberDeadZone);
            _rubber = target == -1 && offset == 0.0
                ? 0.0
                : Math.Sign(offset) * CodeMagicMovePainter.RubberBandLimit * d / (d + RubberHalf);
            InvalidateSurface(layoutChanged: false);
            return;
        }

        _rubber = 0.0;
        if (_dragTarget != target || _plan is null)
        {
            EnsureSteps();
            BeginPlan(
                new CodeMagicMovePlan(new CodeMagicMoveScene(_sources[cur], _bands[cur]), _sources[target], _bands[target]),
                cur,
                target);
            _dragTarget = target;
        }
        _time = DragShare(offset) * _plan!.Duration;
        _plan.Evaluate(_time);
        double curLines = DisplayedLines;
        bool layoutChanged = Math.Abs(curLines - _lastMeasuredLines) > 0.0005;
        _lastMeasuredLines = curLines;
        InvalidateSurface(layoutChanged);
    }

    internal double DragShare(double offset)
    {
        double width = _surfaceRef.Current is DrawingSurfaceElement el ? el.LastContentBox.Width : 0.0;
        double span = Math.Max(1.0, (width > 0.0 ? width : 600.0) * DragSpan);
        return Math.Clamp(Math.Abs(offset) / span, 0.0, 1.0);
    }

    internal void EndDrag(double offset, double velocity)
    {
        if (!_dragging) return;
        _dragging = false;

        if (Math.Abs(_rubber) > 0.001)
        {
            _rubberFrom = _rubber;
            _rubberClock = 0.0;
        }

        int target = _dragTarget;
        _dragTarget = -1;
        if (_plan is null || target < 0)
        {
            EnsureLoopState();
            return;
        }

        int cur = CurrentIndex;
        int toward = target > cur ? -1 : 1;
        bool flick = Math.Sign(velocity) == toward && Math.Abs(velocity) >= FlickSpeed;
        if (DragShare(offset) > CommitShare || flick)
        {
            _committingDrag = true;
            try
            {
                ApplyStepTransition(target, userInitiated: true);
            }
            finally
            {
                _committingDrag = false;
            }
        }
        else
        {
            _direction = -1.0;
            _rate = RewindRate;
            EnsureLoopState();
        }
    }

    private void OnSurfacePointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left && e.Button != PointerButtons.None)
        {
            return;
        }
        _pointerHeld = true;
        _activePointerId = e.PointerId;
        _pointerDownPos = e.Position;
        _lastDragOffset = 0.0;
        _velHead = 0;
        _velCount = 0;
        RecordVelocitySample(e.Position.X, GetEventSeconds(e));
        _surfaceRef.Current?.SetPointerCapture(e.PointerId);
    }

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (!_pointerHeld || e.PointerId != _activePointerId) return;
        double dx = e.Position.X - _pointerDownPos.X;
        double dy = e.Position.Y - _pointerDownPos.Y;
        RecordVelocitySample(e.Position.X, GetEventSeconds(e));

        if (!_dragging)
        {
            if (Math.Abs(dx) >= DragSlopPx && Math.Abs(dx) > Math.Abs(dy))
            {
                BeginDrag();
                DragTo(dx);
            }
            return;
        }

        DragTo(dx);
    }

    private void OnSurfacePointerUp(PointerEvent e)
    {
        if (!_pointerHeld || e.PointerId != _activePointerId) return;
        _pointerHeld = false;
        _activePointerId = -1;
        _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);
        if (_dragging)
        {
            double dx = e.Position.X - _pointerDownPos.X;
            double vx = ComputeVelocityX(GetEventSeconds(e));
            EndDrag(dx, vx);
        }
    }

    private void OnSurfacePointerCancel(PointerEvent e)
    {
        if (!_pointerHeld || e.PointerId != _activePointerId) return;
        _pointerHeld = false;
        _activePointerId = -1;
        _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);
        if (_dragging)
        {
            EndDrag(0.0, 0.0);
        }
    }

    private double GetEventSeconds(PointerEvent e)
        => e.Timestamp > TimeSpan.Zero ? e.Timestamp.TotalSeconds : (Root?.Clock?.Now.TotalSeconds ?? 0.0);

    private void RecordVelocitySample(double x, double timeSec)
    {
        _velSamples[_velHead] = (x, timeSec);
        _velHead = (_velHead + 1) % VelocityWindowCount;
        if (_velCount < VelocityWindowCount) _velCount++;
    }

    private double ComputeVelocityX(double nowSec)
    {
        if (_velCount < 2) return 0.0;
        int newestIdx = (_velHead - 1 + VelocityWindowCount) % VelocityWindowCount;
        int oldestIdx = (_velHead - _velCount + VelocityWindowCount) % VelocityWindowCount;
        var newest = _velSamples[newestIdx];
        var oldest = _velSamples[oldestIdx];
        double dt = newest.TimeSec - oldest.TimeSec;
        if (dt <= 1e-4)
        {
            dt = nowSec - oldest.TimeSec;
        }
        return dt > 1e-4 ? (newest.X - oldest.X) / dt : 0.0;
    }

    private void OnSurfaceKeyDown(KeyEvent e)
    {
        if (ActiveSteps.Count == 0) return;
        switch (e.Key)
        {
            case "ArrowLeft":
            case "ArrowUp":
                e.PreventDefault();
                UserGoTo(CurrentIndex - 1);
                break;
            case "ArrowRight":
            case "ArrowDown":
                e.PreventDefault();
                UserGoTo(CurrentIndex + 1);
                break;
            case "Home":
                e.PreventDefault();
                UserGoTo(0);
                break;
            case "End":
                e.PreventDefault();
                UserGoTo(ActiveSteps.Count - 1);
                break;
        }
    }

    // --- Measure & Paint Callbacks ------------------------------------------------------------------------------------

    private Size MeasureSurface(DrawingSurfaceMeasureContext ctx)
    {
        EnsureSteps();
        double lines = DisplayedLines;
        _lastMeasuredLines = lines;
        return _painter.MeasureSurface(ctx.TextEngine, ctx.AvailableWidth, _maxColumns, _maxLineCount, lines);
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        EnsureSteps();
        ArcDesignTokens tokens = ArcThemeManager.PeekTokens();
        Color accent = AccentColor ?? tokens.Accent;
        int idx = CurrentIndex;
        CodeMagicMoveSource restSource = idx >= 0 && idx < _sources.Length ? _sources[idx] : CodeMagicMoveSource.Empty;
        CodeMagicMoveBand[] restBands = idx >= 0 && idx < _bands.Length ? _bands[idx] : [];

        _painter.PaintSurface(
            ctx.DrawingContext,
            ctx.ContentBox,
            ctx.TextEngine,
            tokens,
            accent,
            restSource,
            restBands,
            _plan,
            _maxColumns,
            _maxLineCount,
            DisplayedLines,
            _rubber,
            _surfaceFocused.Peek());
    }

    private double ComputeDotFill(int dotIndex)
    {
        if (dotIndex != CurrentIndex) return 0.0;
        if (!IsPlaying) return 1.0;
        if (_plan is not null || _dragging) return 0.0;
        double interval = EffectiveIntervalMs;
        return interval <= 0.0 ? 1.0 : Math.Clamp(_rest / interval, 0.0, 1.0);
    }

    // --- Component Tree -----------------------------------------------------------------------------------------------

    protected override Node Build()
    {
        EnsureSteps();
        ArcDesignTokens tokens = ArcTheme.Tokens;
        IReadOnlyList<CodeMagicMoveStep> steps = ActiveSteps;
        int count = steps.Count;

        // Subscribe to discrete state (NOT mutated per frame)
        int stateIndex = _index.Value;
        _ = _paused.Value;
        bool compact = _compact.Value;
        bool surfaceFocused = _surfaceFocused.Value;

        int idx = count == 0 ? 0 : Math.Clamp(Value ?? stateIndex, 0, count - 1);

        // Synchronize controlled Value changes cleanly into animated moves
        if (_lastSyncedIndex < 0)
        {
            _lastSyncedIndex = idx;
            SyncDotTargets(idx, animate: false);
        }
        else if (_lastSyncedIndex != idx)
        {
            int from = _lastSyncedIndex;
            _lastSyncedIndex = idx;
            if (!_committingDrag)
            {
                StartMove(from, idx);
            }
            _rest = 0.0;
            SyncDotTargets(idx, animate: CanAnimate);
            EnsureLoopState();
        }

        CodeMagicMoveStep? step = idx >= 0 && idx < count ? steps[idx] : null;
        string fileName = ResolveStepFileName(step);
        (int addedLines, int removedLines) = idx >= 0 && idx < _counts.Length ? _counts[idx] : (0, 0);
        bool firstStep = idx <= 0;
        bool lastStep = idx >= count - 1;
        bool playing = IsPlaying;
        Color accent = AccentColor ?? tokens.Accent;
        bool isDark = tokens.IsDark;

        // Header: File icon + filename on left; +added / −removed counts & play/pause icon button on right.
        var playBtn = new UIButton
        {
            Class = "inline-flex size-9 shrink-0 items-center justify-center rounded-full text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => TogglePlay(),
            Children =
            [
                ArcSpecialParts.Glyph(playing ? ArcIcons.Pause : ArcIcons.Play, "size-4 shrink-0 pointer-events-none"),
            ],
        };
        playBtn.Attributes["type"] = "button";
        playBtn.Attributes["data-slot"] = "arc-code-magic-move-play";
        playBtn.Attributes["aria-label"] = playing ? "Pause walkthrough" : "Play walkthrough";

        var countsNode = new Div
        {
            Class = "flex items-center font-mono text-xs tabular-nums",
            Style = FormattableString.Invariant($"gap: 6px; opacity: {(firstStep ? "0" : "1")};"),
            Children =
            [
                new Span("+" + addedLines.ToString(CultureInfo.InvariantCulture))
                {
                    Class = "text-success font-medium",
                },
                new Span("\u2212" + removedLines.ToString(CultureInfo.InvariantCulture))
                {
                    Class = "text-danger font-medium",
                },
            ],
        };
        countsNode.Attributes["data-slot"] = "arc-code-magic-move-counts";

        var header = new Div
        {
            Class = "flex items-center justify-between border-b border-border-subtle bg-surface-raised",
            Style = "padding: 8px 8px 8px 16px; gap: 12px;",
            Children =
            [
                new Div
                {
                    Class = "flex min-w-0 items-center",
                    Style = "gap: 8px;",
                    Children =
                    [
                        ArcSpecialParts.Glyph(ArcIcons.FileCode2, "size-4 shrink-0 text-muted pointer-events-none"),
                        new UIText(string.IsNullOrEmpty(fileName) ? Label : fileName)
                        {
                            Class = "truncate text-[13px] font-medium text-foreground",
                        },
                    ],
                },
                new Div
                {
                    Class = "flex shrink-0 items-center",
                    Style = "gap: 8px;",
                    Children = [countsNode, playBtn],
                },
            ],
        };
        header.Attributes["data-slot"] = "arc-code-magic-move-header";

        // Code Surface: single DrawingSurface driving bands, line numbers, word flight, typing caret, rubber band & height.
        var codeSurface = new DrawingSurface
        {
            Ref = _surfaceRef,
            TabIndex = 0,
            Class = "block w-full select-none outline-none cursor-grab",
            Measure = MeasureSurface,
            Draw = PaintSurface,
            AlwaysRepaint = true,
            ClipToBounds = false,
            OnPointerDown = OnSurfacePointerDown,
            OnPointerMove = OnSurfacePointerMove,
            OnPointerUp = OnSurfacePointerUp,
            OnPointerCancel = OnSurfacePointerCancel,
            OnKeyDown = OnSurfaceKeyDown,
            OnFocus = _ =>
            {
                _surfaceFocused.Value = true;
                InvalidateSurface(layoutChanged: false);
            },
            OnBlur = _ =>
            {
                _surfaceFocused.Value = false;
                InvalidateSurface(layoutChanged: false);
            },
            OnContentBoxChanged = (rect, _) =>
            {
                bool nextCompact = rect.Width > 0f && rect.Width < (float)CodeMagicMovePainter.CompactWidth;
                if (nextCompact != _compact.Peek())
                {
                    _compact.Value = nextCompact;
                }
            },
        };
        codeSurface.Attributes["data-slot"] = "arc-code-magic-move-surface";
        codeSurface.Attributes["role"] = "group";
        codeSurface.Attributes["aria-label"] = count == 0
            ? Label
            : string.Format(CultureInfo.InvariantCulture, "{0}, step {1} of {2}", Label, idx + 1, count);

        // Footer: Caption (title + optional description) & step controls (Previous, Dots, Next).
        var captionChildren = new NodeList(2)
        {
            new UIText(step?.Title ?? string.Empty)
            {
                Class = "truncate text-[13px] font-medium text-foreground leading-snug",
            },
        };
        if (!string.IsNullOrEmpty(step?.Caption))
        {
            captionChildren.Add(new UIText(step.Caption)
            {
                Class = "truncate text-xs text-muted leading-snug",
            });
        }
        var caption = new Div
        {
            Class = "flex min-w-0 flex-1 flex-col justify-center",
            Children = captionChildren,
        };
        caption.Attributes["data-slot"] = "arc-code-magic-move-caption";

        var prevBtn = new UIButton
        {
            Disabled = firstStep,
            Class = ArcSpecialParts.Cn(
                "inline-flex size-9 shrink-0 items-center justify-center rounded-full transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                firstStep
                    ? "text-muted opacity-40 cursor-default"
                    : "text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer"),
            OnClick = _ => UserGoTo(idx - 1),
            Children = [ArcSpecialParts.Glyph(ArcIcons.ChevronLeft, "size-4 shrink-0 pointer-events-none")],
        };
        prevBtn.Attributes["type"] = "button";
        prevBtn.Attributes["data-slot"] = "arc-code-magic-move-prev";
        prevBtn.Attributes["aria-label"] = "Previous step";

        var nextBtn = new UIButton
        {
            Disabled = lastStep,
            Class = ArcSpecialParts.Cn(
                "inline-flex size-9 shrink-0 items-center justify-center rounded-full transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                lastStep
                    ? "text-muted opacity-40 cursor-default"
                    : "text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer"),
            OnClick = _ => UserGoTo(idx + 1),
            Children = [ArcSpecialParts.Glyph(ArcIcons.ChevronRight, "size-4 shrink-0 pointer-events-none")],
        };
        nextBtn.Attributes["type"] = "button";
        nextBtn.Attributes["data-slot"] = "arc-code-magic-move-next";
        nextBtn.Attributes["aria-label"] = "Next step";

        double dotHeight = compact ? CodeMagicMovePainter.DotHeightCompact : CodeMagicMovePainter.DotHeight;
        var dotsNodes = new NodeList(count);
        for (int i = 0; i < count; i++)
        {
            int targetIdx = i;
            DotAnimState dotState = _dotStates[i];
            var dotCanvas = new DrawingSurface
            {
                Ref = dotState.SurfaceRef,
                Class = "block pointer-events-none",
                AlwaysRepaint = true,
                Measure = _ =>
                {
                    double w = Math.Max(CodeMagicMovePainter.DotMinWidth, dotState.CurrentWidth + CodeMagicMovePainter.DotPadX * 2.0);
                    return new Size((float)w, (float)dotHeight);
                },
                Draw = ctx =>
                {
                    ArcDesignTokens t = ArcThemeManager.PeekTokens();
                    Color pipColor = t.BorderStrong;
                    Color fillColor = AccentColor ?? t.Accent;
                    CodeMagicMovePainter.PaintDot(
                        ctx.DrawingContext,
                        ctx.ContentBox,
                        dotState.CurrentWidth,
                        targetIdx == CurrentIndex,
                        ComputeDotFill(targetIdx),
                        pipColor,
                        fillColor);
                },
            };

            var dotBtn = new UIButton
            {
                Key = "step-" + i.ToString(CultureInfo.InvariantCulture),
                Class = "inline-flex items-center justify-center bg-transparent p-0 border-0 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-full",
                OnClick = _ => UserGoTo(targetIdx),
                Children = [dotCanvas],
            };
            dotBtn.Attributes["type"] = "button";
            dotBtn.Attributes["data-slot"] = "arc-code-magic-move-step";
            dotBtn.Attributes["data-current"] = i == idx ? "true" : "false";
            dotBtn.Attributes["aria-label"] = string.Format(CultureInfo.InvariantCulture, "Step {0}: {1}", i + 1, steps[i].Title);
            dotsNodes.Add(dotBtn);
        }

        var dotsRow = new Div
        {
            Class = "flex items-center justify-center",
            Children = dotsNodes,
        };
        dotsRow.Attributes["data-slot"] = "arc-code-magic-move-dots";

        var controls = new Div
        {
            Class = compact ? "flex w-full items-center justify-between" : "flex shrink-0 items-center",
            Children = [prevBtn, dotsRow, nextBtn],
        };
        controls.Attributes["data-slot"] = "arc-code-magic-move-controls";

        var footer = new Div
        {
            Class = compact
                ? "flex flex-col border-t border-border-subtle"
                : "flex items-center justify-between border-t border-border-subtle",
            Style = compact
                ? "padding: 12px 8px 4px 12px; gap: 6px;"
                : "padding: 8px 8px 8px 16px; gap: 12px;",
            Children = [caption, controls],
        };
        footer.Attributes["data-slot"] = "arc-code-magic-move-footer";

        var root = new Div
        {
            OnPointerEnter = e =>
            {
                if (e.PointerType == PointerType.Mouse)
                {
                    _hovered = true;
                }
            },
            OnPointerLeave = _ => _hovered = false,
            Children = [header, codeSurface, footer],
        };
        root.Attributes["data-step"] = idx.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-playing"] = playing ? "true" : "false";
        root.Attributes["data-moving"] = IsMoving ? "true" : "false";
        root.Attributes["data-compact"] = compact ? "true" : "false";
        root.Attributes["data-dark"] = isDark ? "true" : "false";
        root.Attributes["data-focused"] = surfaceFocused ? "true" : "false";

        return ArcSpecialParts.Style(
            root,
            "arc-code-magic-move",
            "flex w-full max-w-[680px] flex-col overflow-hidden rounded-[20px] border border-border bg-surface text-foreground",
            Class,
            Rest);
    }
}
