using System;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained zero-allocation simulation, 3D scene composer, and vector painter for <see cref="CubeMascot"/>.
/// Mirrors <c>TKCode.Arc.CubeMascot</c> 1:1 (420ms status blending, thinking quarter turns, xorshift64 blinking,
/// writing ground lines, done dip + sparkle, error shake + auto-stop, OKLab 3-anchor face shading, compact mode
/// below 56px) and adds smooth pointer gaze/tilt tracking, playful tap impulse, and subtle specular top-ridge bevels.
/// </summary>
internal sealed class CubeMascotEngine
{
    private static readonly Rect s_unitFace = new(-0.5f, -0.5f, 1f, 1f);
    private static readonly double s_sinCam = Math.Sin(CubeMascotPose.CameraPitch * Math.PI / 180.0);
    private static readonly double s_homeRad = CubeMascotPose.HomeYaw * Math.PI / 180.0;
    private static readonly double s_homeFx = Math.Sin(s_homeRad);
    private static readonly double s_homeFz = Math.Cos(s_homeRad);
    private static readonly double s_homeRx = Math.Cos(s_homeRad);
    private static readonly double s_homeRz = -Math.Sin(s_homeRad);

    private readonly CubeMascotScene _scene = new();
    private readonly CubeMascotShape _hull = new(8);
    private readonly CubeMascotCurve _mouth = new();
    private readonly CubeMascotChevrons _chevrons = new();
    private readonly double[] _pose = new double[CubeMascotPose.Count];
    private readonly double[] _target = new double[CubeMascotPose.Count];
    private readonly double[] _from = new double[CubeMascotPose.Count];
    private readonly Color[] _faceColors = new Color[CubeMascotScene.FaceCount];
    private readonly double[] _faceLight = [double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN];
    private readonly Point[] _lineFrom = new Point[4];
    private readonly Point[] _lineTo = new Point[4];
    private readonly double[] _lineOpacity = new double[4];
    private readonly double[] _sideVisibility = new double[4];
    private readonly double[] _sideEyes = new double[4];

    private Stroke _inkStroke;
    private Stroke _lineStroke;
    private Stroke _bevelStroke;
    private double _inkThickness = 0.055;
    private double _lineThickness = 2.0;

    private Point _mouthStart;
    private Point _mouthControl;
    private Point _mouthEnd;

    private CubeMascotStatus _effectiveStatus;
    private bool _isSelfPlaying = true;
    private bool _isMounted;
    private bool _isPaused;
    private bool _showsGround = true;
    private bool _pointerEnabled = true;
    private ArcMotionLevel _level = ArcMotionLevel.Off;

    private double _clock;
    private double _statusStart;
    private double _writeStart;

    // Status blend from the pose on screen toward the new status.
    private bool _blending;
    private double _blendStart;
    private double _blendDuration = CubeMascotPose.Blend;

    // Quarter turns: yaw at rest between turns, and turn in progress.
    private double _yaw = CubeMascotPose.HomeYaw;
    private bool _turning;
    private double _turnStart;
    private double _nextTurnAt;

    // One-shot gestures on the clock (NaN when idle).
    private double _shakeStart = double.NaN;
    private double _dipStart = double.NaN;
    private double _tapStart = double.NaN;

    // Blinks: next blink, blink in progress, and occasional double blink.
    private double _nextBlink = 1.4;
    private double _blinkStart = double.NaN;
    private bool _blinkTwice;
    private ulong _random = 0x2545F4914F6CDD1DUL;

    // Self-play while no status is requested.
    private int _playIndex;
    private double _playTime;

    // Smooth pointer gaze & 3D tilt (strictly 0 when no pointer has interacted).
    private bool _pointerActive;
    private double _pointerTargetX;
    private double _pointerTargetY;
    private double _pointerX;
    private double _pointerY;

    // Resolved colors & theme tokens.
    private CubeMascotTokens _tokens;
    private bool _isDark;
    private Color _body;
    private Color _top;
    private Color _front;
    private Color _side;
    private Color _inkColor;
    private Color _lineColor;
    private Color _shadowColor;
    private Color _sparkleColor;

    // Composed frame state.
    private double _size = CubeMascot.DefaultSize;
    private double _boundsWidth;
    private double _boundsHeight;
    private bool _compact;
    private double _unit;
    private double _shadowOpacity;
    private Point _shadowCenter;
    private double _shadowRx;
    private double _shadowRy;
    private Point _sparkleAt;
    private double _sparkleScale;
    private double _sparkleTurn;
    private double _eyeOpen;
    private double _squint;
    private double _brow;
    private double _mouthCurveAmount;
    private double _gazeX;
    private double _gazeY;
    private double _ink;
    private bool _composed;

    public CubeMascotEngine()
    {
        _inkStroke = new Stroke((float)_inkThickness, StrokeCap.Round, StrokeJoin.Round);
        _lineStroke = new Stroke((float)_lineThickness, StrokeCap.Round);
        _bevelStroke = new Stroke(0.026f, StrokeCap.Round, StrokeJoin.Round);
        CubeMascotPose.Rest(_pose);
        _effectiveStatus = CubeMascotSamples.StatusAt(0);
        var defaultTokens = ArcThemeManager.PeekTokens();
        _tokens = CubeMascotTokens.Resolve(defaultTokens);
        _isDark = defaultTokens.IsDark;
        UpdateColors(defaultTokens, null, null, null, null, null, null, null, null);
        WriteTarget();
        Array.Copy(_target, _pose, _pose.Length);
        Compose();
    }

    public CubeMascotStatus EffectiveStatus => _effectiveStatus;
    public bool IsSelfPlaying => _isSelfPlaying;
    public bool IsBlending => _blending;
    public bool IsTurning => _turning;
    public bool IsCompact => _compact;
    public double Yaw => CurrentYaw(out _);
    public double ShakeNow => double.IsNaN(_shakeStart) ? 0 : CubeMascotPose.Shake(_clock - _shakeStart);
    public double DipNow => double.IsNaN(_dipStart) ? 0 : CubeMascotPose.Dip(_clock - _dipStart);
    public double TapImpulseNow => double.IsNaN(_tapStart) ? 0 : CubeMascotPose.TapImpulse(_clock - _tapStart).Lift;
    public double PointerTiltYaw => _pointerEnabled && !Still ? _pointerX * 8.0 : 0.0;
    public double PointerTiltPitch => _pointerEnabled && !Still ? _pointerY * 6.0 : 0.0;
    public ReadOnlySpan<double> Pose => _pose;
    public CubeMascotScene Scene => _scene;
    public ReadOnlySpan<double> SideVisibility => _sideVisibility;
    public ReadOnlySpan<double> LineOpacities => _lineOpacity;
    public Color FaceColorAt(int face) => _faceColors[face];
    public Color InkColor => _inkColor;
    public bool Still => _level != ArcMotionLevel.Full;
    private bool Animates => _level == ArcMotionLevel.Full && !_isPaused && _isMounted;

    public void SetMounted(bool mounted, ArcMotionLevel effectiveLevel)
    {
        _isMounted = mounted;
        if (!mounted)
        {
            _level = ArcMotionLevel.Off;
            SettleNow();
            return;
        }
        SetMotionLevel(effectiveLevel);
    }

    public void SetMotionLevel(ArcMotionLevel level)
    {
        var resolved = _isMounted ? level : ArcMotionLevel.Off;
        if (resolved == _level)
        {
            return;
        }
        _level = resolved;
        if (_level != ArcMotionLevel.Full)
        {
            // Reduced and off: every state is a still pose that switches in place.
            SettleNow();
            _yaw = CubeMascotPose.HomeYaw;
            _turning = false;
        }
        Compose();
    }

    public void SetPaused(bool paused)
    {
        _isPaused = paused;
    }

    public void SetSize(double size)
    {
        double clean = double.IsFinite(size) && size > 0 ? size : CubeMascot.DefaultSize;
        if (_size == clean)
        {
            return;
        }
        _size = clean;
        _boundsWidth = 0;
        _boundsHeight = 0;
        Compose();
    }

    public void SetShowsGround(bool showsGround)
    {
        if (_showsGround == showsGround)
        {
            return;
        }
        _showsGround = showsGround;
        Compose();
    }

    public void SetPointerEnabled(bool enabled)
    {
        if (_pointerEnabled == enabled)
        {
            return;
        }
        _pointerEnabled = enabled;
        if (!enabled)
        {
            _pointerActive = false;
            _pointerTargetX = 0;
            _pointerTargetY = 0;
            _pointerX = 0;
            _pointerY = 0;
            Compose();
        }
    }

    public bool SetRequestedStatus(CubeMascotStatus? requested)
    {
        if (requested is { } explicitStatus)
        {
            _isSelfPlaying = false;
            return SetStatus(explicitStatus);
        }

        bool wasExplicit = !_isSelfPlaying;
        _isSelfPlaying = true;
        if (wasExplicit)
        {
            _playIndex = 0;
            _playTime = 0;
            return SetStatus(CubeMascotSamples.StatusAt(0));
        }
        return false;
    }

    public CubeMascotStatus AdvanceSelfPlayStep()
    {
        _playTime = 0;
        _playIndex = (_playIndex + 1) % CubeMascotSamples.Count;
        var next = CubeMascotSamples.StatusAt(_playIndex);
        SetStatus(next);
        return next;
    }

    public bool TriggerTap()
    {
        if (Still || _isPaused)
        {
            return false;
        }
        _tapStart = _clock;
        Compose();
        return true;
    }

    public bool OnPointerMove(Point local, double width, double height)
    {
        if (!_pointerEnabled || Still || _isPaused || width <= 0 || height <= 0)
        {
            return false;
        }
        double nx = Math.Clamp((local.X / width) * 2.0 - 1.0, -1.0, 1.0);
        double ny = Math.Clamp((local.Y / height) * 2.0 - 1.0, -1.0, 1.0);
        _pointerActive = true;
        _pointerTargetX = nx;
        _pointerTargetY = ny;
        return true;
    }

    public bool OnPointerLeave()
    {
        if (!_pointerActive && Math.Abs(_pointerX) < 1e-4 && Math.Abs(_pointerY) < 1e-4)
        {
            return false;
        }
        _pointerActive = false;
        _pointerTargetX = 0;
        _pointerTargetY = 0;
        return true;
    }

    public void UpdateColors(
        ArcDesignTokens designTokens,
        Color? bodyOverride,
        Color? faceOverride,
        Color? topOverride,
        Color? frontOverride,
        Color? sideOverride,
        Color? lineOverride,
        Color? shadowOverride,
        Color? sparkleOverride)
    {
        _tokens = CubeMascotTokens.Resolve(designTokens);
        _isDark = designTokens.IsDark;

        _body = bodyOverride ?? designTokens.Accent;
        _front = frontOverride ?? (_tokens.FrontShade > 0 ? Oklch.MixOklab(_body, Color.Black, _tokens.FrontShade) : _body);
        _top = topOverride ?? Oklch.MixOklab(_body, Color.White, _tokens.TopLift);
        _side = sideOverride ?? Oklch.MixOklab(_body, Color.Black, _tokens.SideShade);

        // Invalidate face shade cache so next Compose recomputes OKLab shades.
        Array.Fill(_faceLight, double.NaN);

        _inkColor = faceOverride ?? designTokens.AccentForeground;
        _lineColor = lineOverride ?? designTokens.TextMuted;
        _shadowColor = shadowOverride ?? _tokens.ShadowColor;
        _sparkleColor = sparkleOverride ?? designTokens.Accent;
        Compose();
    }

    /// <summary>Whether anything still moves: every status except a settled error loops, plus self-play, blends, gestures, and pointer settling.</summary>
    public bool NeedsFrames()
    {
        if (_level != ArcMotionLevel.Full)
        {
            return false;
        }
        if (_isSelfPlaying || _blending || _turning)
        {
            return true;
        }
        if (!double.IsNaN(_shakeStart) || !double.IsNaN(_dipStart) || !double.IsNaN(_tapStart))
        {
            return true;
        }
        if (_pointerActive || Math.Abs(_pointerX) > 1e-4 || Math.Abs(_pointerY) > 1e-4)
        {
            return true;
        }
        return _effectiveStatus != CubeMascotStatus.Error;
    }

    public bool Step(double dt, out CubeMascotStatus? selfPlayChangedTo)
    {
        selfPlayChangedTo = null;
        dt = Math.Clamp(dt, 0, 0.1);
        _clock += dt;

        if (_isSelfPlaying)
        {
            _playTime += dt;
            if (_playTime >= CubeMascotSamples.SecondsAt(_playIndex))
            {
                _playTime = 0;
                _playIndex = (_playIndex + 1) % CubeMascotSamples.Count;
                var next = CubeMascotSamples.StatusAt(_playIndex);
                SetStatus(next);
                selfPlayChangedTo = next;
            }
        }

        StepTurn();
        StepBlink();
        StepPointer(dt);

        if (_blending && _clock - _blendStart >= _blendDuration)
        {
            _blending = false;
        }
        if (!double.IsNaN(_shakeStart) && _clock - _shakeStart >= CubeMascotPose.ShakeDuration)
        {
            _shakeStart = double.NaN;
        }
        if (!double.IsNaN(_dipStart) && _clock - _dipStart >= CubeMascotPose.DipDuration)
        {
            _dipStart = double.NaN;
        }
        if (!double.IsNaN(_tapStart) && _clock - _tapStart >= CubeMascotPose.TapDuration)
        {
            _tapStart = double.NaN;
        }

        Compose();
        return !_isPaused && NeedsFrames();
    }

    public void SettleNow()
    {
        _blending = false;
        _shakeStart = double.NaN;
        _dipStart = double.NaN;
        _tapStart = double.NaN;
        _blinkStart = double.NaN;
        _pointerActive = false;
        _pointerTargetX = 0;
        _pointerTargetY = 0;
        _pointerX = 0;
        _pointerY = 0;
        if (_turning)
        {
            _turning = false;
            _yaw = Normalize(_yaw + 90);
        }
        Compose();
    }

    public void Paint(DrawingSurfacePaintContext ctx)
    {
        var box = ctx.ContentBox;
        if (box.Width > 0 && box.Height > 0 &&
            (Math.Abs(box.Width - _boundsWidth) > 0.01 || Math.Abs(box.Height - _boundsHeight) > 0.01))
        {
            _boundsWidth = box.Width;
            _boundsHeight = box.Height;
            Compose();
        }

        if (!_composed || _unit <= 0 || _scene.HullCount < 3)
        {
            return;
        }

        var dc = ctx.DrawingContext;
        dc.Save();
        if (box.X != 0f || box.Y != 0f)
        {
            dc.Translate(box.X, box.Y);
        }

        // 1. Contact shadow on the ground plane (56px and up).
        if (_shadowOpacity > 0.001 && _shadowRx > 0.1 && _shadowRy > 0.1)
        {
            var shadowCol = Oklch.WithAlpha(_shadowColor, _shadowColor.A * Math.Min(1.0, _shadowOpacity));
            dc.Save();
            // Project the footprint onto the same floor plane as the printed lines.
            var shadowMatrix = new Matrix3x2(
                (float)(_shadowRx * s_homeRx), (float)(_shadowRy * s_homeRz),
                (float)(_shadowRx * s_homeFx), (float)(_shadowRy * s_homeFz),
                _shadowCenter.X, _shadowCenter.Y + (float)_unit * 0.065f);
            dc.Transform(in shadowMatrix);
            dc.FillRoundRect(new RoundRect(s_unitFace, 0.12f), shadowCol);
            dc.Restore();
        }

        // 2. Printed lines sliding out along the ground while writing (56px and up).
        if (_ink > 0.001)
        {
            for (var i = 3; i >= 0; i--)
            {
                if (_lineOpacity[i] > 0.002)
                {
                    var lineCol = Oklch.WithAlpha(_lineColor, _lineColor.A * Math.Min(1.0, _lineOpacity[i]));
                    dc.DrawLine(_lineFrom[i], _lineTo[i], lineCol, _lineStroke);
                }
            }
        }

        // 3. The cube: rounded convex hull clips depth-sorted shaded faces, subtle top-ridge bevel, and projected face.
        var hullPath = _hull.Path;
        dc.Save();
        dc.ClipPath(hullPath);
        dc.FillPath(hullPath, _front);

        int visCount = _scene.VisibleFaceCount;
        var visOrder = _scene.VisibleFaceOrder;
        for (var idx = 0; idx < visCount; idx++)
        {
            int f = visOrder[idx];
            dc.Save();
            dc.Transform(in _scene.FaceFrames[f]);
            dc.FillRect(s_unitFace, _faceColors[f]);
            dc.Restore();
        }

        // Subtle specular bevel along visible top-face isometric ridges.
        if (_scene.Facing[CubeMascotScene.Top] > 0.08)
        {
            DrawTopBevel(dc);
        }

        // Painted expressive face on front/arriving/leaving sides.
        for (var s = 0; s < 4; s++)
        {
            var visibility = _sideVisibility[s];
            if (visibility > 0.01 && _scene.Facing[s] > 0)
            {
                dc.Save();
                dc.Transform(in _scene.FaceFrames[s]);
                DrawFace(dc, _sideEyes[s], Math.Min(1.0, visibility));
                dc.Restore();
            }
        }

        dc.Restore(); // pops hull clip

        // 4. Done sparkle with satellite dot.
        if (_sparkleScale > 0.05)
        {
            var sparkleMatrix = Matrix3x2.CreateRotation((float)_sparkleTurn)
                * Matrix3x2.CreateScale((float)_sparkleScale, (float)_sparkleScale)
                * Matrix3x2.CreateTranslation(_sparkleAt.X, _sparkleAt.Y);
            dc.Save();
            dc.Transform(in sparkleMatrix);
            dc.FillPath(CubeMascotShape.SparklePath, _sparkleColor);

            var dotMatrix = Matrix3x2.CreateScale(0.2f, 0.2f) * Matrix3x2.CreateTranslation(1.35f, 1.3f);
            dc.Save();
            dc.Transform(in dotMatrix);
            dc.FillPath(CubeMascotShape.UnitCirclePath, _sparkleColor);
            dc.Restore();

            dc.Restore();
        }

        dc.Restore();
    }

    private bool SetStatus(CubeMascotStatus status)
    {
        var previous = _effectiveStatus;
        if (Animates)
        {
            // Blend every pose value from the exact frame on screen.
            Array.Copy(_pose, _from, _pose.Length);
            _blending = true;
            _blendStart = _clock;
            _blendDuration = status == CubeMascotStatus.Error ? CubeMascotPose.ErrorBlend : CubeMascotPose.Blend;
            if (status != previous)
            {
                if (status == CubeMascotStatus.Done)
                {
                    _dipStart = _clock;
                }
                if (status == CubeMascotStatus.Error)
                {
                    _shakeStart = _clock;
                }
            }
        }
        else
        {
            _blending = false;
            if (Still)
            {
                _turning = false;
                _yaw = CubeMascotPose.HomeYaw;
            }
        }

        if (status != previous)
        {
            _statusStart = _clock;
            if (status == CubeMascotStatus.Writing)
            {
                _writeStart = _clock;
            }
            if (status == CubeMascotStatus.Thinking)
            {
                // A turn still finishing goes on; the next one starts after the hold.
                _nextTurnAt = (_turning ? _turnStart + CubeMascotPose.TurnDuration : _clock) + CubeMascotPose.TurnHold;
            }
        }

        _effectiveStatus = status;
        Compose();
        return status != previous;
    }

    private void StepTurn()
    {
        if (_turning && _clock - _turnStart >= CubeMascotPose.TurnDuration)
        {
            _turning = false;
            _yaw = Normalize(_yaw + 90);
            _nextTurnAt = _turnStart + CubeMascotPose.TurnDuration + CubeMascotPose.TurnHold;
        }
        if (!_turning && _effectiveStatus == CubeMascotStatus.Thinking && _clock >= _nextTurnAt)
        {
            _turning = true;
            _turnStart = _clock;
        }
    }

    private void StepBlink()
    {
        if (!double.IsNaN(_blinkStart) && _clock - _blinkStart >= CubeMascotPose.BlinkDuration)
        {
            _blinkStart = double.NaN;
            if (_blinkTwice)
            {
                _blinkTwice = false;
                _nextBlink = _clock + 0.12;
            }
            else
            {
                _nextBlink = _clock + CubeMascotPose.BlinkMin + (CubeMascotPose.BlinkMax - CubeMascotPose.BlinkMin) * Random();
            }
        }
        if (double.IsNaN(_blinkStart) && _clock >= _nextBlink)
        {
            if (_effectiveStatus == CubeMascotStatus.Idle && !_blending)
            {
                _blinkStart = _clock;
                _blinkTwice = _nextBlink - _clock < 0.5 && Random() < 0.28;
            }
            else
            {
                _nextBlink = _clock + CubeMascotPose.BlinkMin;
            }
        }
    }

    private void StepPointer(double dt)
    {
        if (!_pointerEnabled || Still)
        {
            _pointerX = 0;
            _pointerY = 0;
            return;
        }
        if (!_pointerActive && Math.Abs(_pointerX) < 1e-4 && Math.Abs(_pointerY) < 1e-4)
        {
            _pointerX = 0;
            _pointerY = 0;
            return;
        }
        double alpha = 1.0 - Math.Exp(-dt * 12.0);
        _pointerX += (_pointerTargetX - _pointerX) * alpha;
        _pointerY += (_pointerTargetY - _pointerY) * alpha;
        if (!_pointerActive && Math.Abs(_pointerX) < 1e-4 && Math.Abs(_pointerY) < 1e-4)
        {
            _pointerX = 0;
            _pointerY = 0;
        }
    }

    // xorshift64: blink timing varies per cube without allocating.
    private double Random()
    {
        _random ^= _random << 13;
        _random ^= _random >> 7;
        _random ^= _random << 17;
        return (_random >> 11) * (1.0 / (1UL << 53));
    }

    private double CurrentYaw(out double progress)
    {
        progress = 0;
        if (!_turning)
        {
            return _yaw;
        }
        progress = Math.Clamp((_clock - _turnStart) / CubeMascotPose.TurnDuration, 0, 1);
        return _yaw + 90 * CubeMascotPose.EaseInOutCubic(progress);
    }

    private static double Normalize(double yaw)
    {
        // Every quarter turn looks the same: keep the rest yaw near home so it never grows.
        var offset = (yaw - CubeMascotPose.HomeYaw) % 360;
        if (offset < 0)
        {
            offset += 360;
        }
        return CubeMascotPose.HomeYaw + offset;
    }

    private void WriteTarget()
    {
        CurrentYaw(out var progress);
        var since = _clock - _statusStart;
        CubeMascotPose.Write(_effectiveStatus, Still, _clock, since, _turning ? progress : 0, _target);
    }

    /// <summary>Computes the pose for the clock and updates all cached points, strokes, and face colors.</summary>
    public void Compose()
    {
        WriteTarget();
        if (_blending)
        {
            var e = CubeMascotPose.EaseInOutCubic((_clock - _blendStart) / _blendDuration);
            for (var i = 0; i < CubeMascotPose.Count; i++)
            {
                _pose[i] = _from[i] + (_target[i] - _from[i]) * e;
            }
        }
        else
        {
            Array.Copy(_target, _pose, _pose.Length);
        }

        var width = _boundsWidth > 0 ? _boundsWidth : _size;
        var height = _boundsHeight > 0 ? _boundsHeight : _size;
        var side = Math.Min(width, height);
        _compact = side < _tokens.CompactBelow;
        _unit = side * (_compact ? 0.5 : 0.475);
        var origin = new Point((float)(width * 0.5), (float)(height * (_compact ? 0.5 : 0.46)));

        var shake = ShakeNow;
        var (tapLift, tapRoll) = double.IsNaN(_tapStart) ? (0.0, 0.0) : CubeMascotPose.TapImpulse(_clock - _tapStart);
        var ptrYaw = PointerTiltYaw;
        var ptrPitch = PointerTiltPitch;
        var ptrRoll = _pointerEnabled && !Still ? -_pointerX * 3.0 : 0.0;

        var lift = _pose[CubeMascotPose.Lift] + DipNow + tapLift;
        var yaw = CurrentYaw(out _) + _pose[CubeMascotPose.Sway] + ptrYaw;
        var roll = _pose[CubeMascotPose.Roll] + 40 * shake + tapRoll + ptrRoll;
        var pitch = _pose[CubeMascotPose.Pitch] + ptrPitch;

        _scene.Update(yaw, roll, pitch, lift, shake, _unit, origin);
        _hull.Set(_scene.Hull, _scene.HullCount, _unit * (_compact ? 0.12 : 0.14));

        for (var f = 0; f < CubeMascotScene.FaceCount; f++)
        {
            if (_scene.Facing[f] > 0.001)
            {
                var light = _scene.Light[f];
                if (light != _faceLight[f])
                {
                    // The shade is a function of the light alone (color changes reset it), so a face holding its angle skips OKLab mix.
                    _faceLight[f] = light;
                    _faceColors[f] = Shade(light);
                }
            }
        }

        // The painted face: visible on the front side, fading as it turns away, opening as the next arrives.
        var blink = double.IsNaN(_blinkStart) ? 0 : CubeMascotPose.Blink(_clock - _blinkStart);
        for (var s = 0; s < 4; s++)
        {
            var angle = _scene.SideAngles[s];
            _sideVisibility[s] = CubeMascotPose.FaceVisibility(angle) * CubeMascotPose.SmoothStep(0.04, 0.22, _scene.Facing[s]);
            _sideEyes[s] = CubeMascotPose.FaceEyes(angle);
        }

        _eyeOpen = Math.Max(0, _pose[CubeMascotPose.EyeOpen]) * (1 - blink);
        _squint = Math.Clamp(_pose[CubeMascotPose.Squint], 0, 1);
        _brow = Math.Clamp(_pose[CubeMascotPose.Brow], 0, 1);
        _mouthCurveAmount = _pose[CubeMascotPose.Mouth];
        double ptrGazeX = _pointerEnabled && !Still ? _pointerX * 0.08 : 0.0;
        double ptrGazeY = _pointerEnabled && !Still ? _pointerY * 0.06 : 0.0;
        _gazeX = _pose[CubeMascotPose.GazeX] + ptrGazeX;
        _gazeY = _pose[CubeMascotPose.GazeY] + ptrGazeY;

        var thickness = _compact ? 0.075 : 0.032;
        if (_inkThickness != thickness)
        {
            _inkThickness = thickness;
            _inkStroke = new Stroke((float)_inkThickness, StrokeCap.Round, StrokeJoin.Round);
        }
        UpdateMouth();

        // The ground: contact shadow and printed writing lines (drawn at 56px and up).
        var ground = _showsGround && !_compact;
        _shadowCenter = CubeMascotScene.Ground(0, 0, _unit, origin, shake);
        _shadowRx = _unit * 0.98 * Math.Clamp(1 - 1.4 * Math.Max(0, lift), 0.6, 1.1);
        _shadowRy = _shadowRx * s_sinCam;
        _shadowOpacity = ground ? _tokens.ShadowOpacity * Math.Clamp(1 - 2.5 * lift, 0.4, 1.2) : 0;
        _ink = ground ? Math.Clamp(_pose[CubeMascotPose.Ink], 0, 1) : 0;
        UpdateLines(origin);

        var lineThickness = Math.Max(1.0, _unit * 0.07);
        if (Math.Abs(_lineThickness - lineThickness) > 1e-4)
        {
            _lineThickness = lineThickness;
            _lineStroke = new Stroke((float)_lineThickness, StrokeCap.Round);
        }

        // The sparkle: grows and turns in when done, then twinkles slowly.
        var sparkle = Math.Clamp(_pose[CubeMascotPose.Sparkle], 0, 1);
        var twinkle = Still ? 0 : Math.Sin(2 * Math.PI * _clock / 1.9);
        _sparkleScale = sparkle * side * (_compact ? 0.11 : 0.085) * (1 + 0.1 * twinkle);
        _sparkleTurn = (-90 * (1 - sparkle) + (Still ? 0 : 8 * Math.Sin(2 * Math.PI * _clock / 2.6))) * Math.PI / 180;
        _sparkleAt = new Point((float)(width * (_compact ? 0.86 : 0.83)), (float)(height * (_compact ? 0.14 : 0.16)));
        _composed = true;
    }

    private void UpdateMouth()
    {
        const double y = 0.16;
        const double half = 0.045;
        var dx = _gazeX * 0.5;
        var dy = _gazeY * 0.5;
        _mouthStart = new Point((float)(-half + dx), (float)(y + dy));
        _mouthControl = new Point((float)dx, (float)(y + dy + 0.11 * _mouthCurveAmount));
        _mouthEnd = new Point((float)(half + dx), (float)(y + dy));
    }

    private void UpdateLines(Point origin)
    {
        var time = _clock - _writeStart;
        var newest = (long)Math.Floor(time / CubeMascotPose.LineInterval);
        for (var i = 0; i < 4; i++)
        {
            double travel;
            double opacity;
            long index;
            if (Still)
            {
                // Still pose: three printed lines at rest.
                index = i;
                travel = 0.3 + 0.25 * i;
                opacity = i < 3 ? 1 : 0;
            }
            else
            {
                index = newest - i;
                (travel, opacity) = index < 0 ? (0, 0) : CubeMascotPose.Line(time - index * CubeMascotPose.LineInterval);
            }
            _lineOpacity[i] = opacity * _ink * _tokens.LineOpacity;
            var d = 0.42 + 0.80 * travel;
            var start = -0.34;
            var end = start + CubeMascotPose.LineLength(index);
            _lineFrom[i] = CubeMascotScene.Ground(d * s_homeFx + start * s_homeRx, d * s_homeFz + start * s_homeRz, _unit, origin, 0);
            _lineTo[i] = CubeMascotScene.Ground(d * s_homeFx + end * s_homeRx, d * s_homeFz + end * s_homeRz, _unit, origin, 0);
        }
    }

    private Color Shade(double light)
    {
        var top = CubeMascotScene.TopAnchor;
        var front = CubeMascotScene.FrontAnchor;
        var side = CubeMascotScene.SideAnchor;
        return light >= front
            ? Mix(_front, _top, (light - front) / (top - front))
            : Mix(_side, _front, (light - side) / (front - side));
    }

    private static Color Mix(Color a, Color b, double t) => t <= 0 ? a : t >= 1 ? b : Oklch.MixOklab(a, b, t);

    // Subtle specular catchlight along the top face's isometric ridges bordering visible side faces.
    private void DrawTopBevel(DrawingContext dc)
    {
        double baseAlpha = (_isDark ? 0.14 : 0.20) * Math.Clamp(_scene.Facing[CubeMascotScene.Top] * 1.4, 0.0, 1.0);
        if (baseAlpha <= 0.01)
        {
            return;
        }

        dc.Save();
        dc.Transform(in _scene.FaceFrames[CubeMascotScene.Top]);

        // Front (+z) ridge sits at v = +0.485 in Top face coords
        if (_scene.Facing[CubeMascotScene.Front] > 0.05)
        {
            var col = Oklch.WithAlpha(Color.White, baseAlpha * Math.Min(1.0, _scene.Facing[CubeMascotScene.Front] * 1.5));
            dc.DrawLine(new Point(-0.485f, 0.485f), new Point(0.485f, 0.485f), col, _bevelStroke);
        }
        // Right (+x) ridge sits at u = +0.485
        if (_scene.Facing[CubeMascotScene.Right] > 0.05)
        {
            var col = Oklch.WithAlpha(Color.White, baseAlpha * 0.72 * Math.Min(1.0, _scene.Facing[CubeMascotScene.Right] * 1.5));
            dc.DrawLine(new Point(0.485f, -0.485f), new Point(0.485f, 0.485f), col, _bevelStroke);
        }
        // Back (-z) ridge sits at v = -0.485
        if (_scene.Facing[CubeMascotScene.Back] > 0.05)
        {
            var col = Oklch.WithAlpha(Color.White, baseAlpha * Math.Min(1.0, _scene.Facing[CubeMascotScene.Back] * 1.5));
            dc.DrawLine(new Point(-0.485f, -0.485f), new Point(0.485f, -0.485f), col, _bevelStroke);
        }
        // Left (-x) ridge sits at u = -0.485
        if (_scene.Facing[CubeMascotScene.Left] > 0.05)
        {
            var col = Oklch.WithAlpha(Color.White, baseAlpha * Math.Min(1.0, _scene.Facing[CubeMascotScene.Left] * 1.5));
            dc.DrawLine(new Point(-0.485f, -0.485f), new Point(-0.485f, 0.485f), col, _bevelStroke);
        }

        dc.Restore();
    }

    // Eyes, brows, and mouth in face coordinates (-0.5 to 0.5, y down), drawn through the side's projected affine frame.
    private void DrawFace(DrawingContext dc, double eyes, double visibility)
    {
        var compact = _compact;
        var ex = compact ? 0.19 : 0.14;
        var ey = (compact ? -0.03 : -0.05) + _gazeY;
        var ew = compact ? 0.15 : 0.1;
        var eh = compact ? 0.28 : 0.155;
        var line = _inkThickness;
        var open = _eyeOpen * eyes;

        // Open pills pass through a closed line into the squint (and back), never a jump.
        var pill = Math.Max(0, open - _squint);
        var chevron = Math.Max(0, _squint - open);
        var inkCol = Oklch.WithAlpha(_inkColor, _inkColor.A * visibility);

        if (chevron <= 0)
        {
            var h = line + (eh - line) * pill;
            var w = ew * (1 + 0.5 * (1 - pill));
            var r = (float)(Math.Min(w, h) * 0.5);
            for (var k = -1; k <= 1; k += 2)
            {
                var cx = k * ex + _gazeX;
                var rect = new Rect((float)(cx - w * 0.5), (float)(ey - h * 0.5), (float)w, (float)h);
                dc.FillRoundRect(new RoundRect(rect, r), inkCol);
            }
        }
        else
        {
            var hw = (float)(ew * 0.75);
            var halfRise = (float)(0.05 * chevron);
            var chevronPath = _chevrons.Get((float)ex, (float)ey, (float)_gazeX, hw, halfRise);
            dc.StrokePath(chevronPath, inkCol, _inkStroke);
        }

        if (_brow > 0.01)
        {
            var browCol = Oklch.WithAlpha(_inkColor, _inkColor.A * visibility * _brow);
            var outerY = (float)(ey - eh * 0.5 - 0.06);
            var innerY = (float)(ey - eh * 0.5 - 0.13);
            for (var k = -1; k <= 1; k += 2)
            {
                var outer = new Point((float)(k * (ex + 0.08) + _gazeX), outerY);
                var inner = new Point((float)(k * (ex - 0.06) + _gazeX), innerY);
                dc.DrawLine(outer, inner, browCol, _inkStroke);
            }
        }

        if (!compact)
        {
            dc.StrokePath(_mouth.Get(_mouthStart, _mouthControl, _mouthEnd), inkCol, _inkStroke);
        }
    }
}
