using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcCopyButton = AwA.Arc.CopyButton;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>One slice of a <see cref="PrizeWheel"/>: its label, odds weight, reward detail, copyable code, and optional custom colors.</summary>
public sealed record PrizeWheelSegment(
    string Id,
    string Label,
    string? Code = null,
    double Weight = 1.0,
    string? Description = null,
    Color? Color = null,
    bool IsFeatured = false,
    Color? Foreground = null)
{
    /// <summary>Alias for <see cref="Description"/> matching official Arc's <c>Detail</c> property.</summary>
    public string? Detail
    {
        get => Description;
        init => Description = value;
    }

    /// <summary>Alias for <see cref="Color"/> matching official Arc's <c>Fill</c> property.</summary>
    public Color? Fill
    {
        get => Color;
        init => Color = value;
    }

    public PrizeWheelSegment(string label, double weight = 1.0)
        : this(label, label, null, weight, null, null, false, null)
    {
    }

    public override string ToString() => Label ?? string.Empty;
}

/// <summary>
/// Interactive prize wheel with real angular-momentum physics (1:1 port of official Arc <c>PrizeWheel</c>):
/// flick the wheel to throw it at hand velocity, or hold the metallic hub (or Enter/Space) to wind it back
/// while an accent charge ring fills clockwise and release to launch. A flexible tapered-capsule pointer bends
/// against every rim peg via substepped SDF collision and snaps back with a damped spring wobble; the wheel
/// decelerates cubically onto a weighted or server-picked winner; the won slice cross-fades to accent and lifts
/// into a reward card with a dashed copyable code box beside a tabular odds breakdown.
/// </summary>
public sealed partial class PrizeWheel : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);

    private const double HighlightSeconds = 0.36;
    private const double FlightDelay = 0.1;
    private const double FlightStartScale = 0.18;
    private const double CardExitSeconds = 0.15;
    private const double HubPressScale = 0.95;
    private const double HubSpring = 18.2;
    private static readonly SpringSpec s_flight = SpringSpec.FromPhysical(74.0, 15.0);

    private static readonly IReadOnlyList<PrizeWheelSegment> s_defaultSegments =
    [
        new("5-off", "5% off", "WHEEL-5OFF", 30.0, "On your next annual plan"),
        new("free-week", "Free week", "WHEEL-WEEK", 12.0, "Seven extra days on any plan"),
        new("25-off", "25% off", "WHEEL-25OFF", 18.0, "On your next annual plan"),
        new("team-plan", "Team plan", "WHEEL-TEAMYEAR", 1.0, "A full year of the team plan, free", IsFeatured: true),
        new("font-pack", "Font pack", "WHEEL-FONTS", 20.0, "Twelve display typefaces to keep"),
        new("extra-storage", "Extra storage", "WHEEL-50GB", 14.0, "Another 50 GB for six months"),
        new("3x-exports", "3x exports", "WHEEL-3XEXP", 3.0, "Triple export credits this quarter"),
        new("1-1-session", "1:1 session", "WHEEL-SESSION", 2.0, "Thirty minutes with a product designer"),
    ];

    private enum Phase
    {
        Idle,
        Charging,
        Dragging,
        Spinning,
        Won,
    }

    private readonly PrizeWheelModel _model = new();
    private readonly PrizeWheelPainter _painter = new();

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _stageRef = new();
    private readonly Ref<Element> _wheelRef = new();
    private readonly Ref<Element> _hubRef = new();
    private readonly Ref<Element> _idleRef = new();
    private readonly Ref<Element> _cardRef = new();
    private readonly Ref<Element> _statusRef = new();

    // Mutated ONLY on discrete phase transitions (won / cleared / weak hint) — NEVER inside the 60fps loop!
    private readonly State<int> _panelVersion = new(0);

    private readonly double[] _sampleTimes = new double[24];
    private readonly double[] _sampleAngles = new double[24];

    private IDisposable? _timer;
    private DemoViewport? _viewport;
    private TimeSpan _lastClock;
    private bool _hasLastClock;

    private IReadOnlyList<PrizeWheelSegment>? _loadedSegments;
    private bool _loadedSizesByWeight;
    private int _loadedCount = -1;
    private int _geometryVersion;

    private Phase _phase = Phase.Idle;
    private int _resultIndex = -1;
    private PrizeWheelSegment? _result;
    private bool _isClaimed;
    private bool _weak;
    private bool _statusFlip;

    private double _highlight;
    private double _highlightTime;
    private double _charge;
    private bool _chargeByPointer;
    private string? _chargeKey;
    private double _pressRotation;
    private double _hubScale = 1.0;
    private double _hubScaleVelocity;
    private double _hubLabelOpacity = 1.0;

    private long _activePointerId = -1;
    private double _dragAngle;
    private int _sampleCount;
    private int _sampleHead;

    private double _flightTime = -1.0;
    private double _flightOffsetX;
    private double _flightOffsetY;
    private double _exitTime = -1.0;
    private bool _cardVisible;

    private double _lastFaceRotation = double.NaN;
    private double _lastFaceFlap = double.NaN;
    private double _lastFaceHighlight = double.NaN;
    private double _lastFaceCharge = double.NaN;
    private double _lastFaceHubScale = double.NaN;
    private double _lastFaceHubLabelOpacity = double.NaN;
    private double _driftRenderElapsed;

    // --- Public API (1:1 official Arc + full backwards compatibility) ----------------------------------------

    /// <summary>The slices clockwise from 12 o'clock (six to ten read best).</summary>
    public IReadOnlyList<PrizeWheelSegment>? Segments { get; set; }

    /// <summary>Duration of a programmatic spin (<see cref="Spin"/> / <see cref="SpinTo"/>). Default 4.8s.</summary>
    public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(4.8);

    /// <summary>Minimum full rotations for a programmatic spin (<see cref="Spin"/> / <see cref="SpinTo"/>). Default 5.</summary>
    public int Turns { get; set; } = 5;

    /// <summary>Whether slice angles are proportional to weights (true) or equal (false). Default true.</summary>
    public bool SizesByWeight { get; set; } = true;

    /// <summary>Label shown on the center hub. Default "Spin".</summary>
    public string SpinText { get; set; } = "Spin";

    /// <summary>Accessible name of the wheel. Default "Prize wheel".</summary>
    public string Label { get; set; } = "Prize wheel";

    /// <summary>Whether flicking, holding the hub, pressing Enter/Space, and "Spin again" are enabled. Default true.</summary>
    public bool IsInteractive { get; set; } = true;

    /// <summary>Whether the reward panel (idle copy, flying reward card, odds list) is shown beside/below the wheel. Default true.</summary>
    public bool IsPanelVisible { get; set; } = true;

    /// <summary>Whether the odds table is shown inside the reward panel. Default true.</summary>
    public bool IsOddsVisible { get; set; } = true;

    /// <summary>Locks the wheel after one spin: hub reads <see cref="ClaimedText"/> and hides "Spin again" until <see cref="ClearResult"/>.</summary>
    public bool IsSingleSpin { get; set; }

    /// <summary>Multiplier for idle drift before the first spin (default 1; 0 holds still).</summary>
    public double DriftSpeed { get; set; } = 1.0;

    /// <summary>Pauses the idle drift while keeping interactive/programmatic spins working.</summary>
    public bool IsDriftPaused { get; set; }

    /// <summary>Optional accent color override for pointer, featured slice, charge ring, and winning highlight.</summary>
    public Color? AccentColor { get; set; }

    /// <summary>Heading beside the wheel before the first win.</summary>
    public string Title { get; set; } = "Try your luck";

    /// <summary>Supporting copy under the heading.</summary>
    public string Description { get; set; } = "Every slice is a reward you can use right away.";

    /// <summary>Gesture hint under the description.</summary>
    public string HintText { get; set; } = "Drag the wheel and let go, or press and hold the hub.";

    /// <summary>Hint shown after a flick slower than 260 deg/s.</summary>
    public string WeakHintText { get; set; } = "Too gentle. Give it a quicker flick.";

    /// <summary>Label on the reward card's replay button.</summary>
    public string SpinAgainText { get; set; } = "Spin again";

    /// <summary>Label on the center hub once a single-spin wheel has been claimed.</summary>
    public string ClaimedText { get; set; } = "Claimed";

    /// <summary>Copy button idle label.</summary>
    public string CopyText { get; set; } = "Copy code";

    /// <summary>Copy button copied label.</summary>
    public string CopiedText { get; set; } = "Copied";

    /// <summary>Copy button failure label.</summary>
    public string CopyFailedText { get; set; } = "Copy failed";

    /// <summary>Heading above the odds list.</summary>
    public string OddsTitle { get; set; } = "Odds";

    /// <summary>Live announcement when a spin begins.</summary>
    public string SpinningText { get; set; } = "Spinning";

    /// <summary>Live announcement format when a spin lands (<c>{0}</c> = prize label).</summary>
    public string WonAnnouncement { get; set; } = "You won {0}.";

    /// <summary>Live announcement format appended when the winning slice has a code (<c>{0}</c> = spelled code).</summary>
    public string CodeAnnouncement { get; set; } = "Your code is {0}.";

    /// <summary>Optional explicit wheel diameter in CSS pixels (e.g., 300 for compact wheel-only raffles). Null uses responsive sizing up to 480px.</summary>
    public double? WheelSize { get; set; }

    /// <summary>Width of the metallic rim in the 400-unit drawing box. Default 16.</summary>
    public double RimWidth { get; set; } = PrizeWheelPainter.DefaultRimWidth;

    /// <summary>Length of the pointer in the 400-unit drawing box. Default 29.</summary>
    public double PointerLength { get; set; } = PrizeWheelPainter.DefaultPointerLength;

    /// <summary>Optional callback choosing the winning index on user gestures (e.g., server-determined draw).</summary>
    public Func<IReadOnlyList<PrizeWheelSegment>, int>? WinnerPicker { get; set; }

    /// <summary>Optional deterministic random generator in [0, 1) (defaults to <see cref="Random.Shared"/>).</summary>
    public Func<double>? RandomSource { get; set; }

    /// <summary>Optional per-instance motion level override (defaults to <see cref="ArcThemeManager"/>).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Raised when the wheel comes to rest on a winning slice.</summary>
    public Action<int, PrizeWheelSegment>? OnSpinCompleted { get; set; }

    /// <summary>Raised each time a rim peg crosses the top pointer.</summary>
    public Action? OnTicked { get; set; }

    /// <summary>Raised when <see cref="Result"/> changes (to the winner on landing, or (-1, null) when cleared/restarted).</summary>
    public Action<int, PrizeWheelSegment?>? OnSelectionChanged { get; set; }

    /// <summary>Raised when the reward card's Copy button copies the won code.</summary>
    public Action<PrizeWheelSegment>? OnCodeCopied { get; set; }

    /// <summary>Optional callback receiving the mounted <see cref="PrizeWheel"/> instance for imperative <see cref="Spin"/>, <see cref="SpinTo"/>, or <see cref="ClearResult"/> calls.</summary>
    public Action<PrizeWheel>? OnReady { get; set; }

    public string? Style { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // --- Inspection properties -------------------------------------------------------------------------------

    public int ResultIndex => _resultIndex;
    public PrizeWheelSegment? Result => _result;
    public bool IsSpinning => _phase == Phase.Spinning;
    public bool IsCharging => _phase == Phase.Charging;
    public bool IsClaimed => _isClaimed;
    public double Rotation => _model.Rotation;
    public double Flap => _model.Flap;
    public double Charge => _phase == Phase.Charging ? _charge : 0.0;
    public int Ticks => _model.Ticks;
    public double Highlight => _highlight;
    public string DisplayHint => _weak ? WeakHintText : HintText;
    internal PrizeWheelModel Model
    {
        get
        {
            EnsureModel();
            return _model;
        }
    }

    private IReadOnlyList<PrizeWheelSegment> EffectiveSegments
        => Segments is { Count: > 0 } ? Segments : s_defaultSegments;

    private ArcMotionLevel EffectiveMotionLevel
        => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    private bool IsFullMotion => EffectiveMotionLevel == ArcMotionLevel.Full;

    private bool CanStart => (_phase is Phase.Idle or Phase.Won) && !_isClaimed;

    private string HubText => _isClaimed ? ClaimedText : SpinText;

    private bool IsSpinAgainVisible => IsInteractive && !IsSingleSpin;

    // --- Imperative API --------------------------------------------------------------------------------------

    /// <summary>
    /// Draws a winner by segment weights and spins to it over <see cref="Duration"/> with at least
    /// <see cref="Turns"/> full turns. Returns the winner index, or -1 if already spinning or claimed.
    /// </summary>
    public int Spin()
    {
        EnsureModel();
        if (!CanStart || _model.Count == 0)
        {
            return -1;
        }
        int index = _model.Pick(NextRandom());
        if (index < 0)
        {
            return -1;
        }
        Begin(index, spot => _model.Plan(index, spot, Math.Max(1, Turns), Math.Max(0.3, Duration.TotalSeconds)));
        return index;
    }

    /// <summary>
    /// Spins the wheel to a caller-selected segment <paramref name="winnerIndex"/> over <see cref="Duration"/>.
    /// Ignored while spinning, when claimed, or when out of range.
    /// </summary>
    public void SpinTo(int winnerIndex)
    {
        EnsureModel();
        if (!CanStart || winnerIndex < 0 || winnerIndex >= _model.Count)
        {
            return;
        }
        Begin(winnerIndex, spot => _model.Plan(winnerIndex, spot, Math.Max(1, Turns), Math.Max(0.3, Duration.TotalSeconds)));
    }

    /// <summary>
    /// Clears the current result, hides the reward card, restores the idle panel copy, and unlocks a
    /// single-spin wheel. The wheel remains at its current rotation.
    /// </summary>
    public void ClearResult()
    {
        bool hadState = _resultIndex >= 0 || _isClaimed || _weak;
        Dismiss(animate: false);
        _isClaimed = false;
        _weak = false;
        if (_phase == Phase.Won)
        {
            _phase = Phase.Idle;
        }
        if (hadState)
        {
            BumpPanelVersion();
        }
        ApplyElementState();
        EnsureTimerIfNeeded();
        InvalidateWheel();
    }

    /// <summary>Spins at medium throw strength (assistive activation and "Spin again").</summary>
    public void SpinMedium() => Gesture(PrizeWheelModel.MediumThrow, ramp: true);

    protected override void OnUnmount()
    {
        StopTimer();
        _painter.ReleaseCaches();
    }

    // --- Simulation & Lifecycle ------------------------------------------------------------------------------

    private double NextRandom()
    {
        double v = RandomSource is not null ? RandomSource() : Random.Shared.NextDouble();
        return double.IsFinite(v) ? Math.Clamp(v, 0.0, 0.999999999) : 0.5;
    }

    private void EnsureModel()
    {
        var segs = EffectiveSegments;
        if (ReferenceEquals(_loadedSegments, segs) && _loadedCount == segs.Count && _loadedSizesByWeight == SizesByWeight)
        {
            return;
        }
        _loadedSegments = segs;
        _loadedCount = segs.Count;
        _loadedSizesByWeight = SizesByWeight;
        var weights = new double[segs.Count];
        for (int i = 0; i < segs.Count; i++)
        {
            weights[i] = segs[i].Weight;
        }
        _model.Load(weights, SizesByWeight);
        _geometryVersion++;
        _painter.InvalidateGeometry();
        if (_resultIndex >= segs.Count)
        {
            _resultIndex = -1;
            _result = null;
            _cardVisible = false;
            _highlight = 0.0;
        }
    }

    private void StopTimer()
    {
        _viewport?.Cancel();
        _timer?.Dispose();
        _timer = null;
        _hasLastClock = false;
    }

    private bool NeedsSimulationTick()
    {
        bool full = IsFullMotion;
        bool driftActive = full && _phase == Phase.Idle && _resultIndex < 0 && !_isClaimed && !IsDriftPaused && DriftSpeed > 0.0;
        return driftActive
            || _phase is Phase.Charging or Phase.Dragging or Phase.Spinning
            || _model.IsCoasting
            || _model.IsFlapMoving
            || (_resultIndex >= 0 && _highlight < 1.0)
            || Math.Abs(_hubScale - (_phase == Phase.Charging && _chargeByPointer ? HubPressScale : 1.0)) > 0.0005
            || Math.Abs(_hubScaleVelocity) > 0.005
            || Math.Abs(_hubLabelOpacity - (_phase == Phase.Spinning ? 0.5 : 1.0)) > 0.002
            || _flightTime >= 0.0
            || _exitTime >= 0.0;
    }

    private void EnsureTimerIfNeeded()
    {
        if (!NeedsSimulationTick())
        {
            return;
        }
        EnsureTimer();
    }

    private void EnsureTimer()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastClock = clock.Now;
        _hasLastClock = true;

        void ScheduleNext() => _timer = clock.Schedule(FrameInterval, OnFrame);

        void OnFrame()
        {
            _timer = null;
            if (!IsMounted || Root?.Clock is not { } clk)
            {
                return;
            }
            if (DemoViewport.Enabled && _phase == Phase.Idle && !_model.IsCoasting &&
                (_viewport ??= new(_rootRef, EnsureTimerIfNeeded)).WaitIfHidden(Root))
                return;

            double dt = _hasLastClock ? (clk.Now - _lastClock).TotalSeconds : FrameDtSec;
            _lastClock = clk.Now;
            _hasLastClock = true;
            if (dt <= 0.0001 || dt > 0.1)
            {
                dt = FrameDtSec;
            }

            bool keepGoing = Step(dt);
            if (keepGoing)
            {
                ScheduleNext();
            }
        }

        ScheduleNext();
    }

    private bool Step(double dt)
    {
        EnsureModel();
        bool full = IsFullMotion;

        // If motion was reduced mid-spin, land immediately
        if (_phase == Phase.Spinning && !full)
        {
            _model.Jump(_model.Target, NextRandom());
            Finish();
            InvalidateWheel();
            return NeedsSimulationTick();
        }

        _model.IsPointerLive = full;
        _model.Drift = full && _phase == Phase.Idle && _resultIndex < 0 && !_isClaimed && !IsDriftPaused
            ? PrizeWheelModel.DriftRate * Math.Max(0.0, DriftSpeed)
            : 0.0;

        if (_phase == Phase.Charging)
        {
            _charge = Math.Min(1.0, _charge + dt / PrizeWheelModel.ChargeSeconds);
            if (full)
            {
                double wind = _charge * _charge * (3.0 - 2.0 * _charge);
                _model.TurnTo(_pressRotation - PrizeWheelModel.WindBack * wind);
            }
        }

        bool wasSpinning = _model.IsSpinning;
        int ticks = _model.Step(dt);
        for (int i = 0; i < ticks; i++)
        {
            OnTicked?.Invoke();
        }

        if (_phase == Phase.Spinning && wasSpinning && !_model.IsSpinning)
        {
            Finish();
        }

        if (_resultIndex >= 0 && _highlight < 1.0)
        {
            _highlightTime += dt;
            _highlight = PrizeWheelModel.StandardEase(Math.Min(1.0, _highlightTime / HighlightSeconds));
        }

        bool hubMoving = StepHub(dt, full);
        bool cardMoving = StepCard(dt);
        bool keepRunning = _model.Drift != 0.0
            || _phase is Phase.Charging or Phase.Dragging or Phase.Spinning
            || _model.IsCoasting
            || _model.IsFlapMoving
            || (_resultIndex >= 0 && _highlight < 1.0)
            || hubMoving
            || cardMoving;
        double charge = Charge;
        bool faceChanged = double.IsNaN(_lastFaceRotation)
            || Math.Abs(_model.Rotation - _lastFaceRotation) > 1e-6
            || Math.Abs(_model.Flap - _lastFaceFlap) > 1e-5
            || Math.Abs(_highlight - _lastFaceHighlight) > 1e-5
            || Math.Abs(charge - _lastFaceCharge) > 1e-5
            || Math.Abs(_hubScale - _lastFaceHubScale) > 1e-5
            || Math.Abs(_hubLabelOpacity - _lastFaceHubLabelOpacity) > 1e-5;
        if (faceChanged)
        {
            bool slowIdleDrift = keepRunning
                && _phase == Phase.Idle
                && _model.Drift != 0.0
                && !_model.IsSpinning
                && !_model.IsCoasting
                && !_model.IsFlapMoving
                && _resultIndex < 0
                && !hubMoving;
            if (slowIdleDrift)
            {
                _driftRenderElapsed += dt;
                if (_driftRenderElapsed >= 1.0 / 30.0)
                {
                    _driftRenderElapsed = 0.0;
                    CommitFaceVisual(charge);
                }
            }
            else
            {
                _driftRenderElapsed = 0.0;
                CommitFaceVisual(charge);
            }
        }
        return keepRunning;
    }

    private void CommitFaceVisual(double charge)
    {
        _lastFaceRotation = _model.Rotation;
        _lastFaceFlap = _model.Flap;
        _lastFaceHighlight = _highlight;
        _lastFaceCharge = charge;
        _lastFaceHubScale = _hubScale;
        _lastFaceHubLabelOpacity = _hubLabelOpacity;
        InvalidateWheel();
    }

    private bool StepHub(double dt, bool full)
    {
        double target = _phase == Phase.Charging && _chargeByPointer ? HubPressScale : 1.0;
        bool moving = false;
        if (full)
        {
            int steps = Math.Max(1, (int)Math.Ceiling(dt * 240.0));
            double h = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                double accel = HubSpring * HubSpring * (target - _hubScale) - 2.0 * HubSpring * _hubScaleVelocity;
                _hubScaleVelocity += accel * h;
                _hubScale += _hubScaleVelocity * h;
            }
            moving = Math.Abs(target - _hubScale) > 0.0005 || Math.Abs(_hubScaleVelocity) > 0.005;
            if (!moving)
            {
                _hubScale = target;
                _hubScaleVelocity = 0.0;
            }
        }
        else
        {
            _hubScale = target;
            _hubScaleVelocity = 0.0;
        }

        double targetOpacity = _phase == Phase.Spinning ? 0.5 : 1.0;
        if (Math.Abs(_hubLabelOpacity - targetOpacity) > 0.002)
        {
            _hubLabelOpacity += (targetOpacity - _hubLabelOpacity) * (1.0 - Math.Exp(-dt / 0.06));
            moving = true;
        }
        else
        {
            _hubLabelOpacity = targetOpacity;
        }
        return moving;
    }

    private bool StepCard(double dt)
    {
        var cardEl = _cardRef.Current;
        if (_flightTime >= 0.0)
        {
            _flightTime += dt;
            double t = _flightTime - FlightDelay;
            if (t <= 0.0)
            {
                ApplyCardFlight(cardEl, 0.0);
                return true;
            }
            var (displacement, velocity) = SpringSolver.Evaluate(s_flight, 1.0, 0.0, t);
            if (t > 0.3 && Math.Abs(displacement) < 0.0008 && Math.Abs(velocity) < 0.01)
            {
                _flightTime = -1.0;
                if (cardEl is not null)
                {
                    cardEl.SetStyleOverride("transform", null);
                    cardEl.SetStyleOverride("opacity", "1");
                    cardEl.SetStyleOverride("pointer-events", "auto");
                }
                return false;
            }
            ApplyCardFlight(cardEl, 1.0 - displacement);
            return true;
        }

        if (_exitTime >= 0.0)
        {
            _exitTime += dt;
            double u = Math.Min(1.0, _exitTime / CardExitSeconds);
            double op = 1.0 - PrizeWheelModel.StandardEase(u);
            if (cardEl is not null)
            {
                cardEl.SetStyleOverride("opacity", op.ToString("0.###", CultureInfo.InvariantCulture));
            }
            if (u >= 1.0)
            {
                _exitTime = -1.0;
                _cardVisible = false;
                if (cardEl is not null)
                {
                    cardEl.SetStyleOverride("opacity", "0");
                    cardEl.SetStyleOverride("pointer-events", "none");
                    cardEl.SetStyleOverride("transform", null);
                }
                return false;
            }
            return true;
        }
        return false;
    }

    private void ApplyCardFlight(Element? cardEl, double progress)
    {
        if (cardEl is null)
        {
            return;
        }
        double scale = FlightStartScale + (1.0 - FlightStartScale) * progress;
        double tx = _flightOffsetX * (1.0 - progress);
        double ty = _flightOffsetY * (1.0 - progress);
        double opacity = Math.Clamp(progress, 0.0, 1.0);
        cardEl.SetStyleOverride("transform", FormattableString.Invariant($"translate({tx:0.##}px, {ty:0.##}px) scale({scale:0.####})"));
        cardEl.SetStyleOverride("opacity", opacity.ToString("0.###", CultureInfo.InvariantCulture));
    }

    // --- Gestures & Spin Transitions -------------------------------------------------------------------------

    private void Press(bool byPointer)
    {
        Dismiss(animate: true);
        _model.Hold();
        _phase = Phase.Charging;
        _chargeByPointer = byPointer;
        _charge = 0.0;
        _pressRotation = _model.Rotation;
        if (byPointer && !IsFullMotion)
        {
            _hubScale = HubPressScale;
            _hubScaleVelocity = 0.0;
        }
        ApplyElementState();
        EnsureTimer();
        InvalidateWheel();
    }

    private void Release()
    {
        double charge = _charge;
        _phase = Phase.Idle;
        if (!IsFullMotion)
        {
            _hubScale = 1.0;
        }
        ApplyElementState();
        Gesture(518.0 + 1108.0 * charge, ramp: true);
    }

    private void ThrowFromDrag(double timestampMs)
    {
        _phase = Phase.Idle;
        double velocity = ReleaseVelocity(timestampMs);
        if (Math.Abs(velocity) >= PrizeWheelModel.WeakThrow)
        {
            Gesture(Math.Clamp(velocity, -PrizeWheelModel.MaxThrow, PrizeWheelModel.MaxThrow), ramp: false);
            return;
        }

        // Gentle flick: coast gently back into idle drift and swap to weak-flick hint
        if (IsFullMotion)
        {
            _model.Coast(velocity);
        }
        if (!_weak)
        {
            _weak = true;
            BumpPanelVersion();
        }
        ApplyElementState();
        EnsureTimerIfNeeded();
        InvalidateWheel();
    }

    private double ReleaseVelocity(double nowMs)
    {
        if (_sampleCount < 2)
        {
            return 0.0;
        }
        int size = _sampleTimes.Length;
        int newest = (_sampleHead + size - 1) % size;
        int oldest = newest;
        for (int i = 1; i < _sampleCount; i++)
        {
            int index = (newest - i + size) % size;
            if (nowMs - _sampleTimes[index] > 100.0)
            {
                break;
            }
            oldest = index;
        }
        double dt = _sampleTimes[newest] - _sampleTimes[oldest];
        if (dt < 8.0 || nowMs - _sampleTimes[newest] > 60.0)
        {
            return 0.0;
        }
        return (_sampleAngles[newest] - _sampleAngles[oldest]) / dt * 1000.0;
    }

    private void Sample(double timestampMs)
    {
        _sampleTimes[_sampleHead] = timestampMs;
        _sampleAngles[_sampleHead] = _model.Rotation;
        _sampleHead = (_sampleHead + 1) % _sampleTimes.Length;
        _sampleCount = Math.Min(_sampleCount + 1, _sampleTimes.Length);
    }

    private void Gesture(double velocity, bool ramp)
    {
        EnsureModel();
        var segs = EffectiveSegments;
        if (_model.Count == 0 || _isClaimed)
        {
            return;
        }
        int index = WinnerPicker?.Invoke(segs) ?? -1;
        if (index < 0 || index >= _model.Count)
        {
            index = _model.Pick(NextRandom());
        }
        if (index < 0)
        {
            return;
        }
        Begin(index, spot => _model.Throw(index, spot, velocity, ramp));
    }

    private void Begin(int index, Action<double> plan)
    {
        Dismiss(animate: true);
        if (_weak)
        {
            _weak = false;
            BumpPanelVersion();
        }

        double spot = NextRandom();
        if (IsFullMotion && IsMounted)
        {
            plan(spot);
            _phase = Phase.Spinning;
            Announce(SpinningText);
            ApplyElementState();
            EnsureTimer();
            InvalidateWheel();
            return;
        }

        _model.Jump(index, spot);
        Finish();
    }

    private void Finish()
    {
        EnsureModel();
        var segs = EffectiveSegments;
        int index = _model.Target;
        _phase = Phase.Won;
        if (index < 0 || index >= segs.Count)
        {
            _phase = Phase.Idle;
            ApplyElementState();
            return;
        }

        var segment = segs[index];
        SetResult(index, segment);
        if (IsSingleSpin)
        {
            _isClaimed = true;
        }

        var level = EffectiveMotionLevel;
        _highlightTime = 0.0;
        _highlight = level == ArcMotionLevel.Off || !IsMounted ? 1.0 : 0.0;

        ShowCard(fly: level == ArcMotionLevel.Full && IsMounted);
        BumpPanelVersion();
        ApplyElementState();
        EnsureTimerIfNeeded();
        InvalidateWheel();

        string announcement = FormatSafe(WonAnnouncement, segment.Label ?? string.Empty);
        if (!string.IsNullOrEmpty(segment.Code))
        {
            announcement += " " + FormatSafe(CodeAnnouncement, SpellCode(segment.Code));
        }
        Announce(announcement);
        OnSpinCompleted?.Invoke(index, segment);
    }

    private void ShowCard(bool fly)
    {
        if (!IsPanelVisible)
        {
            return;
        }
        _exitTime = -1.0;
        _cardVisible = true;
        var cardEl = _cardRef.Current;
        if (!fly || cardEl is null || _stageRef.Current is not { } stageEl)
        {
            _flightTime = -1.0;
            if (cardEl is not null)
            {
                cardEl.SetStyleOverride("transform", null);
                cardEl.SetStyleOverride("opacity", "1");
                cardEl.SetStyleOverride("pointer-events", "auto");
            }
            return;
        }

        var stageRect = stageEl.GetBoundingClientRect();
        var cardRect = cardEl.GetBoundingClientRect();
        double side = Math.Min(stageRect.Width, stageRect.Height);
        double unit = side / PrizeWheelPainter.Box;
        double startX = stageRect.Left + stageRect.Width * 0.5;
        double startY = stageRect.Top + stageRect.Height * 0.5 - (PrizeWheelPainter.HubRadius + PrizeWheelPainter.SliceRadius) * 0.5 * unit;

        if (cardRect.Width > 1f && cardRect.Height > 1f)
        {
            _flightOffsetX = startX - cardRect.Center.X;
            _flightOffsetY = startY - cardRect.Center.Y;
        }
        else
        {
            _flightOffsetX = -220.0;
            _flightOffsetY = -40.0;
        }

        _flightTime = 0.0;
        cardEl.SetStyleOverride("pointer-events", "auto");
        ApplyCardFlight(cardEl, 0.0);
    }

    private void Dismiss(bool animate)
    {
        if (_resultIndex < 0)
        {
            return;
        }
        SetResult(-1, null);
        _highlight = 0.0;
        _highlightTime = 0.0;
        if (_phase == Phase.Won)
        {
            _phase = Phase.Idle;
        }
        if (_cardVisible)
        {
            _flightTime = -1.0;
            var cardEl = _cardRef.Current;
            cardEl?.SetStyleOverride("transform", null);
            if (animate && EffectiveMotionLevel != ArcMotionLevel.Off && IsMounted)
            {
                _exitTime = 0.0;
                cardEl?.SetStyleOverride("pointer-events", "none");
                EnsureTimer();
            }
            else
            {
                _exitTime = -1.0;
                _cardVisible = false;
                if (cardEl is not null)
                {
                    cardEl.SetStyleOverride("opacity", "0");
                    cardEl.SetStyleOverride("pointer-events", "none");
                }
            }
        }
        BumpPanelVersion();
        ApplyElementState();
    }

    private void SetResult(int index, PrizeWheelSegment? segment)
    {
        if (_resultIndex == index && ReferenceEquals(_result, segment))
        {
            return;
        }
        _resultIndex = index;
        _result = segment;
        OnSelectionChanged?.Invoke(index, segment);
    }

    private void BumpPanelVersion()
    {
        _panelVersion.Value = _panelVersion.Peek() + 1;
    }

    private void InvalidateWheel() => (_wheelRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void ApplyElementState()
    {
        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-phase", _phase.ToString().ToLowerInvariant());
            rootEl.SetAttributeOverride("data-spinning", _phase == Phase.Spinning ? "true" : "false");
            rootEl.SetAttributeOverride("data-charging", _phase == Phase.Charging ? "true" : "false");
            rootEl.SetAttributeOverride("data-won", _resultIndex >= 0 ? "true" : "false");
            rootEl.SetAttributeOverride("data-claimed", _isClaimed ? "true" : "false");
        }

        if (_stageRef.Current is { } stageEl)
        {
            string cursor = !IsInteractive || _phase == Phase.Spinning || _isClaimed
                ? "default"
                : (_phase == Phase.Dragging ? "grabbing" : "pointer");
            stageEl.SetStyleOverride("cursor", cursor);
        }

        if (_idleRef.Current is { } idleEl)
        {
            bool hideIdle = _resultIndex >= 0;
            idleEl.SetStyleOverride("opacity", hideIdle ? "0" : "1");
            idleEl.SetStyleOverride("transform", hideIdle ? "translateY(-4px)" : "translateY(0px)");
            idleEl.SetStyleOverride("pointer-events", hideIdle ? "none" : "auto");
        }
    }

    private void Announce(string message)
    {
        if (_statusRef.Current is { } statusEl)
        {
            _statusFlip = !_statusFlip;
            string text = message.Length == 0 ? string.Empty : (_statusFlip ? message : message + " ");
            statusEl.SetAttributeOverride("aria-label", text);
        }
    }

    // --- Pointer & Keyboard Event Handlers -------------------------------------------------------------------

    private double GetEventTimeMs(Event e)
    {
        TimeSpan ts = e.Timestamp > TimeSpan.Zero ? e.Timestamp : (Root?.Clock?.Now ?? TimeSpan.Zero);
        return ts.TotalMilliseconds;
    }

    private (double Dx, double Dy, double Dist, double OuterRadius, double HubRadius) MeasureWheelHit(Point point)
    {
        if (_stageRef.Current is not { } stageEl)
        {
            return (0, 0, double.PositiveInfinity, 0, 0);
        }
        var rect = stageEl.GetBoundingClientRect();
        double side = Math.Min(rect.Width, rect.Height);
        double unit = side / PrizeWheelPainter.Box;
        double cx = rect.Left + rect.Width * 0.5;
        double cy = rect.Top + rect.Height * 0.5;
        double dx = point.X - cx;
        double dy = point.Y - cy;
        double dist = Math.Sqrt(dx * dx + dy * dy);
        double outer = (PrizeWheelPainter.RimRadius + Math.Max(2.0, RimWidth) * 0.5) * unit;
        double hub = PrizeWheelPainter.HubRadius * unit;
        return (dx, dy, dist, outer, hub);
    }

    private static double AngleOf(double dx, double dy) => Math.Atan2(dx, -dy) * 180.0 / Math.PI;

    private void OnStagePointerDown(PointerEvent e)
    {
        if (!IsInteractive || (e.Button != PointerButtons.Left && e.Button != PointerButtons.None))
        {
            return;
        }
        var (dx, dy, dist, outer, hub) = MeasureWheelHit(e.Position);
        if (dist > outer || !CanStart)
        {
            return;
        }
        e.PreventDefault();
        _hubRef.Current?.Focus();
        _activePointerId = e.PointerId;
        _stageRef.Current?.SetPointerCapture(e.PointerId);

        if (dist <= hub)
        {
            Press(byPointer: true);
            return;
        }

        Dismiss(animate: true);
        _model.Hold();
        _phase = Phase.Dragging;
        _dragAngle = AngleOf(dx, dy);
        _sampleCount = 0;
        _sampleHead = 0;
        Sample(GetEventTimeMs(e));
        ApplyElementState();
        EnsureTimer();
        InvalidateWheel();
    }

    private void OnStagePointerMove(PointerEvent e)
    {
        if (_phase != Phase.Dragging || e.PointerId != _activePointerId)
        {
            return;
        }
        var (dx, dy, _, _, _) = MeasureWheelHit(e.Position);
        double angle = AngleOf(dx, dy);
        double delta = angle - _dragAngle;
        delta -= Math.Round(delta / 360.0) * 360.0;
        _dragAngle = angle;
        _model.TurnTo(_model.Rotation + delta);
        Sample(GetEventTimeMs(e));
        EnsureTimer();
        InvalidateWheel();
    }

    private void OnStagePointerUp(PointerEvent e)
    {
        if (e.PointerId != _activePointerId)
        {
            return;
        }
        _activePointerId = -1;
        _stageRef.Current?.ReleasePointerCapture(e.PointerId);

        if (_phase == Phase.Charging && _chargeByPointer)
        {
            e.PreventDefault();
            Release();
        }
        else if (_phase == Phase.Dragging)
        {
            e.PreventDefault();
            double now = GetEventTimeMs(e);
            Sample(now);
            ThrowFromDrag(now);
        }
    }

    private void OnStagePointerCancel(PointerEvent e)
    {
        if (e.PointerId != _activePointerId)
        {
            return;
        }
        _activePointerId = -1;
        _stageRef.Current?.ReleasePointerCapture(e.PointerId);

        if (_phase == Phase.Charging && _chargeByPointer)
        {
            Release();
        }
        else if (_phase == Phase.Dragging)
        {
            double lastTs = _sampleCount > 0
                ? _sampleTimes[(_sampleHead + _sampleTimes.Length - 1) % _sampleTimes.Length]
                : 0.0;
            ThrowFromDrag(lastTs);
        }
    }

    private void OnHubKeyDown(KeyEvent e)
    {
        if (!IsInteractive || e.Modifiers != KeyModifiers.None)
        {
            return;
        }
        bool isActivate = string.Equals(e.Key, "Enter", StringComparison.Ordinal)
            || string.Equals(e.Key, " ", StringComparison.Ordinal);
        if (!isActivate)
        {
            return;
        }
        e.PreventDefault();
        if (_phase == Phase.Charging || !CanStart)
        {
            return;
        }
        _chargeKey = e.Key;
        Press(byPointer: false);
    }

    private void OnHubKeyUp(KeyEvent e)
    {
        if (_phase == Phase.Charging && !_chargeByPointer && string.Equals(e.Key, _chargeKey, StringComparison.Ordinal))
        {
            e.PreventDefault();
            _chargeKey = null;
            Release();
        }
    }

    private void OnHubBlur(FocusEvent _)
    {
        if (_phase == Phase.Charging && !_chargeByPointer)
        {
            _chargeKey = null;
            Release();
        }
    }

    private void OnSpinAgainClicked(PointerEvent _)
    {
        if (!IsInteractive || _isClaimed || _phase != Phase.Won)
        {
            return;
        }
        _hubRef.Current?.Focus();
        SpinMedium();
    }

    // --- Painting --------------------------------------------------------------------------------------------

    private void PaintWheel(DrawingSurfacePaintContext ctx)
    {
        EnsureModel();
        var tokens = ArcThemeManager.PeekTokens();
        var palette = PrizeWheelPalette.Resolve(tokens, AccentColor);
        var segs = EffectiveSegments;

        _painter.Paint(
            ctx.DrawingContext,
            ctx.ContentBox.Size,
            ctx.TextEngine,
            _model,
            segs,
            palette,
            _geometryVersion,
            RimWidth,
            PointerLength,
            _resultIndex,
            _highlight,
            Charge,
            _hubScale,
            _hubLabelOpacity,
            HubText,
            _isClaimed);
    }

    // --- Build -----------------------------------------------------------------------------------------------

    protected override Node Build()
    {
        _ = _panelVersion.Value;
        var tokens = ArcThemeManager.Tokens;
        var palette = PrizeWheelPalette.Resolve(tokens, AccentColor);
        EnsureModel();
        var segs = EffectiveSegments;

        // Kick off idle drift / post-mount sync cleanly without triggering rebuilds
        UseEffect(() =>
        {
            OnReady?.Invoke(this);
            ApplyElementState();
            EnsureTimerIfNeeded();
            InvalidateWheel();
            return null;
        }, DriftSpeed, IsDriftPaused, IsInteractive, IsSingleSpin, SizesByWeight, AccentColor, MotionLevel, tokens.IsDark);

        var wheelCanvas = new DrawingSurface(PaintWheel)
        {
            Key = "wheel-surface",
            Ref = _wheelRef,
            ClipToBounds = false,
            Class = "pointer-events-none block h-full w-full",
        };
        wheelCanvas.Attributes["role"] = "img";
        wheelCanvas.Attributes["aria-label"] = BuildOddsDescription(segs);
        wheelCanvas.Attributes["data-slot"] = "arc-prize-wheel-face";

        // Center hub keyboard focus target + accessible button (24% diameter = 96 / 400 matching HubRadius = 48)
        var hubTarget = new Div
        {
            Key = "wheel-hub",
            Ref = _hubRef,
            TabIndex = IsInteractive ? 0 : -1,
            Class = "absolute rounded-pill outline-none focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2",
            Style = "left: 38%; top: 38%; width: 24%; height: 24%;",
            OnKeyDown = OnHubKeyDown,
            OnKeyUp = OnHubKeyUp,
            OnBlur = OnHubBlur,
        };
        hubTarget.Attributes["role"] = "button";
        hubTarget.Attributes["aria-label"] = Label;
        hubTarget.Attributes["data-slot"] = "arc-prize-wheel-spin";
        if (!IsInteractive || _isClaimed)
        {
            hubTarget.Attributes["aria-disabled"] = "true";
        }

        string stageCursor = !IsInteractive || _phase == Phase.Spinning || _isClaimed ? "default" : "pointer";
        string stageStyle = WheelSize.HasValue
            ? FormattableString.Invariant($"width: {WheelSize.Value:0.##}px; height: {WheelSize.Value:0.##}px; flex-shrink: 0; overflow: visible; cursor: {stageCursor};")
            : IsPanelVisible
                ? FormattableString.Invariant($"flex: 1 1 340px; width: 100%; max-width: 480px; aspect-ratio: 1 / 1; overflow: visible; cursor: {stageCursor};")
                : FormattableString.Invariant($"width: 100%; max-width: 480px; aspect-ratio: 1 / 1; overflow: visible; cursor: {stageCursor};");

        var wheelStage = new Div
        {
            Key = "wheel-stage",
            Ref = _stageRef,
            Class = "relative select-none",
            Style = stageStyle,
            OnPointerDown = OnStagePointerDown,
            OnPointerMove = OnStagePointerMove,
            OnPointerUp = OnStagePointerUp,
            OnPointerCancel = OnStagePointerCancel,
            Children = [wheelCanvas, hubTarget],
        };
        wheelStage.Attributes["data-slot"] = "arc-prize-wheel-stage";

        var statusRegion = new Div
        {
            Key = "wheel-status",
            Ref = _statusRef,
            Class = "pointer-events-none absolute overflow-hidden",
            Style = "left: 0; top: 0; width: 1px; height: 1px; opacity: 0;",
        };
        statusRegion.Attributes["role"] = "status";
        statusRegion.Attributes["aria-live"] = "polite";
        statusRegion.Attributes["data-slot"] = "arc-prize-wheel-status";

        var rootChildren = new NodeList { wheelStage };
        if (IsPanelVisible)
        {
            rootChildren.Add(BuildRewardPanel(segs, palette));
        }
        rootChildren.Add(statusRegion);

        string rootStyle = IsPanelVisible
            ? "column-gap: 40px; row-gap: 24px; overflow: visible;"
            : "overflow: visible;";
        if (!string.IsNullOrWhiteSpace(Style))
        {
            rootStyle = rootStyle + " " + Style;
        }

        var root = new Div
        {
            Ref = _rootRef,
            Style = rootStyle,
            Children = rootChildren,
        };
        root.Attributes["data-phase"] = _phase.ToString().ToLowerInvariant();
        root.Attributes["data-spinning"] = _phase == Phase.Spinning ? "true" : "false";
        root.Attributes["data-charging"] = _phase == Phase.Charging ? "true" : "false";
        root.Attributes["data-won"] = _resultIndex >= 0 ? "true" : "false";
        root.Attributes["data-claimed"] = _isClaimed ? "true" : "false";

        return ArcSpecialParts.Style(
            root,
            "arc-prize-wheel",
            IsPanelVisible
                ? "relative flex w-full flex-wrap items-center justify-center text-foreground"
                : "relative flex items-center justify-center text-foreground",
            Class,
            Rest);
    }

    private Node BuildRewardPanel(IReadOnlyList<PrizeWheelSegment> segs, PrizeWheelPalette palette)
    {
        bool hasWinner = _resultIndex >= 0 && _resultIndex < segs.Count;
        var won = hasWinner ? segs[_resultIndex] : null;
        string accentCss = ArcSpecialParts.CssColor(palette.Accent);

        // 1. Idle copy (fades and nudges up -4px when a reward card arrives)
        string idleStyle = hasWinner
            ? "gap: 8px; opacity: 0; transform: translateY(-4px); pointer-events: none; transition: opacity 160ms ease, transform 160ms ease;"
            : "gap: 8px; opacity: 1; transform: translateY(0px); pointer-events: auto; transition: opacity 160ms ease, transform 160ms ease;";

        var idleBlock = new Div
        {
            Key = "panel-idle",
            Ref = _idleRef,
            Class = "col-start-1 row-start-1 flex flex-col self-center",
            Style = idleStyle,
            Children =
            [
                new UIText(Title)
                {
                    Class = "font-medium text-foreground",
                    Style = "font-size: 20px; line-height: 22px; letter-spacing: -0.6px;",
                },
                new UIText(Description)
                {
                    Class = "text-secondary",
                    Style = "font-size: 13px; line-height: 18.2px;",
                },
                new UIText(DisplayHint)
                {
                    Class = "text-muted",
                    Style = "margin-top: 8px; font-size: 13px; line-height: 18.2px;",
                },
            ],
        };
        idleBlock.Attributes["data-slot"] = "arc-prize-wheel-idle";

        // 2. Invisible sizer card reserving the tallest card's height so layout never jumps on win
        var sizerSeg = BuildSizerSegment(segs);
        var sizerCard = BuildCardChrome(sizerSeg, palette, isSizer: true);

        // 3. Live reward card (mounted persistently so flight coordinates are always known)
        var liveCard = BuildCardChrome(won ?? sizerSeg, palette, isSizer: false, visible: _cardVisible && won is not null);

        var slot = new Div
        {
            Class = "grid w-full",
            Style = "overflow: visible;",
            Children = [idleBlock, sizerCard, liveCard],
        };
        slot.Attributes["data-slot"] = "arc-prize-wheel-slot";

        var panelChildren = new NodeList { slot };

        // 4. Odds table with featured accent dot and winning row highlight
        if (IsOddsVisible)
        {
            var oddsRows = new NodeList(segs.Count);
            for (int i = 0; i < segs.Count; i++)
            {
                var s = segs[i];
                bool isWon = i == _resultIndex;
                string chanceText = FormatPercent(_model.Chance(i));

                var labelGroup = new NodeList
                {
                    new UIText(s.Label)
                    {
                        Class = isWon ? "truncate text-foreground font-medium" : "truncate text-secondary",
                        Style = "font-size: 13px; line-height: 18.2px;",
                    },
                };

                if (s.IsFeatured)
                {
                    var dot = new Span
                    {
                        Class = "shrink-0 rounded-pill",
                        Style = FormattableString.Invariant($"width: 6px; height: 6px; margin-left: 8px; background: {accentCss};"),
                    };
                    dot.Attributes["aria-hidden"] = "true";
                    dot.Attributes["data-slot"] = "arc-prize-wheel-featured-dot";
                    labelGroup.Add(dot);
                }

                var row = new Div
                {
                    Key = $"{s.Id}-{i}",
                    Class = "flex items-center justify-between gap-2 border-b border-border-subtle",
                    Style = "padding: 7px 0;",
                    Children =
                    [
                        new Div { Class = "flex min-w-0 items-center", Children = labelGroup },
                        new UIText(chanceText)
                        {
                            Class = isWon ? "shrink-0 tabular-nums text-foreground font-medium" : "shrink-0 tabular-nums text-muted",
                            Style = "font-size: 13px; line-height: 18.2px;",
                        },
                    ],
                };
                row.Attributes["data-slot"] = "arc-prize-wheel-odds-row";
                row.Attributes["data-won"] = isWon ? "true" : "false";
                if (s.IsFeatured)
                {
                    row.Attributes["data-featured"] = "true";
                }
                oddsRows.Add(row);
            }

            var oddsSection = new Div
            {
                Class = "flex w-full flex-col",
                Style = "gap: 8px;",
                Children =
                [
                    new UIText(OddsTitle)
                    {
                        Class = "text-muted",
                        Style = "font-size: 12px; line-height: 16px;",
                    },
                    new Div
                    {
                        Class = "flex w-full flex-col border-t border-border-subtle",
                        Children = oddsRows,
                    },
                ],
            };
            oddsSection.Attributes["data-slot"] = "arc-prize-wheel-odds";
            panelChildren.Add(oddsSection);
        }

        var panel = new Div
        {
            Key = "wheel-panel",
            Class = "flex flex-col",
            Style = "width: 320px; max-width: 100%; flex: 0 1 320px; gap: 20px; overflow: visible;",
            Children = panelChildren,
        };
        panel.Attributes["data-slot"] = "arc-prize-wheel-panel";
        return panel;
    }

    private Node BuildCardChrome(PrizeWheelSegment segment, PrizeWheelPalette palette, bool isSizer, bool visible = false)
    {
        var body = new NodeList
        {
            new UIText(segment.Label)
            {
                Class = "font-medium text-foreground",
                Style = "font-size: 28px; line-height: 30.8px; letter-spacing: -0.84px;",
            },
        };

        if (!string.IsNullOrEmpty(segment.Description))
        {
            body.Add(new UIText(segment.Description)
            {
                Class = "text-secondary",
                Style = "font-size: 13px; line-height: 18.2px;",
            });
        }

        if (!string.IsNullOrEmpty(segment.Code))
        {
            var copyBtn = new ArcCopyButton
            {
                Key = isSizer ? "sizer-copy" : $"copy-{segment.Id}-{_resultIndex}",
                Text = segment.Code,
                Label = CopyText,
                CopiedLabel = CopiedText,
                ResetDelayMs = 1800,
                Variant = ButtonVariant.Primary,
                Size = ControlSize.Small,
                Disabled = isSizer,
                Class = "shrink-0",
                Rest = new AttributeDictionary
                {
                    ["style"] = "border-radius: 8px; height: 32px; min-height: 32px; padding: 0 12px;",
                },
                OnCopy = isSizer ? null : _ =>
                {
                    Announce(CopiedText);
                    if (_resultIndex >= 0 && _result is { } won)
                    {
                        OnCodeCopied?.Invoke(won);
                    }
                },
            };

            var copyHost = new Span
            {
                Class = "inline-flex shrink-0",
                Children = [copyBtn],
            };
            copyHost.Attributes["data-slot"] = isSizer ? "arc-prize-wheel-sizer-copy" : "arc-prize-wheel-copy";

            var codeBox = new Div
            {
                Class = "flex items-center justify-between gap-2",
                Style = "margin-top: 12px; padding: 6px 6px 6px 16px; border: 1px dashed var(--arc-border-strong); border-radius: 14px;",
                Children =
                [
                    new UIText(segment.Code)
                    {
                        Class = "min-w-0 truncate font-mono tabular-nums text-foreground",
                        Style = "font-size: 13px; line-height: 18.2px;",
                    },
                    copyHost,
                ],
            };
            codeBox.Attributes["data-slot"] = isSizer ? "arc-prize-wheel-sizer-code" : "arc-prize-wheel-code";
            body.Add(codeBox);
        }

        if (IsSpinAgainVisible)
        {
            var againAttrs = new AttributeDictionary
            {
                ["data-slot"] = isSizer ? "arc-prize-wheel-sizer-again" : "arc-prize-wheel-spin-again",
            };
            var againBtn = new ArcButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ControlSize.Small,
                Disabled = isSizer,
                Class = "self-start text-secondary",
                OnClick = isSizer ? null : OnSpinAgainClicked,
                Rest = againAttrs,
                Children =
                [
                    ArcSpecialParts.Glyph(ArcIcons.RotateCw, "size-4 shrink-0 pointer-events-none"),
                    new UIText(SpinAgainText),
                ],
            };
            body.Add(new Div
            {
                Style = "margin: 8px 0 0 -12px;",
                Children = [againBtn],
            });
        }

        string cardBaseStyle = FormattableString.Invariant(
            $"padding: 20px; border-radius: 24px; border: 1px solid var(--arc-border); background: var(--arc-surface-raised); box-shadow: {palette.CardShadowCss};");

        if (isSizer)
        {
            var sizer = new Div
            {
                Key = "panel-sizer",
                Class = "col-start-1 row-start-1 pointer-events-none select-none flex flex-col",
                Style = cardBaseStyle + " gap: 8px; opacity: 0; visibility: hidden;",
                Children = body,
            };
            sizer.Attributes["aria-hidden"] = "true";
            sizer.Attributes["data-slot"] = "arc-prize-wheel-sizer";
            return sizer;
        }

        bool isAnimating = _flightTime >= 0.0 || _exitTime >= 0.0;
        string liveVisStyle = visible
            ? (isAnimating ? " opacity: 0; pointer-events: auto;" : " opacity: 1; pointer-events: auto;")
            : " opacity: 0; pointer-events: none;";

        var card = new Div
        {
            Key = "panel-card",
            Ref = _cardRef,
            Class = "col-start-1 row-start-1 flex flex-col",
            Style = cardBaseStyle + " gap: 8px;" + liveVisStyle,
            Children = body,
        };
        card.Attributes["data-slot"] = "arc-prize-wheel-card";
        card.Attributes["data-visible"] = visible ? "true" : "false";
        return card;
    }

    private static PrizeWheelSegment BuildSizerSegment(IReadOnlyList<PrizeWheelSegment> segs)
    {
        string longestLabel = string.Empty;
        string? longestDetail = null;
        string? longestCode = null;
        for (int i = 0; i < segs.Count; i++)
        {
            var s = segs[i];
            if (s.Label is { Length: > 0 } lbl && lbl.Length > longestLabel.Length)
            {
                longestLabel = lbl;
            }
            if (s.Description is { Length: > 0 } det && det.Length > (longestDetail?.Length ?? -1))
            {
                longestDetail = det;
            }
            if (s.Code is { Length: > 0 } code && code.Length > (longestCode?.Length ?? -1))
            {
                longestCode = code;
            }
        }
        return new PrizeWheelSegment("sizer", longestLabel, longestCode, 1.0, longestDetail);
    }

    private string BuildOddsDescription(IReadOnlyList<PrizeWheelSegment> segs)
    {
        var sb = new StringBuilder(Label);
        sb.Append('.');
        int count = Math.Min(segs.Count, _model.Count);
        for (int i = 0; i < count; i++)
        {
            sb.Append(i == 0 ? " " : "; ")
              .Append(segs[i].Label)
              .Append(' ')
              .Append(FormatPercent(_model.Chance(i)));
        }
        return sb.Append('.').ToString();
    }

    internal static string FormatPercent(double chance)
    {
        double percent = chance * 100.0;
        if (percent <= 0.0)
        {
            return "0%";
        }
        if (percent < 1.0)
        {
            return "<1%";
        }
        return Math.Round(percent).ToString("0", CultureInfo.InvariantCulture) + "%";
    }

    private static string SpellCode(string code)
    {
        var sb = new StringBuilder(code.Length * 2);
        for (int i = 0; i < code.Length; i++)
        {
            char c = code[i];
            if (char.IsWhiteSpace(c))
            {
                continue;
            }
            if (sb.Length > 0)
            {
                sb.Append(' ');
            }
            sb.Append(c);
        }
        return sb.ToString();
    }

    private static string FormatSafe(string format, string value)
    {
        try
        {
            return string.Format(CultureInfo.CurrentCulture, format, value);
        }
        catch (FormatException)
        {
            return format + " " + value;
        }
    }
}
