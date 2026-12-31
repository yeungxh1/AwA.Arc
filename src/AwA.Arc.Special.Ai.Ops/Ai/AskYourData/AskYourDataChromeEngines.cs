using System;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Status glyph state for <see cref="AskYourData"/> SQL and stage headers.</summary>
internal enum AskYourDataGlyphState : byte
{
    None,
    Running,
    Success,
    Error,
    Stopped,
}

/// <summary>
/// Retained zero-DOM-rebuild breathing bar skeleton drawn while SQL is written or the query runs
/// (1:1 port of official <c>TKCode.Arc.AskYourDataSkeleton</c>: 12 bars breathing 0.45 ↔ 1.0 over 1.6s sine).
/// </summary>
internal sealed class AskYourDataSkeletonEngine
{
    internal bool Analytics { get; set; }
    private static readonly float[] s_heights = [0.42f, 0.55f, 0.50f, 0.64f, 0.70f, 0.60f, 0.74f, 0.80f, 0.72f, 0.86f, 0.90f, 0.96f];

    private double _phase;
    private bool _active;

    public int PaintCount { get; private set; }
    public bool IsActive => _active;

    public void SetActive(bool active)
    {
        if (_active == active) return;
        _active = active;
        if (!active) _phase = 0.0;
    }

    public bool IsAnimating(ArcMotionLevel level) => _active && level == ArcMotionLevel.Full;

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_active) return false;
        if (level != ArcMotionLevel.Full)
        {
            _phase = 0.0;
            return false;
        }
        _phase = (_phase + dt / AskYourDataToken.BreathSeconds) % 1.0;
        return true;
    }

    public void Paint(DrawingContext dc, Rect contentBox, ArcDesignTokens tokens, ArcMotionLevel level)
    {
        PaintCount++;
        float w = contentBox.Width;
        float h = contentBox.Height;
        if (w <= 1f || h <= 1f) return;

        float opacity = _active && level == ArcMotionLevel.Full
            ? (float)(0.725 + 0.275 * Math.Cos(_phase * 2.0 * Math.PI))
            : 1f;
        var fill = ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * opacity);

        dc.Save();
        dc.Translate(contentBox.X, contentBox.Y);

        if (Analytics)
        {
            // Reserve the same legend, plot and insight slots as the finished chart.
            float chipWidth = MathF.Min(72, (w - 32f) / 3f);
            for (int i = 0; i < 3; i++)
                dc.FillRoundRect(new RoundRect(new Rect(i * (chipWidth + 16f), 4f, chipWidth, 8f), 4f), fill);
            float baseline = h - 72f;
            float column = (w - 44f) / 12f;
            ReadOnlySpan<float> heights = [.39f, .53f, .47f, .62f, .45f, .67f, .73f, .65f, .79f, .71f, .85f, .81f];
            for (int i = 0; i < heights.Length; ++i)
            {
                float height = MathF.Round(MathF.Max(1, baseline - 40f) * heights[i]);
                dc.FillRoundRect(new RoundRect(new Rect(44f + (i + .2f) * column, baseline - height, column * .6f, height), 3f), fill);
            }
            dc.DrawLine(new Point(44f, baseline), new Point(w, baseline), tokens.BorderSubtle, new Stroke(1f));
            dc.FillRoundRect(new RoundRect(new Rect(22f, h - 34f, w * .62f, 8f), 4f), fill);
            dc.Restore();
            return;
        }

        int n = s_heights.Length;
        float band = w / n;
        float barW = MathF.Min(band * 0.6f, 40f);
        float bottom = h - 22f;

        for (int i = 0; i < n; i++)
        {
            float barH = MathF.Max(4f, (bottom - 8f) * s_heights[i]);
            float x = band * (i + 0.5f) - barW * 0.5f;
            dc.FillRoundRect(new RoundRect(new Rect(x, bottom - barH, barW, barH), 3f), fill);
        }

        dc.Restore();
    }
}

/// <summary>
/// Retained zero-DOM-rebuild rolling tabular odometer count for rows scanned (<c>"18,342"</c>).
/// </summary>
internal sealed class AskYourDataRowsEngine
{
    private static readonly string[] s_uiFonts = ["Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    private long _target;
    private long _reserve;
    private double _display;
    private bool _animating;

    public int PaintCount { get; private set; }
    public long Target => _target;
    public long Displayed => (long)Math.Round(_display);

    public bool IsAnimating(ArcMotionLevel level) => _animating && level == ArcMotionLevel.Full;

    public void Reset()
    {
        _target = 0;
        _reserve = 0;
        _display = 0.0;
        _animating = false;
    }

    public void SetTarget(long rows, long? total, ArcMotionLevel level)
    {
        _target = Math.Max(0, rows);
        _reserve = Math.Max(_reserve, Math.Max(total ?? 0, _target));
        if (level != ArcMotionLevel.Full)
        {
            _display = _target;
            _animating = false;
        }
        else if (Math.Abs(_display - _target) > 0.5)
        {
            _animating = true;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_animating) return false;
        if (level != ArcMotionLevel.Full)
        {
            _display = _target;
            _animating = false;
            return true;
        }
        double alpha = 1.0 - Math.Exp(-14.0 * dt);
        _display += (_target - _display) * alpha;
        if (Math.Abs(_target - _display) < 0.8)
        {
            _display = _target;
            _animating = false;
        }
        return true;
    }

    public Size Measure(TextEngine engine, ArcDesignTokens tokens)
    {
        string reserveText = AskYourDataFormat.Grouped(Math.Max(_reserve, _target));
        var para = BuildPara(tokens);
        var layout = engine.CreateLayout(reserveText, para, float.PositiveInfinity);
        return new Size(MathF.Ceiling(MathF.Max(14f, layout.Width + 2f)), 20f);
    }

    public void Paint(DrawingContext dc, Rect contentBox, TextEngine engine, ArcDesignTokens tokens)
    {
        PaintCount++;
        if (contentBox.Width <= 1f || contentBox.Height <= 1f) return;

        string text = AskYourDataFormat.Grouped((long)Math.Round(_display));
        var layout = engine.CreateLayout(text, BuildPara(tokens), float.PositiveInfinity);

        dc.Save();
        dc.Translate(contentBox.X, contentBox.Y);
        float x = MathF.Max(0f, contentBox.Width - layout.Width);
        float y = (contentBox.Height - layout.Height) * 0.5f;
        layout.Paint(dc, new Point(x, y));
        dc.Restore();
    }

    private static ParagraphStyle BuildPara(ArcDesignTokens tokens) => new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = AskYourDataToken.CountFontSize,
            FontWeight = FontWeight.Medium,
            Color = tokens.Foreground,
            Features = s_tabular,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };
}

/// <summary>
/// Retained 16×16 status glyph: spinning arc (<see cref="AskYourDataGlyphState.Running"/>),
/// check circle (<see cref="AskYourDataGlyphState.Success"/>), alert circle (<see cref="AskYourDataGlyphState.Error"/>),
/// or slash circle (<see cref="AskYourDataGlyphState.Stopped"/>).
/// </summary>
internal sealed class AskYourDataStatusGlyphEngine
{
    internal bool PlainCheck { get; set; }
    private AskYourDataGlyphState _state = AskYourDataGlyphState.None;
    private double _angle;

    public AskYourDataGlyphState State => _state;

    public void SetState(AskYourDataGlyphState state)
    {
        _state = state;
        if (state != AskYourDataGlyphState.Running)
        {
            _angle = 0.0;
        }
    }

    public bool IsAnimating(ArcMotionLevel level)
        => _state == AskYourDataGlyphState.Running && level == ArcMotionLevel.Full;

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (_state != AskYourDataGlyphState.Running || level != ArcMotionLevel.Full) return false;
        _angle = (_angle + dt * Math.PI * 2.2) % (Math.PI * 2.0);
        return true;
    }

    public void Paint(DrawingContext dc, Rect contentBox, ArcDesignTokens tokens)
    {
        if (_state == AskYourDataGlyphState.None) return;
        float size = MathF.Min(contentBox.Width, contentBox.Height);
        if (size <= 2f) return;

        float cx = contentBox.X + contentBox.Width * 0.5f;
        float cy = contentBox.Y + contentBox.Height * 0.5f;
        float r = size * 0.42f;
        var stroke = new Stroke(1.6f, StrokeCap.Round, StrokeJoin.Round);

        switch (_state)
        {
            case AskYourDataGlyphState.Running:
                ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r, ArcSpecialAiParts.WithAlpha(tokens.Accent, 0.22f), stroke);
                // 110° rotating arc
                var arc = new PathBuilder();
                const int segs = 12;
                double startA = _angle;
                double sweep = Math.PI * 0.65;
                for (int i = 0; i <= segs; i++)
                {
                    double a = startA + sweep * (i / (double)segs);
                    float px = cx + MathF.Cos((float)a) * r;
                    float py = cy + MathF.Sin((float)a) * r;
                    if (i == 0) arc.MoveTo(px, py);
                    else arc.LineTo(px, py);
                }
                dc.StrokePath(arc.ToPath(), tokens.Accent, stroke);
                break;

            case AskYourDataGlyphState.Success:
                if (PlainCheck)
                {
                    dc.DrawLine(new Point(cx - 5, cy), new Point(cx - 1.5f, cy + 3.5f), tokens.Success, stroke);
                    dc.DrawLine(new Point(cx - 1.5f, cy + 3.5f), new Point(cx + 5, cy - 4), tokens.Success, stroke);
                    break;
                }
                ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r, tokens.Success, new Stroke(1.5f));
                var chk = new PathBuilder();
                chk.MoveTo(cx - r * 0.42f, cy + r * 0.04f);
                chk.LineTo(cx - r * 0.12f, cy + r * 0.34f);
                chk.LineTo(cx + r * 0.44f, cy - r * 0.28f);
                dc.StrokePath(chk.ToPath(), tokens.Success, stroke);
                break;

            case AskYourDataGlyphState.Error:
                ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r, tokens.Danger, new Stroke(1.5f));
                dc.DrawLine(new Point(cx, cy - r * 0.42f), new Point(cx, cy + r * 0.08f), tokens.Danger, stroke);
                ArcSpecialAiParts.DrawCircle(dc, cx, cy + r * 0.38f, 0.95f, tokens.Danger);
                break;

            case AskYourDataGlyphState.Stopped:
                ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r, tokens.TextMuted, new Stroke(1.5f));
                dc.DrawLine(new Point(cx - r * 0.42f, cy + r * 0.42f), new Point(cx + r * 0.42f, cy - r * 0.42f), tokens.TextMuted, stroke);
                break;
        }
    }
}

/// <summary>
/// Retained 16×16 Copy → Check morph glyph for the Copy SQL button (1.9s confirmation hold).
/// </summary>
internal sealed class AskYourDataCopyGlyphEngine
{
    private double _morph;
    private double _holdRemaining;
    private bool _confirmed;

    public bool IsConfirmed => _confirmed;

    public void Trigger(ArcMotionLevel level)
    {
        _confirmed = true;
        _holdRemaining = AskYourDataToken.CopyHoldSeconds;
        if (level != ArcMotionLevel.Full)
        {
            _morph = 1.0;
        }
    }

    public void Reset()
    {
        _confirmed = false;
        _holdRemaining = 0.0;
        _morph = 0.0;
    }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_confirmed && _holdRemaining > 0.0) return true;
        if (level == ArcMotionLevel.Full && ((_confirmed && _morph < 1.0) || (!_confirmed && _morph > 0.0))) return true;
        return false;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool dirty = false;
        if (_confirmed)
        {
            _holdRemaining -= dt;
            if (_holdRemaining <= 0.0)
            {
                _holdRemaining = 0.0;
                _confirmed = false;
                if (level != ArcMotionLevel.Full)
                {
                    _morph = 0.0;
                }
                dirty = true;
            }
        }

        double target = _confirmed ? 1.0 : 0.0;
        if (level != ArcMotionLevel.Full)
        {
            if (Math.Abs(_morph - target) > 0.001)
            {
                _morph = target;
                dirty = true;
            }
        }
        else if (Math.Abs(_morph - target) > 0.001)
        {
            double step = dt / AskYourDataToken.CopyMorphSeconds;
            _morph = target > _morph ? Math.Min(1.0, _morph + step) : Math.Max(0.0, _morph - step);
            dirty = true;
        }

        return dirty || (_confirmed && _holdRemaining > 0.0);
    }

    public void Paint(DrawingContext dc, Rect contentBox, ArcDesignTokens tokens)
    {
        float cx = contentBox.X + contentBox.Width * 0.5f;
        float cy = contentBox.Y + contentBox.Height * 0.5f;
        float copyAlpha = (float)Math.Clamp(1.0 - _morph * 1.4, 0.0, 1.0);
        float checkAlpha = (float)Math.Clamp((_morph - 0.3) * 1.45, 0.0, 1.0);

        if (copyAlpha > 0.01f)
        {
            var c = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * copyAlpha);
            var st = new Stroke(1.35f, StrokeCap.Round, StrokeJoin.Round);
            dc.StrokeRoundRect(new RoundRect(new Rect(cx - 2f, cy - 2f, 7f, 7f), 1.5f), c, st);
            var back = new PathBuilder();
            back.MoveTo(cx - 2f, cy + 2f);
            back.LineTo(cx - 4.5f, cy + 2f);
            back.LineTo(cx - 4.5f, cy - 5f);
            back.LineTo(cx + 2.5f, cy - 5f);
            back.LineTo(cx + 2.5f, cy - 2f);
            dc.StrokePath(back.ToPath(), c, st);
        }

        if (checkAlpha > 0.01f)
        {
            var c = ArcSpecialAiParts.WithAlpha(tokens.Success, tokens.Success.A * checkAlpha);
            var st = new Stroke(1.7f, StrokeCap.Round, StrokeJoin.Round);
            var chk = new PathBuilder();
            chk.MoveTo(cx - 4.2f, cy + 0.4f);
            chk.LineTo(cx - 1.2f, cy + 3.4f);
            chk.LineTo(cx + 4.6f, cy - 3.0f);
            dc.StrokePath(chk.ToPath(), c, st);
        }
    }
}

/// <summary>
/// Retained 16×16 disclosure chevron rotating smoothly between 0° (closed) and 180° (open).
/// </summary>
internal sealed class AskYourDataChevronEngine
{
    private double _progress;
    private bool _open;

    public double Progress => _progress;

    public void SetOpen(bool open, ArcMotionLevel level)
    {
        _open = open;
        if (level != ArcMotionLevel.Full)
        {
            _progress = open ? 1.0 : 0.0;
        }
    }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full) return false;
        double target = _open ? 1.0 : 0.0;
        return Math.Abs(_progress - target) > 0.002;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        double target = _open ? 1.0 : 0.0;
        if (Math.Abs(_progress - target) <= 0.002)
        {
            _progress = target;
            return false;
        }
        if (level != ArcMotionLevel.Full)
        {
            _progress = target;
            return true;
        }
        double step = dt / AskYourDataToken.SqlFoldDurationSeconds;
        _progress = target > _progress ? Math.Min(1.0, _progress + step) : Math.Max(0.0, _progress - step);
        return true;
    }

    public void Paint(DrawingContext dc, Rect contentBox, ArcDesignTokens tokens)
    {
        float cx = contentBox.X + contentBox.Width * 0.5f;
        float cy = contentBox.Y + contentBox.Height * 0.5f;
        float eased = (float)AskYourDataToken.EaseSqlFold(_progress);
        float angle = eased * MathF.PI; // 0 -> 180 deg

        float cos = MathF.Cos(angle);
        float sin = MathF.Sin(angle);
        static Point Rot(float cx, float cy, float x, float y, float c, float s)
            => new(cx + x * c - y * s, cy + x * s + y * c);

        var pb = new PathBuilder();
        var p0 = Rot(cx, cy, -4f, -1.8f, cos, sin);
        var p1 = Rot(cx, cy, 0f, 2.2f, cos, sin);
        var p2 = Rot(cx, cy, 4f, -1.8f, cos, sin);
        pb.MoveTo(p0.X, p0.Y);
        pb.LineTo(p1.X, p1.Y);
        pb.LineTo(p2.X, p2.Y);
        dc.StrokePath(pb.ToPath(), tokens.TextMuted, new Stroke(1.5f, StrokeCap.Round, StrokeJoin.Round));
    }
}
