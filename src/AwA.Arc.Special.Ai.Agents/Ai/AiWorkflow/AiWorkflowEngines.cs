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

/// <summary>
/// Closed-form physical spring scalar backed by <see cref="SpringSolver"/> for <see cref="AiWorkflow"/>
/// (height reveals, path swap height, and gliding tab/menu highlights).
/// </summary>
internal struct AiWorkflowSpringScalar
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
    public readonly bool IsInitialized => _initialized;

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

    public void AnimateTo(double target, in SpringSpec spec, bool animate, double restDelta = 0.05)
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
        if (Math.Abs(_x0) < restDelta && Math.Abs(_v0) < 0.05)
        {
            Jump(target);
            return;
        }
        _animating = true;
    }

    public bool Step(double dt, double restDelta = 0.05, double restVelocity = 0.1)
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
internal struct AiWorkflowCachedText
{
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    private TextEngine? _engine;
    private string? _text;
    private float _maxWidth;
    private float _fontSize;
    private float _lineHeight;
    private FontWeight _weight;
    private bool _mono;
    private bool _tabular;
    private int _maxLines;
    private TextLayout? _layout;

    public TextLayout Get(
        TextEngine engine,
        string text,
        float fontSize,
        float lineHeight,
        FontWeight weight,
        float maxWidth,
        bool mono = false,
        bool tabular = false,
        int maxLines = 1)
    {
        float qw = float.IsFinite(maxWidth) ? MathF.Floor(MathF.Max(8f, maxWidth)) : float.PositiveInfinity;
        if (_layout is not null
            && ReferenceEquals(_engine, engine)
            && string.Equals(_text, text, StringComparison.Ordinal)
            && MathF.Abs(_fontSize - fontSize) < 0.05f
            && MathF.Abs(_lineHeight - lineHeight) < 0.05f
            && _weight == weight
            && _mono == mono
            && _tabular == tabular
            && _maxLines == maxLines
            && (float.IsPositiveInfinity(qw) ? float.IsPositiveInfinity(_maxWidth) : MathF.Abs(_maxWidth - qw) <= 0.75f))
        {
            return _layout;
        }

        var style = new TextStyle
        {
            FontFamilies = mono ? AiWorkflowMetrics.MonoFonts : AiWorkflowMetrics.UiFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
            LineHeight = lineHeight > 0f ? new LineHeight(new PixelLineHeight(lineHeight)) : default,
            Features = tabular ? s_tabular : null,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = maxLines,
            Ellipsis = maxLines > 0 ? ParagraphStyle.HorizontalEllipsis : null,
        };
        _layout = engine.CreateLayout(text, para, qw);
        _engine = engine;
        _text = text;
        _maxWidth = qw;
        _fontSize = fontSize;
        _lineHeight = lineHeight;
        _weight = weight;
        _mono = mono;
        _tabular = tabular;
        _maxLines = maxLines;
        return _layout;
    }

    public void Clear() => _layout = null;
}

/// <summary>
/// Retained vertical connector rail engine (1:1 port of <c>TKCode.Arc.AiWorkflowRail</c>):
/// draws a 1 px hairline through consecutive visible step mark centers, fills reached connectors with
/// <c>Accent</c>, and glides a 5 px <c>Accent</c> dot down the next connector over 240 ms (<c>InOut</c> easing)
/// while filling the line behind it in <see cref="ArcMotionLevel.Full"/>.
/// </summary>
internal sealed class AiWorkflowRailEngine
{
    public readonly record struct MarkPoint(string StepId, float CenterY, bool IsReached);

    private static readonly Stroke s_railStroke = new(AiWorkflowMetrics.RailWidth, StrokeCap.Butt, StrokeJoin.Miter);

    private readonly List<MarkPoint> _marks = new(16);
    private string? _travelTo;
    private double _travelElapsed;
    private double _travelDuration = AiWorkflowMetrics.TravelDurationSec;
    private double _travelProgress;
    private bool _travelAnimating;

    public string? TravelingTo => _travelTo;
    public double TravelProgress => _travelProgress;
    public bool IsAnimating => _travelAnimating;
    public IReadOnlyList<MarkPoint> Marks => _marks;

    public void BeginTravel(string stepId, TimeSpan duration, ArcMotionLevel level)
    {
        _travelTo = stepId;
        _travelDuration = Math.Max(0.01, duration.TotalSeconds);
        _travelElapsed = 0.0;
        if (level == ArcMotionLevel.Full)
        {
            _travelProgress = 0.0;
            _travelAnimating = true;
        }
        else
        {
            _travelProgress = 1.0;
            _travelAnimating = false;
        }
    }

    public void EndTravel()
    {
        _travelTo = null;
        _travelElapsed = 0.0;
        _travelProgress = 0.0;
        _travelAnimating = false;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_travelAnimating)
        {
            return false;
        }
        if (level != ArcMotionLevel.Full)
        {
            _travelProgress = 1.0;
            _travelAnimating = false;
            return true;
        }
        _travelElapsed += Math.Max(0.0, dt);
        double t = Math.Clamp(_travelElapsed / _travelDuration, 0.0, 1.0);
        _travelProgress = AiWorkflowMetrics.InOutEase(t);
        if (t >= 1.0)
        {
            _travelProgress = 1.0;
            _travelAnimating = false;
        }
        return true;
    }

    public void SetMarks(IReadOnlyList<MarkPoint> marks)
    {
        _marks.Clear();
        for (int i = 0; i < marks.Count; i++)
        {
            _marks.Add(marks[i]);
        }
    }

    public void Paint(DrawingContext dc, ArcDesignTokens tokens, ArcMotionLevel level, Color? accent = null)
    {
        if (_marks.Count < 2)
        {
            return;
        }
        float x = AiWorkflowMetrics.MarkSize * 0.5f;
        float half = AiWorkflowMetrics.MarkSize * 0.5f;
        Color lineColor = tokens.Border;
        Color fillColor = accent ?? tokens.Accent;

        for (int i = 1; i < _marks.Count; i++)
        {
            float top = _marks[i - 1].CenterY;
            float bottom = _marks[i].CenterY;
            if (bottom <= top + 0.25f)
            {
                continue;
            }
            dc.DrawLine(new Point(x, top), new Point(x, bottom), lineColor, s_railStroke);

            var mark = _marks[i];
            if (_travelTo is not null && string.Equals(mark.StepId, _travelTo, StringComparison.Ordinal))
            {
                float p = (float)Math.Clamp(_travelProgress, 0.0, 1.0);
                float start = top + half;
                float end = bottom - half;
                float at = end > start ? start + (end - start) * p : top + (bottom - top) * p;
                dc.DrawLine(new Point(x, top), new Point(x, at), fillColor, s_railStroke);
                if (level == ArcMotionLevel.Full && p < 0.999f)
                {
                    ArcSpecialAiParts.DrawCircle(dc, x, at, AiWorkflowMetrics.DotSize * 0.5f, fillColor);
                }
            }
            else if (mark.IsReached)
            {
                dc.DrawLine(new Point(x, top), new Point(x, bottom), fillColor, s_railStroke);
            }
        }
    }
}

/// <summary>
/// Retained step detail/activity line engine: crossfades between resting <see cref="AiWorkflowStep.Detail"/> and
/// running <see cref="AiWorkflowStep.Activity"/>, sweeping a smooth 1.8 s bell-band shimmer while running in Full motion.
/// Zero DOM rebuilds per frame.
/// </summary>
internal sealed class AiWorkflowDetailEngine
{
    private AiWorkflowCachedText _currentCache;
    private AiWorkflowCachedText _prevCache;

    private string _text = string.Empty;
    private string? _previous;
    private bool _isShimmering;
    private double _fadeElapsed = AiWorkflowMetrics.DetailFadeSec;
    private bool _fading;
    private double _sweep;
    private double _rest;
    private double _pulsePhase;

    public string Text => _text;
    public bool IsShimmering => _isShimmering;
    public double Sweep => _sweep;

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_fading && level != ArcMotionLevel.Off) return true;
        if (_isShimmering && level != ArcMotionLevel.Off) return true;
        return false;
    }

    public bool Configure(string? text, bool isShimmering, ArcMotionLevel level, bool animate)
    {
        string next = text ?? string.Empty;
        bool changed = false;

        if (!string.Equals(_text, next, StringComparison.Ordinal))
        {
            if (animate && level != ArcMotionLevel.Off && (_text.Length > 0 || next.Length > 0))
            {
                _previous = _text;
                _fadeElapsed = 0.0;
                _fading = true;
            }
            else
            {
                _previous = null;
                _fadeElapsed = AiWorkflowMetrics.DetailFadeSec;
                _fading = false;
            }
            _text = next;
            changed = true;
        }

        if (_isShimmering != isShimmering)
        {
            _isShimmering = isShimmering;
            if (isShimmering)
            {
                _sweep = 0.0;
                _rest = 0.05;
                _pulsePhase = 0.0;
            }
            changed = true;
        }
        return changed;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;
        if (_fading)
        {
            if (level == ArcMotionLevel.Off)
            {
                _previous = null;
                _fading = false;
                _fadeElapsed = AiWorkflowMetrics.DetailFadeSec;
            }
            else
            {
                _fadeElapsed += Math.Max(0.0, dt);
                if (_fadeElapsed >= AiWorkflowMetrics.DetailFadeSec)
                {
                    _fadeElapsed = AiWorkflowMetrics.DetailFadeSec;
                    _previous = null;
                    _fading = false;
                }
            }
            changed = true;
        }

        if (_isShimmering && level == ArcMotionLevel.Full)
        {
            double stepDt = Math.Max(0.0, dt);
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
            _sweep = Math.Min(1.0, _sweep + stepDt / AiWorkflowMetrics.ShimmerSweepSec);
            if (_sweep >= 1.0)
            {
                _rest = AiWorkflowMetrics.ShimmerSweepSec * AiWorkflowMetrics.ShimmerRestShare;
            }
            changed = true;
        }
        else if (_isShimmering && level == ArcMotionLevel.Reduced)
        {
            _pulsePhase += Math.Max(0.0, dt);
            changed = true;
        }

        return changed;
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size size, ArcDesignTokens tokens, ArcMotionLevel level)
    {
        if (size.Width <= 1f || size.Height <= 1f)
        {
            return;
        }

        float fadeT = _fading ? (float)AiWorkflowMetrics.StandardEase(Math.Clamp(_fadeElapsed / AiWorkflowMetrics.DetailFadeSec, 0.0, 1.0)) : 1f;

        if (_fading && !string.IsNullOrEmpty(_previous) && fadeT < 0.999f)
        {
            var prevLayout = _prevCache.Get(engine, _previous, AiWorkflowMetrics.TitleFontSize, AiWorkflowMetrics.TitleLineHeight, FontWeight.Normal, size.Width);
            float py = (size.Height - prevLayout.Height) * 0.5f;
            Color prevColor = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * (1f - fadeT));
            prevLayout.Paint(dc, new Point(0f, py), new Paint(prevColor));
        }

        if (string.IsNullOrEmpty(_text))
        {
            return;
        }

        var layout = _currentCache.Get(engine, _text, AiWorkflowMetrics.TitleFontSize, AiWorkflowMetrics.TitleLineHeight, FontWeight.Normal, size.Width);
        float y = (size.Height - layout.Height) * 0.5f;

        if (_isShimmering && level == ArcMotionLevel.Reduced)
        {
            float pulse = (float)AiWorkflowMetrics.BusyPulseOpacity(_pulsePhase) * fadeT;
            Color c = ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * pulse);
            layout.Paint(dc, new Point(0f, y), new Paint(c));
            return;
        }

        Color baseInk = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * fadeT);
        layout.Paint(dc, new Point(0f, y), new Paint(baseInk));

        if (_isShimmering && level == ArcMotionLevel.Full && _sweep > 0.0 && _sweep < 1.0 && layout.LineCount > 0)
        {
            var line = layout.GetLine(0);
            float lineW = MathF.Max(1f, line.Width);
            float bandHalf = AiWorkflowMetrics.ShimmerBandEm * AiWorkflowMetrics.TitleFontSize;
            float center = (float)_sweep * lineW + (2f * (float)_sweep - 1f) * bandHalf;
            float bandLeft = line.Left + center - bandHalf;
            float bandRight = line.Left + center + bandHalf;

            Color peak = ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * fadeT);
            Color mid = ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * fadeT * 0.85f);
            Color soft = ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * fadeT * 0.45f);
            Color zero = ArcSpecialAiParts.WithAlpha(tokens.Foreground, 0f);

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
            var clip = new Rect(line.Left, y + line.Top, lineW, line.Height);
            if (clip.Width > 0.5f && clip.Height > 0.5f)
            {
                var brush = new LinearGradientBrush(new Point(bandLeft, 0f), new Point(bandRight, 0f), stops);
                dc.Save();
                dc.ClipRect(clip);
                layout.Paint(dc, new Point(0f, y), new Paint(brush));
                dc.Restore();
            }
        }
    }
}

/// <summary>
/// Retained right-aligned fixed-width status slot engine (72 px wide / 64 px narrow):
/// renders Idle (empty), Running (12 px 450°/s quarter-arc Accent spinner + Running), Done (13 px Success check + duration),
/// Failed (13 px Danger alert + Failed), and Skipped (13 px muted minus + Skipped) with 140 ms crossfade.
/// Zero DOM rebuilds per frame.
/// </summary>
internal sealed class AiWorkflowStatusEngine
{
    private const float SpinnerRadius = 5.0f;
    private static readonly Stroke s_spinnerStroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly VectorPath s_quarterArc = BuildQuarterArc(new Point(0f, 0f), SpinnerRadius, 20);

    private AiWorkflowCachedText _textCache;
    private AiWorkflowCachedText _prevTextCache;

    private AiWorkflowStepStatus _status = AiWorkflowStepStatus.Idle;
    private string _label = string.Empty;
    private AiWorkflowStepStatus _prevStatus = AiWorkflowStepStatus.Idle;
    private string _prevLabel = string.Empty;
    private bool _hasPrev;
    private double _fadeElapsed = AiWorkflowMetrics.StatusFadeSec;
    private double _spinAngle;
    private double _pulsePhase;

    public string IdleText { get; set; } = string.Empty;
    public AiWorkflowStepStatus Status => _status;
    public string Label => _label;
    public double SpinAngle => _spinAngle;

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_status == AiWorkflowStepStatus.Running && level != ArcMotionLevel.Off) return true;
        if (_hasPrev && _fadeElapsed < AiWorkflowMetrics.StatusFadeSec && level != ArcMotionLevel.Off) return true;
        return false;
    }

    public bool Configure(AiWorkflowStepStatus status, TimeSpan? duration, AiWorkflowLabels labels, ArcMotionLevel level, bool animate)
    {
        string nextLabel = status switch
        {
            AiWorkflowStepStatus.Running => labels.Running,
            AiWorkflowStepStatus.Done => duration is { } d ? labels.Duration(d) : string.Empty,
            AiWorkflowStepStatus.Failed => labels.Failed,
            AiWorkflowStepStatus.Skipped => labels.Skipped,
            _ => IdleText,
        };

        if (_status == status && string.Equals(_label, nextLabel, StringComparison.Ordinal))
        {
            return false;
        }

        if (animate && level != ArcMotionLevel.Off)
        {
            _prevStatus = _status;
            _prevLabel = _label;
            _hasPrev = true;
            _fadeElapsed = 0.0;
        }
        else
        {
            _hasPrev = false;
            _fadeElapsed = AiWorkflowMetrics.StatusFadeSec;
        }

        if (status == AiWorkflowStepStatus.Running && _status != AiWorkflowStepStatus.Running)
        {
            _spinAngle = 0.0;
            _pulsePhase = 0.0;
        }

        _status = status;
        _label = nextLabel;
        return true;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;
        if (_hasPrev)
        {
            if (level == ArcMotionLevel.Off)
            {
                _hasPrev = false;
                _fadeElapsed = AiWorkflowMetrics.StatusFadeSec;
            }
            else
            {
                _fadeElapsed += Math.Max(0.0, dt);
                if (_fadeElapsed >= AiWorkflowMetrics.StatusFadeSec)
                {
                    _fadeElapsed = AiWorkflowMetrics.StatusFadeSec;
                    _hasPrev = false;
                }
            }
            changed = true;
        }

        if (_status == AiWorkflowStepStatus.Running)
        {
            if (level == ArcMotionLevel.Full)
            {
                _spinAngle = (_spinAngle + Math.Max(0.0, dt) * AiWorkflowMetrics.SpinDegreesPerSecond) % 360.0;
                changed = true;
            }
            else if (level == ArcMotionLevel.Reduced)
            {
                _pulsePhase += Math.Max(0.0, dt);
                changed = true;
            }
        }
        return changed;
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size size, ArcDesignTokens tokens, AiWorkflowIconCache icons, ArcMotionLevel level)
    {
        if (size.Width <= 1f || size.Height <= 1f)
        {
            return;
        }
        float fadeT = _hasPrev ? (float)AiWorkflowMetrics.StandardEase(Math.Clamp(_fadeElapsed / AiWorkflowMetrics.StatusFadeSec, 0.0, 1.0)) : 1f;

        if (_hasPrev && (_prevStatus != AiWorkflowStepStatus.Idle || _prevLabel.Length > 0) && fadeT < 0.999f)
        {
            DrawStatus(dc, engine, size, tokens, icons, level, _prevStatus, _prevLabel, ref _prevTextCache, 1f - fadeT);
        }
        if (_status != AiWorkflowStepStatus.Idle || _label.Length > 0)
        {
            DrawStatus(dc, engine, size, tokens, icons, level, _status, _label, ref _textCache, fadeT);
        }
    }

    private void DrawStatus(
        DrawingContext dc,
        TextEngine engine,
        Size size,
        ArcDesignTokens tokens,
        AiWorkflowIconCache icons,
        ArcMotionLevel level,
        AiWorkflowStepStatus status,
        string label,
        ref AiWorkflowCachedText cache,
        float alpha)
    {
        if (alpha <= 0.01f)
        {
            return;
        }

        const float iconSize = 13f;
        const float gap = 5f;
        float textW = 0f;
        TextLayout? layout = null;
        if (!string.IsNullOrEmpty(label))
        {
            layout = cache.Get(engine, label, 12f, 16f, FontWeight.Normal, MathF.Max(16f, size.Width - iconSize - gap), tabular: status == AiWorkflowStepStatus.Done);
            textW = layout.Width;
        }

        float totalW = iconSize + (textW > 0f ? gap + textW : 0f);
        float startX = MathF.Max(0f, size.Width - totalW);
        float centerY = size.Height * 0.5f;

        Color ink = status switch
        {
            AiWorkflowStepStatus.Running => tokens.TextSecondary,
            AiWorkflowStepStatus.Failed => tokens.Danger,
            _ => tokens.TextMuted,
        };

        switch (status)
        {
            case AiWorkflowStepStatus.Running:
            {
                float cx = startX + iconSize * 0.5f;
                float spinAlpha = level == ArcMotionLevel.Reduced
                    ? alpha * (float)AiWorkflowMetrics.BusyPulseOpacity(_pulsePhase)
                    : alpha;
                Color ringTrack = ArcSpecialAiParts.WithAlpha(tokens.Border, tokens.Border.A * spinAlpha * 0.7f);
                ArcSpecialAiParts.StrokeCircle(dc, cx, centerY, SpinnerRadius, ringTrack, s_spinnerStroke);

                Color arcColor = ArcSpecialAiParts.WithAlpha(tokens.Accent, tokens.Accent.A * spinAlpha);
                dc.Save();
                dc.Translate(cx, centerY);
                if (level == ArcMotionLevel.Full)
                {
                    dc.Transform(Matrix3x2.CreateRotation((float)(_spinAngle * Math.PI / 180.0)));
                }
                dc.StrokePath(s_quarterArc, arcColor, s_spinnerStroke);
                dc.Restore();
                break;
            }
            case AiWorkflowStepStatus.Done:
            {
                Color c = ArcSpecialAiParts.WithAlpha(tokens.Success, tokens.Success.A * alpha);
                icons.Draw(dc, ArcIcons.Check, new Rect(startX, centerY - iconSize * 0.5f, iconSize, iconSize), c);
                break;
            }
            case AiWorkflowStepStatus.Failed:
            {
                Color c = ArcSpecialAiParts.WithAlpha(tokens.Danger, tokens.Danger.A * alpha);
                icons.Draw(dc, ArcIcons.CircleAlert, new Rect(startX, centerY - iconSize * 0.5f, iconSize, iconSize), c);
                break;
            }
            case AiWorkflowStepStatus.Skipped:
            {
                Color c = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * alpha);
                icons.Draw(dc, ArcIcons.Minus, new Rect(startX, centerY - iconSize * 0.5f, iconSize, iconSize), c);
                break;
            }
        }

        if (layout is not null)
        {
            float textX = startX + iconSize + gap;
            float textY = centerY - layout.Height * 0.5f;
            Color tc = ArcSpecialAiParts.WithAlpha(ink, ink.A * alpha);
            layout.Paint(dc, new Point(textX, textY), new Paint(tc));
        }
    }

    private static VectorPath BuildQuarterArc(Point c, float r, int segments)
    {
        var pb = new PathBuilder();
        const float start = -MathF.PI * 0.5f;
        const float sweep = MathF.PI * 0.65f;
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
}

/// <summary>
/// Chunked word-streaming text engine (1:1 port of <c>TKCode.Arc.AiWorkflowStreamText</c>):
/// lays out the full text once so final height is reserved from frame 0, reveals 5 words every 34 ms,
/// and fades each chunk linearly over 140 ms in Full motion (chunk-by-chunk without fade in Reduced, instant in Off).
/// </summary>
internal sealed class AiWorkflowStreamEngine
{
    private readonly record struct Chunk(int Start, int End);

    private readonly List<Chunk> _chunks = new();
    private readonly List<double> _revealedAt = new();
    private readonly List<Rect> _scratchRects = new(4);
    private AiWorkflowCachedText _textCache;

    private string _text = string.Empty;
    private double _clock;
    private int _next;
    private bool _streaming;
    private bool _fades;

    public string Text => _text;
    public int ChunkCount => _chunks.Count;
    public int RevealedChunks => _next;
    public bool IsStreaming => _streaming;

    public void SetText(string? text)
    {
        string value = text ?? string.Empty;
        if (string.Equals(_text, value, StringComparison.Ordinal))
        {
            return;
        }
        _text = value;
        SplitChunks(value);
        _next = _chunks.Count;
        _streaming = false;
        _clock = 0.0;
        _revealedAt.Clear();
    }

    public void Play(ArcMotionLevel level)
    {
        _clock = 0.0;
        _next = 0;
        _revealedAt.Clear();
        if (_chunks.Count == 0 || level == ArcMotionLevel.Off)
        {
            RevealAll();
            return;
        }
        _streaming = true;
        _fades = level == ArcMotionLevel.Full;
        // Reveal first chunk immediately on frame 0 (1:1 TKCode.Arc AiWorkflowStreamText)
        _revealedAt.Add(0.0);
        _next = 1;
        if (_next >= _chunks.Count && !_fades)
        {
            _streaming = false;
        }
    }

    public void RevealAll()
    {
        _streaming = false;
        _next = _chunks.Count;
        _revealedAt.Clear();
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_streaming)
        {
            return false;
        }
        if (level == ArcMotionLevel.Off)
        {
            RevealAll();
            return true;
        }
        _fades = level == ArcMotionLevel.Full;
        _clock += Math.Max(0.0, dt);

        while (_next < _chunks.Count && _next * AiWorkflowMetrics.StreamChunkIntervalSec <= _clock + 1e-9)
        {
            _revealedAt.Add(_clock);
            _next++;
        }

        if (_next >= _chunks.Count)
        {
            if (!_fades)
            {
                _streaming = false;
            }
            else
            {
                double lastAt = _revealedAt.Count > 0 ? _revealedAt[^1] : 0.0;
                if (_clock - lastAt >= AiWorkflowMetrics.StreamChunkFadeSec)
                {
                    _streaming = false;
                }
            }
        }
        return true;
    }

    public TextLayout MeasureLayout(TextEngine engine, float maxWidth)
        => _textCache.Get(engine, _text, AiWorkflowMetrics.OutputFontSize, AiWorkflowMetrics.OutputLineHeight, FontWeight.Normal, maxWidth, maxLines: 0);

    public void Paint(DrawingContext dc, TextEngine engine, Point origin, float maxWidth, Color color)
    {
        if (string.IsNullOrEmpty(_text) || color.A <= 0.005f)
        {
            return;
        }
        var layout = MeasureLayout(engine, maxWidth);
        if (!_streaming)
        {
            layout.Paint(dc, origin, new Paint(color));
            return;
        }

        for (int i = 0; i < _next && i < _chunks.Count; i++)
        {
            float alpha = 1f;
            if (_fades && i < _revealedAt.Count)
            {
                double age = _clock - _revealedAt[i];
                alpha = (float)Math.Clamp(age / AiWorkflowMetrics.StreamChunkFadeSec, 0.0, 1.0);
            }
            if (alpha <= 0.01f)
            {
                continue;
            }
            var chunk = _chunks[i];
            int end = Math.Min(chunk.End, _text.Length);
            if (end <= chunk.Start)
            {
                continue;
            }
            _scratchRects.Clear();
            layout.GetSelectionRects(new TextRange(chunk.Start, end), _scratchRects);
            Color c = ArcSpecialAiParts.WithAlpha(color, color.A * alpha);
            for (int r = 0; r < _scratchRects.Count; r++)
            {
                var rect = _scratchRects[r];
                var shifted = new Rect(origin.X + rect.X, origin.Y + rect.Y, rect.Width, rect.Height);
                dc.Save();
                dc.ClipRect(shifted);
                layout.Paint(dc, origin, new Paint(c));
                dc.Restore();
            }
        }
    }

    private void SplitChunks(string text)
    {
        _chunks.Clear();
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        int start = 0;
        int words = 0;
        for (int i = 0; i < text.Length; i++)
        {
            bool wordEnd = !char.IsWhiteSpace(text[i]) && (i == text.Length - 1 || char.IsWhiteSpace(text[i + 1]));
            if (wordEnd)
            {
                words++;
                if (words % AiWorkflowMetrics.StreamWordsPerChunk == 0 || i == text.Length - 1)
                {
                    _chunks.Add(new Chunk(start, i + 1));
                    start = i + 1;
                }
            }
        }
        if (start < text.Length)
        {
            _chunks.Add(new Chunk(start, text.Length));
        }
    }
}

/// <summary>
/// Retained inline output preview engine (1:1 port of <c>TKCode.Arc.AiWorkflowViews.Output</c> + <c>AiHeightBox</c>):
/// renders all 6 structured output kinds (Email, Label, Route, Message, Record, Text) with 0.22 s critically damped
/// spring height reveal, 160 ms / 120 ms opacity fade, and chunked word streaming for model reasons and drafts.
/// Zero DOM rebuilds per frame.
/// </summary>
internal sealed class AiWorkflowOutputEngine
{
    public bool ActivityLog { get; set; }
    private const float BottomGap = 8f;
    private static readonly Stroke s_chipBorderStroke = new(1f, StrokeCap.Butt, StrokeJoin.Miter);

    private readonly AiWorkflowStreamEngine _stream = new();
    private AiWorkflowCachedText _line1A;
    private AiWorkflowCachedText _line1B;
    private AiWorkflowCachedText _line1C;
    private AiWorkflowCachedText _line2;

    private AiWorkflowOutput? _output;
    private AiWorkflowStep? _step;
    private AiWorkflowLabels _labels = AiWorkflowLabels.Default;

    private AiWorkflowSpringScalar _height;
    private bool _expanded;
    private double _opacity;
    private double _opacityFrom;
    private double _opacityTarget;
    private double _opacityElapsed = 1.0;
    private double _opacityDuration = AiWorkflowMetrics.OutputFadeInSec;
    private bool _opacityAnimating;
    private float _naturalHeight;

    public AiWorkflowOutput? Output => _output;
    public bool IsExpanded => _expanded;
    public bool IsMoving => _height.IsAnimating;
    public double DisplayedHeight => Math.Max(0.0, _height.Value);
    public AiWorkflowStreamEngine Stream => _stream;

    public bool IsAnimating(ArcMotionLevel level)
        => _height.IsAnimating || (_opacityAnimating && level != ArcMotionLevel.Off) || _stream.IsStreaming;

    public bool SetOutput(AiWorkflowOutput? output, AiWorkflowStep step, AiWorkflowLabels labels, ArcMotionLevel level, bool animate)
    {
        _step = step;
        _labels = labels;
        bool open = output is not null;
        bool outputChanged = !ReferenceEquals(_output, output);
        if (!outputChanged && _expanded == open)
        {
            return false;
        }

        if (output is not null)
        {
            _output = output;
            string? streamText = output switch
            {
                AiWorkflowLabelOutput l => l.Reason,
                AiWorkflowTextOutput t => t.Text,
                _ => null,
            };
            _stream.SetText(streamText);
            if (animate && !string.IsNullOrEmpty(streamText))
            {
                _stream.Play(level);
            }
            else
            {
                _stream.RevealAll();
            }
        }

        _expanded = open;
        bool full = animate && level == ArcMotionLevel.Full;
        bool fade = animate && level != ArcMotionLevel.Off;

        if (!open)
        {
            _stream.RevealAll();
            if (full)
            {
                _height.AnimateTo(0.0, AiWorkflowMetrics.Spring, animate: true);
            }
            else
            {
                _height.Jump(0.0);
            }
        }
        else if (!full)
        {
            if (_naturalHeight > 0f)
            {
                _height.Jump(_naturalHeight);
            }
        }

        double targetAlpha = open ? 1.0 : 0.0;
        if (fade)
        {
            _opacityFrom = _opacity;
            _opacityTarget = targetAlpha;
            _opacityElapsed = 0.0;
            _opacityDuration = open ? AiWorkflowMetrics.OutputFadeInSec : AiWorkflowMetrics.OutputFadeOutSec;
            _opacityAnimating = true;
        }
        else
        {
            _opacity = targetAlpha;
            _opacityFrom = targetAlpha;
            _opacityTarget = targetAlpha;
            _opacityAnimating = false;
        }

        return true;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;
        if (_height.IsAnimating)
        {
            if (level != ArcMotionLevel.Full)
            {
                _height.Jump(_expanded ? _naturalHeight : 0.0);
            }
            else
            {
                _height.Step(dt);
            }
            changed = true;
        }
        if (_opacityAnimating)
        {
            if (level == ArcMotionLevel.Off)
            {
                _opacity = _opacityTarget;
                _opacityAnimating = false;
            }
            else
            {
                _opacityElapsed += Math.Max(0.0, dt);
                double t = Math.Clamp(_opacityElapsed / Math.Max(0.001, _opacityDuration), 0.0, 1.0);
                _opacity = _opacityFrom + (_opacityTarget - _opacityFrom) * AiWorkflowMetrics.StandardEase(t);
                if (t >= 1.0)
                {
                    _opacity = _opacityTarget;
                    _opacityAnimating = false;
                }
            }
            changed = true;
        }
        if (_stream.Step(dt, level))
        {
            changed = true;
        }
        return changed;
    }

    public Size Measure(TextEngine engine, float availableWidth, ArcMotionLevel level)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 16f ? availableWidth : 440f;
        float natural = _output is not null ? MeasureNaturalHeight(engine, w) : 0f;
        _naturalHeight = natural;

        double target = _expanded ? natural : 0.0;
        if (!_height.IsInitialized)
        {
            _height.Jump(target);
        }
        else if (Math.Abs(_height.Target - target) > 0.5)
        {
            bool animate = level == ArcMotionLevel.Full && (_expanded || _height.Value > 0.5);
            _height.AnimateTo(target, AiWorkflowMetrics.Spring, animate);
        }

        float h = (float)Math.Max(0.0, _height.Value);
        return new Size(w, h);
    }

    private float MeasureNaturalHeight(TextEngine engine, float width)
    {
        if (_output is null)
        {
            return 0f;
        }
        const float lh = AiWorkflowMetrics.OutputLineHeight;
        switch (_output)
        {
            case AiWorkflowEmailOutput email:
            {
                float h = lh;
                if (ActivityLog && !string.IsNullOrEmpty(email.Subject)) h += lh + 2f;
                if (!string.IsNullOrEmpty(email.Preview))
                {
                    var preview = _line2.Get(engine, email.Preview, AiWorkflowMetrics.OutputFontSize, lh, FontWeight.Normal, width, maxLines: ActivityLog ? 1 : 2);
                    h += 2f + preview.Height;
                }
                return h + BottomGap;
            }
            case AiWorkflowLabelOutput label:
            {
                float h = 20f;
                if (!string.IsNullOrEmpty(label.Reason))
                {
                    var reason = _stream.MeasureLayout(engine, width);
                    h += 4f + reason.Height;
                }
                return h + BottomGap;
            }
            case AiWorkflowRouteOutput:
                return lh + BottomGap;
            case AiWorkflowMessageOutput message:
            {
                float h = lh;
                if (!string.IsNullOrEmpty(message.Text))
                {
                    var body = _line2.Get(engine, message.Text, AiWorkflowMetrics.OutputFontSize, lh, FontWeight.Normal, width, maxLines: 2);
                    h += 2f + body.Height;
                }
                return h + BottomGap;
            }
            case AiWorkflowRecordOutput record:
            {
                float h = lh;
                if (!string.IsNullOrEmpty(record.Meta))
                {
                    h += 2f + lh;
                }
                return h + BottomGap;
            }
            case AiWorkflowTextOutput text:
            {
                if (string.IsNullOrEmpty(text.Text))
                {
                    return 0f;
                }
                var body = _stream.MeasureLayout(engine, width);
                return body.Height + BottomGap;
            }
            default:
                return 0f;
        }
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size size, ArcDesignTokens tokens, AiWorkflowIconCache icons)
    {
        if (_output is null || size.Width <= 1f || size.Height <= 0.5f)
        {
            return;
        }
        float alpha = (float)Math.Clamp(_opacity, 0.0, 1.0);
        if (alpha <= 0.01f)
        {
            return;
        }

        dc.Save();
        dc.ClipRect(new Rect(-4f, 0f, size.Width + 8f, size.Height));

        Color fg = ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * alpha);
        Color secondary = ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * alpha);
        Color muted = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * alpha);
        Color border = ArcSpecialAiParts.WithAlpha(tokens.Border, tokens.Border.A * alpha);
        Color accent = ArcSpecialAiParts.WithAlpha(tokens.Accent, tokens.Accent.A * alpha);

        const float sz = AiWorkflowMetrics.OutputFontSize;
        const float lh = AiWorkflowMetrics.OutputLineHeight;

        switch (_output)
        {
            case AiWorkflowEmailOutput email:
            {
                float x = 0f;
                var fromLayout = _line1A.Get(engine, email.From, sz, lh, FontWeight.Medium, size.Width);
                fromLayout.Paint(dc, new Point(x, 0f), new Paint(ActivityLog ? fg : secondary));
                x += fromLayout.Width + (ActivityLog ? 8 : 0);

                string addrText = ActivityLog ? email.Address ?? string.Empty : string.IsNullOrEmpty(email.Address) ? "  " : " <" + email.Address + ">  ";
                if (x < size.Width - 16f)
                {
                    var addrLayout = _line1B.Get(engine, addrText, sz, lh, FontWeight.Normal, MathF.Max(8f, size.Width - x), mono: ActivityLog);
                    addrLayout.Paint(dc, new Point(x, 0f), new Paint(muted));
                    x += addrLayout.Width;
                }
                float y = 0;
                if (ActivityLog && !string.IsNullOrEmpty(email.Subject))
                {
                    x = 0;
                    y += lh + 2;
                }
                if (!string.IsNullOrEmpty(email.Subject) && x < size.Width - 12f)
                {
                    var subLayout = _line1C.Get(engine, email.Subject, sz, lh, FontWeight.Normal, MathF.Max(8f, size.Width - x));
                    subLayout.Paint(dc, new Point(x, y), new Paint(ActivityLog ? fg : secondary));
                }
                if (!string.IsNullOrEmpty(email.Preview))
                {
                    var prevLayout = _line2.Get(engine, email.Preview, sz, lh, FontWeight.Normal, size.Width, maxLines: ActivityLog ? 1 : 2);
                    prevLayout.Paint(dc, new Point(0f, y + lh + 2f), new Paint(muted));
                }
                break;
            }
            case AiWorkflowLabelOutput label:
            {
                var labelLayout = _line1A.Get(engine, label.Label, sz, 16f, FontWeight.Medium, MathF.Max(24f, size.Width - 80f));
                float chipW = (ActivityLog ? 18 : 27) + labelLayout.Width;
                var chipRect = new Rect(0.5f, 0.5f, chipW - 1f, 19f);
                if (ActivityLog)
                {
                    dc.FillRoundRect(new RoundRect(chipRect, 9.5f), ArcSpecialAiParts.WithAlpha(tokens.Danger, .06f * alpha));
                    dc.StrokeRoundRect(new RoundRect(chipRect, 9.5f), ArcSpecialAiParts.WithAlpha(tokens.Danger, .2f * alpha), s_chipBorderStroke);
                }
                else
                {
                    dc.StrokeRoundRect(new RoundRect(chipRect, 9.5f), border, s_chipBorderStroke);
                    ArcSpecialAiParts.DrawCircle(dc, 10f, 10f, 3f, accent);
                }
                labelLayout.Paint(dc, new Point(ActivityLog ? 9 : 19, (20f - labelLayout.Height) * 0.5f),
                    new Paint(ActivityLog ? ArcSpecialAiParts.WithAlpha(tokens.Danger, alpha) : fg));

                if (label.Confidence is { } confidence)
                {
                    string confText = AiWorkflowFormat.Confidence(confidence);
                    if (ActivityLog) confText = _labels.Confidence(confText);
                    var confLayout = _line1B.Get(engine, confText, AiWorkflowMetrics.MonoFontSize, 16f, FontWeight.Normal, ActivityLog ? Math.Max(1, size.Width - chipW - 8) : 64f, mono: true, tabular: true);
                    confLayout.Paint(dc, new Point(chipW + 8f, (20f - confLayout.Height) * 0.5f), new Paint(muted));
                }
                if (!string.IsNullOrEmpty(label.Reason))
                {
                    _stream.Paint(dc, engine, new Point(0f, 24f), size.Width, muted);
                }
                break;
            }
            case AiWorkflowRouteOutput route:
            {
                string pathLabel = route.PathId;
                if (_step is { Paths.Count: > 0 })
                {
                    for (int i = 0; i < _step.Paths.Count; i++)
                    {
                        if (string.Equals(_step.Paths[i].Id, route.PathId, StringComparison.Ordinal))
                        {
                            pathLabel = _step.Paths[i].Label;
                            break;
                        }
                    }
                }
                icons.Draw(dc, ArcIcons.CornerDownRight, new Rect(0f, (lh - 12f) * 0.5f, 12f, 12f), muted);
                float x = 18f;
                string tookText = _labels.Route(pathLabel);
                var tookLayout = _line1A.Get(engine, tookText, sz, lh, FontWeight.Normal, MathF.Max(16f, size.Width - x));
                tookLayout.Paint(dc, new Point(x, 0f), new Paint(secondary));
                x += tookLayout.Width;

                if (!string.IsNullOrEmpty(route.Note) && x < size.Width - 12f)
                {
                    var noteLayout = _line1B.Get(engine, "  " + route.Note, sz, lh, FontWeight.Normal, MathF.Max(8f, size.Width - x));
                    noteLayout.Paint(dc, new Point(x, 0f), new Paint(muted));
                }
                break;
            }
            case AiWorkflowMessageOutput message:
            {
                float x = 0f;
                var chLayout = _line1A.Get(engine, ActivityLog ? message.Author : message.Channel, sz, lh, FontWeight.Medium, size.Width);
                chLayout.Paint(dc, new Point(x, 0f), new Paint(ActivityLog ? fg : secondary));
                x += chLayout.Width + (ActivityLog ? 8 : 0);

                if (!string.IsNullOrEmpty(message.Author) && x < size.Width - 12f)
                {
                    var authorLayout = _line1B.Get(engine, ActivityLog ? $"{message.Channel}   {_labels.Now}" : "  " + message.Author, sz, lh, FontWeight.Normal, MathF.Max(8f, size.Width - x));
                    authorLayout.Paint(dc, new Point(x, 0f), new Paint(muted));
                }
                if (!string.IsNullOrEmpty(message.Text))
                {
                    var bodyLayout = _line2.Get(engine, message.Text, sz, lh, FontWeight.Normal, size.Width, maxLines: 2);
                    bodyLayout.Paint(dc, new Point(0f, lh + 2f), new Paint(muted));
                }
                break;
            }
            case AiWorkflowRecordOutput record:
            {
                float x = 0f;
                var idLayout = _line1A.Get(engine, record.Id, AiWorkflowMetrics.MonoFontSize, lh, FontWeight.Normal, MathF.Max(24f, size.Width * 0.5f), mono: true, tabular: true);
                idLayout.Paint(dc, new Point(x, (lh - idLayout.Height) * 0.5f), new Paint(secondary));
                x += idLayout.Width + 8f;

                if (!string.IsNullOrEmpty(record.Title) && x < size.Width - 12f)
                {
                    var titleLayout = _line1B.Get(engine, record.Title, sz, lh, FontWeight.Normal, MathF.Max(8f, size.Width - x));
                    titleLayout.Paint(dc, new Point(x, 0f), new Paint(secondary));
                }
                if (!string.IsNullOrEmpty(record.Meta))
                {
                    var metaLayout = _line2.Get(engine, record.Meta, sz, lh, FontWeight.Normal, size.Width);
                    metaLayout.Paint(dc, new Point(0f, lh + 2f), new Paint(muted));
                }
                break;
            }
            case AiWorkflowTextOutput:
            {
                _stream.Paint(dc, engine, Point.Zero, size.Width, muted);
                break;
            }
        }

        dc.Restore();
    }
}

/// <summary>
/// Retained gliding highlight pill engine (1:1 port of <c>GlidingIndicator</c> for both
/// <c>AiWorkflowPathTabs</c> and <c>AiWorkflowAddMenu</c>), driven on <see cref="AiWorkflowMetrics.Spring"/>
/// with zero DOM rebuilds.
/// </summary>
internal sealed class AiWorkflowGlidingPillEngine
{
    private AiWorkflowSpringScalar _x;
    private AiWorkflowSpringScalar _y;
    private AiWorkflowSpringScalar _w;
    private AiWorkflowSpringScalar _h;
    private double _opacity;
    private double _opacityTarget;
    private bool _visible;

    public bool IsVisible => _visible;
    public bool HasTarget => _w.IsInitialized && _w.Target > 0.5;
    public Rect CurrentRect => new((float)_x.Value, (float)_y.Value, (float)Math.Max(0.0, _w.Value), (float)Math.Max(0.0, _h.Value));
    public bool IsAnimating => _x.IsAnimating || _y.IsAnimating || _w.IsAnimating || _h.IsAnimating || Math.Abs(_opacity - _opacityTarget) > 0.01;

    public void MoveTo(Rect target, ArcMotionLevel level, bool animate)
    {
        bool doAnim = animate && level == ArcMotionLevel.Full && _visible && _w.IsInitialized;
        _visible = true;
        _opacityTarget = 1.0;
        if (!doAnim)
        {
            _x.Jump(target.X);
            _y.Jump(target.Y);
            _w.Jump(target.Width);
            _h.Jump(target.Height);
            _opacity = 1.0;
        }
        else
        {
            _x.AnimateTo(target.X, AiWorkflowMetrics.Spring, animate: true);
            _y.AnimateTo(target.Y, AiWorkflowMetrics.Spring, animate: true);
            _w.AnimateTo(target.Width, AiWorkflowMetrics.Spring, animate: true);
            _h.AnimateTo(target.Height, AiWorkflowMetrics.Spring, animate: true);
        }
    }

    public void Hide(bool animate)
    {
        _visible = false;
        _opacityTarget = 0.0;
        if (!animate)
        {
            _opacity = 0.0;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = false;
        if (level != ArcMotionLevel.Full)
        {
            if (IsAnimating)
            {
                _x.Jump(_x.Target);
                _y.Jump(_y.Target);
                _w.Jump(_w.Target);
                _h.Jump(_h.Target);
                _opacity = _opacityTarget;
                return true;
            }
            return false;
        }

        if (_x.Step(dt)) changed = true;
        if (_y.Step(dt)) changed = true;
        if (_w.Step(dt)) changed = true;
        if (_h.Step(dt)) changed = true;
        if (Math.Abs(_opacity - _opacityTarget) > 0.005)
        {
            double step = Math.Max(0.0, dt) / 0.080;
            _opacity = _opacity < _opacityTarget
                ? Math.Min(_opacityTarget, _opacity + step)
                : Math.Max(_opacityTarget, _opacity - step);
            changed = true;
        }
        return changed;
    }

    public void Paint(DrawingContext dc, Color fill, float cornerRadius, bool shadow, Color shadowColor)
    {
        if (_opacity <= 0.01 || _w.Value <= 0.5 || _h.Value <= 0.5)
        {
            return;
        }
        float alpha = (float)Math.Clamp(_opacity, 0.0, 1.0);
        var rect = CurrentRect;
        if (shadow)
        {
            var shRect = new Rect(rect.X, rect.Y + 1f, rect.Width, rect.Height);
            dc.FillRoundRect(new RoundRect(shRect, cornerRadius), ArcSpecialAiParts.WithAlpha(shadowColor, shadowColor.A * alpha * 0.14f));
        }
        dc.FillRoundRect(new RoundRect(rect, cornerRadius), ArcSpecialAiParts.WithAlpha(fill, fill.A * alpha));
    }
}

/// <summary>
/// Branch path crossfade and spring-height controller (1:1 port of <c>TKCode.Arc.AiWorkflowPathSwap</c>):
/// fades the leaving path out in 100 ms, fades the entering path in over 160 ms, and springs container height on 0.22 s.
/// Zero DOM rebuilds during path switch.
/// </summary>
internal sealed class AiWorkflowPathSwapEngine
{
    private string? _currentPathId;
    private string? _leavingPathId;
    private double _inElapsed = 1.0;
    private double _outElapsed = 1.0;
    private double _inDuration = AiWorkflowMetrics.PathInSec;
    private double _outDuration = AiWorkflowMetrics.PathOutSec;
    private AiWorkflowSpringScalar _height;
    private bool _heightFollows;

    public string? CurrentPathId => _currentPathId;
    public string? LeavingPathId => _leavingPathId;
    public bool IsMoving => _height.IsAnimating;
    public bool IsSwapping => _leavingPathId is not null || _inElapsed < _inDuration || _height.IsAnimating;
    public float CurrentOpacity => (float)AiWorkflowMetrics.StandardEase(Math.Clamp(_inElapsed / Math.Max(0.001, _inDuration), 0.0, 1.0));
    public float LeavingOpacity => _leavingPathId is null
        ? 0f
        : 1f - (float)AiWorkflowMetrics.StandardEase(Math.Clamp(_outElapsed / Math.Max(0.001, _outDuration), 0.0, 1.0));
    public float? ConstrainedHeight => _height.IsAnimating ? (float)Math.Max(0.0, _height.Value) : null;

    public bool Show(string? pathId, float currentContainerHeight, float targetHeight, ArcMotionLevel level, bool animate)
    {
        if (string.Equals(_currentPathId, pathId, StringComparison.Ordinal))
        {
            return false;
        }
        bool doAnim = animate && level != ArcMotionLevel.Off && _currentPathId is not null && pathId is not null;
        string? old = _currentPathId;
        _currentPathId = pathId;

        if (!doAnim)
        {
            _leavingPathId = null;
            _inElapsed = 1.0;
            _outElapsed = 1.0;
            _heightFollows = true;
            if (targetHeight > 0f)
            {
                _height.Jump(targetHeight);
            }
            return true;
        }

        bool full = level == ArcMotionLevel.Full;
        _leavingPathId = old;
        _outElapsed = 0.0;
        _inElapsed = 0.0;
        _outDuration = full ? AiWorkflowMetrics.PathOutSec : AiWorkflowMetrics.ReducedSwapSec;
        _inDuration = full ? AiWorkflowMetrics.PathInSec : AiWorkflowMetrics.ReducedSwapSec;
        _heightFollows = !full;

        if (full && currentContainerHeight > 0.5f && targetHeight > 0.5f && MathF.Abs(currentContainerHeight - targetHeight) > 0.5f)
        {
            _height.Jump(currentContainerHeight);
            _height.AnimateTo(targetHeight, AiWorkflowMetrics.Spring, animate: true);
        }
        else
        {
            _height.Jump(targetHeight);
        }
        return true;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!IsSwapping)
        {
            return false;
        }
        if (level == ArcMotionLevel.Off)
        {
            _leavingPathId = null;
            _inElapsed = _inDuration;
            _outElapsed = _outDuration;
            _height.Jump(_height.Target);
            return true;
        }

        double stepDt = Math.Max(0.0, dt);
        if (_inElapsed < _inDuration)
        {
            _inElapsed = Math.Min(_inDuration, _inElapsed + stepDt);
        }
        if (_leavingPathId is not null)
        {
            _outElapsed += stepDt;
            if (_outElapsed >= _outDuration)
            {
                _leavingPathId = null;
                _outElapsed = _outDuration;
            }
        }
        if (!_heightFollows && _height.IsAnimating)
        {
            _height.Step(stepDt);
        }
        return true;
    }
}

/// <summary>
/// Retained Run/Stop button content engine (draws Play or Square glyph + label) so starting/stopping a run
/// updates the header button with 0 DOM rebuilds.
/// </summary>
internal sealed class AiWorkflowRunButtonEngine
{
    private AiWorkflowCachedText _textCache;
    private bool _running;
    private string _label = "Test run";
    private bool _again;
    private bool _primary;

    public bool IsRunning => _running;
    public string Label => _label;

    public bool Configure(bool running, AiWorkflowLabels labels, bool primary = false, bool hasRun = false)
    {
        _again = primary && hasRun && !running;
        _primary = primary;
        string nextLabel = running ? labels.Stop : _again ? labels.RunAgain : labels.TestRun;
        if (_running == running && string.Equals(_label, nextLabel, StringComparison.Ordinal))
        {
            return false;
        }
        _running = running;
        _label = nextLabel;
        return true;
    }

    public Size Measure(TextEngine engine)
    {
        var layout = _textCache.Get(engine, _label, _primary ? 13f : 12f, 16f, FontWeight.Medium, 160f);
        return new Size(MathF.Ceiling(14f + 6f + layout.Width), 16f);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size size, ArcDesignTokens tokens, AiWorkflowIconCache icons)
    {
        var doc = _running ? ArcIcons.Square : _again ? ArcIcons.RotateCcw : ArcIcons.Play;
        var ink = _primary ? Color.White : tokens.Foreground;
        float glyphY = (size.Height - 14f) * 0.5f;
        icons.Draw(dc, doc, new Rect(0f, glyphY, 14f, 14f), ink);

        var layout = _textCache.Get(engine, _label, _primary ? 13f : 12f, 16f, FontWeight.Medium, MathF.Max(20f, size.Width - 20f));
        float textY = (size.Height - layout.Height) * 0.5f;
        layout.Paint(dc, new Point(20f, textY), new Paint(ink));
    }
}

/// <summary>
/// Retained footer summary text engine (<c>"Ready to test"</c>, <c>"Testing"</c>, <c>"Passed in 3.4s"</c>,
/// <c>"Failed at ..."</c>, <c>"Stopped"</c>) so run lifecycle updates cause 0 DOM rebuilds.
/// </summary>
internal sealed class AiWorkflowSummaryEngine
{
    private AiWorkflowCachedText _textCache;
    private string _text = "Ready to test";

    public string Text => _text;

    public bool Configure(string text)
    {
        if (string.Equals(_text, text, StringComparison.Ordinal))
        {
            return false;
        }
        _text = text;
        return true;
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size size, ArcDesignTokens tokens,
        bool alignLeft = false, AiWorkflowIconCache? icons = null, AiWorkflowRunStatus? status = null)
    {
        if (string.IsNullOrEmpty(_text) || size.Width <= 1f || size.Height <= 1f)
        {
            return;
        }
        float indent = 0;
        if (alignLeft && icons is not null && status is AiWorkflowRunStatus.Passed or AiWorkflowRunStatus.Failed)
        {
            bool passed = status == AiWorkflowRunStatus.Passed;
            icons.Draw(dc, passed ? ArcIcons.Check : ArcIcons.CircleAlert, new Rect(0, (size.Height - 14) / 2, 14, 14),
                passed ? tokens.Success : tokens.Danger);
            indent = 20;
        }
        var layout = _textCache.Get(engine, _text, AiWorkflowMetrics.SummaryFontSize, 18f, FontWeight.Normal,
            Math.Max(1, size.Width - indent), maxLines: alignLeft ? 2 : 1, tabular: true);
        float x = alignLeft ? indent : MathF.Max(0f, size.Width - layout.Width);
        float y = (size.Height - layout.Height) * 0.5f;
        layout.Paint(dc, new Point(x, y), new Paint(tokens.TextMuted));
    }
}
