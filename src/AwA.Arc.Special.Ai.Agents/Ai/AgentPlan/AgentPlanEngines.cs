using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>What <see cref="AgentPlanGlyphEngine"/> draws.</summary>
internal enum AgentPlanGlyphKind
{
    Pending,
    Active,
    Paused,
    Done,
    Failed,
    Skipped,
}

/// <summary>
/// Closed-form physical spring scalar backed by <see cref="SpringSolver"/>. Preserves velocity seamlessly across
/// mid-flight retargets and settles cleanly to <see cref="Target"/> with zero residual drift.
/// </summary>
internal struct AgentPlanSpringScalar
{
    private SpringSpec _spec;
    private double _x0;
    private double _v0;
    private double _elapsed;
    private double _value;
    private double _velocity;
    private double _target;
    private bool _animating;
    private bool _initialized;

    public readonly double Value => _value;
    public readonly double Target => _target;
    public readonly bool IsAnimating => _animating;

    public void Jump(double value)
    {
        _initialized = true;
        _value = value;
        _target = value;
        _x0 = 0.0;
        _v0 = 0.0;
        _velocity = 0.0;
        _elapsed = 0.0;
        _animating = false;
    }

    public void AnimateTo(double target, in SpringSpec spec, bool animate, double restDelta = 0.005)
    {
        if (!_initialized)
        {
            _initialized = true;
            if (!animate)
            {
                Jump(target);
                return;
            }
        }
        if (Math.Abs(_target - target) < restDelta && (_animating || Math.Abs(_value - target) < restDelta))
        {
            return;
        }
        if (!animate)
        {
            Jump(target);
            return;
        }
        _spec = spec;
        _target = target;
        _x0 = _value - target;
        _v0 = _velocity;
        _elapsed = 0.0;
        if (Math.Abs(_x0) < restDelta && Math.Abs(_v0) < 0.01)
        {
            Jump(target);
            return;
        }
        _animating = true;
    }

    public bool Step(double dt, double restDelta = 0.01, double restVelocity = 0.05)
    {
        if (!_animating)
        {
            return false;
        }
        _elapsed += Math.Max(0.0, dt);
        var (disp, vel) = SpringSolver.Evaluate(_spec, _x0, _v0, _elapsed);
        _value = _target + disp;
        _velocity = vel;
        if (Math.Abs(disp) <= restDelta && Math.Abs(vel) <= restVelocity)
        {
            Jump(_target);
            return true;
        }
        if (_elapsed > 4.0)
        {
            Jump(_target);
            return true;
        }
        return true;
    }
}

/// <summary>Zero-allocation steady-state single/multi-line <see cref="TextLayout"/> cache.</summary>
internal struct AgentPlanCachedText
{
    private TextEngine? _engine;
    private string? _text;
    private float _maxWidth;
    private float _fontSize;
    private float _lineHeight;
    private float _letterSpacing;
    private FontWeight _weight;
    private bool _tabular;
    private bool _singleLine;
    private bool _displayFont;
    private TextLayout? _layout;

    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    public TextLayout Get(
        TextEngine engine,
        string text,
        float fontSize,
        float lineHeight,
        FontWeight weight,
        float maxWidth,
        float letterSpacing = AgentPlanTokens.LetterSpacingTight,
        bool tabular = false,
        bool singleLine = true,
        bool displayFont = false)
    {
        float qw = float.IsFinite(maxWidth) ? MathF.Floor(MathF.Max(8f, maxWidth)) : float.PositiveInfinity;
        if (_layout is not null
            && ReferenceEquals(_engine, engine)
            && string.Equals(_text, text, StringComparison.Ordinal)
            && MathF.Abs(_fontSize - fontSize) < 0.05f
            && MathF.Abs(_lineHeight - lineHeight) < 0.05f
            && MathF.Abs(_letterSpacing - letterSpacing) < 0.01f
            && _weight == weight
            && _tabular == tabular
            && _singleLine == singleLine
            && _displayFont == displayFont
            && (float.IsPositiveInfinity(qw) ? float.IsPositiveInfinity(_maxWidth) : MathF.Abs(_maxWidth - qw) <= 0.75f))
        {
            return _layout;
        }

        var style = new TextStyle
        {
            FontFamilies = displayFont ? AgentPlanTokens.DisplayFonts : AgentPlanTokens.UiFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
            LetterSpacing = letterSpacing,
            LineHeight = lineHeight > 0f ? new LineHeight(new PixelLineHeight(lineHeight)) : default,
            Features = tabular ? s_tabular : null,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = singleLine ? 1 : 0,
            Ellipsis = singleLine ? ParagraphStyle.HorizontalEllipsis : null,
        };
        _layout = engine.CreateLayout(text, para, qw);
        _engine = engine;
        _text = text;
        _maxWidth = qw;
        _fontSize = fontSize;
        _lineHeight = lineHeight;
        _letterSpacing = letterSpacing;
        _weight = weight;
        _tabular = tabular;
        _singleLine = singleLine;
        _displayFont = displayFont;
        return _layout;
    }

    public void Clear() => _layout = null;
}

/// <summary>
/// Retained 20×20 step status mark engine (1:1 port of <c>TKCode.Arc.AgentPlanGlyph</c>):
/// 6 distinct shapes (Pending ring, Active 450°/s quarter-arc spinner with Reduced-motion breath pulse,
/// Paused ring+bars, Done disc + 45 ms delayed 220 ms stroked check draw-in, Failed disc + exclamation,
/// Skipped dashed ring + bar) with 60 ms / 145 ms + 3 px crossfade swap. Zero DOM rebuilds per frame.
/// </summary>
internal sealed class AgentPlanGlyphEngine
{
    private const float Box = AgentPlanTokens.GlyphBoxSize;
    private const float Ring = AgentPlanTokens.GlyphRingRadius;
    private const float StrokeW = AgentPlanTokens.GlyphStroke;
    private const float CutoutW = AgentPlanTokens.GlyphCutoutStroke;
    private static readonly Point Center = new(8f, 8f);

    private static readonly Point s_chk0 = new(2.5f, 8.2f);
    private static readonly Point s_chk1 = new(6.4f, 12f);
    private static readonly Point s_chk2 = new(13.5f, 4f);
    private static readonly float s_chkLen1 = MathF.Sqrt((s_chk1.X - s_chk0.X) * (s_chk1.X - s_chk0.X) + (s_chk1.Y - s_chk0.Y) * (s_chk1.Y - s_chk0.Y));
    private static readonly float s_chkLen2 = MathF.Sqrt((s_chk2.X - s_chk1.X) * (s_chk2.X - s_chk1.X) + (s_chk2.Y - s_chk1.Y) * (s_chk2.Y - s_chk1.Y));
    private static readonly float s_chkTotal = s_chkLen1 + s_chkLen2;

    private static readonly VectorPath s_ringPath = VectorPath.FromEllipse(new Rect(Center.X - Ring, Center.Y - Ring, Ring * 2f, Ring * 2f));
    private static readonly VectorPath s_quarterArc = BuildQuarterArc(Center, Ring, 24);
    private static readonly VectorPath s_dashedRing = BuildDashedCircle(Center, Ring, 2.45f, 2.45f);
    private static readonly Stroke s_roundStroke = new(StrokeW, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_flatStroke = new(StrokeW, StrokeCap.Butt, StrokeJoin.Miter);
    private static readonly Stroke s_cutoutStroke = new(CutoutW, StrokeCap.Round, StrokeJoin.Round);

    private AgentPlanGlyphKind _kind = AgentPlanGlyphKind.Pending;
    private AgentPlanGlyphKind _previous = AgentPlanGlyphKind.Pending;
    private bool _hasPrevious;
    private double _swapElapsed = 1.0;
    private double _swapDuration = AgentPlanMotion.SwapEnterSec;
    private bool _swapFull = true;

    private double _spinAngle;
    private double _pulsePhase;

    private double _checkElapsed = 1.0;
    private bool _checkAnimating;

    public AgentPlanGlyphKind Kind => _kind;
    public double Angle => _spinAngle;
    public double CheckProgress => EvaluateCheckProgress();
    public bool IsSpinning(ArcMotionLevel level) => _kind == AgentPlanGlyphKind.Active && level == ArcMotionLevel.Full;
    public bool IsPulsing(ArcMotionLevel level) => _kind == AgentPlanGlyphKind.Active && level == ArcMotionLevel.Reduced;

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_kind == AgentPlanGlyphKind.Active && level != ArcMotionLevel.Off) return true;
        if (_hasPrevious && _swapElapsed < _swapDuration) return true;
        if (_checkAnimating) return true;
        return false;
    }

    public bool SetKind(AgentPlanGlyphKind next, ArcMotionLevel level, bool animate)
    {
        if (next == _kind)
        {
            return false;
        }
        var old = _kind;
        _kind = next;

        if (next == AgentPlanGlyphKind.Active && old != AgentPlanGlyphKind.Paused)
        {
            _spinAngle = 0.0;
            _pulsePhase = 0.0;
        }

        bool canFade = animate && level != ArcMotionLevel.Off;
        _swapFull = level == ArcMotionLevel.Full;
        if (canFade)
        {
            _previous = old;
            _hasPrevious = true;
            _swapElapsed = 0.0;
            _swapDuration = _swapFull ? AgentPlanMotion.SwapEnterSec : AgentPlanMotion.ReducedSwapSec;
        }
        else
        {
            _hasPrevious = false;
            _swapElapsed = _swapDuration;
        }

        if (next == AgentPlanGlyphKind.Done && animate && _swapFull)
        {
            _checkElapsed = 0.0;
            _checkAnimating = true;
        }
        else
        {
            _checkElapsed = AgentPlanMotion.CheckDelaySec + AgentPlanMotion.CheckDrawSec;
            _checkAnimating = false;
        }
        return true;
    }

    public void Snap()
    {
        _hasPrevious = false;
        _swapElapsed = _swapDuration;
        _checkElapsed = AgentPlanMotion.CheckDelaySec + AgentPlanMotion.CheckDrawSec;
        _checkAnimating = false;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;
        if (level == ArcMotionLevel.Off)
        {
            if (_hasPrevious || _checkAnimating)
            {
                Snap();
                changed = true;
            }
            return changed;
        }

        if (_kind == AgentPlanGlyphKind.Active)
        {
            if (level == ArcMotionLevel.Full)
            {
                _spinAngle = (_spinAngle + dt * AgentPlanMotion.SpinDegreesPerSecond) % 360.0;
                changed = true;
            }
            else if (level == ArcMotionLevel.Reduced)
            {
                _pulsePhase += dt;
                changed = true;
            }
        }

        if (_hasPrevious && _swapElapsed < _swapDuration)
        {
            _swapElapsed += dt;
            if (_swapElapsed >= _swapDuration)
            {
                _swapElapsed = _swapDuration;
                _hasPrevious = false;
            }
            changed = true;
        }

        if (_checkAnimating)
        {
            _checkElapsed += dt;
            if (_checkElapsed >= AgentPlanMotion.CheckDelaySec + AgentPlanMotion.CheckDrawSec)
            {
                _checkElapsed = AgentPlanMotion.CheckDelaySec + AgentPlanMotion.CheckDrawSec;
                _checkAnimating = false;
            }
            changed = true;
        }

        return changed;
    }

    private double EvaluateCheckProgress()
    {
        if (!_checkAnimating)
        {
            return 1.0;
        }
        double afterDelay = _checkElapsed - AgentPlanMotion.CheckDelaySec;
        if (afterDelay <= 0.0)
        {
            return 0.0;
        }
        double t = Math.Clamp(afterDelay / AgentPlanMotion.CheckDrawSec, 0.0, 1.0);
        return AgentPlanTokens.CheckEase(t);
    }

    public void Paint(DrawingContext dc, Size size, ArcDesignTokens tokens, ArcMotionLevel level)
    {
        float ox = (size.Width - Box) * 0.5f;
        float oy = (size.Height - Box) * 0.5f;

        if (_hasPrevious && _swapElapsed < _swapDuration)
        {
            double p = Math.Clamp(_swapElapsed / Math.Max(0.001, _swapDuration), 0.0, 1.0);
            double exitT = _swapFull
                ? Math.Clamp(p * AgentPlanMotion.SwapEnterSec / AgentPlanMotion.SwapExitSec, 0.0, 1.0)
                : p;
            float exitAlpha = (float)(1.0 - exitT);
            if (exitAlpha > 0.01f)
            {
                DrawKind(dc, _previous, ox, oy, exitAlpha, tokens, level);
            }

            double enterAlpha = _swapFull
                ? AgentPlanTokens.EnterEase(Math.Clamp(p * AgentPlanMotion.SwapEnterSec / AgentPlanMotion.SwapFadeInSec, 0.0, 1.0))
                : p;
            float rise = _swapFull
                ? AgentPlanMotion.SwapRisePx * (float)(1.0 - AgentPlanTokens.EnterEase(p))
                : 0f;
            if (enterAlpha > 0.01f)
            {
                DrawKind(dc, _kind, ox, oy + rise, (float)enterAlpha, tokens, level);
            }
            return;
        }

        DrawKind(dc, _kind, ox, oy, 1f, tokens, level);
    }

    private void DrawKind(
        DrawingContext dc,
        AgentPlanGlyphKind kind,
        float ox,
        float oy,
        float alpha,
        ArcDesignTokens tokens,
        ArcMotionLevel level)
    {
        dc.Save();
        dc.Translate(ox, oy);
        switch (kind)
        {
            case AgentPlanGlyphKind.Pending:
                dc.StrokePath(s_ringPath, WithA(tokens.BorderStrong, alpha), s_roundStroke);
                break;

            case AgentPlanGlyphKind.Active:
            {
                dc.StrokePath(s_ringPath, WithA(tokens.Border, alpha), s_roundStroke);
                float arcAlpha = level == ArcMotionLevel.Reduced
                    ? alpha * (float)AgentPlanTokens.BusyPulseOpacity(_pulsePhase)
                    : alpha;
                dc.Save();
                dc.Translate(Center.X, Center.Y);
                dc.Transform(Matrix3x2.CreateRotation((float)(_spinAngle * Math.PI / 180.0)));
                dc.Translate(-Center.X, -Center.Y);
                dc.StrokePath(s_quarterArc, WithA(tokens.Accent, arcAlpha), s_roundStroke);
                dc.Restore();
                break;
            }

            case AgentPlanGlyphKind.Paused:
            {
                dc.StrokePath(s_ringPath, WithA(tokens.BorderStrong, alpha), s_roundStroke);
                Color bar = WithA(tokens.TextSecondary, alpha);
                dc.DrawLine(new Point(6.6f, 5.9f), new Point(6.6f, 10.1f), bar, s_roundStroke);
                dc.DrawLine(new Point(9.4f, 5.9f), new Point(9.4f, 10.1f), bar, s_roundStroke);
                break;
            }

            case AgentPlanGlyphKind.Done:
            {
                double prog = EvaluateCheckProgress();
                if (prog > 0.001)
                {
                    DrawCheck(dc, (float)prog, WithA(tokens.Success, alpha));
                }
                break;
            }

            case AgentPlanGlyphKind.Failed:
            {
                Color cut = WithA(tokens.Danger, alpha);
                dc.StrokePath(s_ringPath, cut, s_roundStroke);
                dc.DrawLine(new Point(8.0f, 4.6f), new Point(8.0f, 8.2f), cut, s_cutoutStroke);
                dc.FillCircle(new Point(8.0f, 11.1f), 0.95f, cut);
                break;
            }

            case AgentPlanGlyphKind.Skipped:
            {
                Color muted = WithA(tokens.TextMuted, alpha);
                dc.StrokePath(s_dashedRing, muted, s_flatStroke);
                dc.DrawLine(new Point(5.6f, 8.0f), new Point(10.4f, 8.0f), muted, s_roundStroke);
                break;
            }
        }
        dc.Restore();
    }

    private static void DrawCheck(DrawingContext dc, float progress, Color color)
    {
        float drawn = s_chkTotal * Math.Clamp(progress, 0f, 1f);
        if (drawn <= 0.001f) return;

        float t1 = Math.Clamp(drawn / s_chkLen1, 0f, 1f);
        Point end1 = t1 >= 1f
            ? s_chk1
            : new Point(s_chk0.X + (s_chk1.X - s_chk0.X) * t1, s_chk0.Y + (s_chk1.Y - s_chk0.Y) * t1);
        dc.DrawLine(s_chk0, end1, color, s_cutoutStroke);

        if (drawn > s_chkLen1)
        {
            float t2 = Math.Clamp((drawn - s_chkLen1) / s_chkLen2, 0f, 1f);
            Point end2 = t2 >= 1f
                ? s_chk2
                : new Point(s_chk1.X + (s_chk2.X - s_chk1.X) * t2, s_chk1.Y + (s_chk2.Y - s_chk1.Y) * t2);
            dc.DrawLine(s_chk1, end2, color, s_cutoutStroke);
        }
    }

    private static Color WithA(Color c, float alpha) => ArcSpecialAiParts.WithAlpha(c, c.A * Math.Clamp(alpha, 0f, 1f));

    private static VectorPath BuildQuarterArc(Point c, float r, int segments)
    {
        var pb = new PathBuilder();
        const float start = -MathF.PI * 0.5f;
        const float sweep = MathF.PI * 0.5f;
        for (int i = 0; i <= segments; i++)
        {
            float a = start + sweep * (i / (float)segments);
            float x = c.X + MathF.Cos(a) * r;
            float y = c.Y + MathF.Sin(a) * r;
            if (i == 0) pb.MoveTo(x, y);
            else pb.LineTo(x, y);
        }
        return pb.ToPath();
    }

    private static VectorPath BuildDashedCircle(Point c, float r, float dashPx, float gapPx)
    {
        float circumference = MathF.Tau * r;
        int count = Math.Max(4, (int)MathF.Round(circumference / (dashPx + gapPx)));
        float stepAngle = MathF.Tau / count;
        float dashAngle = stepAngle * (dashPx / (dashPx + gapPx));
        var pb = new PathBuilder();
        for (int i = 0; i < count; i++)
        {
            float a0 = -MathF.PI * 0.5f + i * stepAngle;
            const int segs = 4;
            for (int s = 0; s <= segs; s++)
            {
                float a = a0 + dashAngle * (s / (float)segs);
                float x = c.X + MathF.Cos(a) * r;
                float y = c.Y + MathF.Sin(a) * r;
                if (s == 0) pb.MoveTo(x, y);
                else pb.LineTo(x, y);
            }
        }
        return pb.ToPath();
    }
}

/// <summary>
/// Rolling tabular digit counter (1:1 port of <c>TKCode.Arc.AgentPlanCount</c>):
/// old number leaves over 100 ms (±0.4 em), new number rises over 210 ms while fading in over 160 ms,
/// and reserved slot width settles over 240 ms. Zero DOM rebuilds.
/// </summary>
internal sealed class AgentPlanCountEngine
{
    private readonly TextLayout?[] _digits = new TextLayout?[10];
    private TextEngine? _cachedEngine;
    private float _cachedFontSize;
    private float _cachedLineHeight;
    private FontWeight _cachedWeight;
    private bool _cachedDisplay;
    private float _cellWidth;
    private float _cellHeight;

    private int _value;
    private string _current = "0";
    private string? _previous;
    private int _direction = 1;
    private double _rollElapsed = AgentPlanMotion.CountRollSec;
    private bool _rolling;

    private float _width;
    private float _widthFrom;
    private float _widthTarget;
    private double _widthElapsed = AgentPlanMotion.CountWidthSec;
    private bool _widthAnimating;
    private bool _hasValue;

    public int Value => _value;
    public string Text => _current;
    public bool IsRolling => _rolling;
    public bool IsAnimating => _rolling || _widthAnimating;

    public bool SetValue(int value, ArcMotionLevel level, bool animate)
    {
        string text = value.ToString(CultureInfo.CurrentCulture);
        if (_hasValue && value == _value && string.Equals(text, _current, StringComparison.Ordinal))
        {
            return false;
        }
        int old = _value;
        bool wasInitialized = _hasValue;
        _hasValue = true;
        _value = value;

        bool doRoll = wasInitialized && animate && level == ArcMotionLevel.Full;
        _previous = doRoll ? _current : null;
        _current = text;
        _direction = value >= old ? 1 : -1;

        if (doRoll)
        {
            _rollElapsed = 0.0;
            _rolling = true;
        }
        else
        {
            _rollElapsed = AgentPlanMotion.CountRollSec;
            _rolling = false;
        }

        if (_cellWidth > 0f)
        {
            float targetW = _cellWidth * _current.Length;
            if (doRoll && MathF.Abs(_width - targetW) > 0.25f)
            {
                _widthFrom = _width;
                _widthTarget = targetW;
                _widthElapsed = 0.0;
                _widthAnimating = true;
            }
            else
            {
                _width = targetW;
                _widthTarget = targetW;
                _widthAnimating = false;
            }
        }
        return true;
    }

    public void Snap()
    {
        _previous = null;
        _rolling = false;
        _rollElapsed = AgentPlanMotion.CountRollSec;
        if (_cellWidth > 0f)
        {
            _width = _cellWidth * _current.Length;
            _widthTarget = _width;
        }
        _widthAnimating = false;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            if (IsAnimating)
            {
                Snap();
                return true;
            }
            return false;
        }

        bool changed = false;
        if (_rolling)
        {
            _rollElapsed += dt;
            if (_rollElapsed >= AgentPlanMotion.CountRollSec)
            {
                _rollElapsed = AgentPlanMotion.CountRollSec;
                _rolling = false;
                _previous = null;
            }
            changed = true;
        }
        if (_widthAnimating)
        {
            _widthElapsed += dt;
            double t = Math.Clamp(_widthElapsed / AgentPlanMotion.CountWidthSec, 0.0, 1.0);
            _width = _widthFrom + (_widthTarget - _widthFrom) * (float)AgentPlanTokens.StandardEase(t);
            if (t >= 1.0)
            {
                _width = _widthTarget;
                _widthAnimating = false;
            }
            changed = true;
        }
        return changed;
    }

    public float MeasureWidth(TextEngine engine, float fontSize, float lineHeight, FontWeight weight, bool displayFont)
    {
        EnsureDigits(engine, fontSize, lineHeight, weight, displayFont);
        return MathF.Max(0f, _width);
    }

    public void Paint(
        DrawingContext dc,
        TextEngine engine,
        float x,
        float y,
        float fontSize,
        float lineHeight,
        FontWeight weight,
        bool displayFont,
        Color color)
    {
        EnsureDigits(engine, fontSize, lineHeight, weight, displayFont);
        if (color.A <= 0.002f) return;

        float slotW = MathF.Max(0f, _width);
        float yOffset = (lineHeight - _cellHeight) * 0.5f;
        if (_rolling && _previous is { } prev)
        {
            double p = Math.Clamp(_rollElapsed / AgentPlanMotion.CountRollSec, 0.0, 1.0);
            double q = Math.Clamp(p * AgentPlanMotion.CountRollSec / AgentPlanMotion.CountExitSec, 0.0, 1.0);
            float outAlpha = (float)(1.0 - q);
            if (outAlpha > 0.01f)
            {
                float dyOut = -_direction * 0.4f * fontSize * (float)AgentPlanTokens.StandardEase(q);
                DrawDigits(dc, prev, x, y + yOffset + dyOut, slotW, ArcSpecialAiParts.WithAlpha(color, color.A * outAlpha));
            }
            double inFade = AgentPlanTokens.EnterEase(Math.Clamp(p * AgentPlanMotion.CountRollSec / AgentPlanMotion.CountEnterFadeSec, 0.0, 1.0));
            if (inFade > 0.01)
            {
                float dyIn = _direction * 0.4f * fontSize * (float)(1.0 - AgentPlanTokens.StandardEase(p));
                DrawDigits(dc, _current, x, y + yOffset + dyIn, slotW, ArcSpecialAiParts.WithAlpha(color, color.A * (float)inFade));
            }
            return;
        }

        DrawDigits(dc, _current, x, y + yOffset, slotW, color);
    }

    private void DrawDigits(DrawingContext dc, string text, float x, float y, float slotW, Color color)
    {
        float start = x + (slotW - _cellWidth * text.Length) * 0.5f;
        var paint = new Paint(color);
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c is < '0' or > '9') continue;
            var layout = _digits[c - '0'];
            if (layout is null) continue;
            float dx = start + i * _cellWidth + (_cellWidth - layout.Width) * 0.5f;
            layout.Paint(dc, new Point(dx, y), paint);
        }
    }

    private void EnsureDigits(TextEngine engine, float fontSize, float lineHeight, FontWeight weight, bool displayFont)
    {
        if (ReferenceEquals(_cachedEngine, engine)
            && MathF.Abs(_cachedFontSize - fontSize) < 0.05f
            && MathF.Abs(_cachedLineHeight - lineHeight) < 0.05f
            && _cachedWeight == weight
            && _cachedDisplay == displayFont
            && _digits[0] is not null)
        {
            return;
        }
        _cachedEngine = engine;
        _cachedFontSize = fontSize;
        _cachedLineHeight = lineHeight;
        _cachedWeight = weight;
        _cachedDisplay = displayFont;
        _cellWidth = 0f;
        _cellHeight = lineHeight;

        var style = new TextStyle
        {
            FontFamilies = displayFont ? AgentPlanTokens.DisplayFonts : AgentPlanTokens.UiFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
            LineHeight = new LineHeight(new PixelLineHeight(lineHeight)),
            Features = [new FontFeature("tnum", 1)],
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1 };

        for (int d = 0; d < 10; d++)
        {
            var layout = engine.CreateLayout(((char)('0' + d)).ToString(), para, float.PositiveInfinity);
            _digits[d] = layout;
            _cellWidth = MathF.Max(_cellWidth, layout.Width);
            _cellHeight = layout.Height;
        }
        if (!_widthAnimating)
        {
            _width = _cellWidth * _current.Length;
            _widthTarget = _width;
        }
    }
}

/// <summary>
/// Wrapping text engine (1:1 port of <c>TKCode.Arc.AgentPlanText</c>):
/// 240 ms OKLab color settling, 1.8 s + 0.32 rest bell-band shimmer over 12% muted base (Full motion only),
/// 3-4-5 word chunk streaming every 34 ms with 120 ms per-chunk fade + 40 ms settle, and optional bold prefix
/// for the Done summary. Zero DOM rebuilds per frame.
/// </summary>
internal sealed class AgentPlanTextEngine
{
    private sealed class StreamChunk
    {
        public int Start;
        public int Length;
        public double RevealedAt = -1.0;
    }

    private string _text = string.Empty;
    private string? _prefix;
    private float _fontSize = AgentPlanTokens.BodyFontSize;
    private float _lineHeight = AgentPlanTokens.BodyLineHeight;

    // Color tweening (OKLab)
    private Color _colorFrom;
    private Color _colorTarget;
    private Color _colorCurrent;
    private double _colorElapsed = AgentPlanMotion.TitleColorSec;
    private double _colorDuration = AgentPlanMotion.TitleColorSec;
    private bool _colorAnimating;
    private bool _colorStarted;

    // Shimmer
    private bool _isShimmering;
    private double _sweep;
    private double _rest;
    private double _settle = 1.0;
    private double _settleFrom = 1.0;
    private double _settleElapsed = AgentPlanMotion.TitleColorSec;
    private double _settleDuration = AgentPlanMotion.TitleColorSec;
    private bool _settleAnimating;

    // Streaming
    private readonly List<StreamChunk> _chunks = new();
    private readonly List<Rect> _scratchRects = new(4);
    private int _streamStart = -1;
    private int _revealed;
    private double _streamClock;
    private bool _streamFades;
    private bool _streaming;

    // Layout cache
    private TextEngine? _layoutEngine;
    private TextLayout? _layout;
    private string? _laidOutText;
    private string? _laidOutPrefix;
    private float _laidOutWidth = -1f;
    private Color _laidOutPrefixColor;
    private Color _laidOutBodyColor;
    private bool _layoutDirty = true;

    public event Action? StreamCompleted;

    public string Text => _text;
    public string? Prefix => _prefix;
    public string FullText => string.IsNullOrEmpty(_prefix) ? _text : _prefix + " " + _text;
    public bool IsShimmering => _isShimmering;
    public bool IsStreaming => _streaming;
    public double Sweep => _sweep;
    public Color CurrentColor => _colorCurrent;
    public int VisibleLength => !_streaming
        ? FullText.Length
        : _revealed == 0
            ? Math.Max(0, _streamStart)
            : _chunks[_revealed - 1].Start + _chunks[_revealed - 1].Length;

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_streaming) return true;
        if (_isShimmering && level == ArcMotionLevel.Full) return true;
        if (_colorAnimating && level != ArcMotionLevel.Off) return true;
        if (_settleAnimating && level != ArcMotionLevel.Off) return true;
        return false;
    }

    public void Configure(
        string? text,
        string? prefix,
        Color targetColor,
        bool isShimmering,
        ArcMotionLevel level,
        bool animate)
    {
        string nextText = text ?? string.Empty;
        if (!string.Equals(_text, nextText, StringComparison.Ordinal)
            || !string.Equals(_prefix, prefix, StringComparison.Ordinal))
        {
            _text = nextText;
            _prefix = prefix;
            _layoutDirty = true;
            if (_streaming)
            {
                FinishStream(raise: false);
            }
        }

        if (!_colorStarted)
        {
            _colorStarted = true;
            _colorFrom = targetColor;
            _colorTarget = targetColor;
            _colorCurrent = targetColor;
            _colorAnimating = false;
        }
        else if (_colorTarget != targetColor)
        {
            if (!animate || level == ArcMotionLevel.Off)
            {
                _colorFrom = targetColor;
                _colorTarget = targetColor;
                _colorCurrent = targetColor;
                _colorAnimating = false;
            }
            else
            {
                _colorFrom = _colorCurrent;
                _colorTarget = targetColor;
                _colorElapsed = 0.0;
                _colorDuration = level == ArcMotionLevel.Full ? AgentPlanMotion.TitleColorSec : AgentPlanMotion.ReducedSwapSec;
                _colorAnimating = true;
            }
        }

        bool effShimmer = isShimmering && level == ArcMotionLevel.Full;
        if (effShimmer != _isShimmering)
        {
            _isShimmering = effShimmer;
            if (effShimmer)
            {
                _sweep = 0.0;
                _rest = AgentPlanMotion.ShimmerInitialRestSec;
                _settle = 0.0;
                _settleAnimating = false;
            }
            else if (animate && level != ArcMotionLevel.Off && _settle < 0.999)
            {
                _settleFrom = _settle;
                _settleElapsed = 0.0;
                _settleDuration = level == ArcMotionLevel.Full ? AgentPlanMotion.TitleColorSec : AgentPlanMotion.ReducedSwapSec;
                _settleAnimating = true;
            }
            else
            {
                _settle = 1.0;
                _settleAnimating = false;
                _sweep = 0.0;
            }
        }
    }

    public void Stream(int fromIndex, ArcMotionLevel level, bool isMounted)
    {
        string full = FullText;
        _chunks.Clear();
        _streamStart = Math.Clamp(fromIndex, 0, full.Length);

        // Chunks of 3, 4, 5, 3, 4, 5... words; each chunk keeps leading whitespace.
        int sizes = 0;
        int i = _streamStart;
        while (i < full.Length)
        {
            int words = 3 + (sizes % 3);
            sizes++;
            int start = i;
            int seen = 0;
            while (i < full.Length)
            {
                while (i < full.Length && char.IsWhiteSpace(full[i])) i++;
                if (i >= full.Length || seen == words) break;
                while (i < full.Length && !char.IsWhiteSpace(full[i])) i++;
                seen++;
            }
            if (i > start)
            {
                _chunks.Add(new StreamChunk { Start = start, Length = i - start });
            }
        }

        _revealed = 0;
        _streamClock = 0.0;
        _streaming = _chunks.Count > 0;
        _streamFades = level == ArcMotionLevel.Full;

        if (!_streaming || level == ArcMotionLevel.Off || !isMounted)
        {
            FinishStream(raise: true);
            return;
        }

        RevealNext();
    }

    public void FinishStream(bool raise)
    {
        bool was = _streaming;
        int oldStart = _streamStart;
        _streaming = false;
        _chunks.Clear();
        _streamStart = -1;
        if (raise && (was || oldStart >= 0))
        {
            StreamCompleted?.Invoke();
        }
    }

    public void Snap()
    {
        _colorFrom = _colorTarget;
        _colorCurrent = _colorTarget;
        _colorAnimating = false;
        _isShimmering = false;
        _sweep = 0.0;
        _settle = 1.0;
        _settleAnimating = false;
        if (_streaming)
        {
            FinishStream(raise: true);
        }
    }

    private void RevealNext()
    {
        if (_revealed < _chunks.Count)
        {
            _chunks[_revealed].RevealedAt = _streamClock;
            _revealed++;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;

        if (_streaming)
        {
            if (level == ArcMotionLevel.Off)
            {
                FinishStream(raise: true);
                return true;
            }
            _streamClock += dt;
            while (_revealed < _chunks.Count && _streamClock >= _revealed * AgentPlanMotion.ChunkIntervalSec)
            {
                RevealNext();
            }
            changed = true;
            if (_revealed >= _chunks.Count)
            {
                double lastAt = _chunks[^1].RevealedAt;
                double settleWait = Math.Max(AgentPlanMotion.StreamSettleSec, _streamFades ? AgentPlanMotion.ChunkFadeSec : 0.0);
                if (_streamClock - lastAt >= settleWait)
                {
                    FinishStream(raise: true);
                }
            }
        }

        if (_colorAnimating)
        {
            if (level == ArcMotionLevel.Off)
            {
                _colorCurrent = _colorTarget;
                _colorAnimating = false;
            }
            else
            {
                _colorElapsed += dt;
                double t = Math.Clamp(_colorElapsed / Math.Max(0.001, _colorDuration), 0.0, 1.0);
                _colorCurrent = Oklch.MixOklab(_colorFrom, _colorTarget, AgentPlanTokens.StandardEase(t));
                if (t >= 1.0)
                {
                    _colorCurrent = _colorTarget;
                    _colorAnimating = false;
                }
            }
            changed = true;
        }

        if (_settleAnimating)
        {
            if (level == ArcMotionLevel.Off)
            {
                _settle = 1.0;
                _settleAnimating = false;
            }
            else
            {
                _settleElapsed += dt;
                double t = Math.Clamp(_settleElapsed / Math.Max(0.001, _settleDuration), 0.0, 1.0);
                _settle = _settleFrom + (1.0 - _settleFrom) * AgentPlanTokens.StandardEase(t);
                if (t >= 1.0)
                {
                    _settle = 1.0;
                    _settleAnimating = false;
                }
            }
            changed = true;
        }

        if (_isShimmering && level == ArcMotionLevel.Full)
        {
            double stepDt = dt;
            if (_rest > 0.0)
            {
                _rest -= stepDt;
                if (_rest > 0.0)
                {
                    return changed;
                }
                stepDt = -_rest;
                _rest = 0.0;
                if (_sweep >= 1.0)
                {
                    _sweep = 0.0;
                }
            }
            _sweep = Math.Min(1.0, _sweep + stepDt / AgentPlanMotion.ShimmerSweepSec);
            if (_sweep >= 1.0)
            {
                _rest = AgentPlanMotion.ShimmerSweepSec * AgentPlanMotion.ShimmerRestShare;
            }
            changed = true;
        }

        return changed;
    }

    public Size Measure(TextEngine engine, float availableWidth, Color prefixColor)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 16f ? availableWidth : 440f;
        var layout = EnsureLayout(engine, w, prefixColor, _colorCurrent);
        return new Size(w, MathF.Max(_lineHeight, layout.Height));
    }

    public void Paint(
        DrawingContext dc,
        TextEngine engine,
        Size size,
        Color prefixColor,
        Color mutedColor,
        ArcMotionLevel level)
    {
        if (size.Width <= 1f || size.Height <= 1f) return;
        string full = FullText;
        if (string.IsNullOrEmpty(full)) return;

        var layout = EnsureLayout(engine, size.Width, prefixColor, _colorCurrent);

        if (_streaming)
        {
            PaintStreamed(dc, layout, full);
            return;
        }

        double settle = Math.Clamp(_settle, 0.0, 1.0);
        if (settle >= 0.999)
        {
            if (string.IsNullOrEmpty(_prefix))
            {
                layout.Paint(dc, default, new Paint(_colorCurrent));
            }
            else
            {
                layout.Paint(dc, default);
            }
            return;
        }

        Color baseColor = Oklch.MixOklab(mutedColor, _colorCurrent, AgentPlanMotion.ShimmerBaseMix);
        layout.Paint(dc, default, new Paint(baseColor));

        if (settle > 0.001)
        {
            Color overlay = ArcSpecialAiParts.WithAlpha(_colorCurrent, _colorCurrent.A * (float)settle);
            layout.Paint(dc, default, new Paint(overlay));
        }

        if (_isShimmering && level == ArcMotionLevel.Full && _sweep > 0.0 && _sweep < 1.0)
        {
            PaintShimmerBand(dc, layout, (float)(1.0 - settle));
        }
    }

    private void PaintShimmerBand(DrawingContext dc, TextLayout layout, float strength)
    {
        int lineCount = layout.LineCount;
        if (lineCount <= 0 || strength <= 0.01f) return;

        float total = 0f;
        for (int i = 0; i < lineCount; i++)
        {
            total += layout.GetLine(i).Width;
        }
        if (total <= 1f) return;

        float bandHalf = AgentPlanMotion.ShimmerBandEm * _fontSize;
        float center = (float)_sweep * total + (2f * (float)_sweep - 1f) * bandHalf;
        float before = 0f;
        Color peak = ArcSpecialAiParts.WithAlpha(_colorCurrent, _colorCurrent.A * strength);
        Color mid = ArcSpecialAiParts.WithAlpha(_colorCurrent, _colorCurrent.A * strength * 0.90f);
        Color soft = ArcSpecialAiParts.WithAlpha(_colorCurrent, _colorCurrent.A * strength * 0.50f);
        Color zero = ArcSpecialAiParts.WithAlpha(_colorCurrent, 0f);

        Span<GradientStop> stops =
        [
            new GradientStop(0.00f, zero),
            new GradientStop(0.25f, soft),
            new GradientStop(0.40f, mid),
            new GradientStop(0.50f, peak),
            new GradientStop(0.60f, mid),
            new GradientStop(0.75f, soft),
            new GradientStop(1.00f, zero),
        ];

        for (int i = 0; i < lineCount; i++)
        {
            var line = layout.GetLine(i);
            float local = center - before;
            if (local + bandHalf > 0f && local - bandHalf < line.Width)
            {
                float bandLeft = line.Left + local - bandHalf;
                float bandRight = line.Left + local + bandHalf;
                var clip = new Rect(line.Left, line.Top, MathF.Max(0f, line.Width), line.Height);
                if (clip.Width > 0.5f && clip.Height > 0.5f)
                {
                    var brush = new LinearGradientBrush(new Point(bandLeft, 0f), new Point(bandRight, 0f), stops);
                    dc.Save();
                    dc.ClipRect(clip);
                    layout.Paint(dc, default, new Paint(brush));
                    dc.Restore();
                }
            }
            before += line.Width;
        }
    }

    private void PaintStreamed(DrawingContext dc, TextLayout layout, string full)
    {
        // Solid prefix / pre-stream portion
        if (_streamStart > 0)
        {
            _scratchRects.Clear();
            layout.GetSelectionRects(new TextRange(0, Math.Min(_streamStart, full.Length)), _scratchRects);
            for (int r = 0; r < _scratchRects.Count; r++)
            {
                dc.Save();
                dc.ClipRect(_scratchRects[r]);
                if (string.IsNullOrEmpty(_prefix))
                {
                    layout.Paint(dc, default, new Paint(_colorCurrent));
                }
                else
                {
                    layout.Paint(dc, default);
                }
                dc.Restore();
            }
        }

        // Revealed chunks (each fading in over 120 ms at Full motion)
        for (int c = 0; c < _revealed; c++)
        {
            var chunk = _chunks[c];
            float alpha = 1f;
            if (_streamFades)
            {
                double age = _streamClock - chunk.RevealedAt;
                alpha = (float)AgentPlanTokens.EnterEase(Math.Clamp(age / AgentPlanMotion.ChunkFadeSec, 0.0, 1.0));
            }
            if (alpha <= 0.01f) continue;

            int end = Math.Min(chunk.Start + chunk.Length, full.Length);
            if (end <= chunk.Start) continue;

            _scratchRects.Clear();
            layout.GetSelectionRects(new TextRange(chunk.Start, end), _scratchRects);
            Color chunkColor = ArcSpecialAiParts.WithAlpha(_colorCurrent, _colorCurrent.A * alpha);
            for (int r = 0; r < _scratchRects.Count; r++)
            {
                dc.Save();
                dc.ClipRect(_scratchRects[r]);
                layout.Paint(dc, default, new Paint(chunkColor));
                dc.Restore();
            }
        }
    }

    private TextLayout EnsureLayout(TextEngine engine, float maxWidth, Color prefixColor, Color bodyColor)
    {
        float qw = MathF.Floor(MathF.Max(16f, maxWidth));
        bool prefixColorChanged = !string.IsNullOrEmpty(_prefix) && (_laidOutPrefixColor != prefixColor || _laidOutBodyColor != bodyColor);
        if (!_layoutDirty
            && !prefixColorChanged
            && _layout is not null
            && ReferenceEquals(_layoutEngine, engine)
            && string.Equals(_laidOutText, _text, StringComparison.Ordinal)
            && string.Equals(_laidOutPrefix, _prefix, StringComparison.Ordinal)
            && MathF.Abs(_laidOutWidth - qw) <= 0.75f)
        {
            return _layout;
        }

        var baseStyle = new TextStyle
        {
            FontFamilies = AgentPlanTokens.UiFonts,
            FontSize = _fontSize,
            FontWeight = FontWeight.Normal,
            Color = bodyColor,
            LetterSpacing = AgentPlanTokens.LetterSpacingTight,
            LineHeight = new LineHeight(new PixelLineHeight(_lineHeight)),
        };
        var para = new ParagraphStyle
        {
            TextStyle = baseStyle,
            MaxLines = 0,
        };

        if (string.IsNullOrEmpty(_prefix))
        {
            _layout = engine.CreateLayout(_text, para, qw);
        }
        else
        {
            var pb = engine.CreateParagraphBuilder(para);
            var prefixStyle = new TextStyle
            {
                FontFamilies = AgentPlanTokens.UiFonts,
                FontSize = _fontSize,
                FontWeight = FontWeight.Medium,
                Color = prefixColor,
                LetterSpacing = AgentPlanTokens.LetterSpacingTight,
                LineHeight = new LineHeight(new PixelLineHeight(_lineHeight)),
            };
            pb.PushStyle(prefixStyle);
            pb.AddText(_prefix);
            pb.Pop();
            if (!string.IsNullOrEmpty(_text))
            {
                pb.AddText(" ");
                pb.AddText(_text);
            }
            var built = pb.Build();
            built.Layout(qw);
            _layout = built;
        }

        _layoutEngine = engine;
        _laidOutText = _text;
        _laidOutPrefix = _prefix;
        _laidOutWidth = qw;
        _laidOutPrefixColor = prefixColor;
        _laidOutBodyColor = bodyColor;
        _layoutDirty = false;
        return _layout;
    }
}

/// <summary>
/// Retained header engine (1:1 port of <c>TKCode.Arc.AgentPlan</c> header + <c>AgentPlanProgress</c>):
/// model mark, "Plan · N steps" rolling count, crossfading right meta (model name in Draft vs "M of N" rolling position
/// while running), goal line, and 2 px bottom Accent progress hairline springing on <see cref="AgentPlanMotion.Layout"/>.
/// Zero DOM rebuilds per frame.
/// </summary>
internal sealed class AgentPlanHeaderEngine
{
    private readonly AgentPlanCountEngine _headingCount = new();
    private readonly AgentPlanCountEngine _posCount0 = new();
    private readonly AgentPlanCountEngine _posCount1 = new();
    private AgentPlanSpringScalar _progressFraction;

    private AgentPlanCachedText _headingLayout;
    private AgentPlanCachedText _beforeLayout;
    private AgentPlanCachedText _afterLayout;
    private AgentPlanCachedText _modelLayout;
    private AgentPlanCachedText _goalLayout;
    private readonly AgentPlanCachedText[] _posWordLayouts = new AgentPlanCachedText[3];

    private AgentPlanModel? _model;
    private string _heading = "Plan";
    private string _headingBefore = " · ";
    private string _headingAfter = " steps";
    private bool _headingHasNumber = true;
    private string? _goal;
    private bool _isDraft = true;
    private bool _isNarrow;

    // Position words
    private string[] _posWords = ["", " of ", ""];
    private bool _posFirstFirst = true;
    private bool _posHasNumbers = true;

    // Meta swap (Draft model name <-> Running position)
    private bool _metaShowingPosition;
    private double _metaSwapElapsed = AgentPlanMotion.SwapEnterSec;
    private double _metaSwapDuration = AgentPlanMotion.SwapEnterSec;
    private bool _metaSwapping;
    private bool _metaFull = true;

    // Progress hairline presence fade
    private double _progressPresence;
    private double _progressPresenceTarget;
    private double _progressPresenceFrom;
    private double _progressFadeElapsed = AgentPlanMotion.ProgressFadeSec;
    private bool _progressFading;

    public AgentPlanCountEngine HeadingCount => _headingCount;
    public AgentPlanCountEngine PositionCount0 => _posCount0;
    public AgentPlanCountEngine PositionCount1 => _posCount1;
    public double DrawnProgressFraction => _progressFraction.Value;
    public double DrawnProgressOpacity => _progressPresence;

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_headingCount.IsAnimating || _posCount0.IsAnimating || _posCount1.IsAnimating) return true;
        if (_progressFraction.IsAnimating) return true;
        if (_metaSwapping && level != ArcMotionLevel.Off) return true;
        if (_progressFading && level != ArcMotionLevel.Off) return true;
        return false;
    }

    public void Sync(
        AgentPlanModel? model,
        string? goal,
        AgentPlanStatus status,
        IReadOnlyList<AgentPlanStep> steps,
        AgentPlanLabels labels,
        bool isNarrow,
        ArcMotionLevel level,
        bool animate)
    {
        _model = model;
        _goal = goal;
        _isNarrow = isNarrow;
        bool draft = status == AgentPlanStatus.Draft;
        _isDraft = draft;
        int count = steps.Count;

        _heading = labels.Heading;
        var (before, number, after) = AgentPlanFormat.SplitOne(labels.StepCount(count), count);
        _headingBefore = labels.HeadingSeparator + before;
        _headingAfter = after;
        _headingHasNumber = number >= 0;
        _headingCount.SetValue(Math.Max(0, count), level, animate);

        int position = AgentPlanFormat.Position(steps);
        var splitTwo = AgentPlanFormat.SplitTwo(labels.Position);
        if (splitTwo is { } parts)
        {
            _posWords = parts.Words;
            _posFirstFirst = parts.FirstComesFirst;
            _posHasNumbers = true;
            _posCount0.SetValue(_posFirstFirst ? position : count, level, animate);
            _posCount1.SetValue(_posFirstFirst ? count : position, level, animate);
        }
        else
        {
            _posWords = [labels.Position(position, count), string.Empty, string.Empty];
            _posHasNumbers = false;
        }

        // Meta swap between model name (Draft) and position (!Draft)
        bool showPos = !draft;
        if (showPos != _metaShowingPosition)
        {
            _metaShowingPosition = showPos;
            if (animate && level != ArcMotionLevel.Off)
            {
                _metaFull = level == ArcMotionLevel.Full;
                _metaSwapDuration = _metaFull ? AgentPlanMotion.SwapEnterSec : AgentPlanMotion.ReducedSwapSec;
                _metaSwapElapsed = 0.0;
                _metaSwapping = true;
            }
            else
            {
                _metaSwapping = false;
                _metaSwapElapsed = _metaSwapDuration;
            }
        }

        // Progress hairline fraction (Layout spring) + presence (100 ms fade)
        double frac = AgentPlanFormat.Progress(steps);
        _progressFraction.AnimateTo(frac, AgentPlanMotion.Layout, animate && level == ArcMotionLevel.Full, restDelta: 0.0005);

        double targetPresence = draft ? 0.0 : 1.0;
        if (Math.Abs(_progressPresenceTarget - targetPresence) > 0.001)
        {
            _progressPresenceTarget = targetPresence;
            if (animate && level != ArcMotionLevel.Off)
            {
                _progressPresenceFrom = _progressPresence;
                _progressFadeElapsed = 0.0;
                _progressFading = true;
            }
            else
            {
                _progressPresence = targetPresence;
                _progressFading = false;
            }
        }
    }

    public void Snap()
    {
        _headingCount.Snap();
        _posCount0.Snap();
        _posCount1.Snap();
        _progressFraction.Jump(_progressFraction.Target);
        _metaSwapping = false;
        _progressPresence = _progressPresenceTarget;
        _progressFading = false;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;
        changed |= _headingCount.Step(dt, level);
        changed |= _posCount0.Step(dt, level);
        changed |= _posCount1.Step(dt, level);

        if (_progressFraction.IsAnimating)
        {
            if (level != ArcMotionLevel.Full)
            {
                _progressFraction.Jump(_progressFraction.Target);
                changed = true;
            }
            else
            {
                changed |= _progressFraction.Step(dt, restDelta: 0.0005, restVelocity: 0.005);
            }
        }

        if (_metaSwapping)
        {
            if (level == ArcMotionLevel.Off)
            {
                _metaSwapping = false;
                changed = true;
            }
            else
            {
                _metaSwapElapsed += dt;
                if (_metaSwapElapsed >= _metaSwapDuration)
                {
                    _metaSwapElapsed = _metaSwapDuration;
                    _metaSwapping = false;
                }
                changed = true;
            }
        }

        if (_progressFading)
        {
            if (level == ArcMotionLevel.Off)
            {
                _progressPresence = _progressPresenceTarget;
                _progressFading = false;
                changed = true;
            }
            else
            {
                _progressFadeElapsed += dt;
                double t = Math.Clamp(_progressFadeElapsed / AgentPlanMotion.ProgressFadeSec, 0.0, 1.0);
                _progressPresence = _progressPresenceFrom + (_progressPresenceTarget - _progressPresenceFrom) * AgentPlanTokens.EnterEase(t);
                if (t >= 1.0)
                {
                    _progressPresence = _progressPresenceTarget;
                    _progressFading = false;
                }
                changed = true;
            }
        }

        return changed;
    }

    public Size Measure(float availableWidth)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 16f ? availableWidth : AgentPlanTokens.CardMaxWidth;
        float h = AgentPlanTokens.HeaderPadTop + AgentPlanTokens.HeaderRowHeight + AgentPlanTokens.HeaderPadBottom;
        if (!string.IsNullOrEmpty(_goal))
        {
            h += AgentPlanTokens.GoalMarginTop + AgentPlanTokens.BodyLineHeight;
        }
        return new Size(w, h);
    }

    public void Paint(
        DrawingContext dc,
        TextEngine engine,
        Size size,
        ArcDesignTokens tokens,
        AgentPlanIconCache icons)
    {
        if (size.Width <= 1f || size.Height <= 1f) return;

        float padX = _isNarrow ? AgentPlanTokens.NarrowHeaderPadX : AgentPlanTokens.HeaderPadX;
        float topY = AgentPlanTokens.HeaderPadTop;
        float contentW = MathF.Max(32f, size.Width - padX * 2f);

        // 1. Model mark in 20×20 lead slot
        if (_model is not null)
        {
            var markDoc = _model.Mark ?? ArcIcons.Sparkles;
            Color markColor = _model.MarkColor ?? tokens.Foreground;
            icons.Draw(dc, markDoc, new Rect(padX + 2f, topY + 2f, 16f, 16f), markColor);
        }

        // 2. Right meta (model name in Draft <-> rolling position while running)
        float rightEdge = padX + contentW;
        float metaWidth = PaintMeta(dc, engine, rightEdge, topY, contentW * 0.42f, tokens);

        // 3. Heading + rolling step count ("Plan · 6 steps")
        float headX = padX + AgentPlanTokens.LeadWidth + AgentPlanTokens.HeaderGap;
        float headMaxW = MathF.Max(24f, contentW - AgentPlanTokens.LeadWidth - AgentPlanTokens.HeaderGap - metaWidth - AgentPlanTokens.HeaderGap);
        dc.Save();
        dc.ClipRect(new Rect(headX, topY - 4f, headMaxW, AgentPlanTokens.HeaderRowHeight + 8f));
        float cx = headX;
        var hLayout = _headingLayout.Get(engine, _heading, AgentPlanTokens.HeadingFontSize, AgentPlanTokens.HeadingLineHeight, FontWeight.Medium, headMaxW, displayFont: true);
        float headTextY = topY + (AgentPlanTokens.HeaderRowHeight - hLayout.Height) * 0.5f;
        hLayout.Paint(dc, new Point(cx, headTextY), new Paint(tokens.Foreground));
        cx += hLayout.Width;

        if (!string.IsNullOrEmpty(_headingBefore))
        {
            var bLayout = _beforeLayout.Get(engine, PreserveEdgeSpaces(_headingBefore), AgentPlanTokens.HeadingFontSize, AgentPlanTokens.HeadingLineHeight, FontWeight.Normal, headMaxW, displayFont: true);
            bLayout.Paint(dc, new Point(cx, topY + (AgentPlanTokens.HeaderRowHeight - bLayout.Height) * 0.5f), new Paint(tokens.TextSecondary));
            cx += bLayout.Width;
        }

        if (_headingHasNumber)
        {
            float countW = _headingCount.MeasureWidth(engine, AgentPlanTokens.HeadingFontSize, AgentPlanTokens.HeadingLineHeight, FontWeight.Normal, displayFont: true);
            _headingCount.Paint(dc, engine, cx, topY + (AgentPlanTokens.HeaderRowHeight - AgentPlanTokens.HeadingLineHeight) * 0.5f, AgentPlanTokens.HeadingFontSize, AgentPlanTokens.HeadingLineHeight, FontWeight.Normal, displayFont: true, tokens.TextSecondary);
            cx += countW;
        }

        if (!string.IsNullOrEmpty(_headingAfter))
        {
            var aLayout = _afterLayout.Get(engine, PreserveEdgeSpaces(_headingAfter), AgentPlanTokens.HeadingFontSize, AgentPlanTokens.HeadingLineHeight, FontWeight.Normal, headMaxW, displayFont: true);
            aLayout.Paint(dc, new Point(cx, topY + (AgentPlanTokens.HeaderRowHeight - aLayout.Height) * 0.5f), new Paint(tokens.TextSecondary));
        }
        dc.Restore();

        // 4. Goal line aligned with heading
        if (!string.IsNullOrEmpty(_goal))
        {
            float goalX = padX + AgentPlanTokens.GoalInsetLeft;
            float goalY = topY + AgentPlanTokens.HeaderRowHeight + AgentPlanTokens.GoalMarginTop;
            float goalMaxW = MathF.Max(24f, size.Width - padX - goalX);
            var gLayout = _goalLayout.Get(engine, _goal, AgentPlanTokens.MetaFontSize, AgentPlanTokens.BodyLineHeight, FontWeight.Normal, goalMaxW, singleLine: true);
            gLayout.Paint(dc, new Point(goalX, goalY + (AgentPlanTokens.BodyLineHeight - gLayout.Height) * 0.5f), new Paint(tokens.TextSecondary));
        }

        // 5. Bottom 1px header divider rule
        dc.FillRect(new Rect(0f, size.Height - 1f, size.Width, 1f), tokens.Border);

        // 6. 2px bottom Accent progress hairline
        float progAlpha = (float)Math.Clamp(_progressPresence, 0.0, 1.0);
        float progFrac = (float)Math.Clamp(_progressFraction.Value, 0.0, 1.0);
        if (progAlpha > 0.005f && progFrac > 0.0005f)
        {
            Color fill = ArcSpecialAiParts.WithAlpha(tokens.Accent, tokens.Accent.A * progAlpha);
            dc.FillRect(new Rect(0f, size.Height - AgentPlanTokens.ProgressHeight, size.Width * progFrac, AgentPlanTokens.ProgressHeight), fill);
        }
    }

    private float PaintMeta(DrawingContext dc, TextEngine engine, float rightEdge, float topY, float maxW, ArcDesignTokens tokens)
    {
        float modelW = MeasureModelName(engine, maxW);
        float posW = MeasurePosition(engine);

        if (_metaSwapping)
        {
            double p = Math.Clamp(_metaSwapElapsed / Math.Max(0.001, _metaSwapDuration), 0.0, 1.0);
            double exitT = _metaFull
                ? Math.Clamp(p * AgentPlanMotion.SwapEnterSec / AgentPlanMotion.SwapExitSec, 0.0, 1.0)
                : p;
            float exitAlpha = (float)(1.0 - exitT);
            double enterAlpha = _metaFull
                ? AgentPlanTokens.EnterEase(Math.Clamp(p * AgentPlanMotion.SwapEnterSec / AgentPlanMotion.SwapFadeInSec, 0.0, 1.0))
                : p;
            float rise = _metaFull
                ? AgentPlanMotion.SwapRisePx * (float)(1.0 - AgentPlanTokens.EnterEase(p))
                : 0f;

            if (exitAlpha > 0.01f)
            {
                if (_metaShowingPosition) PaintModelName(dc, engine, rightEdge, topY, maxW, ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * exitAlpha));
                else PaintPosition(dc, engine, rightEdge, topY, ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * exitAlpha));
            }
            if (enterAlpha > 0.01)
            {
                Color ink = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * (float)enterAlpha);
                if (_metaShowingPosition) PaintPosition(dc, engine, rightEdge, topY + rise, ink);
                else PaintModelName(dc, engine, rightEdge, topY + rise, maxW, ink);
            }
            return MathF.Max(modelW, posW);
        }

        if (_metaShowingPosition)
        {
            PaintPosition(dc, engine, rightEdge, topY, tokens.TextMuted);
            return posW;
        }
        PaintModelName(dc, engine, rightEdge, topY, maxW, tokens.TextMuted);
        return modelW;
    }

    private float MeasureModelName(TextEngine engine, float maxW)
    {
        string? name = _model?.Name;
        if (string.IsNullOrEmpty(name)) return 0f;
        return _modelLayout.Get(engine, name, AgentPlanTokens.MetaFontSize, AgentPlanTokens.MetaLineHeight, FontWeight.Normal, maxW).Width;
    }

    private void PaintModelName(DrawingContext dc, TextEngine engine, float rightEdge, float topY, float maxW, Color color)
    {
        string? name = _model?.Name;
        if (string.IsNullOrEmpty(name) || color.A <= 0.002f) return;
        var layout = _modelLayout.Get(engine, name, AgentPlanTokens.MetaFontSize, AgentPlanTokens.MetaLineHeight, FontWeight.Normal, maxW);
        layout.Paint(dc, new Point(rightEdge - layout.Width, topY + (AgentPlanTokens.HeaderRowHeight - layout.Height) * 0.5f), new Paint(color));
    }

    private float MeasurePosition(TextEngine engine)
    {
        float w = 0f;
        if (!string.IsNullOrEmpty(_posWords[0]))
            w += _posWordLayouts[0].Get(engine, _posWords[0], AgentPlanTokens.MetaFontSize, AgentPlanTokens.MetaLineHeight, FontWeight.Normal, 160f).Width;
        if (_posHasNumbers)
        {
            w += _posCount0.MeasureWidth(engine, AgentPlanTokens.MetaFontSize, AgentPlanTokens.MetaLineHeight, FontWeight.Normal, displayFont: false);
            if (!string.IsNullOrEmpty(_posWords[1]))
                w += _posWordLayouts[1].Get(engine, PreserveEdgeSpaces(_posWords[1]), AgentPlanTokens.MetaFontSize, AgentPlanTokens.MetaLineHeight, FontWeight.Normal, 160f).Width;
            w += _posCount1.MeasureWidth(engine, AgentPlanTokens.MetaFontSize, AgentPlanTokens.MetaLineHeight, FontWeight.Normal, displayFont: false);
            if (!string.IsNullOrEmpty(_posWords[2]))
                w += _posWordLayouts[2].Get(engine, PreserveEdgeSpaces(_posWords[2]), AgentPlanTokens.MetaFontSize, AgentPlanTokens.MetaLineHeight, FontWeight.Normal, 160f).Width;
        }
        return w;
    }

    private void PaintPosition(DrawingContext dc, TextEngine engine, float rightEdge, float topY, Color color)
    {
        if (color.A <= 0.002f) return;
        float totalW = MeasurePosition(engine);
        float x = rightEdge - totalW;
        var paint = new Paint(color);

        if (!string.IsNullOrEmpty(_posWords[0]))
        {
            var l0 = _posWordLayouts[0].Get(engine, PreserveEdgeSpaces(_posWords[0]), AgentPlanTokens.MetaFontSize, AgentPlanTokens.MetaLineHeight, FontWeight.Normal, 160f);
            l0.Paint(dc, new Point(x, topY + (AgentPlanTokens.HeaderRowHeight - l0.Height) * 0.5f), paint);
            x += l0.Width;
        }
        if (!_posHasNumbers) return;

        float w0 = _posCount0.MeasureWidth(engine, AgentPlanTokens.MetaFontSize, AgentPlanTokens.MetaLineHeight, FontWeight.Normal, displayFont: false);
        _posCount0.Paint(dc, engine, x, topY, AgentPlanTokens.MetaFontSize, AgentPlanTokens.MetaLineHeight, FontWeight.Normal, displayFont: false, color);
        x += w0;

        if (!string.IsNullOrEmpty(_posWords[1]))
        {
            var l1 = _posWordLayouts[1].Get(engine, PreserveEdgeSpaces(_posWords[1]), AgentPlanTokens.MetaFontSize, AgentPlanTokens.MetaLineHeight, FontWeight.Normal, 160f);
            l1.Paint(dc, new Point(x, topY + (AgentPlanTokens.HeaderRowHeight - l1.Height) * 0.5f), paint);
            x += l1.Width;
        }

        float w1 = _posCount1.MeasureWidth(engine, AgentPlanTokens.MetaFontSize, AgentPlanTokens.MetaLineHeight, FontWeight.Normal, displayFont: false);
        _posCount1.Paint(dc, engine, x, topY, AgentPlanTokens.MetaFontSize, AgentPlanTokens.MetaLineHeight, FontWeight.Normal, displayFont: false, color);
        x += w1;

        if (!string.IsNullOrEmpty(_posWords[2]))
        {
            var l2 = _posWordLayouts[2].Get(engine, PreserveEdgeSpaces(_posWords[2]), AgentPlanTokens.MetaFontSize, AgentPlanTokens.MetaLineHeight, FontWeight.Normal, 160f);
            l2.Paint(dc, new Point(x, topY + (AgentPlanTokens.HeaderRowHeight - l2.Height) * 0.5f), paint);
        }
    }

    private static string PreserveEdgeSpaces(string text)
    {
        if (string.IsNullOrEmpty(text)) return text;
        if (text[0] != ' ' && text[^1] != ' ') return text;
        return text.Replace(' ', '\u00A0');
    }
}

/// <summary>
/// Spring-animated collapsible activity lines surface (1:1 port of <c>AgentPlanCollapse</c> + <c>AgentPlanActivityLine</c>):
/// each new activity line springs from 0 to 20 px on <see cref="AgentPlanMotion.Layout"/> while fading in over 100 ms;
/// when the step completes or skips, the entire block fades out in 60 ms and springs cleanly to 0 px height.
/// Zero DOM rebuilds per frame.
/// </summary>
internal sealed class AgentPlanActivitiesEngine
{
    private sealed class LineItem
    {
        public string Text = string.Empty;
        public SvgDocument Icon = AgentPlanActivityIcons.Fallback;
        public AgentPlanSpringScalar Height;
        public double FadeElapsed = AgentPlanMotion.LineEnterSec;
        public bool Fading;
        public AgentPlanCachedText Layout;
    }

    private readonly List<LineItem> _lines = new();
    private AgentPlanSpringScalar _blockHeight;
    private double _blockFade;
    private double _blockFadeFrom;
    private double _blockFadeTarget;
    private double _blockFadeElapsed = AgentPlanMotion.RowEnterSec;
    private double _blockFadeDuration = AgentPlanMotion.RowEnterSec;
    private bool _blockFading;
    private bool _isOpen;
    private double _lastMeasuredHeight = double.NaN;

    public bool IsOpen => _isOpen;
    public int LineCount => _lines.Count;
    public double CurrentHeight => Math.Max(0.0, _blockHeight.Value);

    public bool IsAnimating
    {
        get
        {
            if (_blockHeight.IsAnimating || _blockFading) return true;
            for (int i = 0; i < _lines.Count; i++)
            {
                if (_lines[i].Height.IsAnimating || _lines[i].Fading) return true;
            }
            return false;
        }
    }

    public bool Sync(IReadOnlyList<string>? activities, bool open, ArcMotionLevel level, bool animate)
    {
        bool changed = false;
        int targetCount = activities?.Count ?? 0;

        // Keep existing matching prefix so lines animate smoothly when appended
        int prefix = 0;
        while (prefix < _lines.Count && prefix < targetCount
               && string.Equals(_lines[prefix].Text, activities![prefix], StringComparison.Ordinal))
        {
            prefix++;
        }

        if (prefix < _lines.Count)
        {
            if (targetCount == 0 && _isOpen && !open && animate && level != ArcMotionLevel.Off)
            {
                // Keep lines visible while folding closed; cleared once height hits 0
            }
            else
            {
                _lines.RemoveRange(prefix, _lines.Count - prefix);
                changed = true;
            }
        }

        bool growLines = animate && _isOpen && open && level != ArcMotionLevel.Off;
        for (int i = prefix; i < targetCount; i++)
        {
            string lineText = activities![i];
            var item = new LineItem
            {
                Text = lineText,
                Icon = AgentPlanActivityIcons.Get(lineText),
            };
            if (growLines)
            {
                item.Height.Jump(level == ArcMotionLevel.Full ? 0.0 : AgentPlanTokens.ActivityLineTotalHeight);
                item.Height.AnimateTo(AgentPlanTokens.ActivityLineTotalHeight, AgentPlanMotion.Layout, level == ArcMotionLevel.Full);
                item.FadeElapsed = 0.0;
                item.Fading = true;
            }
            else
            {
                item.Height.Jump(AgentPlanTokens.ActivityLineTotalHeight);
                item.FadeElapsed = AgentPlanMotion.LineEnterSec;
                item.Fading = false;
            }
            _lines.Add(item);
            changed = true;
        }

        if (open != _isOpen)
        {
            _isOpen = open;
            double fadeTarget = open ? 1.0 : 0.0;
            if (animate && level != ArcMotionLevel.Off)
            {
                _blockFadeFrom = _blockFade;
                _blockFadeTarget = fadeTarget;
                _blockFadeElapsed = 0.0;
                _blockFadeDuration = open ? AgentPlanMotion.RowEnterSec : AgentPlanMotion.BlockExitSec;
                _blockFading = true;
            }
            else
            {
                _blockFade = fadeTarget;
                _blockFadeTarget = fadeTarget;
                _blockFading = false;
            }
            changed = true;
        }

        double contentH = ComputeInnerHeight();
        double targetH = _isOpen ? contentH : 0.0;
        _blockHeight.AnimateTo(targetH, AgentPlanMotion.Layout, animate && level == ArcMotionLevel.Full, restDelta: 0.25);

        if (!_isOpen && !_blockHeight.IsAnimating && _blockHeight.Value < 0.25 && targetCount == 0 && _lines.Count > 0)
        {
            _lines.Clear();
        }
        return changed;
    }

    public void Snap()
    {
        for (int i = 0; i < _lines.Count; i++)
        {
            _lines[i].Height.Jump(AgentPlanTokens.ActivityLineTotalHeight);
            _lines[i].Fading = false;
            _lines[i].FadeElapsed = AgentPlanMotion.LineEnterSec;
        }
        _blockFade = _isOpen ? 1.0 : 0.0;
        _blockFadeTarget = _blockFade;
        _blockFading = false;
        _blockHeight.Jump(_isOpen ? ComputeInnerHeight() : 0.0);
    }

    public bool Step(double dt, ArcMotionLevel level, out bool heightChanged)
    {
        heightChanged = false;
        bool changed = false;

        if (level == ArcMotionLevel.Off)
        {
            if (IsAnimating)
            {
                Snap();
                heightChanged = true;
                return true;
            }
            return false;
        }

        for (int i = 0; i < _lines.Count; i++)
        {
            var line = _lines[i];
            if (line.Height.IsAnimating)
            {
                if (level != ArcMotionLevel.Full) line.Height.Jump(line.Height.Target);
                else line.Height.Step(dt, restDelta: 0.25, restVelocity: 0.5);
                changed = true;
            }
            if (line.Fading)
            {
                line.FadeElapsed += dt;
                if (line.FadeElapsed >= AgentPlanMotion.LineEnterSec)
                {
                    line.FadeElapsed = AgentPlanMotion.LineEnterSec;
                    line.Fading = false;
                }
                changed = true;
            }
        }

        if (_isOpen)
        {
            double innerH = ComputeInnerHeight();
            if (Math.Abs(_blockHeight.Target - innerH) > 0.25)
            {
                _blockHeight.AnimateTo(innerH, AgentPlanMotion.Layout, level == ArcMotionLevel.Full, restDelta: 0.25);
            }
        }

        if (_blockHeight.IsAnimating)
        {
            if (level != ArcMotionLevel.Full) _blockHeight.Jump(_blockHeight.Target);
            else _blockHeight.Step(dt, restDelta: 0.25, restVelocity: 0.5);
            changed = true;
        }

        if (_blockFading)
        {
            _blockFadeElapsed += dt;
            double t = Math.Clamp(_blockFadeElapsed / Math.Max(0.001, _blockFadeDuration), 0.0, 1.0);
            _blockFade = _blockFadeFrom + (_blockFadeTarget - _blockFadeFrom) * AgentPlanTokens.EnterEase(t);
            if (t >= 1.0)
            {
                _blockFade = _blockFadeTarget;
                _blockFading = false;
            }
            changed = true;
        }

        double snapped = Math.Round(Math.Max(0.0, _blockHeight.Value) * 2.0) / 2.0;
        if (double.IsNaN(_lastMeasuredHeight) || Math.Abs(snapped - _lastMeasuredHeight) >= 0.49)
        {
            _lastMeasuredHeight = snapped;
            heightChanged = true;
        }

        return changed;
    }

    private double ComputeInnerHeight()
    {
        double h = 0.0;
        for (int i = 0; i < _lines.Count; i++)
        {
            h += Math.Max(0.0, _lines[i].Height.Value);
        }
        return h;
    }

    public Size Measure(float availableWidth)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 16f ? availableWidth : 440f;
        float h = (float)Math.Max(0.0, _blockHeight.Value);
        return new Size(w, h);
    }

    public void Paint(
        DrawingContext dc,
        TextEngine engine,
        Size size,
        ArcDesignTokens tokens,
        AgentPlanIconCache icons)
    {
        float blockAlpha = (float)Math.Clamp(_blockFade, 0.0, 1.0);
        if (size.Width <= 1f || size.Height <= 0.5f || blockAlpha <= 0.01f || _lines.Count == 0)
        {
            return;
        }

        float y = 0f;
        float textX = AgentPlanTokens.ActivityIconSize + AgentPlanTokens.ActivityIconGap;
        float textMaxW = MathF.Max(16f, size.Width - textX);

        for (int i = 0; i < _lines.Count; i++)
        {
            var line = _lines[i];
            float lineH = (float)Math.Max(0.0, line.Height.Value);
            if (lineH <= 0.25f) continue;

            float lineAlpha = line.Fading
                ? (float)AgentPlanTokens.EnterEase(Math.Clamp(line.FadeElapsed / AgentPlanMotion.LineEnterSec, 0.0, 1.0))
                : 1f;
            float effAlpha = blockAlpha * lineAlpha;
            if (effAlpha > 0.01f)
            {
                float rowY = y + AgentPlanTokens.ActivityLineGapTop;
                float iconY = rowY + (AgentPlanTokens.ActivityLineRowHeight - AgentPlanTokens.ActivityIconSize) * 0.5f;
                icons.Draw(dc, line.Icon, new Rect(0f, iconY, AgentPlanTokens.ActivityIconSize, AgentPlanTokens.ActivityIconSize),
                    ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * effAlpha));

                var layout = line.Layout.Get(engine, line.Text, AgentPlanTokens.SubFontSize, AgentPlanTokens.SubLineHeight, FontWeight.Normal, textMaxW);
                Color ink = ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * effAlpha);
                layout.Paint(dc, new Point(textX, rowY + (AgentPlanTokens.ActivityLineRowHeight - layout.Height) * 0.5f), new Paint(ink));
            }
            y += lineH;
        }
    }
}

/// <summary>
/// Crossfading single-label surface for trailing step time/Skipped and footer running/paused/failed status.
/// 60 ms exit / 145 ms enter + 3 px rise on <see cref="AgentPlanTokens.EnterEase"/>. Zero DOM rebuilds.
/// </summary>
internal sealed class AgentPlanSwapLabelEngine
{
    private string _current = string.Empty;
    private string? _previous;
    private double _elapsed = AgentPlanMotion.SwapEnterSec;
    private double _duration = AgentPlanMotion.SwapEnterSec;
    private bool _animating;
    private bool _full = true;
    private AgentPlanCachedText _curLayout;
    private AgentPlanCachedText _prevLayout;

    public string Current => _current;
    public bool IsAnimating => _animating;

    public bool SetText(string? text, ArcMotionLevel level, bool animate)
    {
        string next = text ?? string.Empty;
        if (string.Equals(_current, next, StringComparison.Ordinal))
        {
            return false;
        }
        if (!animate || level == ArcMotionLevel.Off)
        {
            _previous = null;
            _current = next;
            _animating = false;
            _elapsed = _duration;
            return true;
        }
        _previous = _current;
        _current = next;
        _full = level == ArcMotionLevel.Full;
        _duration = _full ? AgentPlanMotion.SwapEnterSec : AgentPlanMotion.ReducedSwapSec;
        _elapsed = 0.0;
        _animating = true;
        return true;
    }

    public void Snap()
    {
        _previous = null;
        _animating = false;
        _elapsed = _duration;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_animating) return false;
        if (level == ArcMotionLevel.Off)
        {
            Snap();
            return true;
        }
        _elapsed += dt;
        if (_elapsed >= _duration)
        {
            Snap();
        }
        return true;
    }

    public void Paint(
        DrawingContext dc,
        TextEngine engine,
        Size size,
        float fontSize,
        float lineHeight,
        Color color,
        bool alignRight,
        bool tabular = false)
    {
        if (size.Width <= 1f || size.Height <= 1f) return;

        if (_animating)
        {
            double p = Math.Clamp(_elapsed / Math.Max(0.001, _duration), 0.0, 1.0);
            double exitT = _full
                ? Math.Clamp(p * AgentPlanMotion.SwapEnterSec / AgentPlanMotion.SwapExitSec, 0.0, 1.0)
                : p;
            float exitAlpha = (float)(1.0 - exitT);
            if (exitAlpha > 0.01f && !string.IsNullOrEmpty(_previous))
            {
                DrawOne(dc, engine, ref _prevLayout, _previous, size, fontSize, lineHeight, 0f,
                    ArcSpecialAiParts.WithAlpha(color, color.A * exitAlpha), alignRight, tabular);
            }
            double enterAlpha = _full
                ? AgentPlanTokens.EnterEase(Math.Clamp(p * AgentPlanMotion.SwapEnterSec / AgentPlanMotion.SwapFadeInSec, 0.0, 1.0))
                : p;
            float rise = _full ? AgentPlanMotion.SwapRisePx * (float)(1.0 - AgentPlanTokens.EnterEase(p)) : 0f;
            if (enterAlpha > 0.01 && !string.IsNullOrEmpty(_current))
            {
                DrawOne(dc, engine, ref _curLayout, _current, size, fontSize, lineHeight, rise,
                    ArcSpecialAiParts.WithAlpha(color, color.A * (float)enterAlpha), alignRight, tabular);
            }
            return;
        }

        if (!string.IsNullOrEmpty(_current))
        {
            DrawOne(dc, engine, ref _curLayout, _current, size, fontSize, lineHeight, 0f, color, alignRight, tabular);
        }
    }

    private static void DrawOne(
        DrawingContext dc,
        TextEngine engine,
        ref AgentPlanCachedText cache,
        string text,
        Size size,
        float fontSize,
        float lineHeight,
        float offsetY,
        Color color,
        bool alignRight,
        bool tabular)
    {
        var layout = cache.Get(engine, text, fontSize, lineHeight, FontWeight.Normal, size.Width, tabular: tabular);
        float x = alignRight ? MathF.Max(0f, size.Width - layout.Width) : 0f;
        float y = (size.Height - layout.Height) * 0.5f + offsetY;
        layout.Paint(dc, new Point(x, y), new Paint(color));
    }
}

/// <summary>
/// Per-row ambient backdrop & transform physics engine:
/// inserted-step 8% Accent wash (640 ms hold + 1175 ms StandardEase fade, Full motion only),
/// drag lift (160 ms Surface + subtle outline/shadow), and FLIP vertical offset spring (<see cref="AgentPlanMotion.Layout"/>
/// or <see cref="AgentPlanMotion.Drop"/> on pointer release). Zero DOM rebuilds per frame.
/// </summary>
internal sealed class AgentPlanRowVisualEngine
{
    private double _washElapsed = AgentPlanMotion.WashHoldSec + AgentPlanMotion.WashFadeSec;
    private bool _washing;

    private double _lift;
    private double _liftFrom;
    private double _liftTarget;
    private double _liftElapsed = AgentPlanMotion.ColorSec;
    private bool _lifting;

    private AgentPlanSpringScalar _offset;
    private bool _dragging;

    public double WashAmount => EvaluateWash();
    public double LiftAmount => _lift;
    public double OffsetY => _offset.Value;
    public bool IsDragging => _dragging;

    public bool IsAnimating => _washing || _lifting || _offset.IsAnimating;

    public void TriggerWash(ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            _washing = false;
            _washElapsed = AgentPlanMotion.WashHoldSec + AgentPlanMotion.WashFadeSec;
            return;
        }
        _washElapsed = 0.0;
        _washing = true;
    }

    public void SetLifted(bool lifted, ArcMotionLevel level, bool animate)
    {
        _dragging = lifted;
        double target = lifted ? 1.0 : 0.0;
        if (!animate || level == ArcMotionLevel.Off)
        {
            _lift = target;
            _liftTarget = target;
            _lifting = false;
            return;
        }
        _liftFrom = _lift;
        _liftTarget = target;
        _liftElapsed = 0.0;
        _lifting = true;
    }

    public void JumpOffset(double y) => _offset.Jump(y);

    public void SpringOffsetToZero(in SpringSpec spec, ArcMotionLevel level, bool animate)
        => _offset.AnimateTo(0.0, spec, animate && level == ArcMotionLevel.Full, restDelta: 0.25);

    public void Snap()
    {
        _washing = false;
        _washElapsed = AgentPlanMotion.WashHoldSec + AgentPlanMotion.WashFadeSec;
        _lift = _liftTarget;
        _lifting = false;
        _offset.Jump(0.0);
    }

    public bool Step(double dt, ArcMotionLevel level, out bool backdropChanged, out bool offsetChanged)
    {
        backdropChanged = false;
        offsetChanged = false;

        if (level == ArcMotionLevel.Off)
        {
            if (IsAnimating)
            {
                Snap();
                backdropChanged = true;
                offsetChanged = true;
                return true;
            }
            return false;
        }

        if (_washing)
        {
            if (level != ArcMotionLevel.Full)
            {
                _washing = false;
                _washElapsed = AgentPlanMotion.WashHoldSec + AgentPlanMotion.WashFadeSec;
                backdropChanged = true;
            }
            else
            {
                _washElapsed += dt;
                if (_washElapsed >= AgentPlanMotion.WashHoldSec + AgentPlanMotion.WashFadeSec)
                {
                    _washElapsed = AgentPlanMotion.WashHoldSec + AgentPlanMotion.WashFadeSec;
                    _washing = false;
                }
                backdropChanged = true;
            }
        }

        if (_lifting)
        {
            _liftElapsed += dt;
            double t = Math.Clamp(_liftElapsed / AgentPlanMotion.ColorSec, 0.0, 1.0);
            _lift = _liftFrom + (_liftTarget - _liftFrom) * AgentPlanTokens.StandardEase(t);
            if (t >= 1.0)
            {
                _lift = _liftTarget;
                _lifting = false;
            }
            backdropChanged = true;
        }

        if (_offset.IsAnimating)
        {
            if (level != ArcMotionLevel.Full) _offset.Jump(0.0);
            else _offset.Step(dt, restDelta: 0.25, restVelocity: 0.5);
            offsetChanged = true;
        }

        return backdropChanged || offsetChanged;
    }

    private double EvaluateWash()
    {
        if (!_washing) return 0.0;
        if (_washElapsed <= AgentPlanMotion.WashHoldSec) return 1.0;
        double fadeT = Math.Clamp((_washElapsed - AgentPlanMotion.WashHoldSec) / AgentPlanMotion.WashFadeSec, 0.0, 1.0);
        return Math.Max(0.0, 1.0 - AgentPlanTokens.StandardEase(fadeT));
    }

    public void PaintBackdrop(DrawingContext dc, Size size, ArcDesignTokens tokens)
    {
        if (size.Width <= 1f || size.Height <= 1f) return;
        var rr = new RoundRect(new Rect(0f, 0f, size.Width, size.Height), AgentPlanTokens.RowCornerRadius);

        if (_lift > 0.005)
        {
            float la = (float)Math.Clamp(_lift, 0.0, 1.0);
            dc.FillRoundRect(rr, ArcSpecialAiParts.WithAlpha(tokens.Surface, tokens.Surface.A * la));
            dc.StrokeRoundRect(rr, ArcSpecialAiParts.WithAlpha(tokens.BorderStrong, tokens.BorderStrong.A * la * 0.7f), new Stroke(1f));
        }

        double wash = EvaluateWash();
        if (wash > 0.005)
        {
            float wa = AgentPlanMotion.WashAlpha * (float)wash;
            dc.FillRoundRect(rr, ArcSpecialAiParts.WithAlpha(tokens.Accent, tokens.Accent.A * wa));
        }
    }
}

/// <summary>Tiny 14×14 retained spinner for the <c>Keep planning</c> button while <see cref="AgentPlan.IsPlanning"/> is true.</summary>
internal sealed class AgentPlanSpinnerEngine
{
    private static readonly VectorPath s_ring = VectorPath.FromEllipse(new Rect(1.5f, 1.5f, 11f, 11f));
    private static readonly VectorPath s_arc = BuildArc(new Point(7f, 7f), 5.5f);
    private static readonly Stroke s_stroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);

    private double _angle;
    private bool _active;

    public bool IsActive => _active;

    public void SetActive(bool active)
    {
        if (_active == active) return;
        _active = active;
        if (!active) _angle = 0.0;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_active || level != ArcMotionLevel.Full) return false;
        _angle = (_angle + dt * AgentPlanMotion.SpinDegreesPerSecond) % 360.0;
        return true;
    }

    public void Paint(DrawingContext dc, Size size, ArcDesignTokens tokens)
    {
        if (!_active) return;
        float ox = (size.Width - 14f) * 0.5f;
        float oy = (size.Height - 14f) * 0.5f;
        dc.Save();
        dc.Translate(ox, oy);
        dc.StrokePath(s_ring, tokens.Border, s_stroke);
        dc.Translate(7f, 7f);
        dc.Transform(Matrix3x2.CreateRotation((float)(_angle * Math.PI / 180.0)));
        dc.Translate(-7f, -7f);
        dc.StrokePath(s_arc, tokens.TextSecondary, s_stroke);
        dc.Restore();
    }

    private static VectorPath BuildArc(Point c, float r)
    {
        var pb = new PathBuilder();
        const int segs = 16;
        for (int i = 0; i <= segs; i++)
        {
            float a = -MathF.PI * 0.5f + MathF.PI * 0.55f * (i / (float)segs);
            float x = c.X + MathF.Cos(a) * r;
            float y = c.Y + MathF.Sin(a) * r;
            if (i == 0) pb.MoveTo(x, y);
            else pb.LineTo(x, y);
        }
        return pb.ToPath();
    }
}
