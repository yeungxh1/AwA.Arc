using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// The motion of <see cref="GhostMascot"/>, matching official <c>TKCode.Arc</c>'s <c>GhostMascot.Motion.cs</c> 1:1
/// and driven by AwAUI's <see cref="UIClock"/> -> <see cref="AwAUI.UI.DrawingSurfaceElement.InvalidatePaint"/> with
/// zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class GhostMascot
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private double[] _pose = null!;
    private double[] _from = null!;
    private double[] _fromVelocity = null!;
    private double[] _to = null!;
    private double[] _velocity = null!;
    private bool _motionReady;

    private ArcMotionLevel _level = ArcMotionLevel.Off;
    private GhostMascotStatus _poseStatus = GhostMascotStatus.Idle;
    private GhostMascotStatus _effectiveStatus = GhostMascotStatus.Idle;
    private double _clock;

    private bool _blending;
    private double _blendStart;

    // Phases that only grow (cycles).
    private double _floatPhase;
    private double _hemPhase;
    private double _swirlPhase;
    private double _writePhase;

    // The eyes' spring (x, y in -1 to 1) and its target.
    private double _gazeX;
    private double _gazeY;
    private double _gazeVelocityX;
    private double _gazeVelocityY;
    private double _gazeTargetX;
    private double _gazeTargetY;

    // Interactive pointer gaze tracking (hover/move over mascot).
    private bool _pointerInside;
    private double _pointerGazeX;
    private double _pointerGazeY;

    // Blinks and idle glances.
    private double _blinkStart = double.NegativeInfinity;
    private double _nextBlink = 1.6;
    private int _blinkCount;
    private int _glanceIndex;
    private double _nextGlance = 1.2;

    // One-shot gestures on the real clock.
    private double _sparkleStart = double.NaN;
    private double _wobbleStart = double.NaN;
    private double _bounceStart = double.NaN;

    // Self-play while no status is set.
    private int _playIndex;
    private double _playTime;

    // UIClock timer (zero per-frame allocations via cached delegate).
    private IDisposable? _loopTimer;
    private DemoViewport? _viewport;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private Action? _tickDelegate;

    // Test & diagnostics hooks (1:1 with TKCode.Arc).
    public bool IsLoopActive => _loopTimer is not null;
    public bool IsBlending => _blending;
    public bool IsStill => _level != ArcMotionLevel.Full;
    public ReadOnlySpan<double> Pose
    {
        get
        {
            EnsureMotion();
            return _pose;
        }
    }
    public double Clock => _clock;
    public double FloatPhase => _floatPhase;
    public double HemPhase => _hemPhase;
    public double SwirlPhase => _swirlPhase;
    public double WritePhase => _writePhase;
    public (double X, double Y) Gaze => (_gazeX, _gazeY);
    public double WobbleNow => double.IsNaN(_wobbleStart) ? 0 : GhostMascotPose.Wobble(_clock - _wobbleStart);
    public double SparkleGrowNow => IsStill || double.IsNaN(_sparkleStart) ? 1 : GhostMascotPose.SparkleGrow(_clock - _sparkleStart);
    public double BlinkNow
    {
        get
        {
            if (IsStill) return 0;
            EnsureMotion();
            return GhostMascotPose.BlinkClosure(_clock - _blinkStart) * _pose[GhostMascotPose.Blink];
        }
    }
    public (double HopY, double ScaleX, double ScaleY) BounceNow =>
        IsStill || double.IsNaN(_bounceStart) ? (0.0, 1.0, 1.0) : GhostMascotPose.TapBounce(_clock - _bounceStart);

    /// <summary>Advances the clocks by <paramref name="seconds"/> as one frame would (tests drive the motion with it).</summary>
    public bool Advance(double seconds)
    {
        EnsureMotion();
        return Step(seconds);
    }

    private bool Animates => _level == ArcMotionLevel.Full && IsMounted;

    private void EnsureMotion()
    {
        if (_motionReady)
        {
            return;
        }
        _motionReady = true;
        _pose = new double[GhostMascotPose.Count];
        _from = new double[GhostMascotPose.Count];
        _fromVelocity = new double[GhostMascotPose.Count];
        _to = new double[GhostMascotPose.Count];
        _velocity = new double[GhostMascotPose.Count];
        var initial = _status ?? GhostMascotSamples.StatusAt(0);
        _effectiveStatus = initial;
        _poseStatus = initial;
        GhostMascotPose.Write(initial, _to);
        CreateDrawing();
        SettleNow();
        SyncOutline();
    }

    private ArcMotionLevel ResolveEffectiveMotionLevel()
    {
        if (!IsMounted)
        {
            return ArcMotionLevel.Off;
        }
        return _motionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;
    }

    private void RefreshLevel(ArcMotionLevel? explicitLevel = null)
    {
        var level = explicitLevel ?? ResolveEffectiveMotionLevel();
        if (level != _level)
        {
            _level = level;
            if (level != ArcMotionLevel.Full)
            {
                // Reduced and off: a still pose for the status, switched in place; no loops, glances, blinks or wobble.
                SettleNow();
            }
            SyncOutline();
            InvalidateSurface();
        }
        UpdateLoop();
    }

    private void OnRequestedStatusChanged(GhostMascotStatus? requested)
    {
        if (requested is { } status)
        {
            ShowStatus(status, selfPlay: false);
        }
        else
        {
            _playIndex = 0;
            _playTime = 0;
            ShowStatus(GhostMascotSamples.StatusAt(0), selfPlay: false);
        }
        UpdateLoop();
    }

    /// <summary>Shows <paramref name="status"/> (a requested status or the next self-play step).</summary>
    private void ShowStatus(GhostMascotStatus status, bool selfPlay)
    {
        var previous = _effectiveStatus;
        SetPoseStatus(status);
        _effectiveStatus = status;
        SyncDomAttributes();
        SyncStatusLabel(status);
        if (selfPlay && status != previous)
        {
            OnStatusChanged?.Invoke(status);
            StatusChanged?.Invoke(this, new GhostMascotStatusChangedEventArgs(status));
        }
    }

    /// <summary>Points the pose at <paramref name="status"/>, blending from the frame on screen under full motion.</summary>
    private void SetPoseStatus(GhostMascotStatus status)
    {
        var previous = _poseStatus;
        _poseStatus = status;
        if (Animates)
        {
            // The blend starts exactly where the ghost is, with the velocity it has.
            for (var i = 0; i < GhostMascotPose.Count; i++)
            {
                _from[i] = _pose[i];
                _fromVelocity[i] = _velocity[i];
            }
            GhostMascotPose.Write(status, _to);
            _blending = true;
            _blendStart = _clock;
            if (status != previous)
            {
                if (status == GhostMascotStatus.Done)
                {
                    _sparkleStart = _clock;
                }
                if (status == GhostMascotStatus.Error)
                {
                    _wobbleStart = _clock;
                }
            }
        }
        else
        {
            GhostMascotPose.Write(status, _to);
            SettleNow();
        }
        SyncOutline();
        InvalidateSurface();
    }

    private void SettleNow()
    {
        _blending = false;
        _sparkleStart = double.NaN;
        _wobbleStart = double.NaN;
        _bounceStart = double.NaN;
        _blinkStart = double.NegativeInfinity;
        for (var i = 0; i < GhostMascotPose.Count; i++)
        {
            _pose[i] = _to[i];
            _velocity[i] = 0;
        }
        UpdateGazeTarget();
        _gazeX = _gazeTargetX;
        _gazeY = _gazeTargetY;
        _gazeVelocityX = 0;
        _gazeVelocityY = 0;
    }

    /// <summary>Whether frames are needed: always under full motion (the ghost floats); under reduced only to self-play.</summary>
    public bool NeedsFrames() => _level switch
    {
        ArcMotionLevel.Full => true,
        ArcMotionLevel.Reduced => IsSelfPlaying,
        _ => false,
    };

    private void UpdateLoop()
    {
        if (!IsMounted || _isPaused || !NeedsFrames() || Root?.Clock is not { } clock)
        {
            StopLoop();
            return;
        }
        if (_loopTimer is not null)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _tickDelegate ??= OnAnimationTick;
        _loopTimer = clock.Schedule(s_frameInterval, _tickDelegate);
    }

    private void StopLoop()
    {
        _viewport?.Cancel();
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }

    private void OnAnimationTick()
    {
        _loopTimer = null;
        if (!IsMounted || _isPaused)
        {
            return;
        }
        if (!DemoViewport.Enabled && _rootRef is not null && AiVisibleTimer.WaitIfHidden(_rootRef, _tickDelegate ??= OnAnimationTick, out _loopTimer))
        {
            _hasLastTickTime = false;
            return;
        }

        if (DemoViewport.Enabled && _rootRef is { } view &&
            (_viewport ??= new(view, UpdateLoop)).WaitIfHidden(Root))
            return;

        // Re-check motion level in case it changed without a rebuild yet.
        var currentLevel = ResolveEffectiveMotionLevel();
        if (currentLevel != _level)
        {
            RefreshLevel(currentLevel);
            if (!NeedsFrames())
            {
                return;
            }
        }

        var clock = Root?.Clock;
        if (clock is null)
        {
            return;
        }

        double dt = _hasLastTickTime
            ? (clock.Now - _lastTickTime).TotalSeconds
            : s_frameInterval.TotalSeconds;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;

        if (dt <= 0.0)
        {
            dt = s_frameInterval.TotalSeconds;
        }

        bool keepGoing = Step(dt);
        if (keepGoing && IsMounted && !_isPaused && _loopTimer is null)
        {
            _tickDelegate ??= OnAnimationTick;
            _loopTimer = clock.Schedule(s_frameInterval, _tickDelegate);
        }
    }

    private bool Step(double dt)
    {
        dt = Math.Clamp(dt, 0.0, 0.1);
        _clock += dt;

        if (IsSelfPlaying)
        {
            _playTime += dt;
            double stepSeconds = GhostMascotSamples.SecondsAt(_playIndex);
            if (_playTime >= stepSeconds)
            {
                // Keep the overshoot so the steps keep their lengths over many loops.
                _playTime -= stepSeconds;
                _playIndex = (_playIndex + 1) % GhostMascotSamples.Count;
                ShowStatus(GhostMascotSamples.StatusAt(_playIndex), selfPlay: true);
            }
        }

        if (_level != ArcMotionLevel.Full)
        {
            // Reduced: the loop only keeps self-play going; the still pose repaints when the status changes.
            return !_isPaused && NeedsFrames();
        }

        EvaluatePose();
        _floatPhase += _pose[GhostMascotPose.FloatRate] * dt;
        _hemPhase += _pose[GhostMascotPose.HemRate] * dt;
        _swirlPhase += _pose[GhostMascotPose.SwirlRate] * dt;
        _writePhase += _pose[GhostMascotPose.WriteRate] * dt;
        StepBlinkAndGlance();
        UpdateGazeTarget();

        var omega = Math.Max(1.0, _pose[GhostMascotPose.GazeStiffness]);
        (_gazeX, _gazeVelocityX) = GhostMascotPose.Spring(_gazeX, _gazeVelocityX, _gazeTargetX, omega, dt);
        (_gazeY, _gazeVelocityY) = GhostMascotPose.Spring(_gazeY, _gazeVelocityY, _gazeTargetY, omega, dt);

        if (!double.IsNaN(_wobbleStart) && _clock - _wobbleStart >= GhostMascotPose.WobbleDuration)
        {
            _wobbleStart = double.NaN;
        }
        if (!double.IsNaN(_sparkleStart) && _clock - _sparkleStart >= GhostMascotPose.SparkleGrowDuration)
        {
            _sparkleStart = double.NaN;
        }
        if (!double.IsNaN(_bounceStart) && _clock - _bounceStart >= GhostMascotPose.BounceDuration)
        {
            _bounceStart = double.NaN;
        }

        SyncOutline();
        InvalidateSurface();
        return !_isPaused && NeedsFrames();
    }

    private void EvaluatePose()
    {
        if (!_blending)
        {
            for (var i = 0; i < GhostMascotPose.Count; i++)
            {
                _pose[i] = _to[i];
                _velocity[i] = 0;
            }
            return;
        }
        var p = (_clock - _blendStart) / GhostMascotPose.BlendDuration;
        for (var i = 0; i < GhostMascotPose.Count; i++)
        {
            (_pose[i], _velocity[i]) = GhostMascotPose.Blend(_from[i], _fromVelocity[i], _to[i], p);
        }
        // The eye spring's stiffness switches at once: a slow drift starts slow, a quick saccade starts quick.
        _pose[GhostMascotPose.GazeStiffness] = _to[GhostMascotPose.GazeStiffness];
        _velocity[GhostMascotPose.GazeStiffness] = 0;
        if (p >= 1)
        {
            _blending = false;
        }
    }

    private void StepBlinkAndGlance()
    {
        if (_clock >= _nextBlink)
        {
            _blinkStart = _clock;
            _blinkCount++;
            _nextBlink = _clock + 2.4 + 2.8 * GhostMascotPose.Hash(_blinkCount);
        }
        if (_clock >= _nextGlance)
        {
            _glanceIndex++;
            _nextGlance = _clock + 1.1 + 1.4 * GhostMascotPose.Hash(_glanceIndex + 101);
        }
    }

    /// <summary>
    /// The eyes' target: the status's gaze, the idle glance (weighted by the pose's glance value), interactive pointer
    /// follow while hovered, and, while writing, the pen tip (weighted by the pen's visibility).
    /// </summary>
    private void UpdateGazeTarget()
    {
        var (x, y) = GhostMascotPose.Gaze(_poseStatus);
        if (!IsStill)
        {
            if (_pointerInside && FollowPointer && _pose[GhostMascotPose.Sleep] < 0.5)
            {
                // Smoothly follow pointer while hovered (writing pen takes priority below).
                x = x * 0.15 + _pointerGazeX * 0.85;
                y = y * 0.15 + _pointerGazeY * 0.85;
            }
            else
            {
                var glance = _pose[GhostMascotPose.Glance];
                if (glance > 0.001)
                {
                    var (gx, gy) = GhostMascotPose.GlanceAt(_glanceIndex);
                    x += glance * gx;
                    y += glance * gy;
                }
            }
        }
        var pen = _pose[GhostMascotPose.Pen];
        if (pen > 0.001)
        {
            var layout = Layout;
            var (tipX, tipY) = PenTip(layout);
            var eyeX = 50.0 + _pose[GhostMascotPose.Shift] * layout.Motion;
            var eyeY = BodyEyeY + (_pose[GhostMascotPose.Lift] + FloatOffset) * layout.Motion;
            var dx = tipX - eyeX;
            var dy = tipY - eyeY;
            var length = Math.Max(1.0, Math.Sqrt(dx * dx + dy * dy));
            x = x * (1.0 - pen) + pen * dx / length;
            y = y * (1.0 - pen) + pen * dy / length;
        }
        _gazeTargetX = Math.Clamp(x, -1.0, 1.0);
        _gazeTargetY = Math.Clamp(y, -1.0, 1.0);
    }

    /// <summary>The float's vertical offset now (drawing units, negative is up).</summary>
    public double FloatOffset
    {
        get
        {
            if (IsStill) return 0.0;
            EnsureMotion();
            return -2.6 * _pose[GhostMascotPose.FloatAmp] * Math.Sin(2.0 * Math.PI * _floatPhase);
        }
    }

    /// <summary>The float's vertical velocity now (units per second, positive is down).</summary>
    public double FloatVelocity
    {
        get
        {
            if (IsStill) return 0.0;
            EnsureMotion();
            return -2.6 * _pose[GhostMascotPose.FloatAmp] * 2.0 * Math.PI * _pose[GhostMascotPose.FloatRate] * Math.Cos(2.0 * Math.PI * _floatPhase);
        }
    }

    /// <summary>The swirl's drawn window (from its outer end) now; a half drawn swirl when still.</summary>
    public (double Tail, double Head) SwirlNow => IsStill ? (0.0, 0.5) : GhostMascotPose.SwirlWindow(_swirlPhase);

    /// <summary>The writing cycle now; half a written line with the pen down when still.</summary>
    public (double Written, double Pen, double PenLift) WritingNow =>
        GhostMascotPose.Writing(IsStill ? GhostMascotPose.StillWritingPhase : _writePhase);
}
