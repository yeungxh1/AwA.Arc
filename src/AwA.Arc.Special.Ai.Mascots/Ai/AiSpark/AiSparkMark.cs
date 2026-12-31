using System;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// The drawn spark engine of <see cref="AiSpark"/>, ported 1:1 from official <c>TKCode.Arc.AiSparkMark</c> onto
/// AwAUI's retained <see cref="DrawingSurface"/> with zero per-frame simulation allocations:
/// four tapered primary rays, four lighter diagonals (dots under 18 px), a soft core, subtle OKLCH radial &amp; conic
/// luminescence, two orbiting satellite particles while writing (40 px and up), and for the avatar a round tinted tile.
/// <para>
/// Every status transition blends from the mark's live pose and velocity on a critically damped spring
/// (<see cref="AiSparkPose.Blend"/>), done gathers toward the core while spin glides home monotonically on a cubic
/// Hermite curve to the next quarter turn, and error plays a decaying shake while easing to a muted danger tone in OKLab.
/// </para>
/// </summary>
public sealed class AiSparkMark
{
    // Primary rays on the axes, diagonals between them (clockwise from 12 o'clock).
    private static readonly Matrix3x2[] s_primaryTurns =
    [
        Turn(0.0),
        Turn(90.0),
        Turn(180.0),
        Turn(270.0),
    ];

    private static readonly Matrix3x2[] s_diagonalTurns =
    [
        Turn(45.0),
        Turn(135.0),
        Turn(225.0),
        Turn(315.0),
    ];

    // Pre-allocated unit circle path (radius 1, centered at origin) so drawing circles allocates 0 bytes per frame.
    private static readonly VectorPath s_unitCircle = VectorPath.FromEllipse(new Rect(-1f, -1f, 2f, 2f));

    // Geometry in a 100-unit box centered on the origin (exact TKCode.Arc constants).
    private const double PrimaryStart = 13.5;
    private const double PrimaryReach = 33.0;
    private const double PrimaryHalfWidth = 6.1;
    private const double DiagonalStart = 21.0;
    private const double DiagonalReach = 14.5;
    private const double DiagonalHalfWidth = 3.9;
    private const double DotRadius = 25.0;
    private const double CoreRadius = 3.5;
    private const double ParticleOrbit = 50.0;
    private const double ParticleRadius = 2.3;
    private const double ParticleTurn = 2.08;
    private const double ParticleFade = 0.3;
    private const double SpinEase = 0.25;
    private const double MaxGlide = 3.0;

    private readonly AiSparkRay[] _primary = [new(), new(), new(), new()];
    private readonly AiSparkRay[] _diagonal = [new(), new(), new(), new()];
    private readonly double[] _pose = new double[AiSparkPose.Count];
    private readonly double[] _target = new double[AiSparkPose.Count];
    private readonly double[] _ahead = new double[AiSparkPose.Count];
    private readonly double[] _offset = new double[AiSparkPose.Count];
    private readonly double[] _offsetVelocity = new double[AiSparkPose.Count];

    private ArcMotionLevel _level = ArcMotionLevel.Off;
    private bool _mounted;
    private double _clock;
    private double _phase;

    // Configuration
    private AiSparkStatus? _requestedStatus;
    private AiSparkTone _tone = AiSparkTone.Accent;
    private Color? _overrideColor;
    private Color? _inheritColor;
    private double _speed = 1.0;
    private bool _twinkle = true;
    private bool _isPaused;
    private bool _isTile;
    private bool _luminescence = true;
    private double _lastRenderedSide = AiSparkTokens.MarkDefaultSize;
    private double _hoverBoost;

    // Theme inks & tokens
    private bool _isDark;
    private AiSparkTokens _sparkTokens = AiSparkTokens.For(false);
    private Color _accentInk = Color.Black;
    private Color _foregroundInk = Color.Black;
    private Color _mutedInk = Color.FromRgb(128, 128, 128);
    private Color _dangerInk = Color.FromRgb(220, 38, 38);
    private Color _surfaceInk = Color.White;

    // Resolved colors & cached luminescence paints (rebuilt only on color change -> 0 B/frame)
    private Color _rayColor = Color.Black;
    private Color _softColor = Color.FromRgb(128, 128, 128);
    private Color _dimColor = Color.FromRgb(128, 128, 128);
    private Color _tileColor = Color.Transparent;
    private Color _cachedGlowColor;
    private bool _cachedGlowDark;
    private bool _hasGlowPaints;
    private Paint _radialGlowPaint;
    private Paint _conicGlowPaint;

    // Target pose state
    private AiSparkStatus _status = AiSparkStatus.Idle;
    private bool _poseTwinkle = true;
    private bool _still = true;

    // Critically damped spring blend offset
    private bool _blending;
    private bool _blendReduced;
    private double _blendStart;

    // One-shot gestures
    private double _gatherStart = double.NaN;
    private double _shakeStart = double.NaN;

    // Error tone easing (0 = tone color, 1 = muted danger tone)
    private double _errorFrom;
    private double _errorTo;
    private double _errorStart = double.NegativeInfinity;
    private double _errorDuration = AiSparkPose.ErrorToneDuration;

    // Spin + monotonic cubic-Hermite glide home
    private double _angle;
    private double _spinSpeed;
    private bool _gliding;
    private double _glideFrom;
    private double _glideDistance;
    private double _glideDuration;
    private double _glideStart;
    private double _glideSpeed;

    // Writing satellite particles opacity tween
    private double _particleFrom;
    private double _particleTo;
    private double _particleStart = double.NegativeInfinity;

    // Self-play sequence while RequestedStatus is null
    private int _playIndex;
    private double _playTime;

    public AiSparkMark()
    {
        AiSparkPose.Rest(_pose);
    }

    /// <summary>Raised whenever <see cref="EffectiveStatus"/> changes (explicit change or next self-play step).</summary>
    public event Action<AiSparkStatus>? EffectiveStatusChanged;

    /// <summary>The status currently shown: requested status, or active self-play step.</summary>
    public AiSparkStatus EffectiveStatus => _status;

    /// <summary>True while <see cref="RequestedStatus"/> is null and the mark cycles through <see cref="AiSparkSamples"/>.</summary>
    public bool IsSelfPlaying => _requestedStatus is null;

    /// <summary>Requested status (null enables self-play).</summary>
    public AiSparkStatus? RequestedStatus => _requestedStatus;

    /// <summary>Whether the spark is presented inside a tinted circular avatar tile.</summary>
    public bool IsTile => _isTile;

    /// <summary>Current spin angle in degrees [0, 360).</summary>
    public double Angle => _angle;

    /// <summary>Current angular velocity in degrees/second.</summary>
    public double SpinSpeedNow => _spinSpeed;

    /// <summary>Whether a critically damped or reduced status blend is currently active.</summary>
    public bool IsBlending => _blending;

    /// <summary>Current OKLab error tone mix factor [0, 1].</summary>
    public double ErrorMix => ErrorMixAt(_clock);

    /// <summary>Current satellite particle opacity [0, 1].</summary>
    public double ParticleOpacity => ParticleAt(_clock);

    /// <summary>Current done-gather envelope [0, 1].</summary>
    public double GatherNow => double.IsNaN(_gatherStart) ? 0.0 : AiSparkPose.Gather(_clock - _gatherStart);

    /// <summary>Current error-shake horizontal offset in 100-unit viewBox coordinates.</summary>
    public double ShakeNow => double.IsNaN(_shakeStart) ? 0.0 : AiSparkPose.Shake(_clock - _shakeStart);

    /// <summary>Current evaluated 11-element pose vector.</summary>
    public ReadOnlySpan<double> Pose => _pose;

    /// <summary>Resolved primary ray color.</summary>
    public Color RayColor => _rayColor;

    /// <summary>Resolved core &amp; satellite soft color.</summary>
    public Color SoftColor => _softColor;

    /// <summary>Resolved diagonal ray color.</summary>
    public Color DimColor => _dimColor;

    /// <summary>Resolved circular avatar tile tint color.</summary>
    public Color TileColor => _tileColor;

    /// <summary>Effective motion level currently applied to this mark.</summary>
    public ArcMotionLevel EffectiveMotionLevel => _level;

    /// <summary>Effective mark side in px (excluding avatar tile margin when <see cref="IsTile"/> is true).</summary>
    public double MarkSide => _isTile ? _lastRenderedSide * _sparkTokens.AvatarMarkRatio : _lastRenderedSide;

    /// <summary>Hover luminescence boost [0, 1] used by interactive variants.</summary>
    public double HoverBoost
    {
        get => _hoverBoost;
        set => _hoverBoost = Math.Clamp(value, 0.0, 1.0);
    }

    private bool Animates => _level != ArcMotionLevel.Off && _mounted;

    /// <summary>Marks the control mounted/unmounted; unmounting settles one-shot motion cleanly.</summary>
    public void SetMounted(bool mounted, ArcMotionLevel level)
    {
        _mounted = mounted;
        if (!mounted)
        {
            _level = ArcMotionLevel.Off;
            SettleNow();
            return;
        }
        RefreshLevel(level);
    }

    /// <summary>Synchronizes theme tokens and inks from <see cref="ArcDesignTokens"/>.</summary>
    public void ApplyTheme(ArcDesignTokens tokens, Color? inheritColor = null)
    {
        _isDark = tokens.IsDark;
        _sparkTokens = AiSparkTokens.For(tokens.IsDark);
        _accentInk = tokens.Accent;
        _foregroundInk = tokens.Foreground;
        _mutedInk = tokens.TextMuted;
        _dangerInk = tokens.Danger;
        _surfaceInk = tokens.Surface;
        _inheritColor = inheritColor;
        UpdateColors();
    }

    /// <summary>Updates the effective motion level, preserving continuous blends when switching between Full and Reduced.</summary>
    public void RefreshLevel(ArcMotionLevel level)
    {
        ArcMotionLevel effective = _mounted ? level : ArcMotionLevel.Off;
        if (effective == _level)
        {
            return;
        }
        ArcMotionLevel was = _level;
        _level = effective;
        Retarget(_status, _twinkle, effective != ArcMotionLevel.Full, was != ArcMotionLevel.Off && effective != ArcMotionLevel.Off);
        if (effective != ArcMotionLevel.Full)
        {
            _angle = 0.0;
            _spinSpeed = 0.0;
            _gliding = false;
            _gatherStart = double.NaN;
            _shakeStart = double.NaN;
            _particleFrom = _particleTo = 0.0;
            _particleStart = double.NegativeInfinity;
        }
        if (effective == ArcMotionLevel.Off)
        {
            _errorFrom = _errorTo;
            _errorStart = double.NegativeInfinity;
        }
        UpdateParticles(animate: false);
        Evaluate();
    }

    /// <summary>Applies all component properties in a single pass without redundant evaluations.</summary>
    public void Configure(
        AiSparkStatus? requestedStatus,
        AiSparkTone tone,
        Color? overrideColor,
        Color? inheritColor,
        double speed,
        bool twinkle,
        bool isPaused,
        bool isTile,
        bool luminescence,
        double renderedSide,
        ArcDesignTokens tokens,
        ArcMotionLevel motionLevel)
    {
        _tone = tone;
        _overrideColor = overrideColor;
        _inheritColor = inheritColor;
        _speed = double.IsFinite(speed) ? Math.Max(0.0, speed) : 1.0;
        _isPaused = isPaused;
        _isTile = isTile;
        _luminescence = luminescence;

        if (double.IsFinite(renderedSide) && renderedSide > 0.0)
        {
            _lastRenderedSide = renderedSide;
        }

        _isDark = tokens.IsDark;
        _sparkTokens = AiSparkTokens.For(tokens.IsDark);
        _accentInk = tokens.Accent;
        _foregroundInk = tokens.Foreground;
        _mutedInk = tokens.TextMuted;
        _dangerInk = tokens.Danger;
        _surfaceInk = tokens.Surface;

        ArcMotionLevel effective = _mounted ? motionLevel : ArcMotionLevel.Off;
        if (effective != _level)
        {
            RefreshLevel(effective);
        }

        if (_twinkle != twinkle)
        {
            _twinkle = twinkle;
            Retarget(_status, twinkle, _still, Animates);
        }

        if (_requestedStatus != requestedStatus)
        {
            _requestedStatus = requestedStatus;
            if (requestedStatus is { } req)
            {
                SetStatus(req);
            }
            else
            {
                _playIndex = 0;
                _playTime = 0.0;
                SetStatus(AiSparkSamples.StatusAt(0));
            }
        }
        else
        {
            UpdateParticles(Animates);
            Evaluate();
        }
    }

    /// <summary>Updates the rendered box side (e.g. on resize) and adjusts satellite particles threshold (40 px).</summary>
    public void UpdateRenderedSide(double side)
    {
        if (!double.IsFinite(side) || side <= 0.0 || Math.Abs(side - _lastRenderedSide) < 0.01)
        {
            return;
        }
        _lastRenderedSide = side;
        UpdateParticles(Animates);
    }

    /// <summary>Cycles self-play immediately to the next sample status (used on interactive click in self-play mode).</summary>
    public AiSparkStatus CycleSampleStatus()
    {
        _playTime = 0.0;
        _playIndex = (_playIndex + 1) % AiSparkSamples.Count;
        var next = AiSparkSamples.StatusAt(_playIndex);
        SetStatus(next);
        return next;
    }

    /// <summary>Whether anything still moves: a looping status, self-play, blend, gesture, tone ease, spin, or particles.</summary>
    public bool NeedsFrames()
    {
        if (_level == ArcMotionLevel.Off)
        {
            return false;
        }
        if (IsSelfPlaying)
        {
            return true;
        }
        if (_level == ArcMotionLevel.Full && AiSparkPose.Loops(_status, _poseTwinkle))
        {
            return true;
        }
        if (!BlendSettled(_clock))
        {
            return true;
        }
        if (GatherNow > 0.0 || (!double.IsNaN(_gatherStart) && _clock - _gatherStart < AiSparkPose.GatherIn + AiSparkPose.GatherOut))
        {
            return true;
        }
        if (!double.IsNaN(_shakeStart) && _clock - _shakeStart < AiSparkPose.ShakeDuration)
        {
            return true;
        }
        if (_clock - _errorStart < _errorDuration || _clock - _particleStart < ParticleFade)
        {
            return true;
        }
        return _level == ArcMotionLevel.Full && (_spinSpeed > 0.01 || _gliding || Math.Abs(HomeDistance(_angle)) > 0.01);
    }

    /// <summary>Advances the simulation by <paramref name="seconds"/> as one frame would. Zero allocations.</summary>
    public bool Advance(double seconds)
    {
        double dt = Math.Clamp(seconds, 0.0, 0.1);
        _clock += dt;
        if (!_still)
        {
            _phase += dt * _speed;
        }
        if (IsSelfPlaying)
        {
            _playTime += dt;
            if (_playTime >= AiSparkSamples.SecondsAt(_playIndex))
            {
                _playTime = 0.0;
                _playIndex = (_playIndex + 1) % AiSparkSamples.Count;
                SetStatus(AiSparkSamples.StatusAt(_playIndex));
            }
        }
        StepSpin(dt);
        if (_blending && BlendSettled(_clock))
        {
            _blending = false;
        }
        if (!double.IsNaN(_gatherStart) && _clock - _gatherStart >= AiSparkPose.GatherIn + AiSparkPose.GatherOut)
        {
            _gatherStart = double.NaN;
        }
        if (!double.IsNaN(_shakeStart) && _clock - _shakeStart >= AiSparkPose.ShakeDuration)
        {
            _shakeStart = double.NaN;
        }
        Evaluate();
        return !_isPaused && NeedsFrames();
    }

    /// <summary>
    /// Paints the spark centered in <paramref name="box"/> using pre-allocated unit geometries, cached luminescence
    /// paints, and reusable ray buffers.
    /// </summary>
    public void Paint(DrawingContext dc, Rect box)
    {
        float side = MathF.Min(box.Width, box.Height);
        if (side <= 0f)
        {
            return;
        }

        float cx = box.X + box.Width * 0.5f;
        float cy = box.Y + box.Height * 0.5f;

        if (_isTile && _tileColor.A > 0f)
        {
            float tileR = side * 0.5f;
            DrawUnitCircle(dc, cx, cy, tileR, _tileColor);
        }

        double markSide = _isTile ? side * _sparkTokens.AvatarMarkRatio : side;
        double weight = AiSparkPose.Weight(markSide);
        bool dots = markSide < AiSparkPose.DotSize;
        float unit = (float)(markSide / 100.0 * _pose[AiSparkPose.Scale]);
        if (unit <= 0.0001f)
        {
            return;
        }

        float shake = (float)ShakeNow;
        float angleRad = (float)(_angle * Math.PI / 180.0);

        var world = Matrix3x2.CreateRotation(angleRad)
            * Matrix3x2.CreateScale(unit, unit)
            * Matrix3x2.CreateTranslation(cx + shake * unit, cy);

        dc.Save();
        dc.Transform(in world);

        // Subtle radial & conic luminescence aura behind the spark (cached Paint -> 0 B/frame).
        if (_luminescence && markSide >= 14.0 && _hasGlowPaints)
        {
            float coreFactor = (float)Math.Max(0.75, _pose[AiSparkPose.Core]);
            float activeScale = _status is AiSparkStatus.Thinking or AiSparkStatus.Writing ? 1.12f : 1.0f;
            float hoverScale = 1f + (float)_hoverBoost * 0.14f;
            float radialRadius = 46f * coreFactor * activeScale * hoverScale;
            DrawUnitCirclePaint(dc, 0f, 0f, radialRadius, _radialGlowPaint);

            if (_status is AiSparkStatus.Thinking or AiSparkStatus.Writing || _hoverBoost > 0.01)
            {
                float conicRadius = 44f * activeScale * hoverScale;
                float conicAngle = _status == AiSparkStatus.Thinking
                    ? (float)(2.0 * Math.PI * _phase / AiSparkPose.ThinkingPeriod)
                    : (float)(2.0 * Math.PI * _phase / AiSparkPose.BeatPeriod * 0.5);
                var conicXform = Matrix3x2.CreateScale(conicRadius, conicRadius) * Matrix3x2.CreateRotation(conicAngle);
                dc.Save();
                dc.Transform(in conicXform);
                dc.FillPath(s_unitCircle, _conicGlowPaint);
                dc.Restore();
            }
        }

        // A small center dot leaves clear space between the eight moving rays.
        float coreRadius = (float)(CoreRadius * Math.Max(0.0, _pose[AiSparkPose.Core]) * (0.9 + 0.1 * weight));
        if (coreRadius > 0.01f)
        {
            DrawUnitCircle(dc, 0f, 0f, coreRadius, _softColor);
        }

        // 4 diagonal rays (dots under 18 px).
        for (int i = 0; i < 4; i++)
        {
            double length = Math.Max(0.0, _pose[AiSparkPose.Diagonal + i]);
            if (dots)
            {
                float radius = (float)(4.4 * weight * (0.7 + 0.3 * length));
                var at = Vector2.Transform(new Vector2(0f, -(float)(DotRadius + 3.0 * (length - 1.0))), s_diagonalTurns[i]);
                DrawUnitCircle(dc, at.X, at.Y, radius, _dimColor);
            }
            else
            {
                AiSparkRay ray = _diagonal[i];
                ray.Update(DiagonalStart, DiagonalStart + DiagonalReach * length, DiagonalHalfWidth * weight);
                dc.Save();
                dc.Transform(in s_diagonalTurns[i]);
                dc.FillPath(ray.GetPath(), _dimColor);
                dc.Restore();
            }
        }

        // 4 primary tapered rays on the cardinal axes.
        for (int i = 0; i < 4; i++)
        {
            AiSparkRay ray = _primary[i];
            ray.Update(PrimaryStart, PrimaryStart + PrimaryReach * Math.Max(0.0, _pose[AiSparkPose.Primary + i]), PrimaryHalfWidth * weight);
            dc.Save();
            dc.Transform(in s_primaryTurns[i]);
            dc.FillPath(ray.GetPath(), _rayColor);
            dc.Restore();
        }

        // 2 orbiting satellite particles while writing/generating at 40 px and up.
        double particles = ParticleAt(_clock);
        if (particles > 0.001)
        {
            Color particleColor = new(_softColor.R, _softColor.G, _softColor.B, Math.Clamp(_softColor.A * (float)particles, 0f, 1f));
            double orbit = 2.0 * Math.PI * _phase / ParticleTurn - _angle * Math.PI / 180.0;
            for (int k = 0; k < 2; k++)
            {
                double a = orbit + k * Math.PI;
                double r = ParticleOrbit + 1.5 * Math.Sin(2.0 * a + _phase * 3.0);
                DrawUnitCircle(dc, (float)(Math.Sin(a) * r), (float)(-Math.Cos(a) * r), (float)ParticleRadius, particleColor);
            }
        }

        dc.Restore();
    }

    private void SetStatus(AiSparkStatus status)
    {
        AiSparkStatus previous = _status;
        bool animate = Animates;
        Retarget(status, _twinkle, _still, animate);
        if (status != previous)
        {
            bool full = animate && _level == ArcMotionLevel.Full;
            if (status == AiSparkStatus.Done && full)
            {
                _gatherStart = _clock;
            }
            if (status == AiSparkStatus.Error && full)
            {
                _shakeStart = _clock;
            }
            double errorNow = ErrorMixAt(_clock);
            _errorTo = status == AiSparkStatus.Error ? 1.0 : 0.0;
            if (animate)
            {
                _errorFrom = errorNow;
                _errorStart = _clock;
                _errorDuration = _level == ArcMotionLevel.Full ? AiSparkPose.ErrorToneDuration : AiSparkPose.ReducedBlend;
            }
            else
            {
                _errorFrom = _errorTo;
                _errorStart = double.NegativeInfinity;
            }
            UpdateParticles(animate);
        }
        Evaluate();
        if (status != previous)
        {
            EffectiveStatusChanged?.Invoke(status);
        }
    }

    private void Retarget(AiSparkStatus status, bool twinkle, bool still, bool animate)
    {
        if (!animate)
        {
            _status = status;
            _poseTwinkle = twinkle;
            _still = still;
            _blending = false;
            return;
        }
        const double h = 1.0 / 240.0;
        double rate = _still ? 0.0 : _speed;
        AiSparkPose.Write(_status, _poseTwinkle, _still, _phase, _target);
        AiSparkPose.Write(_status, _poseTwinkle, _still, _phase + h, _ahead);
        for (int i = 0; i < AiSparkPose.Count; i++)
        {
            var (x, v) = OffsetAt(i, _clock);
            _offset[i] = _target[i] + x;
            _offsetVelocity[i] = (_ahead[i] - _target[i]) / h * rate + v;
        }
        _status = status;
        _poseTwinkle = twinkle;
        _still = still;
        rate = _still ? 0.0 : _speed;
        AiSparkPose.Write(_status, _poseTwinkle, _still, _phase, _target);
        AiSparkPose.Write(_status, _poseTwinkle, _still, _phase + h, _ahead);
        for (int i = 0; i < AiSparkPose.Count; i++)
        {
            _offset[i] -= _target[i];
            _offsetVelocity[i] -= (_ahead[i] - _target[i]) / h * rate;
        }
        _blending = true;
        _blendReduced = _level != ArcMotionLevel.Full;
        _blendStart = _clock;
    }

    private (double X, double V) OffsetAt(int index, double clock)
    {
        if (!_blending)
        {
            return (0.0, 0.0);
        }
        double tau = clock - _blendStart;
        if (_blendReduced)
        {
            double p = tau / AiSparkPose.ReducedBlend;
            return p >= 1.0 ? (0.0, 0.0) : (_offset[index] * (1.0 - AiSparkPose.EaseOut(p)), 0.0);
        }
        return SpringSolver.Evaluate(AiSparkPose.Blend, _offset[index], _offsetVelocity[index], tau);
    }

    private bool BlendSettled(double clock) =>
        !_blending || clock - _blendStart >= (_blendReduced ? AiSparkPose.ReducedBlend : AiSparkPose.BlendSettle);

    private double ErrorMixAt(double clock)
    {
        double p = (clock - _errorStart) / _errorDuration;
        return p >= 1.0 ? _errorTo : _errorFrom + (_errorTo - _errorFrom) * AiSparkPose.EaseOut(p);
    }

    private double ParticleAt(double clock)
    {
        double p = (clock - _particleStart) / ParticleFade;
        return p >= 1.0 ? _particleTo : _particleFrom + (_particleTo - _particleFrom) * AiSparkPose.EaseOut(p);
    }

    private void UpdateParticles(bool animate)
    {
        double target = _status == AiSparkStatus.Writing &&
            _level == ArcMotionLevel.Full &&
            MarkSide >= AiSparkPose.ParticleMinSize
            ? 1.0
            : 0.0;
        if (target == _particleTo)
        {
            return;
        }
        double now = ParticleAt(_clock);
        _particleTo = target;
        if (animate)
        {
            _particleFrom = now;
            _particleStart = _clock;
        }
        else
        {
            _particleFrom = target;
            _particleStart = double.NegativeInfinity;
        }
    }

    private void SettleNow()
    {
        _blending = false;
        _gatherStart = double.NaN;
        _shakeStart = double.NaN;
        _errorFrom = _errorTo;
        _errorStart = double.NegativeInfinity;
        _particleFrom = _particleTo;
        _particleStart = double.NegativeInfinity;
        if (AiSparkPose.SpinSpeed(_status) == 0.0)
        {
            _angle = 0.0;
            _spinSpeed = 0.0;
            _gliding = false;
        }
        Evaluate();
    }

    private void StepSpin(double dt)
    {
        if (_level != ArcMotionLevel.Full)
        {
            return;
        }
        double target = AiSparkPose.SpinSpeed(_status) * _speed;
        if (target > 0.0)
        {
            if (_gliding)
            {
                _gliding = false;
            }
            _spinSpeed += (target - _spinSpeed) * (1.0 - Math.Exp(-dt / SpinEase));
            _angle = Wrap(_angle + _spinSpeed * dt);
            return;
        }
        if (!_gliding)
        {
            if (_spinSpeed <= 0.01 && Math.Abs(HomeDistance(_angle)) <= 0.01)
            {
                _spinSpeed = 0.0;
                return;
            }
            StartGlide();
        }
        double p = (_clock - _glideStart) / _glideDuration;
        if (p >= 1.0)
        {
            _angle = Wrap(_glideFrom + _glideDistance);
            _spinSpeed = 0.0;
            _gliding = false;
            return;
        }
        double d = _glideDistance;
        double vt = _glideSpeed * _glideDuration;
        double p2 = p * p;
        double p3 = p2 * p;
        _angle = Wrap(_glideFrom + d * (3.0 * p2 - 2.0 * p3) + vt * (p - 2.0 * p2 + p3));
        _spinSpeed = Math.Max(0.0, (d * (6.0 * p - 6.0 * p2) + vt * (1.0 - 4.0 * p + 3.0 * p2)) / _glideDuration);
    }

    private void StartGlide()
    {
        _gliding = true;
        _glideFrom = _angle;
        _glideStart = _clock;
        double v = _spinSpeed;
        if (v > 1.0)
        {
            double home = Math.Ceiling((_angle + v * 0.12) / 90.0) * 90.0;
            _glideDistance = home - _angle;
            _glideDuration = Math.Clamp(2.0 * _glideDistance / v, 0.35, MaxGlide);
            _glideSpeed = v;
        }
        else
        {
            _glideDistance = HomeDistance(_angle);
            _glideDuration = AiSparkPose.GatherOut;
            _glideSpeed = 0.0;
        }
    }

    private static double HomeDistance(double angle) => Math.Round(angle / 90.0) * 90.0 - angle;

    private static double Wrap(double angle) => angle >= 360.0 ? angle - 360.0 * Math.Floor(angle / 360.0) : angle;

    private void Evaluate()
    {
        AiSparkPose.Write(_status, _poseTwinkle, _still, _phase, _pose);
        if (_blending)
        {
            for (int i = 0; i < AiSparkPose.Count; i++)
            {
                _pose[i] += OffsetAt(i, _clock).X;
            }
        }
        double gather = GatherNow;
        if (gather > 0.0)
        {
            for (int i = 0; i < 4; i++)
            {
                _pose[AiSparkPose.Primary + i] *= 1.0 - 0.32 * gather;
                _pose[AiSparkPose.Diagonal + i] *= 1.0 - 0.42 * gather;
            }
            _pose[AiSparkPose.Core] *= 1.0 + 0.2 * gather;
            _pose[AiSparkPose.Scale] *= 1.0 - 0.05 * gather;
        }
        UpdateColors();
    }

    private void UpdateColors()
    {
        Color tone = _overrideColor is { } custom
            ? custom
            : _tone switch
            {
                AiSparkTone.Foreground => _foregroundInk,
                AiSparkTone.Muted => _mutedInk,
                AiSparkTone.Soft => Oklch.MixOklab(_accentInk, _surfaceInk, 0.28),
                AiSparkTone.Inherit => _inheritColor ?? _foregroundInk,
                _ => _accentInk,
            };

        double error = ErrorMixAt(_clock);
        Color color = tone;
        if (error > 0.0)
        {
            Color danger = Oklch.MixOklab(_dangerInk, _mutedInk, _sparkTokens.ErrorMuteMix);
            color = Oklch.MixOklab(tone, danger, error);
        }

        Color soft = Oklch.MixOklab(color, _surfaceInk, _sparkTokens.SoftToneMix);
        _rayColor = color;
        _softColor = soft;
        _tileColor = Oklch.WithAlpha(color, _sparkTokens.AvatarTint * color.A);

        double dim = Math.Clamp(1.0 - _pose[AiSparkPose.DiagonalTone], 0.0, 1.0);
        _dimColor = dim <= 0.001
            ? soft
            : Oklch.MixOklab(color, _surfaceInk, Math.Min(0.92, _sparkTokens.SoftToneMix + 0.45 * dim));

        if (!_hasGlowPaints || !_cachedGlowColor.Equals(color) || _cachedGlowDark != _isDark)
        {
            _hasGlowPaints = true;
            _cachedGlowColor = color;
            _cachedGlowDark = _isDark;
            double ra = _sparkTokens.RadialGlowAlpha * color.A;
            double ca = _sparkTokens.ConicGlowAlpha * color.A;

            Span<GradientStop> radialStops =
            [
                new GradientStop(0f, Oklch.WithAlpha(color, ra)),
                new GradientStop(0.5f, Oklch.WithAlpha(color, ra * 0.38)),
                new GradientStop(1f, Oklch.WithAlpha(color, 0.0)),
            ];
            _radialGlowPaint = new Paint(new RadialGradientBrush(default, 1f, radialStops));

            Span<GradientStop> conicStops =
            [
                new GradientStop(0f, Oklch.WithAlpha(color, ca)),
                new GradientStop(0.24f, Oklch.WithAlpha(color, 0.0)),
                new GradientStop(0.5f, Oklch.WithAlpha(color, ca * 0.65)),
                new GradientStop(0.76f, Oklch.WithAlpha(color, 0.0)),
                new GradientStop(1f, Oklch.WithAlpha(color, ca)),
            ];
            _conicGlowPaint = new Paint(new ConicGradientBrush(default, 0f, conicStops));
        }
    }

    private static void DrawUnitCircle(DrawingContext dc, float cx, float cy, float radius, Color color)
    {
        if (radius <= 0.01f || color.A <= 0f)
        {
            return;
        }
        var m = Matrix3x2.CreateScale(radius, radius) * Matrix3x2.CreateTranslation(cx, cy);
        dc.Save();
        dc.Transform(in m);
        dc.FillPath(s_unitCircle, color);
        dc.Restore();
    }

    private static void DrawUnitCirclePaint(DrawingContext dc, float cx, float cy, float radius, Paint paint)
    {
        if (radius <= 0.01f)
        {
            return;
        }
        var m = Matrix3x2.CreateScale(radius, radius) * Matrix3x2.CreateTranslation(cx, cy);
        dc.Save();
        dc.Transform(in m);
        dc.FillPath(s_unitCircle, paint);
        dc.Restore();
    }

    private static Matrix3x2 Turn(double degrees) => Matrix3x2.CreateRotation((float)(degrees * Math.PI / 180.0));
}
