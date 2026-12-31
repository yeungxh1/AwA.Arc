using System;
using System.Numerics;
using System.Threading;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Zero-allocation animation engine and vector renderer for <see cref="AiMascot"/> (1:1 port of official
/// <c>TKCode.Arc.AiMascotCanvas</c>):
/// <list type="bullet">
///   <item>Static precomputed <see cref="VectorPath"/> geometry (pebble body, analytical lower-right crescent form shade, happy squint arc, 4-point sparkle, unit circle) — zero per-frame path allocations and zero clip masks.</item>
///   <item>6 critically damped velocity-preserving state-weight springs (<see cref="SpringSpec.FromVisual"/> over 420 ms), stepped on one shared clock with zero heap allocations.</item>
///   <item>Sub-stepped critically damped eye gaze spring, per-instance xorshift32 blinks (160 ms, 28 % double-blinks) and idle glances, plus optional playful tap bounce.</item>
///   <item>Dirty-frame detection so settled frames (e.g. settled Error between blinks) skip redundant <c>InvalidatePaint()</c>.</item>
/// </list>
/// </summary>
internal sealed class AiMascotEngine
{
    private const int StateCount = 6;
    private const double BlinkSeconds = 0.16;
    private const double TapDuration = 0.55;

    private static readonly VectorPath s_body = BuildBodyPath();
    private static readonly VectorPath s_shade = BuildShadeCrescentPath();
    private static readonly VectorPath s_squint = BuildSquintPath();
    private static readonly VectorPath s_sparkle = BuildSparklePath();
    private static readonly VectorPath s_unitCircle = VectorPath.FromEllipse(new Rect(-1f, -1f, 2f, 2f));

    private static int s_seed = 0x2F6B1D;

    // Zero-allocation critically damped spring per status weight.
    private struct WeightSpring
    {
        public double Value;
        public double Velocity;
        public double Target;
        private double _x0;
        private double _bCoef;
        private double _w0;
        private double _elapsed;
        public bool Active;

        public void Jump(double target)
        {
            Value = target;
            Target = target;
            Velocity = 0;
            _elapsed = 0;
            Active = false;
        }

        public void AnimateTo(double target, double w0)
        {
            double x0 = Value - target;
            if (Math.Abs(x0) < 1e-6 && Math.Abs(Velocity) < 1e-5)
            {
                Jump(target);
                return;
            }
            Target = target;
            _x0 = x0;
            _w0 = w0;
            _bCoef = Velocity + w0 * x0;
            _elapsed = 0;
            Active = true;
        }

        public bool Step(double dt)
        {
            if (!Active)
            {
                return false;
            }
            _elapsed += dt;
            double e = Math.Exp(-_w0 * _elapsed);
            double inner = _x0 + _bCoef * _elapsed;
            double dx = e * inner;
            double v = e * (_bCoef - _w0 * inner);
            Value = Target + dx;
            Velocity = v;
            if ((Math.Abs(dx) < 1e-5 && Math.Abs(v) < 1e-4) || _elapsed > 6.0)
            {
                Value = Target;
                Velocity = 0;
                Active = false;
            }
            return true;
        }
    }

    private readonly WeightSpring[] _weights = new WeightSpring[StateCount];
    private readonly double[] _entered = new double[StateCount];

    private AiMascotStatus _status;
    private bool _statusSet;

    // Clock, ease out of still pose, eye spring, and optional tap bounce.
    private double _t;
    private double _liveMix;
    private double _gazeX, _gazeY, _gazeVX, _gazeVY;
    private bool _gazeReady;
    private double _tapSince;
    private bool _tapActive;

    // Per-mascot RNG for idle glances and blinks (on the loop clock so they pause with it).
    private uint _rng;
    private double _glanceX, _glanceY, _nextGlance;
    private double _blinkA = double.NegativeInfinity, _blinkB = double.NegativeInfinity, _nextBlink;

    // Pointer position in mascot-local logical coordinates (null when not tracking).
    private Point? _pointer;

    // Cached palette & strokes (rebuilt only on theme/color/size/compact change -> 0 allocs in Paint).
    private Color _bodyColor, _eyeColor, _dotColor, _shadeColor, _groundColor, _borderColor, _lineColor;
    private bool _hasBorder;
    private bool _paletteValid;
    private (bool IsDark, Color Accent, Color AccentFg, Color Fg, Color Bg, Color Muted, Color Border, Color BorderStrong, Color Scrim,
        AiMascotTone Tone, Color? Body, Color? Eye, Color? Dot) _paletteKey;

    private Stroke? _borderStroke, _browStroke, _squintStroke, _lineStroke;
    private bool _strokeCompact;
    private float _borderScale = -1f;

    // Last drawn snapshot for dirty-frame deduplication.
    private AiMascotPose _drawnPose;
    private double _drawnGazeX, _drawnGazeY, _drawnBlink, _drawnTap;
    private bool _drawn;

    public AiMascotEngine()
    {
        _rng = (uint)Interlocked.Add(ref s_seed, 0x9E3779B) | 1u;
        _nextBlink = 1.2 + Next() * 2.0;
        _nextGlance = 1.0 + Next();
    }

    /// <summary>The loop clock in seconds (advances only at Full motion while unpaused).</summary>
    public double Now => _t;

    /// <summary>The ease out of the still pose (0 on first paint and below Full motion, 1 once live).</summary>
    public double LiveMix => _liveMix;

    /// <summary>How many loop steps requested a canvas repaint (identical frames are skipped).</summary>
    public int FramesRequested { get; private set; }

    /// <summary>The eye spring's current normalized position (-1..1 each way).</summary>
    public Point Gaze => new((float)_gazeX, (float)_gazeY);

    /// <summary>Whether any state-weight spring or tap bounce is actively settling.</summary>
    public bool HasActiveSprings
    {
        get
        {
            if (_tapActive) return true;
            for (int i = 0; i < StateCount; i++)
            {
                if (_weights[i].Active) return true;
            }
            return false;
        }
    }

    /// <summary>Current normalized weight (0..1) of <paramref name="status"/>.</summary>
    public double WeightOf(AiMascotStatus status) => _weights[(int)status].Value;

    /// <summary>Frame framing (Regular vs Small compact) for <paramref name="size"/>.</summary>
    public static AiMascotFrame FrameFor(double size, double compactBelow = AiMascotTokens.DefaultCompactBelow)
        => size < compactBelow ? AiMascotFrame.Small : AiMascotFrame.Regular;

    /// <summary>Blends to <paramref name="status"/> from the pose on screen (jumps on first call or below Full motion).</summary>
    public void ShowStatus(AiMascotStatus status, bool fullMotion, TimeSpan blendDuration)
    {
        if (_statusSet && status == _status)
        {
            return;
        }
        bool first = !_statusSet;
        _statusSet = true;
        _status = status;
        _entered[(int)status] = _t;

        double dur = Math.Max(0.01, blendDuration.TotalSeconds);
        double w0 = SpringSpec.FromVisual(dur, 0.0).NaturalFrequency;

        for (int i = 0; i < StateCount; i++)
        {
            double target = i == (int)status ? 1.0 : 0.0;
            if (first || !fullMotion)
            {
                _weights[i].Jump(target);
            }
            else
            {
                _weights[i].AnimateTo(target, w0);
            }
        }
        _drawn = false;
    }

    /// <summary>Snaps all weight springs immediately to the active status (e.g. when switching to Reduced/Off motion).</summary>
    public void SnapForStillPose()
    {
        _liveMix = 0;
        _gazeReady = false;
        _tapActive = false;
        _tapSince = 0;
        if (_statusSet)
        {
            for (int i = 0; i < StateCount; i++)
            {
                _weights[i].Jump(i == (int)_status ? 1.0 : 0.0);
            }
        }
        _drawn = false;
    }

    /// <summary>Marks cached palette dirty so colors re-resolve on next paint or query.</summary>
    public void InvalidatePalette()
    {
        _paletteValid = false;
        _drawn = false;
    }

    /// <summary>Sets pointer position in mascot-local coordinates; null clears pointer tracking.</summary>
    public void SetPointer(Point? localPoint)
    {
        _pointer = localPoint;
    }

    /// <summary>Triggers a subtle tactile squash/hop + blink impulse on user click/tap (Full motion only).</summary>
    public void TriggerTap(bool fullMotion)
    {
        if (!fullMotion)
        {
            return;
        }
        _tapSince = 0;
        _tapActive = true;
        _blinkA = _t;
        _drawn = false;
    }

    /// <summary>Resolves and returns the active (Body, Eye, Dot) colors for the given theme and overrides.</summary>
    public (Color Body, Color Eye, Color Dot) GetResolvedColors(
        ArcDesignTokens tokens,
        AiMascotTone tone,
        Color? bodyOverride,
        Color? eyeOverride,
        Color? dotOverride)
    {
        EnsurePalette(tokens, tone, bodyOverride, eyeOverride, dotOverride);
        return (_bodyColor, _eyeColor, _dotColor);
    }

    /// <summary>Computes the pose that would be drawn right now.</summary>
    public AiMascotPose ComputeCurrentPose(
        double size,
        bool fullMotion,
        AiMascotPointerFollow followPointer,
        double compactBelow = AiMascotTokens.DefaultCompactBelow)
    {
        var frame = FrameFor(size, compactBelow);
        return Compose(in frame, size, fullMotion, followPointer, out _);
    }

    /// <summary>
    /// Advances the simulation by <paramref name="dt"/> seconds. Returns <see langword="true"/> when the canvas needs repainting.
    /// </summary>
    public bool Step(
        double dt,
        double size,
        bool fullMotion,
        AiMascotPointerFollow followPointer,
        TimeSpan blendDuration,
        double compactBelow = AiMascotTokens.DefaultCompactBelow)
    {
        dt = Math.Clamp(dt, 0.0, 0.1);
        if (!fullMotion)
        {
            bool changed = _liveMix != 0 || _gazeReady || _tapActive;
            _liveMix = 0;
            _gazeReady = false;
            _tapActive = false;
            if (changed)
            {
                _drawn = false;
            }
            return changed;
        }

        _t += dt;
        double blend = Math.Max(0.01, blendDuration.TotalSeconds);
        _liveMix = Math.Min(1.0, _liveMix + dt / blend);

        for (int i = 0; i < StateCount; i++)
        {
            _weights[i].Step(dt);
        }

        if (_tapActive)
        {
            _tapSince += dt;
            if (_tapSince >= TapDuration)
            {
                _tapActive = false;
                _tapSince = 0;
            }
        }

        Schedule();

        var frame = FrameFor(size, compactBelow);
        var target = Compose(in frame, size, fullMotion: true, followPointer, out double stiffness);
        if (!_gazeReady)
        {
            _gazeX = target.GazeX;
            _gazeY = target.GazeY;
            _gazeVX = 0;
            _gazeVY = 0;
            _gazeReady = true;
        }
        else
        {
            StepSpring(ref _gazeX, ref _gazeVX, target.GazeX, stiffness, dt);
            StepSpring(ref _gazeY, ref _gazeVY, target.GazeY, stiffness, dt);
        }

        double blink = BlinkOpen(_t, _blinkA, _blinkB);
        double tapEnv = TapEnvelope();
        if (!_drawn || _gazeX != _drawnGazeX || _gazeY != _drawnGazeY || blink != _drawnBlink
            || tapEnv != _drawnTap || !target.Same(in _drawnPose))
        {
            FramesRequested++;
            return true;
        }
        return false;
    }

    /// <summary>How open the eyes are at loop time <paramref name="t"/> for blinks starting at <paramref name="a"/> and <paramref name="b"/>.</summary>
    public static double BlinkOpen(double t, double a, double b)
    {
        double closure = Math.Max(Closure(t - a), Closure(t - b));
        return 1.0 - 0.94 * closure;

        static double Closure(double dt) => dt < 0 || dt > BlinkSeconds ? 0 : Math.Sin(Math.PI * dt / BlinkSeconds);
    }

    /// <summary>Zero-allocation vector paint of the mascot into <paramref name="dc"/>.</summary>
    public void Paint(
        DrawingContext dc,
        Rect contentBox,
        ArcDesignTokens tokens,
        double configuredSize,
        AiMascotTone tone,
        Color? bodyOverride,
        Color? eyeOverride,
        Color? dotOverride,
        AiMascotPointerFollow followPointer,
        bool showCompanion,
        bool showGround,
        bool fullMotion,
        double compactBelow = AiMascotTokens.DefaultCompactBelow)
    {
        _drawn = false;
        double size = Math.Max(1.0, configuredSize);
        if (contentBox.Width <= 0f || contentBox.Height <= 0f)
        {
            return;
        }

        EnsurePalette(tokens, tone, bodyOverride, eyeOverride, dotOverride);

        var frame = FrameFor(size, compactBelow);
        float scale = (float)(size / frame.Crop.Width);
        EnsureStrokes(in frame, scale);

        if (!fullMotion)
        {
            _liveMix = 0;
            _gazeReady = false;
            _tapActive = false;
        }

        var pose = Compose(in frame, size, fullMotion, followPointer, out _);
        double gazeX = fullMotion && _gazeReady ? _gazeX : pose.GazeX;
        double gazeY = fullMotion && _gazeReady ? _gazeY : pose.GazeY;
        double blink = fullMotion ? BlinkOpen(_t, _blinkA, _blinkB) : 1.0;
        double tapEnv = fullMotion ? TapEnvelope() : 0.0;

        if (fullMotion)
        {
            _drawnPose = pose;
            _drawnGazeX = gazeX;
            _drawnGazeY = gazeY;
            _drawnBlink = blink;
            _drawnTap = tapEnv;
            _drawn = _gazeReady;
        }

        // Apply optional tap impulse cleanly on a local copy so _drawnPose stays pure.
        if (tapEnv != 0.0)
        {
            pose.BodyY -= 2.4 * tapEnv;
            pose.ScaleY += 0.07 * tapEnv;
            pose.ScaleX -= 0.045 * tapEnv;
        }

        float originX = contentBox.X + (float)((contentBox.Width - size) * 0.5);
        float originY = contentBox.Y + (float)((contentBox.Height - size) * 0.5);

        var root = Matrix3x2.CreateTranslation(-frame.Crop.X, -frame.Crop.Y)
                   * Matrix3x2.CreateScale(scale, scale)
                   * Matrix3x2.CreateTranslation(originX, originY);

        bool ground = showGround && !frame.Compact;
        float dotR = (float)(pose.DotR * frame.DotScale);
        float dotX = (float)pose.DotX;
        float dotY = (float)pose.DotY;

        dc.Save();
        dc.Transform(root);

        // 1. Ground contact shadow & writing line (56px and up)
        if (ground)
        {
            double lift = Math.Max(-2.0, -pose.BodyY);
            float rx = (float)(26.0 * (1.0 - lift * 0.02) * pose.ScaleX);
            double shadowAlpha = Math.Clamp(1.0 - lift * 0.05, 0.4, 1.0);
            if (rx > 0.05f)
            {
                FillUnitEllipse(
                    dc,
                    (float)(AiMascotPose.AnchorX + pose.BodyX * 0.6),
                    88f,
                    rx,
                    2.4f,
                    Oklch.WithAlpha(_groundColor, _groundColor.A * shadowAlpha));
            }
            if (pose.LineOpacity > 0.01 && pose.LineTo - pose.LineFrom > 0.2)
            {
                double lineAlpha = Math.Min(1.0, pose.LineOpacity);
                dc.DrawLine(
                    new Point((float)pose.LineFrom, (float)AiMascotPose.LineY),
                    new Point((float)pose.LineTo, (float)AiMascotPose.LineY),
                    Oklch.WithAlpha(_lineColor, _lineColor.A * lineAlpha),
                    _lineStroke!);
            }
        }

        // 2. Companion dot behind body (upper half of Thinking orbit)
        double dotOpacity = Math.Clamp(pose.DotOpacity, 0.0, 1.0);
        double back = Math.Clamp(pose.DotBack, 0.0, 1.0);
        if (showCompanion && dotR > 0.05f && dotOpacity * back > 0.01)
        {
            FillUnitEllipse(
                dc,
                dotX,
                dotY,
                dotR,
                dotR,
                Oklch.WithAlpha(_dotColor, _dotColor.A * dotOpacity * back));
        }

        // 3. Pebble body + form shade + optional Soft border + pill eyes / happy squint / worried brows
        DrawBody(dc, in frame, in pose, gazeX, gazeY, blink);

        // 4. Companion dot in front of body (blending smoothly into eye color across crown during Thinking)
        if (showCompanion && dotR > 0.05f && dotOpacity * (1.0 - back) > 0.01)
        {
            var frontDotColor = CompositeDotColor(_dotColor, _eyeColor, pose.DotInk, dotOpacity * (1.0 - back));
            FillUnitEllipse(dc, dotX, dotY, dotR, dotR, frontDotColor);
        }

        // 5. Done 4-point sparkle
        if (showCompanion && pose.Sparkle > 0.01)
        {
            float s = (float)(7.5 * frame.SparkleScale * pose.Sparkle);
            float rad = (float)(pose.SparkleTurn * Math.PI / 180.0);
            var m = Matrix3x2.CreateScale(s, s)
                    * Matrix3x2.CreateRotation(rad)
                    * Matrix3x2.CreateTranslation((float)AiMascotPose.SparkleX, (float)AiMascotPose.SparkleY);
            dc.Save();
            dc.Transform(m);
            dc.FillPath(s_sparkle, Oklch.WithAlpha(_dotColor, _dotColor.A * Math.Clamp(pose.Sparkle, 0.0, 1.0)));
            dc.Restore();
        }

        dc.Restore();
    }

    private void DrawBody(DrawingContext dc, in AiMascotFrame frame, in AiMascotPose pose, double gazeX, double gazeY, double blink)
    {
        var body = Matrix3x2.CreateTranslation((float)-AiMascotPose.AnchorX, (float)-AiMascotPose.AnchorY)
                   * Matrix3x2.CreateScale((float)pose.ScaleX * (frame.Compact ? 1f : 1.03f), (float)pose.ScaleY * (frame.Compact ? 1f : 1.16f))
                   * Matrix3x2.CreateRotation((float)(pose.Tilt * Math.PI / 180.0))
                   * Matrix3x2.CreateTranslation((float)(AiMascotPose.AnchorX + pose.BodyX), (float)(AiMascotPose.AnchorY + pose.BodyY - (frame.Compact ? 0 : 3)));

        dc.Save();
        dc.Transform(body);

        // Pebble body, quiet lower-right crescent form shade, and Soft tone 1px hairline border
        dc.FillPath(s_body, _bodyColor);
        dc.FillPath(s_shade, _shadeColor);
        if (_hasBorder && _borderStroke is not null)
        {
            dc.StrokePath(s_body, _borderColor, _borderStroke);
        }

        double spread = AiMascotPose.EyeSpread * (frame.Compact ? 1.06 : 1.14);
        double shiftX = gazeX * AiMascotPose.GazeRangeX;
        double shiftY = gazeY * AiMascotPose.GazeRangeY;
        double eyeW = AiMascotPose.EyeWidth * frame.EyeScale * pose.EyeWide * (frame.Compact ? 1 : 1.12);
        double squint = Math.Clamp(pose.Squint, 0.0, 1.0);

        // Done passes the eyes through a closed line into the happy squint.
        double closeK = AiMascotPose.SmoothStep(0.0, 0.55, squint);
        double openH = AiMascotPose.EyeHeight * frame.EyeScale * pose.EyeOpen * blink;
        double lineH = eyeW * 0.34;
        double eyeH = Math.Max(lineH, openH + (lineH - openH) * closeK);
        double pillOpacity = 1.0 - AiMascotPose.SmoothStep(0.5, 0.75, squint);
        double arcOpacity = AiMascotPose.SmoothStep(0.5, 0.9, squint);
        double brows = Math.Clamp(pose.Brows, 0.0, 1.0);

        for (int side = -1; side <= 1; side += 2)
        {
            double cx = AiMascotPose.AnchorX + side * spread + shiftX;
            double cy = AiMascotPose.EyeY + shiftY;

            if (pillOpacity > 0.01)
            {
                float w = (float)eyeW;
                float h = (float)eyeH;
                var rect = new Rect((float)(cx - eyeW * 0.5), (float)(cy - eyeH * 0.5), w, h);
                float radius = MathF.Min(w, h) * 0.5f;
                dc.FillRoundRect(new RoundRect(rect, radius), Oklch.WithAlpha(_eyeColor, _eyeColor.A * pillOpacity));
            }

            if (arcOpacity > 0.01)
            {
                float s = (float)(frame.EyeScale * (0.85 + 0.15 * arcOpacity));
                dc.Save();
                dc.Transform(Matrix3x2.CreateScale(s, s) * Matrix3x2.CreateTranslation((float)cx, (float)cy));
                dc.StrokePath(s_squint, Oklch.WithAlpha(_eyeColor, _eyeColor.A * arcOpacity), _squintStroke!);
                dc.Restore();
            }

            if (brows > 0.01)
            {
                // Worried brows: the inner ends raised, lifting into place as they appear.
                double top = cy - AiMascotPose.EyeHeight * frame.EyeScale * 0.5 - 4.2 * frame.EyeScale + (1.0 - brows) * 2.0;
                var inner = new Point((float)(cx - side * 3.6 * frame.EyeScale), (float)(top - 1.6 * frame.EyeScale));
                var outer = new Point((float)(cx + side * 4.4 * frame.EyeScale), (float)(top + 1.8 * frame.EyeScale));
                dc.DrawLine(inner, outer, Oklch.WithAlpha(_eyeColor, _eyeColor.A * brows), _browStroke!);
            }
        }

        dc.Restore();
    }

    private static void FillUnitEllipse(DrawingContext dc, float cx, float cy, float rx, float ry, Color color)
    {
        if (color.IsTransparent || rx <= 0.01f || ry <= 0.01f)
        {
            return;
        }
        dc.Save();
        dc.Transform(Matrix3x2.CreateScale(rx, ry) * Matrix3x2.CreateTranslation(cx, cy));
        dc.FillPath(s_unitCircle, color);
        dc.Restore();
    }

    private static Color CompositeDotColor(Color dot, Color eye, double ink, double groupOpacity)
    {
        double aGroup = Math.Clamp(groupOpacity, 0.0, 1.0);
        if (ink <= 0.01)
        {
            return Oklch.WithAlpha(dot, dot.A * aGroup);
        }
        double k = Math.Clamp(ink, 0.0, 1.0);
        double ae = eye.A * k;
        double ad = dot.A;
        double aOut = ae + ad * (1.0 - ae);
        if (aOut <= 1e-6)
        {
            return Color.Transparent;
        }
        float r = (float)((eye.R * ae + dot.R * ad * (1.0 - ae)) / aOut);
        float g = (float)((eye.G * ae + dot.G * ad * (1.0 - ae)) / aOut);
        float b = (float)((eye.B * ae + dot.B * ad * (1.0 - ae)) / aOut);
        return new Color(r, g, b, (float)Math.Clamp(aOut * aGroup, 0.0, 1.0));
    }

    private double TapEnvelope()
    {
        if (!_tapActive || _tapSince < 0.0 || _tapSince >= TapDuration)
        {
            return 0.0;
        }
        return Math.Exp(-_tapSince / 0.12) * Math.Sin(AiMascotPose.Tau * 3.2 * _tapSince);
    }

    /// <summary>The weighted sum of the states' frames; gaze includes the pointer while followed.</summary>
    private AiMascotPose Compose(
        in AiMascotFrame frame,
        double size,
        bool fullMotion,
        AiMascotPointerFollow followPointer,
        out double stiffness)
    {
        double mix = fullMotion ? AiMascotPose.EaseInOut(_liveMix) : 0.0;
        double total = 0.0;
        for (int i = 0; i < StateCount; i++)
        {
            total += Math.Max(0.0, _weights[i].Value);
        }

        // Before the first status (nothing weighted yet) the current status is drawn alone.
        bool unweighted = total < 1e-6;
        var pose = new AiMascotPose();
        double follows = 0.0;

        for (int i = 0; i < StateCount; i++)
        {
            double w = unweighted ? (i == (int)_status ? 1.0 : 0.0) : Math.Max(0.0, _weights[i].Value) / total;
            if (w < 1e-4)
            {
                continue;
            }
            var status = (AiMascotStatus)i;
            double since = _t - _entered[i];
            var state = mix >= 1.0
                ? AiMascotPose.Of(status, _t, since, true, _glanceX, _glanceY, in frame)
                : AiMascotPose.Of(status, _t, since, false, _glanceX, _glanceY, in frame);
            if (mix > 0.0 && mix < 1.0)
            {
                state = AiMascotPose.Lerp(in state, AiMascotPose.Of(status, _t, since, true, _glanceX, _glanceY, in frame), mix);
            }
            pose.Add(in state, w);
            if (status is not (AiMascotStatus.Thinking or AiMascotStatus.Writing))
            {
                follows += w;
            }
        }

        stiffness = pose.GazeStiffness;
        if (fullMotion && _pointer is { } pointer && followPointer != AiMascotPointerFollow.Never && follows > 0.0)
        {
            // Thinking and writing keep their own gaze; the other states look at the pointer.
            double dx = pointer.X - size * 0.5;
            double dy = pointer.Y - size * 0.55;
            double reach = Math.Sqrt(dx * dx + dy * dy + size * size * 0.16);
            pose.GazeX += (dx / reach - pose.GazeX) * follows;
            pose.GazeY += (dy / reach - pose.GazeY) * follows;
            stiffness = Math.Max(stiffness, 26.0);
        }
        return pose;
    }

    // Critically damped spring integrated in 240 Hz sub-steps so long frames stay stable.
    private static void StepSpring(ref double x, ref double v, double target, double omega, double dt)
    {
        int steps = (int)Math.Ceiling(dt / (1.0 / 240.0));
        double h = steps > 0 ? dt / steps : 0.0;
        for (int i = 0; i < steps; i++)
        {
            double a = omega * omega * (target - x) - 2.0 * omega * v;
            v += a * h;
            x += v * h;
        }
    }

    private void Schedule()
    {
        if (_t >= _nextGlance)
        {
            bool centered = Math.Abs(_glanceX) > 0.01 || Math.Abs(_glanceY) > 0.01;
            if (centered)
            {
                _glanceX = 0;
                _glanceY = 0;
            }
            else
            {
                double angle = Next() * AiMascotPose.Tau;
                double reach = 0.55 + Next() * 0.4;
                var (sin, cos) = Math.SinCos(angle);
                _glanceX = cos * reach;
                _glanceY = sin * reach * 0.7;
            }
            _nextGlance = _t + 1.2 + Next() * 2.2;
        }
        if (_t >= _nextBlink)
        {
            _blinkA = _t;
            _blinkB = Next() < 0.28 ? _t + 0.26 : double.NegativeInfinity;
            _nextBlink = _t + 2.4 + Next() * 2.8;
        }
    }

    private double Next()
    {
        _rng ^= _rng << 13;
        _rng ^= _rng >> 17;
        _rng ^= _rng << 5;
        return (_rng & 0xFFFFFF) / (double)0x1000000;
    }

    private void EnsurePalette(
        ArcDesignTokens tokens,
        AiMascotTone tone,
        Color? bodyOverride,
        Color? eyeOverride,
        Color? dotOverride)
    {
        var key = (tokens.IsDark, tokens.Accent, tokens.AccentForeground, tokens.Foreground, tokens.Background,
            tokens.SurfaceMuted, tokens.Border, tokens.BorderStrong, tokens.Scrim, tone, bodyOverride, eyeOverride, dotOverride);
        if (_paletteValid && key == _paletteKey)
        {
            return;
        }
        _paletteKey = key;
        _paletteValid = true;

        var mascotTokens = AiMascotTokens.Resolve(tokens);
        Color body, eye, dot;
        bool bordered = false;

        if (bodyOverride is { } custom)
        {
            body = custom;
            eye = Oklch.MixOklab(custom, Color.Black, 0.72);
            dot = custom;
        }
        else
        {
            switch (tone)
            {
                case AiMascotTone.Ink:
                    body = tokens.Foreground;
                    eye = tokens.Background;
                    dot = tokens.Foreground;
                    break;
                case AiMascotTone.Soft:
                    body = tokens.SurfaceMuted;
                    eye = tokens.Foreground;
                    dot = tokens.Foreground;
                    bordered = true;
                    break;
                default:
                    body = tokens.Accent;
                    eye = tokens.AccentForeground;
                    dot = tokens.Accent;
                    break;
            }
        }

        if (eyeOverride is { } eyeColor)
        {
            eye = eyeColor;
        }
        if (dotOverride is { } dotColor)
        {
            dot = dotColor;
        }

        _bodyColor = body;
        _eyeColor = eye;
        _dotColor = dot;
        _shadeColor = mascotTokens.ShadeColor;
        _groundColor = mascotTokens.GroundColor;
        _borderColor = tokens.Border;
        _lineColor = mascotTokens.LineColor;
        _hasBorder = bordered;
    }

    private void EnsureStrokes(in AiMascotFrame frame, float scale)
    {
        if (_hasBorder && (_borderStroke is null || MathF.Abs(_borderScale - scale) > 1e-5f))
        {
            // Soft tone's border stays 1 device pixel wide at every size.
            _borderStroke = new Stroke(1f / MathF.Max(0.05f, scale));
            _borderScale = scale;
        }
        if (_browStroke is not null && _strokeCompact == frame.Compact)
        {
            return;
        }
        _strokeCompact = frame.Compact;
        _browStroke = new Stroke((float)(2.4 * frame.StrokeScale), StrokeCap.Round);
        _squintStroke = new Stroke((float)(3.0 * frame.StrokeScale), StrokeCap.Round, StrokeJoin.Round);
        _lineStroke = new Stroke(2f, StrokeCap.Round);
    }

    // ------------------------------------------------------------------ Static Geometry (built once, 0 runtime allocs)

    private static VectorPath BuildBodyPath()
    {
        // M50,30 C69,30 81,42 81,58 C81,74 68,82 50,82 C32,82 19,74 19,58 C19,42 31,30 50,30 Z
        var pb = new PathBuilder();
        pb.MoveTo(50f, 30f);
        pb.CubicTo(new Point(69f, 30f), new Point(81f, 42f), new Point(81f, 58f));
        pb.CubicTo(new Point(81f, 74f), new Point(68f, 82f), new Point(50f, 82f));
        pb.CubicTo(new Point(32f, 82f), new Point(19f, 74f), new Point(19f, 58f));
        pb.CubicTo(new Point(19f, 42f), new Point(31f, 30f), new Point(50f, 30f));
        pb.Close();
        return pb.ToPath();
    }

    /// <summary>
    /// Exact static analytical crescent <c>s_body \ Ellipse(cx=46.5, cy=52.5, rx=31, ry=26.5)</c>,
    /// matching Avalonia's <c>CombinedGeometry(Exclude, s_body, Ellipse)</c> with a single fill and zero clip mask.
    /// </summary>
    private static VectorPath BuildShadeCrescentPath()
    {
        const double cx = 46.5, cy = 52.5, rx = 31.0, ry = 26.5;

        static double EllipseF(double x, double y)
        {
            double nx = (x - cx) / rx;
            double ny = (y - cy) / ry;
            return nx * nx + ny * ny - 1.0;
        }

        static (double X, double Y) EvalCubic(
            double x0, double y0, double x1, double y1, double x2, double y2, double x3, double y3, double t)
        {
            double u = 1.0 - t;
            double u2 = u * u;
            double t2 = t * t;
            double x = u2 * u * x0 + 3.0 * u2 * t * x1 + 3.0 * u * t2 * x2 + t2 * t * x3;
            double y = u2 * u * y0 + 3.0 * u2 * t * y1 + 3.0 * u * t2 * y2 + t2 * t * y3;
            return (x, y);
        }

        // Bisect C0: (50,30)-(69,30)-(81,42)-(81,58) where F goes negative -> positive.
        double lo0 = 0.0, hi0 = 1.0;
        for (int i = 0; i < 52; i++)
        {
            double mid = 0.5 * (lo0 + hi0);
            var (mx, my) = EvalCubic(50, 30, 69, 30, 81, 42, 81, 58, mid);
            if (EllipseF(mx, my) < 0.0) lo0 = mid;
            else hi0 = mid;
        }
        double t1 = 0.5 * (lo0 + hi0);

        // de Casteljau right sub-curve of C0 from t1 to 1.
        var c01 = Lerp2(50, 30, 69, 30, t1);
        var c02 = Lerp2(69, 30, 81, 42, t1);
        var c03 = Lerp2(81, 42, 81, 58, t1);
        var c012 = Lerp2(c01.X, c01.Y, c02.X, c02.Y, t1);
        var c023 = Lerp2(c02.X, c02.Y, c03.X, c03.Y, t1);
        var p1 = Lerp2(c012.X, c012.Y, c023.X, c023.Y, t1);

        // Bisect C2: (50,82)-(32,82)-(19,74)-(19,58) where F goes positive -> negative.
        double lo2 = 0.0, hi2 = 1.0;
        for (int i = 0; i < 52; i++)
        {
            double mid = 0.5 * (lo2 + hi2);
            var (mx, my) = EvalCubic(50, 82, 32, 82, 19, 74, 19, 58, mid);
            if (EllipseF(mx, my) > 0.0) lo2 = mid;
            else hi2 = mid;
        }
        double t2 = 0.5 * (lo2 + hi2);

        // de Casteljau left sub-curve of C2 from 0 to t2.
        var d01 = Lerp2(50, 82, 32, 82, t2);
        var d02 = Lerp2(32, 82, 19, 74, t2);
        var d03 = Lerp2(19, 74, 19, 58, t2);
        var d012 = Lerp2(d01.X, d01.Y, d02.X, d02.Y, t2);
        var d023 = Lerp2(d02.X, d02.Y, d03.X, d03.Y, t2);
        var p2 = Lerp2(d012.X, d012.Y, d023.X, d023.Y, t2);

        var pb = new PathBuilder();
        pb.MoveTo((float)p1.X, (float)p1.Y);
        // C0 suffix: p1 -> (81, 58)
        pb.CubicTo(new Point((float)c023.X, (float)c023.Y), new Point((float)c03.X, (float)c03.Y), new Point(81f, 58f));
        // C1 full: (81, 58) -> (50, 82)
        pb.CubicTo(new Point(81f, 74f), new Point(68f, 82f), new Point(50f, 82f));
        // C2 prefix: (50, 82) -> p2
        pb.CubicTo(new Point((float)d01.X, (float)d01.Y), new Point((float)d012.X, (float)d012.Y), new Point((float)p2.X, (float)p2.Y));

        // Inner ellipse arc counter-clockwise from theta2 back to theta1 (4 exact cubic segments).
        double theta1 = Math.Atan2((p1.Y - cy) / ry, (p1.X - cx) / rx);
        double theta2 = Math.Atan2((p2.Y - cy) / ry, (p2.X - cx) / rx);
        if (theta2 < theta1)
        {
            theta2 += AiMascotPose.Tau;
        }
        const int segments = 4;
        double step = (theta1 - theta2) / segments;
        double alpha = (4.0 / 3.0) * Math.Tan(step * 0.25);

        for (int i = 0; i < segments; i++)
        {
            double a0 = theta2 + step * i;
            double a1 = theta2 + step * (i + 1);
            var (s0, c0) = Math.SinCos(a0);
            var (s1, c1) = Math.SinCos(a1);
            double sx = cx + rx * c0, sy = cy + ry * s0;
            double ex = cx + rx * c1, ey = cy + ry * s1;
            double cp1x = sx + alpha * (-rx * s0);
            double cp1y = sy + alpha * (ry * c0);
            double cp2x = ex - alpha * (-rx * s1);
            double cp2y = ey - alpha * (ry * c1);
            pb.CubicTo(new Point((float)cp1x, (float)cp1y), new Point((float)cp2x, (float)cp2y), new Point((float)ex, (float)ey));
        }

        pb.Close();
        return pb.ToPath();

        static (double X, double Y) Lerp2(double ax, double ay, double bx, double by, double t)
            => (ax + (bx - ax) * t, ay + (by - ay) * t);
    }

    private static VectorPath BuildSquintPath()
    {
        // M-5,2 Q0,-5.5 5,2
        var pb = new PathBuilder();
        pb.MoveTo(-5f, 2f);
        pb.QuadTo(new Point(0f, -5.5f), new Point(5f, 2f));
        return pb.ToPath();
    }

    private static VectorPath BuildSparklePath()
    {
        // M0,-1 C0.1,-0.22 0.22,-0.1 1,0 C0.22,0.1 0.1,0.22 0,1 C-0.1,0.22 -0.22,0.1 -1,0 C-0.22,-0.1 -0.1,-0.22 0,-1 Z
        var pb = new PathBuilder();
        pb.MoveTo(0f, -1f);
        pb.CubicTo(new Point(0.1f, -0.22f), new Point(0.22f, -0.1f), new Point(1f, 0f));
        pb.CubicTo(new Point(0.22f, 0.1f), new Point(0.1f, 0.22f), new Point(0f, 1f));
        pb.CubicTo(new Point(-0.1f, 0.22f), new Point(-0.22f, 0.1f), new Point(-1f, 0f));
        pb.CubicTo(new Point(-0.22f, -0.1f), new Point(-0.1f, -0.22f), new Point(0f, -1f));
        pb.Close();
        return pb.ToPath();
    }
}
