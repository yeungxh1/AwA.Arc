using System;
using System.Collections.Generic;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>How a label in <see cref="AgentStatusFaceEngine"/> is drawn.</summary>
internal enum AgentStatusLabelTone
{
    Live,
    Plain,
    Quiet,
}

/// <summary>The four center glyphs that share the orb's center.</summary>
internal enum AgentStatusGlyph
{
    Mark = 0,
    Check = 1,
    Cross = 2,
    Stop = 3,
}

/// <summary>Easing selector for <see cref="AgentStatusValue"/> (zero delegate allocation).</summary>
internal enum AgentStatusEase
{
    Standard,
    Enter,
    Exit,
    InOut,
}

/// <summary>
/// Closed-form animated scalar matching official <c>TKCode.Arc.ExplainerValue</c>: supports instant <see cref="Jump"/>,
/// eased <see cref="Tween"/> with optional delay, and closed-form physical <see cref="Spring"/> preserving velocity across retargets.
/// </summary>
internal struct AgentStatusValue
{
    private enum Mode : byte
    {
        Static,
        Tween,
        Spring,
    }

    private Mode _mode;
    private double _from;
    private double _target;
    private double _startTime;
    private double _duration;
    private double _x0;
    private double _v0;
    private SpringSpec _spec;
    private AgentStatusEase _ease;

    public AgentStatusValue(double initial)
    {
        _mode = Mode.Static;
        _from = initial;
        _target = initial;
    }

    public readonly double Target => _target;

    public void Jump(double value)
    {
        _mode = Mode.Static;
        _from = value;
        _target = value;
        _x0 = 0.0;
        _v0 = 0.0;
    }

    public void Tween(double target, double now, double duration, AgentStatusEase ease, double delay = 0.0)
    {
        double cur = Value(now);
        if (duration <= 0.0001 || (delay <= 0.0 && Math.Abs(cur - target) < 0.0001))
        {
            Jump(target);
            return;
        }
        _mode = Mode.Tween;
        _from = cur;
        _target = target;
        _startTime = now + Math.Max(0.0, delay);
        _duration = duration;
        _ease = ease;
        _x0 = 0.0;
        _v0 = 0.0;
    }

    public void Spring(double target, double now, in SpringSpec spec)
    {
        var (cur, vel) = Evaluate(now);
        double disp = cur - target;
        if (Math.Abs(disp) < 0.0005 && Math.Abs(vel) < 0.01)
        {
            Jump(target);
            return;
        }
        _mode = Mode.Spring;
        _from = cur;
        _target = target;
        _startTime = now;
        _x0 = disp;
        _v0 = vel;
        _spec = spec;
    }

    public readonly double Value(double now, double restDelta = 0.005, double restVelocity = 0.05)
        => Evaluate(now, restDelta, restVelocity).Value;

    public readonly bool IsMoving(double now, double restDelta = 0.005, double restVelocity = 0.05)
    {
        switch (_mode)
        {
            case Mode.Static:
                return false;
            case Mode.Tween:
                return now < _startTime + _duration;
            case Mode.Spring:
            {
                double dt = now - _startTime;
                if (dt <= 0.0) return true;
                if (dt > 4.0) return false;
                var (disp, vel) = SpringSolver.Evaluate(_spec, _x0, _v0, dt);
                return Math.Abs(disp) > restDelta || Math.Abs(vel) > restVelocity;
            }
            default:
                return false;
        }
    }

    private readonly (double Value, double Velocity) Evaluate(double now, double restDelta = 0.005, double restVelocity = 0.05)
    {
        switch (_mode)
        {
            case Mode.Static:
                return (_target, 0.0);
            case Mode.Tween:
            {
                double dt = now - _startTime;
                if (dt <= 0.0) return (_from, 0.0);
                if (dt >= _duration) return (_target, 0.0);
                double u = dt / _duration;
                double e = _ease switch
                {
                    AgentStatusEase.Enter => AgentStatusTokens.EnterEase(u),
                    AgentStatusEase.Exit => AgentStatusTokens.ExitEase(u),
                    AgentStatusEase.InOut => AgentStatusTokens.InOutEase(u),
                    _ => AgentStatusTokens.StandardEase(u),
                };
                return (_from + (_target - _from) * e, 0.0);
            }
            case Mode.Spring:
            {
                double dt = now - _startTime;
                if (dt <= 0.0) return (_from, _v0);
                if (dt > 4.0) return (_target, 0.0);
                var (disp, vel) = SpringSolver.Evaluate(_spec, _x0, _v0, dt);
                if (Math.Abs(disp) <= restDelta && Math.Abs(vel) <= restVelocity)
                {
                    return (_target, 0.0);
                }
                return (_target + disp, vel);
            }
            default:
                return (_target, 0.0);
        }
    }
}

/// <summary>Zero-allocation polyline stroke drawer (1:1 port of official <c>TKCode.Arc.AiStroke</c>).</summary>
internal sealed class AgentStatusStroke
{
    private readonly Point[] _points;
    private readonly float[] _ends;

    public AgentStatusStroke(params Point[] points)
    {
        _points = points;
        _ends = new float[points.Length];
        for (int i = 1; i < points.Length; i++)
        {
            float dx = points[i].X - points[i - 1].X;
            float dy = points[i].Y - points[i - 1].Y;
            _ends[i] = _ends[i - 1] + MathF.Sqrt(dx * dx + dy * dy);
        }
    }

    public float Length => _ends[^1];

    public void Draw(DrawingContext dc, Color color, Stroke stroke, float progress)
    {
        if (progress <= 0.001f || color.A <= 0.002f) return;
        float drawn = Length * MathF.Min(1f, progress);
        for (int i = 1; i < _points.Length && drawn > _ends[i - 1]; i++)
        {
            float segLen = _ends[i] - _ends[i - 1];
            float t = segLen > 0f ? MathF.Min(1f, (drawn - _ends[i - 1]) / segLen) : 1f;
            var a = _points[i - 1];
            var b = t >= 1f
                ? _points[i]
                : new Point(a.X + (_points[i].X - a.X) * t, a.Y + (_points[i].Y - a.Y) * t);
            dc.DrawLine(a, b, color, stroke);
        }
    }
}

/// <summary>Zero-allocation steady-state <see cref="TextLayout"/> cache with tabular figures support.</summary>
internal struct AgentStatusCachedText
{
    private TextEngine? _engine;
    private string? _text;
    private float _maxWidth;
    private float _fontSize;
    private float _lineHeight;
    private float _letterSpacing;
    private bool _tabular;
    private bool _singleLine;
    private TextLayout? _layout;

    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    public TextLayout Get(
        TextEngine engine,
        string text,
        float fontSize,
        float lineHeight,
        float maxWidth,
        float letterSpacing = 0f,
        bool tabular = true,
        bool singleLine = true)
    {
        float qw = float.IsFinite(maxWidth) ? MathF.Floor(MathF.Max(8f, maxWidth)) : float.PositiveInfinity;
        if (_layout is not null
            && ReferenceEquals(_engine, engine)
            && string.Equals(_text, text, StringComparison.Ordinal)
            && MathF.Abs(_fontSize - fontSize) < 0.05f
            && MathF.Abs(_lineHeight - lineHeight) < 0.05f
            && MathF.Abs(_letterSpacing - letterSpacing) < 0.01f
            && _tabular == tabular
            && _singleLine == singleLine
            && (float.IsPositiveInfinity(qw) ? float.IsPositiveInfinity(_maxWidth) : MathF.Abs(_maxWidth - qw) <= 0.75f))
        {
            return _layout;
        }

        var style = new TextStyle
        {
            FontFamilies = AgentStatusTokens.UiFonts,
            FontSize = fontSize,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
            LetterSpacing = letterSpacing,
            LineHeight = lineHeight > 0f ? new LineHeight(new PixelLineHeight(lineHeight)) : default,
            Features = tabular ? s_tabular : null,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = singleLine ? 1 : 0,
            Ellipsis = null,
        };
        _layout = engine.CreateLayout(text, para, qw);
        _engine = engine;
        _text = text;
        _maxWidth = qw;
        _fontSize = fontSize;
        _lineHeight = lineHeight;
        _letterSpacing = letterSpacing;
        _tabular = tabular;
        _singleLine = singleLine;
        return _layout;
    }

    public void Clear() => _layout = null;
}

/// <summary>
/// Retained 38px pill face drawing engine (1:1 port of official <c>TKCode.Arc.AgentStatusFace</c>):
/// 24px orb (track, 86.4° spinning arc at 400°/s with OKLab pause crossfade, 440ms closed ring draw-in,
/// spring-scaled Mark / stroked Check / stroked Cross / Stop glyphs, NeedsInput dot + single 900ms ping),
/// rolling activity labels with 2.4s shimmer sweep &amp; 24px right-edge fade, and tabular elapsed timer.
/// Zero DOM rebuilds per frame.
/// </summary>
internal sealed class AgentStatusFaceEngine
{
    private const double SpinDegreesPerSecond = 360.0 / AgentStatusTokens.TurnSeconds;

    // Exact 24-unit check & cross strokes from TKCode.Arc AgentStatusFace
    private static readonly AgentStatusStroke s_check = new(new Point(5.5f, 12.5f), new Point(10f, 17f), new Point(18.5f, 8f));
    private static readonly AgentStatusStroke s_crossA = new(new Point(7.5f, 7.5f), new Point(16.5f, 16.5f));
    private static readonly AgentStatusStroke s_crossB = new(new Point(16.5f, 7.5f), new Point(7.5f, 16.5f));

    private static readonly VectorPath s_circlePath = VectorPath.FromEllipse(
        new Rect(12f - AgentStatusTokens.RingRadius, 12f - AgentStatusTokens.RingRadius,
            AgentStatusTokens.RingRadius * 2f, AgentStatusTokens.RingRadius * 2f));

    private static readonly VectorPath s_spinnerArc = BuildArcPath(12f, 12f, AgentStatusTokens.RingRadius, 0f, AgentStatusTokens.ArcSweepDegrees, 20);
    private static readonly Stroke s_ringStroke = new(AgentStatusTokens.RingThickness, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_trackStroke = new(AgentStatusTokens.RingThickness, StrokeCap.Butt, StrokeJoin.Miter);
    private static readonly Stroke s_glyphStroke = new(2f, StrokeCap.Round, StrokeJoin.Round);

    private sealed class Unit
    {
        public string Key = string.Empty;
        public string Text = string.Empty;
        public string? Count;
        public string FullText = string.Empty;
        public SvgDocument? Icon;
        public AgentStatusLabelTone Tone;
        public AgentStatusCachedText Cached;
        public float Width;
        public bool WidthMeasured;
        public AgentStatusValue Opacity = new(1);
        public AgentStatusValue Y = new(0);
        public double RemoveAt = double.MaxValue;
    }

    private readonly List<Unit> _leaving = new(4);
    private Unit? _current;
    private AgentStatusCachedText _timerCache;
    private string _timerText = "0:00";
    private float _timerWidth = 30f;
    private bool _timerWidthMeasured;
    private bool _timerVisible;
    private AgentStatusValue _timerOpacity = new(0);

    private AgentStatusRunState _state = AgentStatusRunState.Idle;
    private bool _stateSet;
    private ArcMotionLevel _level = ArcMotionLevel.Full;
    private double _now;
    private double _spinAngle;
    private double _pingStart = double.NegativeInfinity;

    private readonly AgentStatusValue[] _glyphOpacity = [new(1), new(0), new(0), new(0)];
    private readonly AgentStatusValue[] _glyphScale = [new(1), new(0.4), new(0.4), new(0.4)];
    private AgentStatusValue _checkDraw = new(0);
    private AgentStatusValue _crossDraw = new(0);
    private AgentStatusValue _trackOpacity = new(0);
    private AgentStatusValue _arcOpacity = new(0);
    private AgentStatusValue _arcMuted = new(0);
    private AgentStatusValue _closedDraw = new(0);
    private AgentStatusValue _closedOpacity = new(0);
    private AgentStatusValue _dotScale = new(0);
    private AgentStatusValue _dotOpacity = new(0);
    private bool _closedDanger;
    private AgentStatusGlyph _glyph = AgentStatusGlyph.Mark;
    private SvgDocument _mark = AgentStatusIcons.Bot;
    private Color? _markColor;
    private float _lastBoundsWidth;

    public AgentStatusRunState State => _state;
    public string? LabelKey => _current?.Key;
    public string? LabelText => _current?.FullText;
    public AgentStatusLabelTone LabelTone => _current?.Tone ?? AgentStatusLabelTone.Quiet;
    public int LeavingCount => _leaving.Count;
    public string TimerText => _timerText;
    public bool IsTimerVisible => _timerVisible;
    public AgentStatusGlyph Glyph => _glyph;
    public double SpinAngle => _spinAngle;
    public double DotOpacity => _dotOpacity.Value(_now);
    public (double Scale, double Opacity) Ping => PingAt(_now);
    public double ClosedProgress => _closedDraw.Value(_now);
    public double ClosedOpacity => _closedOpacity.Value(_now);
    public double GlyphOpacity(AgentStatusGlyph glyph) => _glyphOpacity[(int)glyph].Value(_now);
    public double GlyphScale(AgentStatusGlyph glyph) => _glyphScale[(int)glyph].Value(_now);
    public double GlyphDraw(AgentStatusGlyph glyph) => glyph == AgentStatusGlyph.Check ? _checkDraw.Value(_now) : glyph == AgentStatusGlyph.Cross ? _crossDraw.Value(_now) : 1.0;
    public double TrackOpacity => _trackOpacity.Value(_now);
    public double ArcOpacity => _arcOpacity.Value(_now);
    public double ArcMuted => _arcMuted.Value(_now);
    public double TimerOpacity => _timerOpacity.Value(_now);
    public float LabelWidth => _current?.Width ?? 0f;
    public float TimerWidth => _timerWidth;
    public float NaturalWidth => AgentStatusTokens.LabelLeft + LabelWidth + (_timerVisible ? AgentStatusTokens.TimerGap + _timerWidth : 0f) + AgentStatusTokens.RightPadding;
    public float CurrentFade => FadeFor(_lastBoundsWidth > 0f ? _lastBoundsWidth : NaturalWidth);

    public void SetMotionLevel(ArcMotionLevel level)
    {
        if (_level == level) return;
        _level = level;
        if (level != ArcMotionLevel.Full)
        {
            _spinAngle = 0.0;
            _pingStart = double.NegativeInfinity;
        }
        if (level == ArcMotionLevel.Off)
        {
            SettleAll();
        }
    }

    public void SetMark(SvgDocument? mark, Color? markColor)
    {
        _mark = mark ?? AgentStatusIcons.Bot;
        _markColor = markColor;
    }

    public void SetState(AgentStatusRunState state, bool canAnimate)
    {
        bool first = !_stateSet;
        if (!first && state == _state) return;

        var previous = _state;
        _state = state;
        _stateSet = true;
        bool animate = !first && canAnimate && _level != ArcMotionLevel.Off;
        bool full = animate && _level == ArcMotionLevel.Full;
        double now = _now;

        bool wasClosed = previous is AgentStatusRunState.Completed or AgentStatusRunState.Failed;
        bool closed = state is AgentStatusRunState.Completed or AgentStatusRunState.Failed;
        bool live = state is AgentStatusRunState.Running or AgentStatusRunState.WaitingApproval or AgentStatusRunState.Paused;

        Move(ref _trackOpacity, live ? 1.0 : 0.0, animate, 0.24);
        Move(ref _arcOpacity, state is AgentStatusRunState.Running or AgentStatusRunState.Paused ? 1.0 : 0.0, animate, 0.24);
        Move(ref _arcMuted, state == AgentStatusRunState.Paused ? 1.0 : 0.0, animate, 0.24);

        if (closed)
        {
            _closedDanger = state == AgentStatusRunState.Failed;
            _closedOpacity.Jump(0.0);
            _closedDraw.Jump(0.0);
            if (full)
            {
                _closedOpacity.Tween(1.0, now, 0.15, AgentStatusEase.Standard);
                _closedDraw.Tween(1.0, now, 0.44, AgentStatusEase.Enter);
            }
            else
            {
                if (animate) _closedOpacity.Tween(1.0, now, 0.13, AgentStatusEase.Standard);
                else _closedOpacity.Jump(1.0);
                _closedDraw.Jump(1.0);
            }
        }
        else if (wasClosed)
        {
            if (full)
            {
                _closedOpacity.Tween(0.0, now, 0.4, AgentStatusEase.Standard);
                _closedDraw.Tween(0.0, now, 0.4, AgentStatusEase.Standard);
            }
            else if (animate)
            {
                _closedOpacity.Tween(0.0, now, 0.12, AgentStatusEase.Standard);
            }
            else
            {
                _closedOpacity.Jump(0.0);
                _closedDraw.Jump(0.0);
            }
        }

        if (state == AgentStatusRunState.WaitingApproval)
        {
            if (full)
            {
                _dotScale.Jump(0.0);
                _dotScale.Spring(1.0, now, AgentStatusTokens.DotSpring);
                _dotOpacity.Tween(1.0, now, 0.12, AgentStatusEase.Standard);
                _pingStart = now;
            }
            else
            {
                _dotScale.Jump(1.0);
                Move(ref _dotOpacity, 1.0, animate, 0.12);
            }
        }
        else
        {
            _pingStart = double.NegativeInfinity;
            if (full) _dotScale.Tween(0.0, now, 0.1, AgentStatusEase.Standard);
            else if (!animate) _dotScale.Jump(0.0);
            Move(ref _dotOpacity, 0.0, animate, 0.1);
        }

        var glyph = state switch
        {
            AgentStatusRunState.Completed => AgentStatusGlyph.Check,
            AgentStatusRunState.Failed => AgentStatusGlyph.Cross,
            AgentStatusRunState.Stopped => AgentStatusGlyph.Stop,
            _ => AgentStatusGlyph.Mark,
        };
        MoveGlyph(glyph, animate, full);
    }

    private void MoveGlyph(AgentStatusGlyph glyph, bool animate, bool full)
    {
        double now = _now;
        bool changed = glyph != _glyph;
        _glyph = glyph;
        for (int i = 0; i < _glyphOpacity.Length; i++)
        {
            bool shown = i == (int)glyph;
            double target = !shown ? 0.0 : (i == (int)AgentStatusGlyph.Mark && _state == AgentStatusRunState.Paused ? 0.5 : 1.0);
            if (!animate)
            {
                _glyphOpacity[i].Jump(target);
                _glyphScale[i].Jump(shown ? 1.0 : 0.4);
                continue;
            }
            if (shown && changed)
            {
                _glyphOpacity[i].Jump(0.0);
                _glyphOpacity[i].Tween(target, now, full ? 0.15 : 0.13, AgentStatusEase.Standard);
                if (full)
                {
                    _glyphScale[i].Jump(0.4);
                    _glyphScale[i].Spring(1.0, now, AgentStatusTokens.GlyphSpring);
                }
                else
                {
                    _glyphScale[i].Jump(1.0);
                }
            }
            else if (shown)
            {
                _glyphOpacity[i].Tween(target, now, 0.24, AgentStatusEase.Standard);
            }
            else if (_glyphOpacity[i].Value(now) > 0.001)
            {
                _glyphOpacity[i].Tween(0.0, now, full ? 0.09 : 0.12, AgentStatusEase.Standard);
                if (full)
                {
                    _glyphScale[i].Tween(0.4, now, 0.14, AgentStatusEase.Exit);
                }
            }
        }
        if (changed && glyph is AgentStatusGlyph.Check or AgentStatusGlyph.Cross)
        {
            ref var draw = ref (glyph == AgentStatusGlyph.Check ? ref _checkDraw : ref _crossDraw);
            draw.Jump(0.0);
            if (full) draw.Tween(1.0, now, 0.28, AgentStatusEase.Enter, 0.12);
            else draw.Jump(1.0);
        }
    }

    private void Move(ref AgentStatusValue value, double target, bool animate, double seconds)
    {
        if (animate) value.Tween(target, _now, seconds, AgentStatusEase.Standard);
        else value.Jump(target);
    }

    public bool SetLabel(string key, string text, string? count, SvgDocument? icon, AgentStatusLabelTone tone, bool canAnimate)
    {
        string fullText = count is null ? text : text + " " + count;
        if (_current is { } current
            && string.Equals(current.Key, key, StringComparison.Ordinal)
            && current.Tone == tone
            && ReferenceEquals(current.Icon, icon))
        {
            if (!string.Equals(current.Text, text, StringComparison.Ordinal)
                || !string.Equals(current.Count, count, StringComparison.Ordinal))
            {
                current.Text = text;
                current.Count = count;
                current.FullText = fullText;
                current.WidthMeasured = false;
                current.Width = EstimateUnitWidth(current);
                return true;
            }
            return false;
        }

        var unit = new Unit
        {
            Key = key,
            Text = text,
            Count = count,
            FullText = fullText,
            Icon = icon,
            Tone = tone,
        };
        unit.Width = EstimateUnitWidth(unit);

        bool animate = canAnimate && _level != ArcMotionLevel.Off && _current is not null;
        if (_current is { } old && animate)
        {
            double now = _now;
            if (_level == ArcMotionLevel.Full)
            {
                old.Opacity.Tween(0.0, now, 0.14, AgentStatusEase.Standard);
                old.Y.Spring(-12.0, now, AgentStatusTokens.RollOutSpring);
                old.RemoveAt = now + 0.16;
                _leaving.Add(old);

                unit.Opacity.Jump(0.0);
                unit.Opacity.Tween(1.0, now, 0.18, AgentStatusEase.Standard);
                unit.Y.Jump(12.0);
                unit.Y.Spring(0.0, now, AgentStatusTokens.RollInSpring);
            }
            else
            {
                unit.Opacity.Jump(0.0);
                unit.Opacity.Tween(1.0, now, 0.10, AgentStatusEase.Standard);
            }
        }
        _current = unit;
        return true;
    }

    public bool SetTimer(string text, bool visible, bool canAnimate)
    {
        bool changed = false;
        if (!string.Equals(_timerText, text, StringComparison.Ordinal))
        {
            _timerText = text;
            _timerWidthMeasured = false;
            _timerWidth = MathF.Max(28f, text.Length * 7.6f);
            changed = true;
        }
        if (_timerVisible != visible)
        {
            _timerVisible = visible;
            if (canAnimate && _level != ArcMotionLevel.Off)
            {
                _timerOpacity.Tween(visible ? 1.0 : 0.0, _now, visible ? 0.16 : 0.10, AgentStatusEase.Standard);
            }
            else
            {
                _timerOpacity.Jump(visible ? 1.0 : 0.0);
            }
            changed = true;
        }
        return changed;
    }

    public bool Step(double dt)
    {
        _now += Math.Max(0.0, dt);
        if (_level == ArcMotionLevel.Full && _state == AgentStatusRunState.Running)
        {
            _spinAngle = (_spinAngle + dt * SpinDegreesPerSecond) % 360.0;
        }
        for (int i = _leaving.Count - 1; i >= 0; i--)
        {
            if (_now >= _leaving[i].RemoveAt)
            {
                _leaving.RemoveAt(i);
            }
        }
        return NeedsLoop;
    }

    public bool NeedsLoop
    {
        get
        {
            if (_level == ArcMotionLevel.Off) return false;
            if (_level == ArcMotionLevel.Full && _state == AgentStatusRunState.Running) return true;
            if (_leaving.Count > 0 || PingAt(_now).Opacity > 0.0 || _now - _pingStart < 1.01) return true;
            double now = _now;
            if (_current is { } c && (c.Opacity.IsMoving(now) || c.Y.IsMoving(now, 0.25, 0.5))) return true;
            for (int i = 0; i < _glyphOpacity.Length; i++)
            {
                if (_glyphOpacity[i].IsMoving(now) || _glyphScale[i].IsMoving(now)) return true;
            }
            return _checkDraw.IsMoving(now) || _crossDraw.IsMoving(now)
                || _trackOpacity.IsMoving(now) || _arcOpacity.IsMoving(now) || _arcMuted.IsMoving(now)
                || _closedDraw.IsMoving(now) || _closedOpacity.IsMoving(now)
                || _dotScale.IsMoving(now) || _dotOpacity.IsMoving(now)
                || _timerOpacity.IsMoving(now);
        }
    }

    public void SettleAll()
    {
        _leaving.Clear();
        if (_current is { } c)
        {
            c.Opacity.Jump(1.0);
            c.Y.Jump(0.0);
        }
        _timerOpacity.Jump(_timerVisible ? 1.0 : 0.0);
        _trackOpacity.Jump(_trackOpacity.Target);
        _arcOpacity.Jump(_arcOpacity.Target);
        _arcMuted.Jump(_arcMuted.Target);
        _closedOpacity.Jump(_closedOpacity.Target);
        _closedDraw.Jump(_closedDraw.Target);
        _dotScale.Jump(_dotScale.Target);
        _dotOpacity.Jump(_dotOpacity.Target);
        _checkDraw.Jump(_checkDraw.Target);
        _crossDraw.Jump(_crossDraw.Target);
        for (int i = 0; i < _glyphOpacity.Length; i++)
        {
            _glyphOpacity[i].Jump(_glyphOpacity[i].Target);
            _glyphScale[i].Jump(_glyphScale[i].Target);
        }
    }

    public Size Measure(TextEngine engine, float availableWidth)
    {
        EnsureMeasured(engine);
        float nat = NaturalWidth;
        float w = float.IsFinite(availableWidth) ? MathF.Min(nat, MathF.Max(0f, availableWidth)) : nat;
        return new Size(w, AgentStatusTokens.FaceHeight);
    }

    public void EnsureMeasured(TextEngine engine)
    {
        if (!_timerWidthMeasured)
        {
            var tl = _timerCache.Get(engine, _timerText, AgentStatusTokens.LabelFontSize, AgentStatusTokens.LabelLineHeight, float.PositiveInfinity, AgentStatusTokens.LabelLetterSpacing, tabular: true, singleLine: true);
            _timerWidth = tl.Width;
            _timerWidthMeasured = true;
        }
        if (_current is { WidthMeasured: false } cur)
        {
            var ul = cur.Cached.Get(engine, cur.FullText, AgentStatusTokens.LabelFontSize, AgentStatusTokens.LabelLineHeight, float.PositiveInfinity, AgentStatusTokens.LabelLetterSpacing, tabular: true, singleLine: true);
            cur.Width = (cur.Icon is null ? 0f : AgentStatusTokens.IconSize + AgentStatusTokens.IconGap) + ul.Width;
            cur.WidthMeasured = true;
        }
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size size, ArcDesignTokens tokens, AgentStatusIconCache icons, Color surfaceFadeColor)
    {
        if (_current is null || size.Width <= 1f || size.Height <= 1f) return;
        EnsureMeasured(engine);
        _lastBoundsWidth = size.Width;

        dc.Save();
        dc.Translate(AgentStatusTokens.OrbLeft, AgentStatusTokens.OrbTop);
        DrawOrb(dc, tokens, icons);
        dc.Restore();

        float slot = SlotWidth(size.Width);
        if (slot > 0.5f)
        {
            var clip = new Rect(AgentStatusTokens.LabelLeft, 9f, slot, 20f);
            dc.Save();
            dc.ClipRect(clip);
            for (int i = 0; i < _leaving.Count; i++)
            {
                DrawUnit(dc, engine, _leaving[i], tokens, icons);
            }
            DrawUnit(dc, engine, _current, tokens, icons);

            float fade = FadeFor(size.Width);
            if (fade > 0.5f)
            {
                float fx0 = AgentStatusTokens.LabelLeft + slot - fade;
                float fx1 = AgentStatusTokens.LabelLeft + slot;
                Span<GradientStop> fadeStops =
                [
                    new GradientStop(0f, ArcSpecialAiParts.WithAlpha(surfaceFadeColor, 0f)),
                    new GradientStop(1f, surfaceFadeColor),
                ];
                var fadeBrush = new LinearGradientBrush(new Point(fx0, 0f), new Point(fx1, 0f), fadeStops);
                dc.FillRect(new Rect(fx0, 9f, fade + 1f, 20f), fadeBrush);
            }
            dc.Restore();
        }

        double timerAlpha = _timerOpacity.Value(_now);
        if (timerAlpha > 0.003)
        {
            var tl = _timerCache.Get(engine, _timerText, AgentStatusTokens.LabelFontSize, AgentStatusTokens.LabelLineHeight, float.PositiveInfinity, AgentStatusTokens.LabelLetterSpacing, tabular: true, singleLine: true);
            float tx = size.Width - AgentStatusTokens.RightPadding - tl.Width;
            float ty = (AgentStatusTokens.FaceHeight - tl.Height) * 0.5f;
            tl.Paint(dc, new Point(tx, ty), new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * (float)timerAlpha)));
        }
    }

    private void DrawUnit(DrawingContext dc, TextEngine engine, Unit unit, ArcDesignTokens tokens, AgentStatusIconCache icons)
    {
        double opacity = unit.Opacity.Value(_now);
        if (opacity <= 0.003) return;

        float dy = (float)unit.Y.Value(_now);
        float x = AgentStatusTokens.LabelLeft;
        float alpha = (float)Math.Clamp(opacity, 0.0, 1.0);

        if (unit.Icon is { } icon)
        {
            var iconRect = new Rect(x, (AgentStatusTokens.FaceHeight - AgentStatusTokens.IconSize) * 0.5f + dy, AgentStatusTokens.IconSize, AgentStatusTokens.IconSize);
            icons.Draw(dc, icon, iconRect, ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * alpha));
            x += AgentStatusTokens.IconSize + AgentStatusTokens.IconGap;
        }

        var layout = unit.Cached.Get(engine, unit.FullText, AgentStatusTokens.LabelFontSize, AgentStatusTokens.LabelLineHeight, float.PositiveInfinity, AgentStatusTokens.LabelLetterSpacing, tabular: true, singleLine: true);
        var origin = new Point(x, (AgentStatusTokens.FaceHeight - layout.Height) * 0.5f + dy);

        if (unit.Tone != AgentStatusLabelTone.Live)
        {
            Color textColor = unit.Tone == AgentStatusLabelTone.Plain ? tokens.Foreground : tokens.TextSecondary;
            layout.Paint(dc, origin, new Paint(ArcSpecialAiParts.WithAlpha(textColor, textColor.A * alpha)));
            return;
        }

        if (!(_level == ArcMotionLevel.Full && _state == AgentStatusRunState.Running))
        {
            layout.Paint(dc, origin, new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * alpha)));
            return;
        }

        Color shimmerBase = AgentStatusTokens.ShimmerBaseColor(tokens);
        layout.Paint(dc, origin, new Paint(ArcSpecialAiParts.WithAlpha(shimmerBase, shimmerBase.A * alpha)));

        float w = MathF.Max(1f, layout.Width);
        double phase = (_now % AgentStatusTokens.ShimmerPeriod) / AgentStatusTokens.ShimmerPeriod;
        if (phase < AgentStatusTokens.ShimmerSweep)
        {
            double eased = AgentStatusTokens.InOutEase(phase / AgentStatusTokens.ShimmerSweep);
            float center = (float)(-0.5 * w + 2.0 * w * eased);
            float half = 0.36f * w;
            float left = origin.X + center - half;
            float right = origin.X + center + half;
            Color zero = ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0f);
            Color peak = ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * alpha);
            Span<GradientStop> stops =
            [
                new GradientStop(0.0f, zero),
                new GradientStop(0.5f, peak),
                new GradientStop(1.0f, zero),
            ];
            var bandBrush = new LinearGradientBrush(new Point(left, 0f), new Point(right, 0f), stops);
            dc.Save();
            dc.ClipRect(new Rect(left, origin.Y, 2f * half, layout.Height));
            layout.Paint(dc, origin, new Paint(bandBrush));
            dc.Restore();
        }
    }

    private void DrawOrb(DrawingContext dc, ArcDesignTokens tokens, AgentStatusIconCache icons)
    {
        const float c = AgentStatusTokens.OrbSize * 0.5f;

        double track = _trackOpacity.Value(_now);
        if (track > 0.003)
        {
            dc.StrokePath(s_circlePath, ArcSpecialAiParts.WithAlpha(tokens.Border, tokens.Border.A * (float)track), s_trackStroke);
        }

        double arc = _arcOpacity.Value(_now);
        if (arc > 0.003)
        {
            double mutedMix = Math.Clamp(_arcMuted.Value(_now), 0.0, 1.0);
            Color arcColor = Oklch.MixOklab(tokens.Accent, tokens.TextMuted, mutedMix);
            dc.Save();
            dc.Translate(c, c);
            dc.Transform(Matrix3x2.CreateRotation((float)(_spinAngle * Math.PI / 180.0)));
            dc.Translate(-c, -c);
            dc.StrokePath(s_spinnerArc, ArcSpecialAiParts.WithAlpha(arcColor, arcColor.A * (float)arc), s_ringStroke);
            dc.Restore();
        }

        double closedOpacity = _closedOpacity.Value(_now);
        double closedDraw = _closedDraw.Value(_now);
        if (closedOpacity > 0.003 && closedDraw > 0.001)
        {
            Color ringColor = _closedDanger ? tokens.Danger : tokens.Success;
            Color paintColor = ArcSpecialAiParts.WithAlpha(ringColor, ringColor.A * (float)closedOpacity);
            if (closedDraw >= 0.999)
            {
                dc.StrokePath(s_circlePath, paintColor, s_ringStroke);
            }
            else
            {
                var path = BuildArcPath(c, c, AgentStatusTokens.RingRadius, -90f, (float)(closedDraw * 360.0), 32);
                dc.StrokePath(path, paintColor, s_ringStroke);
            }
        }

        DrawGlyph(dc, AgentStatusGlyph.Mark, c, tokens, icons);
        DrawGlyph(dc, AgentStatusGlyph.Check, c, tokens, icons);
        DrawGlyph(dc, AgentStatusGlyph.Cross, c, tokens, icons);
        DrawGlyph(dc, AgentStatusGlyph.Stop, c, tokens, icons);

        double dotOpacity = _dotOpacity.Value(_now);
        double dotScale = Math.Max(0.0, _dotScale.Value(_now));
        if (dotOpacity > 0.003 && dotScale > 0.003)
        {
            var center = new Point(20f, 4f);
            var ping = PingAt(_now);
            if (ping.Opacity > 0.003)
            {
                float pr = (float)(4.0 * ping.Scale);
                dc.FillCircle(center, pr, ArcSpecialAiParts.WithAlpha(tokens.Accent, tokens.Accent.A * (float)ping.Opacity));
            }
            float haloR = (float)(6.0 * dotScale);
            float coreR = (float)(4.0 * dotScale);
            dc.FillCircle(center, haloR, ArcSpecialAiParts.WithAlpha(tokens.Surface, tokens.Surface.A * (float)dotOpacity));
            dc.FillCircle(center, coreR, ArcSpecialAiParts.WithAlpha(tokens.Accent, tokens.Accent.A * (float)dotOpacity));
        }
    }

    private void DrawGlyph(DrawingContext dc, AgentStatusGlyph glyph, float c, ArcDesignTokens tokens, AgentStatusIconCache icons)
    {
        double opacity = _glyphOpacity[(int)glyph].Value(_now);
        if (opacity <= 0.003) return;
        float scale = MathF.Max(0f, (float)_glyphScale[(int)glyph].Value(_now));
        float alpha = (float)Math.Clamp(opacity, 0.0, 1.0);

        switch (glyph)
        {
            case AgentStatusGlyph.Mark:
            {
                float sz = 12f * scale;
                if (sz <= 0.5f) return;
                Color baseColor = _markColor ?? tokens.Foreground;
                icons.Draw(dc, _mark, new Rect(c - sz * 0.5f, c - sz * 0.5f, sz, sz), ArcSpecialAiParts.WithAlpha(baseColor, baseColor.A * alpha));
                break;
            }
            case AgentStatusGlyph.Stop:
            {
                float sz = 8f * scale;
                if (sz <= 0.5f) return;
                var rr = new RoundRect(new Rect(c - sz * 0.5f, c - sz * 0.5f, sz, sz), 2f * scale);
                dc.FillRoundRect(rr, ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * alpha));
                break;
            }
            case AgentStatusGlyph.Check:
            {
                float p = (float)Math.Clamp(_checkDraw.Value(_now), 0.0, 1.0);
                if (p <= 0.001f) return;
                float s = (14f / 24f) * scale;
                dc.Save();
                dc.Translate(c, c);
                dc.Transform(Matrix3x2.CreateScale(s, s));
                dc.Translate(-12f, -12f);
                s_check.Draw(dc, ArcSpecialAiParts.WithAlpha(tokens.Success, tokens.Success.A * alpha), s_glyphStroke, p);
                dc.Restore();
                break;
            }
            case AgentStatusGlyph.Cross:
            {
                float p = (float)Math.Clamp(_crossDraw.Value(_now), 0.0, 1.0);
                if (p <= 0.001f) return;
                float s = (14f / 24f) * scale;
                Color col = ArcSpecialAiParts.WithAlpha(tokens.Danger, tokens.Danger.A * alpha);
                dc.Save();
                dc.Translate(c, c);
                dc.Transform(Matrix3x2.CreateScale(s, s));
                dc.Translate(-12f, -12f);
                s_crossA.Draw(dc, col, s_glyphStroke, Math.Clamp(p * 2f, 0f, 1f));
                s_crossB.Draw(dc, col, s_glyphStroke, Math.Clamp(p * 2f - 1f, 0f, 1f));
                dc.Restore();
                break;
            }
        }
    }

    private float SlotWidth(float width)
        => MathF.Max(0f, width - AgentStatusTokens.RightPadding - AgentStatusTokens.LabelLeft - (_timerVisible ? AgentStatusTokens.TimerGap + _timerWidth : 0f));

    private float FadeFor(float width)
    {
        if (_current is null) return 0f;
        float slot = SlotWidth(width);
        return Math.Clamp(_current.Width - slot, 0f, AgentStatusTokens.MaxFade);
    }

    private (double Scale, double Opacity) PingAt(double now)
    {
        double t = now - _pingStart - 0.1;
        if (t < 0.0 || t >= 0.9) return (1.0, 0.0);
        double e = AgentStatusTokens.StandardEase(t / 0.9);
        return (1.0 + 1.6 * e, 0.4 * (1.0 - e));
    }

    private static float EstimateUnitWidth(Unit unit)
        => (unit.Icon is null ? 0f : AgentStatusTokens.IconSize + AgentStatusTokens.IconGap) + unit.FullText.Length * 7.4f;

    private static VectorPath BuildArcPath(float cx, float cy, float r, float startDeg, float sweepDeg, int segments)
    {
        var pb = new PathBuilder();
        int count = Math.Max(4, segments);
        float startRad = startDeg * (MathF.PI / 180f);
        float sweepRad = sweepDeg * (MathF.PI / 180f);
        for (int i = 0; i <= count; i++)
        {
            float a = startRad + sweepRad * (i / (float)count);
            float x = cx + MathF.Cos(a) * r;
            float y = cy + MathF.Sin(a) * r;
            if (i == 0) pb.MoveTo(x, y);
            else pb.LineTo(x, y);
        }
        return pb.ToPath();
    }
}

/// <summary>
/// Retained 3px segmented step progress bar engine (1:1 port of official <c>TKCode.Arc.AgentStatusSegments</c>):
/// 3px tall, 3px gap, equal widths, 480ms left-to-right fill in Accent (Done), Danger (Failed), Muted (Skipped),
/// 24% Accent-tinted Border rail for Active/Waiting, plain Border for Pending. Zero DOM rebuilds.
/// </summary>
internal sealed class AgentStatusSegmentsEngine
{
    private enum FillKind : byte
    {
        None,
        Accent,
        Danger,
        Muted,
    }

    private sealed class Segment
    {
        public AgentStatusStepState State;
        public FillKind Kind;
        public AgentStatusValue Amount = new(0);
        public bool Tinted;
    }

    private readonly List<Segment> _segments = new(8);
    private double _now;
    private ArcMotionLevel _level = ArcMotionLevel.Full;
    private int _finished;
    private string _valueText = string.Empty;

    public int Count => _segments.Count;
    public int Finished => _finished;
    public string ValueText => _valueText;
    public double AmountOf(int index) => _segments[index].Amount.Value(_now);
    public AgentStatusStepState StateOf(int index) => _segments[index].State;

    public bool NeedsLoop
    {
        get
        {
            if (_level == ArcMotionLevel.Off) return false;
            for (int i = 0; i < _segments.Count; i++)
            {
                if (_segments[i].Amount.IsMoving(_now)) return true;
            }
            return false;
        }
    }

    public void SetMotionLevel(ArcMotionLevel level)
    {
        _level = level;
        if (level == ArcMotionLevel.Off)
        {
            for (int i = 0; i < _segments.Count; i++)
            {
                _segments[i].Amount.Jump(_segments[i].Amount.Target);
            }
        }
    }

    public void SetStates(IReadOnlyList<AgentStatusStepState> states, int finished, string valueText, bool canAnimate)
    {
        _finished = finished;
        _valueText = valueText;
        bool full = canAnimate && _level == ArcMotionLevel.Full;

        while (_segments.Count > states.Count)
        {
            _segments.RemoveAt(_segments.Count - 1);
        }
        int previousCount = _segments.Count;
        while (_segments.Count < states.Count)
        {
            _segments.Add(new Segment());
        }

        for (int i = 0; i < states.Count; i++)
        {
            var seg = _segments[i];
            var st = states[i];
            if (i < previousCount && seg.State == st)
            {
                continue;
            }
            seg.State = st;
            seg.Tinted = st is AgentStatusStepState.Active or AgentStatusStepState.Waiting;
            var kind = st switch
            {
                AgentStatusStepState.Done => FillKind.Accent,
                AgentStatusStepState.Failed => FillKind.Danger,
                AgentStatusStepState.Skipped => FillKind.Muted,
                _ => FillKind.None,
            };
            double target = kind == FillKind.None ? 0.0 : 1.0;
            if (kind != FillKind.None)
            {
                seg.Kind = kind;
            }
            if (full)
            {
                seg.Amount.Tween(target, _now, 0.48, AgentStatusEase.Standard);
            }
            else
            {
                seg.Amount.Jump(target);
            }
        }
    }

    public bool Step(double dt)
    {
        _now += Math.Max(0.0, dt);
        return NeedsLoop;
    }

    public void Paint(DrawingContext dc, Size size, ArcDesignTokens tokens)
    {
        int n = _segments.Count;
        if (n == 0 || size.Width <= 1f) return;

        float segW = (size.Width - AgentStatusTokens.SegmentGap * (n - 1)) / n;
        if (segW <= 0.5f) return;

        Color tint = AgentStatusTokens.ActiveSegmentColor(tokens);
        float radius = AgentStatusTokens.SegmentHeight * 0.5f;

        for (int i = 0; i < n; i++)
        {
            var seg = _segments[i];
            var rect = new Rect(i * (segW + AgentStatusTokens.SegmentGap), 0f, segW, AgentStatusTokens.SegmentHeight);
            dc.FillRoundRect(new RoundRect(rect, radius), seg.Tinted ? tint : tokens.Border);

            double amount = Math.Clamp(seg.Amount.Value(_now), 0.0, 1.0);
            if (amount > 0.001)
            {
                Color fillCol = seg.Kind switch
                {
                    FillKind.Danger => tokens.Danger,
                    FillKind.Muted => tokens.TextMuted,
                    _ => tokens.Accent,
                };
                float fillW = MathF.Max(AgentStatusTokens.SegmentHeight, rect.Width * (float)amount);
                dc.Save();
                dc.ClipRoundRect(new RoundRect(rect, radius));
                dc.FillRoundRect(new RoundRect(new Rect(rect.X, rect.Y, fillW, rect.Height), radius), fillCol);
                dc.Restore();
            }
        }
    }
}

/// <summary>
/// Retained step list engine for the open panel (1:1 port of official <c>TKCode.Arc.AgentStatusStepList</c>):
/// 16px Lucide icon, 12px gap, wrapped 14px/20px label with 2.4s active shimmer and 110ms tense-change fade,
/// right-aligned 12px tabular duration, 155ms enter fade, 120ms top eviction fade, and Smooth spring row sliding.
/// Zero DOM rebuilds per frame.
/// </summary>
internal sealed class AgentStatusStepListEngine
{
    private sealed class Row
    {
        public string Key = string.Empty;
        public AgentStatusStep Step = null!;
        public string Label = string.Empty;
        public string? PendingLabel;
        public SvgDocument? Icon;
        public AgentStatusStepState State;
        public string Time = string.Empty;
        public AgentStatusCachedText LabelCache;
        public AgentStatusCachedText TimeCache;
        public float TimeWidth;
        public bool TimeMeasured;
        public float Height = AgentStatusTokens.StepRowMinHeight;
        public float TargetY;
        public AgentStatusValue Y = new(0);
        public AgentStatusValue Opacity = new(1);
        public AgentStatusValue LabelOpacity = new(1);
        public double RemoveAt = double.MaxValue;
        public float ExitY;
        public float LayoutWidth = -1f;
    }

    private readonly List<Row> _rows = new(8);
    private readonly List<Row> _exiting = new(4);
    private double _now;
    private float _width = 358f;
    private ArcMotionLevel _level = ArcMotionLevel.Full;
    private bool _paused;

    public int RowCount => _rows.Count;
    public int ExitingCount => _exiting.Count;
    public float ListHeight { get; private set; }
    public string LabelOf(int index) => _rows[index].Label;
    public string TimeOf(int index) => _rows[index].Time;
    public float HeightOf(int index) => _rows[index].Height;
    public double YOf(int index) => _rows[index].Y.Value(_now);
    public float TargetYOf(int index) => _rows[index].TargetY;
    public double OpacityOf(int index) => _rows[index].Opacity.Value(_now);
    public AgentStatusStepState StateOf(int index) => _rows[index].State;

    public Func<AgentStatusStep, string?>? TimeText { get; set; }

    public bool IsPaused
    {
        get => _paused;
        set
        {
            if (_paused != value)
            {
                _paused = value;
            }
        }
    }

    public bool NeedsLoop
    {
        get
        {
            if (_level == ArcMotionLevel.Off) return false;
            if (_exiting.Count > 0) return true;
            for (int i = 0; i < _rows.Count; i++)
            {
                var r = _rows[i];
                if (r.Y.IsMoving(_now, 0.25, 0.5) || r.Opacity.IsMoving(_now) || r.LabelOpacity.IsMoving(_now) || r.PendingLabel is not null)
                {
                    return true;
                }
                if (_level == ArcMotionLevel.Full && !_paused && r.State == AgentStatusStepState.Active)
                {
                    return true;
                }
            }
            return false;
        }
    }

    public void SetMotionLevel(ArcMotionLevel level)
    {
        _level = level;
        if (level == ArcMotionLevel.Off)
        {
            _exiting.Clear();
            for (int i = 0; i < _rows.Count; i++)
            {
                var r = _rows[i];
                r.Y.Jump(r.TargetY);
                r.Opacity.Jump(1.0);
                ApplyPendingLabel(r);
            }
            Relayout(null, animate: false);
        }
    }

    public void SetSteps(IReadOnlyList<AgentStatusStep> steps, bool animate)
    {
        bool anim = animate && _level != ArcMotionLevel.Off;
        bool full = anim && _level == ArcMotionLevel.Full;

        var old = new Dictionary<string, Row>(_rows.Count, StringComparer.Ordinal);
        for (int i = 0; i < _rows.Count; i++)
        {
            old[_rows[i].Key] = _rows[i];
        }

        var next = new List<Row>(steps.Count);
        for (int i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            string key = string.IsNullOrEmpty(step.Id) ? $"step-{i}" : step.Id;
            if (old.Remove(key, out var row))
            {
                if (!string.Equals(row.Label, step.Label, StringComparison.Ordinal)
                    && !string.Equals(row.PendingLabel, step.Label, StringComparison.Ordinal))
                {
                    if (full && row.State != AgentStatusStepState.Waiting)
                    {
                        row.PendingLabel = step.Label;
                        row.LabelOpacity.Tween(0.0, _now, 0.11, AgentStatusEase.Standard);
                    }
                    else
                    {
                        row.Label = step.Label;
                        row.PendingLabel = null;
                        row.LabelOpacity.Jump(1.0);
                        row.LayoutWidth = -1f;
                    }
                }
                row.Step = step;
                row.Icon = step.Icon;
                if (row.State != step.State)
                {
                    row.State = step.State;
                    row.LayoutWidth = -1f;
                }
                next.Add(row);
            }
            else
            {
                var created = new Row
                {
                    Key = key,
                    Step = step,
                    Label = step.Label,
                    Icon = step.Icon,
                    State = step.State,
                };
                if (anim)
                {
                    created.Opacity.Jump(0.0);
                    created.Opacity.Tween(1.0, _now, 0.155, AgentStatusEase.Enter);
                }
                next.Add(created);
            }
        }

        foreach (var gone in old.Values)
        {
            if (anim)
            {
                gone.ExitY = (float)gone.Y.Value(_now);
                gone.Opacity.Tween(0.0, _now, 0.12, AgentStatusEase.Exit);
                gone.RemoveAt = _now + 0.12;
                _exiting.Add(gone);
            }
        }

        _rows.Clear();
        _rows.AddRange(next);
        RefreshTimes();
        Relayout(null, anim);
    }

    public bool RefreshTimes()
    {
        bool changed = false;
        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            string text = TimeText?.Invoke(row.Step) ?? string.Empty;
            if (!string.Equals(text, row.Time, StringComparison.Ordinal))
            {
                row.Time = text;
                row.TimeMeasured = false;
                row.TimeWidth = text.Length == 0 ? 0f : text.Length * 6.8f;
                row.LayoutWidth = -1f;
                changed = true;
            }
        }
        return changed;
    }

    public bool Step(double dt)
    {
        _now += Math.Max(0.0, dt);
        bool relayout = false;
        for (int i = _exiting.Count - 1; i >= 0; i--)
        {
            if (_now >= _exiting[i].RemoveAt)
            {
                _exiting.RemoveAt(i);
            }
        }
        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            if (row.PendingLabel is not null && row.LabelOpacity.Value(_now) <= 0.001)
            {
                ApplyPendingLabel(row);
                row.LabelOpacity.Jump(1.0);
                relayout = true;
            }
        }
        if (relayout)
        {
            Relayout(null, animate: false);
        }
        return NeedsLoop;
    }

    public Size Measure(TextEngine engine, float availableWidth)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 20f ? availableWidth : _width;
        if (MathF.Abs(w - _width) > 0.25f)
        {
            _width = w;
        }
        Relayout(engine, animate: false);
        return new Size(_width, ListHeight);
    }

    public string BuildAccessibleSummary()
    {
        if (_rows.Count == 0) return string.Empty;
        if (_rows.Count == 1) return _rows[0].Label;
        var arr = new string[_rows.Count];
        for (int i = 0; i < _rows.Count; i++) arr[i] = _rows[i].Label;
        return string.Join(", ", arr);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size size, ArcDesignTokens tokens, AgentStatusIconCache icons)
    {
        if (size.Width > 20f && MathF.Abs(size.Width - _width) > 0.25f)
        {
            _width = size.Width;
            Relayout(engine, animate: false);
        }
        for (int i = 0; i < _exiting.Count; i++)
        {
            DrawRow(dc, engine, _exiting[i], _exiting[i].ExitY, tokens, icons);
        }
        for (int i = 0; i < _rows.Count; i++)
        {
            DrawRow(dc, engine, _rows[i], (float)_rows[i].Y.Value(_now), tokens, icons);
        }
    }

    private void Relayout(TextEngine? engine, bool animate)
    {
        float y = 0f;
        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            if (engine is not null && !row.TimeMeasured)
            {
                if (row.Time.Length > 0)
                {
                    var tl = row.TimeCache.Get(engine, row.Time, AgentStatusTokens.MetaFontSize, AgentStatusTokens.MetaLineHeight, float.PositiveInfinity, 0f, tabular: true, singleLine: true);
                    row.TimeWidth = tl.Width;
                }
                else
                {
                    row.TimeWidth = 0f;
                }
                row.TimeMeasured = true;
            }

            float textWidth = MathF.Max(20f, _width - AgentStatusTokens.StepIconColumn - AgentStatusTokens.StepColumnGap - (row.TimeWidth > 0f ? row.TimeWidth + AgentStatusTokens.StepColumnGap : 0f));
            if (engine is not null)
            {
                var ll = row.LabelCache.Get(engine, row.Label, AgentStatusTokens.LabelFontSize, AgentStatusTokens.StepLineHeight, textWidth, 0f, tabular: true, singleLine: false);
                row.LayoutWidth = textWidth;
                int lines = Math.Max(1, ll.LineCount);
                row.Height = MathF.Max(AgentStatusTokens.StepRowMinHeight, 8f + lines * AgentStatusTokens.StepLineHeight);
            }
            else if (row.LayoutWidth < 0f)
            {
                int estLines = Math.Max(1, (int)MathF.Ceiling((row.Label.Length * 7.4f) / MathF.Max(40f, textWidth)));
                row.Height = MathF.Max(AgentStatusTokens.StepRowMinHeight, 8f + estLines * AgentStatusTokens.StepLineHeight);
            }
            row.TargetY = y;
            y += row.Height;
        }

        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            bool fresh = row.Opacity.Value(_now) < 0.01;
            if (animate && _level == ArcMotionLevel.Full && !fresh && Math.Abs(row.Y.Target - row.TargetY) > 0.01)
            {
                row.Y.Spring(row.TargetY, _now, AgentStatusTokens.SmoothSpring);
            }
            else if (Math.Abs(row.Y.Target - row.TargetY) > 0.01)
            {
                row.Y.Jump(row.TargetY);
            }
        }
        ListHeight = y;
    }

    private void DrawRow(DrawingContext dc, TextEngine engine, Row row, float y, ArcDesignTokens tokens, AgentStatusIconCache icons)
    {
        double opacity = row.Opacity.Value(_now);
        if (opacity <= 0.003) return;
        float alpha = (float)Math.Clamp(opacity, 0.0, 1.0);

        Color iconColor = row.State switch
        {
            AgentStatusStepState.Active or AgentStatusStepState.Waiting => tokens.Accent,
            AgentStatusStepState.Failed => tokens.Danger,
            _ => tokens.TextMuted,
        };
        var iconDoc = row.Icon ?? DefaultStepIcon(row.State);
        icons.Draw(dc, iconDoc, new Rect(0f, y + 6f, AgentStatusTokens.StepIconColumn, AgentStatusTokens.StepIconColumn), ArcSpecialAiParts.WithAlpha(iconColor, iconColor.A * alpha));

        float timeWidth = 0f;
        TextLayout? timeLayout = null;
        if (row.Time.Length > 0)
        {
            timeLayout = row.TimeCache.Get(engine, row.Time, AgentStatusTokens.MetaFontSize, AgentStatusTokens.MetaLineHeight, float.PositiveInfinity, 0f, tabular: true, singleLine: true);
            timeWidth = timeLayout.Width;
        }

        float textWidth = MathF.Max(20f, _width - AgentStatusTokens.StepIconColumn - AgentStatusTokens.StepColumnGap - (timeWidth > 0f ? timeWidth + AgentStatusTokens.StepColumnGap : 0f));
        var labelLayout = row.LabelCache.Get(engine, row.Label, AgentStatusTokens.LabelFontSize, AgentStatusTokens.StepLineHeight, textWidth, 0f, tabular: true, singleLine: false);
        var origin = new Point(AgentStatusTokens.StepIconColumn + AgentStatusTokens.StepColumnGap, y + 4f);
        float labelAlpha = alpha * (float)Math.Clamp(row.LabelOpacity.Value(_now), 0.0, 1.0);

        bool activeShimmer = row.State == AgentStatusStepState.Active && _level == ArcMotionLevel.Full && !_paused;
        if (activeShimmer)
        {
            Color shimmerBase = AgentStatusTokens.ShimmerBaseColor(tokens);
            labelLayout.Paint(dc, origin, new Paint(ArcSpecialAiParts.WithAlpha(shimmerBase, shimmerBase.A * labelAlpha)));

            float w = MathF.Max(1f, labelLayout.Width);
            double phase = (_now % AgentStatusTokens.ShimmerPeriod) / AgentStatusTokens.ShimmerPeriod;
            if (phase < AgentStatusTokens.ShimmerSweep)
            {
                double eased = AgentStatusTokens.InOutEase(phase / AgentStatusTokens.ShimmerSweep);
                float center = (float)(-0.5 * w + 2.0 * w * eased);
                float half = 0.36f * w;
                float left = origin.X + center - half;
                float right = origin.X + center + half;
                Color zero = ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0f);
                Color peak = ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * labelAlpha);
                Span<GradientStop> stops =
                [
                    new GradientStop(0.0f, zero),
                    new GradientStop(0.5f, peak),
                    new GradientStop(1.0f, zero),
                ];
                var bandBrush = new LinearGradientBrush(new Point(left, 0f), new Point(right, 0f), stops);
                dc.Save();
                dc.ClipRect(new Rect(left, origin.Y, 2f * half, labelLayout.Height));
                labelLayout.Paint(dc, origin, new Paint(bandBrush));
                dc.Restore();
            }
        }
        else
        {
            Color textColor = row.State switch
            {
                AgentStatusStepState.Done => tokens.TextSecondary,
                AgentStatusStepState.Skipped => tokens.TextMuted,
                AgentStatusStepState.Active => _paused ? tokens.TextSecondary : tokens.Foreground,
                _ => tokens.Foreground,
            };
            labelLayout.Paint(dc, origin, new Paint(ArcSpecialAiParts.WithAlpha(textColor, textColor.A * labelAlpha)));
        }

        if (timeLayout is not null)
        {
            float tx = _width - timeLayout.Width;
            float ty = y + 4f + (AgentStatusTokens.StepLineHeight - timeLayout.Height) * 0.5f;
            timeLayout.Paint(dc, new Point(tx, ty), new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * alpha)));
        }
    }

    private static SvgDocument DefaultStepIcon(AgentStatusStepState state) => state switch
    {
        AgentStatusStepState.Done => ArcIcons.CircleCheck,
        AgentStatusStepState.Active => ArcIcons.Sparkles,
        AgentStatusStepState.Waiting => ArcIcons.CircleAlert,
        AgentStatusStepState.Failed => ArcIcons.CircleX,
        _ => ArcIcons.CircleDot,
    };

    private static void ApplyPendingLabel(Row row)
    {
        if (row.PendingLabel is { } pending)
        {
            row.Label = pending;
            row.PendingLabel = null;
            row.LabelOpacity.Jump(1.0);
            row.LayoutWidth = -1f;
        }
    }
}
