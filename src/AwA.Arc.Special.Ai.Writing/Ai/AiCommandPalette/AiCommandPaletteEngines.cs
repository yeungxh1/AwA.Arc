using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Which view occupies the fixed-height results area of <see cref="AiCommandPalette"/>.</summary>
internal enum AiCommandPaletteView : byte
{
    Search,
    Questions,
    Answer,
}

/// <summary>Semantic kind of a selectable row inside a results list.</summary>
internal enum AiCommandPaletteRowKind : byte
{
    Item,
    AskQuery,
    Question,
    Action,
    Retry,
}

/// <summary>Hit-test result kind inside <see cref="AiCommandPaletteResultsEngine"/>.</summary>
internal enum AiCommandPaletteHitKind : byte
{
    None,
    Row,
    SourceChip,
    Citation,
    CopyAnswer,
    RegenerateAnswer,
}

internal readonly record struct AiCommandPaletteHit(AiCommandPaletteHitKind Kind, int Index);

/// <summary>Zero-allocation vector glyph painter for retained <see cref="DrawingSurface"/> rendering.</summary>
internal static class AiCommandPaletteGlyphs
{
    public static void Paint(DrawingContext dc, SvgDocument? doc, float x, float y, float size, Color color, float strokeWidth = 1.6f)
    {
        if (size <= 1f || color.A <= 0.004f) return;
        float sw = strokeWidth * (size / 16f);
        var stroke = new Stroke(MathF.Max(1.1f, sw), StrokeCap.Round, StrokeJoin.Round);

        if (ReferenceEquals(doc, ArcIcons.Search))
        {
            PaintSearch(dc, x, y, size, color, stroke);
        }
        else if (ReferenceEquals(doc, ArcIcons.Sparkles))
        {
            PaintSparkles(dc, x, y, size, color, stroke);
        }
        else if (ReferenceEquals(doc, ArcIcons.CreditCard))
        {
            PaintCreditCard(dc, x, y, size, color, stroke);
        }
        else if (ReferenceEquals(doc, ArcIcons.Key))
        {
            PaintKey(dc, x, y, size, color, stroke);
        }
        else if (ReferenceEquals(doc, ArcIcons.Users))
        {
            PaintUsers(dc, x, y, size, color, stroke);
        }
        else if (ReferenceEquals(doc, ArcIcons.Zap))
        {
            PaintZap(dc, x, y, size, color, stroke);
        }
        else if (ReferenceEquals(doc, ArcIcons.Terminal))
        {
            PaintTerminal(dc, x, y, size, color, stroke);
        }
        else if (ReferenceEquals(doc, ArcIcons.Shield))
        {
            PaintShield(dc, x, y, size, color, stroke);
        }
        else if (ReferenceEquals(doc, ArcIcons.Link))
        {
            PaintLink(dc, x, y, size, color, stroke);
        }
        else if (ReferenceEquals(doc, ArcIcons.FileText))
        {
            PaintFileText(dc, x, y, size, color, stroke);
        }
        else if (ReferenceEquals(doc, ArcIcons.MessageCircle))
        {
            PaintMessageCircle(dc, x, y, size, color, stroke);
        }
        else if (ReferenceEquals(doc, ArcIcons.RotateCcw) || ReferenceEquals(doc, ArcIcons.RefreshCw))
        {
            PaintRotateCcw(dc, x, y, size, color, stroke);
        }
        else if (ReferenceEquals(doc, ArcIcons.ArrowRight))
        {
            PaintArrowRight(dc, x, y, size, color, stroke);
        }
        else if (ReferenceEquals(doc, ArcIcons.Copy))
        {
            PaintCopy(dc, x, y, size, color, stroke);
        }
        else if (ReferenceEquals(doc, ArcIcons.Check))
        {
            PaintCheck(dc, x, y, size, color, stroke, 1f);
        }
        else if (ReferenceEquals(doc, ArcIcons.CircleAlert))
        {
            PaintAlert(dc, x, y, size, color, stroke);
        }
        else if (ReferenceEquals(doc, ArcIcons.Settings))
        {
            PaintSettings(dc, x, y, size, color, stroke);
        }
        else if (ReferenceEquals(doc, ArcIcons.Layers) || ReferenceEquals(doc, ArcIcons.Bug))
        {
            PaintLayers(dc, x, y, size, color, stroke);
        }
        else if (ReferenceEquals(doc, ArcIcons.Command))
        {
            PaintCommand(dc, x, y, size, color, stroke);
        }
        else
        {
            // Subtle neutral circle / dot fallback
            float cx = x + size * 0.5f;
            float cy = y + size * 0.5f;
            ArcSpecialAiParts.StrokeCircle(dc, cx, cy, size * 0.28f, color, stroke);
        }
    }

    public static void PaintSearch(DrawingContext dc, float x, float y, float s, Color c, Stroke st)
    {
        float cx = x + s * 0.44f;
        float cy = y + s * 0.44f;
        float r = s * 0.30f;
        ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r, c, st);
        dc.DrawLine(new Point(cx + r * 0.72f, cy + r * 0.72f), new Point(x + s * 0.88f, y + s * 0.88f), c, st);
    }

    public static void PaintSparkles(DrawingContext dc, float x, float y, float s, Color c, Stroke st)
    {
        float cx = x + s * 0.46f;
        float cy = y + s * 0.52f;
        float r = s * 0.38f;
        float inner = r * 0.28f;
        var pb = new PathBuilder();
        pb.MoveTo(cx, cy - r);
        pb.QuadTo(new Point(cx + inner * 0.4f, cy - inner * 0.4f), new Point(cx + r, cy));
        pb.QuadTo(new Point(cx + inner * 0.4f, cy + inner * 0.4f), new Point(cx, cy + r));
        pb.QuadTo(new Point(cx - inner * 0.4f, cy + inner * 0.4f), new Point(cx - r, cy));
        pb.QuadTo(new Point(cx - inner * 0.4f, cy - inner * 0.4f), new Point(cx, cy - r));
        pb.Close();
        dc.StrokePath(pb.ToPath(), c, st);

        // Secondary small twinkle top-right
        float tx = x + s * 0.82f;
        float ty = y + s * 0.20f;
        float tr = s * 0.12f;
        dc.DrawLine(new Point(tx, ty - tr), new Point(tx, ty + tr), c, st);
        dc.DrawLine(new Point(tx - tr, ty), new Point(tx + tr, ty), c, st);
    }

    public static void PaintCommand(DrawingContext dc, float x, float y, float s, Color c, Stroke st)
    {
        float m = s * 0.34f;
        float r = s * 0.14f;
        dc.StrokeRoundRect(new RoundRect(new Rect(x + m, y + m, s - m * 2f, s - m * 2f), 1.2f), c, st);
        ArcSpecialAiParts.StrokeCircle(dc, x + m - r * 0.6f, y + m - r * 0.6f, r, c, st);
        ArcSpecialAiParts.StrokeCircle(dc, x + s - m + r * 0.6f, y + m - r * 0.6f, r, c, st);
        ArcSpecialAiParts.StrokeCircle(dc, x + m - r * 0.6f, y + s - m + r * 0.6f, r, c, st);
        ArcSpecialAiParts.StrokeCircle(dc, x + s - m + r * 0.6f, y + s - m + r * 0.6f, r, c, st);
    }

    public static void PaintCreditCard(DrawingContext dc, float x, float y, float s, Color c, Stroke st)
    {
        dc.StrokeRoundRect(new RoundRect(new Rect(x + s * 0.10f, y + s * 0.22f, s * 0.80f, s * 0.56f), s * 0.10f), c, st);
        dc.DrawLine(new Point(x + s * 0.10f, y + s * 0.42f), new Point(x + s * 0.90f, y + s * 0.42f), c, st);
        dc.DrawLine(new Point(x + s * 0.24f, y + s * 0.60f), new Point(x + s * 0.42f, y + s * 0.60f), c, st);
    }

    public static void PaintKey(DrawingContext dc, float x, float y, float s, Color c, Stroke st)
    {
        ArcSpecialAiParts.StrokeCircle(dc, x + s * 0.66f, y + s * 0.34f, s * 0.20f, c, st);
        dc.DrawLine(new Point(x + s * 0.51f, y + s * 0.49f), new Point(x + s * 0.15f, y + s * 0.85f), c, st);
        dc.DrawLine(new Point(x + s * 0.28f, y + s * 0.72f), new Point(x + s * 0.40f, y + s * 0.84f), c, st);
    }

    public static void PaintUsers(DrawingContext dc, float x, float y, float s, Color c, Stroke st)
    {
        ArcSpecialAiParts.StrokeCircle(dc, x + s * 0.42f, y + s * 0.33f, s * 0.16f, c, st);
        var pb = new PathBuilder();
        pb.MoveTo(x + s * 0.14f, y + s * 0.84f);
        pb.QuadTo(new Point(x + s * 0.14f, y + s * 0.58f), new Point(x + s * 0.42f, y + s * 0.58f));
        pb.QuadTo(new Point(x + s * 0.70f, y + s * 0.58f), new Point(x + s * 0.70f, y + s * 0.84f));
        dc.StrokePath(pb.ToPath(), c, st);
        ArcSpecialAiParts.StrokeCircle(dc, x + s * 0.72f, y + s * 0.36f, s * 0.11f, c, st);
    }

    public static void PaintZap(DrawingContext dc, float x, float y, float s, Color c, Stroke st)
    {
        var pb = new PathBuilder();
        pb.MoveTo(x + s * 0.56f, y + s * 0.10f);
        pb.LineTo(x + s * 0.20f, y + s * 0.56f);
        pb.LineTo(x + s * 0.50f, y + s * 0.56f);
        pb.LineTo(x + s * 0.44f, y + s * 0.90f);
        pb.LineTo(x + s * 0.80f, y + s * 0.44f);
        pb.LineTo(x + s * 0.50f, y + s * 0.44f);
        pb.Close();
        dc.StrokePath(pb.ToPath(), c, st);
    }

    public static void PaintTerminal(DrawingContext dc, float x, float y, float s, Color c, Stroke st)
    {
        var pb = new PathBuilder();
        pb.MoveTo(x + s * 0.18f, y + s * 0.28f);
        pb.LineTo(x + s * 0.44f, y + s * 0.52f);
        pb.LineTo(x + s * 0.18f, y + s * 0.76f);
        dc.StrokePath(pb.ToPath(), c, st);
        dc.DrawLine(new Point(x + s * 0.50f, y + s * 0.76f), new Point(x + s * 0.84f, y + s * 0.76f), c, st);
    }

    public static void PaintShield(DrawingContext dc, float x, float y, float s, Color c, Stroke st)
    {
        var pb = new PathBuilder();
        pb.MoveTo(x + s * 0.50f, y + s * 0.12f);
        pb.LineTo(x + s * 0.82f, y + s * 0.24f);
        pb.LineTo(x + s * 0.82f, y + s * 0.52f);
        pb.QuadTo(new Point(x + s * 0.82f, y + s * 0.76f), new Point(x + s * 0.50f, y + s * 0.88f));
        pb.QuadTo(new Point(x + s * 0.18f, y + s * 0.76f), new Point(x + s * 0.18f, y + s * 0.52f));
        pb.LineTo(x + s * 0.18f, y + s * 0.24f);
        pb.Close();
        dc.StrokePath(pb.ToPath(), c, st);
    }

    public static void PaintLink(DrawingContext dc, float x, float y, float s, Color c, Stroke st)
    {
        dc.StrokeRoundRect(new RoundRect(new Rect(x + s * 0.12f, y + s * 0.36f, s * 0.42f, s * 0.28f), s * 0.14f), c, st);
        dc.StrokeRoundRect(new RoundRect(new Rect(x + s * 0.46f, y + s * 0.36f, s * 0.42f, s * 0.28f), s * 0.14f), c, st);
    }

    public static void PaintFileText(DrawingContext dc, float x, float y, float s, Color c, Stroke st)
    {
        dc.StrokeRoundRect(new RoundRect(new Rect(x + s * 0.20f, y + s * 0.12f, s * 0.60f, s * 0.76f), s * 0.10f), c, st);
        dc.DrawLine(new Point(x + s * 0.34f, y + s * 0.42f), new Point(x + s * 0.66f, y + s * 0.42f), c, st);
        dc.DrawLine(new Point(x + s * 0.34f, y + s * 0.62f), new Point(x + s * 0.60f, y + s * 0.62f), c, st);
    }

    public static void PaintMessageCircle(DrawingContext dc, float x, float y, float s, Color c, Stroke st)
    {
        ArcSpecialAiParts.StrokeCircle(dc, x + s * 0.50f, y + s * 0.48f, s * 0.35f, c, st);
        dc.DrawLine(new Point(x + s * 0.26f, y + s * 0.74f), new Point(x + s * 0.16f, y + s * 0.86f), c, st);
    }

    public static void PaintRotateCcw(DrawingContext dc, float x, float y, float s, Color c, Stroke st)
    {
        float cx = x + s * 0.50f;
        float cy = y + s * 0.50f;
        float r = s * 0.34f;
        var pb = new PathBuilder();
        const int segs = 12;
        for (int i = 0; i <= segs; i++)
        {
            double a = -Math.PI * 0.75 + Math.PI * 1.55 * (i / (double)segs);
            float px = cx + MathF.Cos((float)a) * r;
            float py = cy + MathF.Sin((float)a) * r;
            if (i == 0) pb.MoveTo(px, py);
            else pb.LineTo(px, py);
        }
        dc.StrokePath(pb.ToPath(), c, st);
        dc.DrawLine(new Point(x + s * 0.18f, y + s * 0.22f), new Point(x + s * 0.18f, y + s * 0.42f), c, st);
        dc.DrawLine(new Point(x + s * 0.18f, y + s * 0.42f), new Point(x + s * 0.38f, y + s * 0.42f), c, st);
    }

    public static void PaintArrowRight(DrawingContext dc, float x, float y, float s, Color c, Stroke st)
    {
        dc.DrawLine(new Point(x + s * 0.20f, y + s * 0.50f), new Point(x + s * 0.80f, y + s * 0.50f), c, st);
        var pb = new PathBuilder();
        pb.MoveTo(x + s * 0.54f, y + s * 0.24f);
        pb.LineTo(x + s * 0.80f, y + s * 0.50f);
        pb.LineTo(x + s * 0.54f, y + s * 0.76f);
        dc.StrokePath(pb.ToPath(), c, st);
    }

    public static void PaintCopy(DrawingContext dc, float x, float y, float s, Color c, Stroke st)
    {
        dc.StrokeRoundRect(new RoundRect(new Rect(x + s * 0.36f, y + s * 0.36f, s * 0.48f, s * 0.48f), s * 0.08f), c, st);
        var pb = new PathBuilder();
        pb.MoveTo(x + s * 0.26f, y + s * 0.64f);
        pb.LineTo(x + s * 0.18f, y + s * 0.64f);
        pb.LineTo(x + s * 0.18f, y + s * 0.18f);
        pb.LineTo(x + s * 0.64f, y + s * 0.18f);
        pb.LineTo(x + s * 0.64f, y + s * 0.26f);
        dc.StrokePath(pb.ToPath(), c, st);
    }

    public static void PaintCheck(DrawingContext dc, float x, float y, float s, Color c, Stroke st, float progress)
    {
        progress = Math.Clamp(progress, 0f, 1f);
        if (progress <= 0.01f) return;
        float x0 = x + s * 0.20f, y0 = y + s * 0.52f;
        float x1 = x + s * 0.42f, y1 = y + s * 0.74f;
        float x2 = x + s * 0.82f, y2 = y + s * 0.28f;
        var pb = new PathBuilder();
        pb.MoveTo(x0, y0);
        if (progress <= 0.38f)
        {
            float t = progress / 0.38f;
            pb.LineTo(AiCommandPaletteTokens.Lerp(x0, x1, t), AiCommandPaletteTokens.Lerp(y0, y1, t));
        }
        else
        {
            pb.LineTo(x1, y1);
            float t = (progress - 0.38f) / 0.62f;
            pb.LineTo(AiCommandPaletteTokens.Lerp(x1, x2, t), AiCommandPaletteTokens.Lerp(y1, y2, t));
        }
        dc.StrokePath(pb.ToPath(), c, st);
    }

    public static void PaintSpinner(DrawingContext dc, float x, float y, float s, Color c, double angle)
    {
        float cx = x + s * 0.5f;
        float cy = y + s * 0.5f;
        float r = s * 0.38f;
        var st = new Stroke(1.7f, StrokeCap.Round, StrokeJoin.Round);
        ArcSpecialAiParts.StrokeCircle(dc, cx, cy, r, ArcSpecialAiParts.WithAlpha(c, 0.22f), st);
        var pb = new PathBuilder();
        const int segs = 10;
        for (int i = 0; i <= segs; i++)
        {
            double a = angle + Math.PI * 0.65 * (i / (double)segs);
            float px = cx + MathF.Cos((float)a) * r;
            float py = cy + MathF.Sin((float)a) * r;
            if (i == 0) pb.MoveTo(px, py);
            else pb.LineTo(px, py);
        }
        dc.StrokePath(pb.ToPath(), c, st);
    }

    public static void PaintAlert(DrawingContext dc, float x, float y, float s, Color c, Stroke st)
    {
        float cx = x + s * 0.5f;
        float cy = y + s * 0.5f;
        ArcSpecialAiParts.StrokeCircle(dc, cx, cy, s * 0.38f, c, st);
        dc.DrawLine(new Point(cx, y + s * 0.30f), new Point(cx, y + s * 0.54f), c, st);
        ArcSpecialAiParts.DrawCircle(dc, cx, y + s * 0.70f, MathF.Max(0.9f, s * 0.06f), c);
    }

    public static void PaintSettings(DrawingContext dc, float x, float y, float s, Color c, Stroke st)
    {
        float cx = x + s * 0.5f;
        float cy = y + s * 0.5f;
        ArcSpecialAiParts.StrokeCircle(dc, cx, cy, s * 0.22f, c, st);
        ArcSpecialAiParts.StrokeCircle(dc, cx, cy, s * 0.36f, ArcSpecialAiParts.WithAlpha(c, c.A * 0.6f), st);
    }

    public static void PaintLayers(DrawingContext dc, float x, float y, float s, Color c, Stroke st)
    {
        var pb = new PathBuilder();
        pb.MoveTo(x + s * 0.50f, y + s * 0.16f);
        pb.LineTo(x + s * 0.84f, y + s * 0.38f);
        pb.LineTo(x + s * 0.50f, y + s * 0.58f);
        pb.LineTo(x + s * 0.16f, y + s * 0.38f);
        pb.Close();
        dc.StrokePath(pb.ToPath(), c, st);
        var pb2 = new PathBuilder();
        pb2.MoveTo(x + s * 0.18f, y + s * 0.62f);
        pb2.LineTo(x + s * 0.50f, y + s * 0.82f);
        pb2.LineTo(x + s * 0.82f, y + s * 0.62f);
        dc.StrokePath(pb2.ToPath(), c, st);
    }
}

/// <summary>
/// Retained 20×20 leading input glyph that smoothly morphs/crossfades between Search loupe and Ask AI Sparkles.
/// </summary>
internal sealed class AiCommandPaletteInputGlyphEngine
{
    private double _askBlend; // 0 = Search, 1 = Ask
    private double _target;

    public int PaintCount { get; private set; }

    public void SetMode(AiCommandPaletteMode mode, ArcMotionLevel level)
    {
        _target = mode == AiCommandPaletteMode.Ask ? 1.0 : 0.0;
        if (level != ArcMotionLevel.Full)
        {
            _askBlend = _target;
        }
    }

    public bool IsAnimating(ArcMotionLevel level)
        => level == ArcMotionLevel.Full && Math.Abs(_askBlend - _target) > 0.001;

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (Math.Abs(_askBlend - _target) <= 0.001) return false;
        if (level != ArcMotionLevel.Full)
        {
            _askBlend = _target;
            return true;
        }
        double step = dt / AiCommandPaletteTokens.ModePillGlideSec;
        _askBlend = _target > _askBlend
            ? Math.Min(_target, _askBlend + step)
            : Math.Max(_target, _askBlend - step);
        return true;
    }

    private readonly AiGlyphCache _marks = new();

    public void Paint(DrawingContext dc, Rect box, ArcDesignTokens tokens, bool compact = false)
    {
        PaintCount++;
        float size = MathF.Min(box.Width, box.Height);
        if (size <= 2f) return;
        float x = box.X + (box.Width - size) * 0.5f;
        float y = box.Y + (box.Height - size) * 0.5f;
        float t = (float)AiCommandPaletteTokens.EaseStandard(_askBlend);

        if (t < 0.995f)
        {
            var col = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * (1f - t));
            if (compact) _marks.Draw(dc, ArcIcons.Search, new Rect(x, y, size, size), col);
            else AiCommandPaletteGlyphs.Paint(dc, ArcIcons.Search, x, y, size, col, 1.7f);
        }
        if (t > 0.005f)
        {
            var col = ArcSpecialAiParts.WithAlpha(tokens.Accent, tokens.Accent.A * t);
            if (compact) _marks.Draw(dc, AiMarks.Claude, new Rect(x, y, size, size), col);
            else AiCommandPaletteGlyphs.Paint(dc, ArcIcons.Sparkles, x, y, size, col, 1.7f);
        }
    }
}

/// <summary>
/// Retained zero-DOM-rebuild gliding pill background behind the <c>Search | Ask AI</c> mode toggle.
/// Glides over 160 ms with <see cref="AiCommandPaletteTokens.EaseStandard"/>.
/// </summary>
internal sealed class AiCommandPaletteModePillEngine
{
    private double _pos; // 0 = Search, 1 = Ask
    private double _from;
    private double _target;
    private double _elapsed = 1.0;

    public int PaintCount { get; private set; }
    public double Position => _pos;

    public void SetMode(AiCommandPaletteMode mode, ArcMotionLevel level, bool animate)
    {
        double next = mode == AiCommandPaletteMode.Ask ? 1.0 : 0.0;
        if (Math.Abs(_target - next) < 0.001 && _elapsed >= 1.0) return;
        _from = _pos;
        _target = next;
        if (!animate || level != ArcMotionLevel.Full)
        {
            _pos = next;
            _elapsed = 1.0;
        }
        else
        {
            _elapsed = 0.0;
        }
    }

    public bool IsAnimating(ArcMotionLevel level)
        => level == ArcMotionLevel.Full && _elapsed < 1.0;

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (_elapsed >= 1.0) return false;
        if (level != ArcMotionLevel.Full)
        {
            _pos = _target;
            _elapsed = 1.0;
            return true;
        }
        _elapsed = Math.Min(1.0, _elapsed + dt / AiCommandPaletteTokens.ModePillGlideSec);
        double eased = AiCommandPaletteTokens.EaseStandard(_elapsed);
        _pos = _from + (_target - _from) * eased;
        return true;
    }

    public void Paint(DrawingContext dc, Rect box, ArcDesignTokens tokens, bool isDark)
    {
        PaintCount++;
        if (box.Width <= 4f || box.Height <= 4f) return;

        float pad = AiCommandPaletteTokens.ModeTrackPad;
        float trackRadius = box.Height * 0.5f;
        dc.FillRoundRect(new RoundRect(box, trackRadius), tokens.SurfaceMuted);

        float innerW = MathF.Max(2f, box.Width - pad * 2f);
        float innerH = MathF.Max(2f, box.Height - pad * 2f);
        float pillW = innerW * 0.5f;
        float pillX = box.X + pad + (float)_pos * (innerW - pillW);
        float pillY = box.Y + pad;
        var pillRect = new Rect(pillX, pillY, pillW, innerH);
        float pillR = innerH * 0.5f;

        // Subtle shadow + crisp elevated pill fill
        dc.FillRoundRect(new RoundRect(new Rect(pillX, pillY + 1f, pillW, innerH), pillR),
            ArcSpecialAiParts.WithAlpha(Color.Black, isDark ? 0.25f : 0.07f));
        dc.FillRoundRect(new RoundRect(pillRect, pillR), tokens.Surface);
        dc.StrokeRoundRect(new RoundRect(pillRect, pillR),
            ArcSpecialAiParts.WithAlpha(tokens.Border, isDark ? 0.7f : 0.5f), new Stroke(0.75f));
    }
}

/// <summary>
/// Retained zero-DOM-rebuild results viewport engine rendering all three palette views
/// (<see cref="AiCommandPaletteView.Search"/>, <see cref="AiCommandPaletteView.Questions"/>,
/// <see cref="AiCommandPaletteView.Answer"/>) with:
/// <list type="bullet">
///   <item>Gliding active row highlight (130 ms EaseStandard; instant jump when query changes).</item>
///   <item>Match-span highlighting on filtered search commands and tabular keycaps.</item>
///   <item>View crossfade (100 ms out, 160 ms in + 2 px rise; 120 ms Reduced; instant Off).</item>
///   <item>Thinking shimmer (1.4 s OKLCH highlight sweep), source chips (160 ms fade), word-paced streaming with 140 ms per-batch fades, inline [n] citations with bidirectional partner hover lighting, Copy → Check / Regenerate buttons, error state, and animated follow-up action rows (spinner / stroke-drawn check / alert).</item>
/// </list>
/// </summary>
internal sealed partial class AiCommandPaletteResultsEngine
{
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly string[] s_monoFonts = ["JetBrains Mono", "SF Mono", "Menlo", "Consolas", "monospace"];
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    internal sealed class ListEntry
    {
        public bool IsHeading;
        public bool IsEmpty;
        public string Text = string.Empty;
        public AiCommandPaletteRowKind Kind;
        public object? Payload;
        public SvgDocument? Icon;
        public string? Meta;
        public string? Shortcut;
        public bool IsAccent;
        public AiCommandPaletteActionState ActionState;
        public double CheckDrawProgress = 1.0;
        public double CopyFadeProgress = 1.0;
        public List<AiCommandPaletteMatchSpan>? MatchSpans;
        public Rect Bounds;
        public int SelectableIndex = -1;
    }

    internal readonly record struct AnswerWordChunk(AiCommandPaletteWord Word, double BornTime);

    private readonly List<ListEntry> _searchEntries = new(24);
    private readonly List<ListEntry> _questionEntries = new(8);
    private readonly List<ListEntry> _actionEntries = new(8);

    private readonly List<AiCommandPaletteSource> _sources = new(6);
    private readonly List<AnswerWordChunk> _shownWords = new(128);
    private readonly List<Rect> _chipRects = new(6);
    private readonly List<(Rect Bounds, int SourceNumber)> _citationRects = new(24);
    private readonly List<Rect> _rectsScratch = new(8);

    // Gliding highlight state per view
    private int _searchActive = -1;
    private int _questionActive = -1;
    private int _actionActive = -1;
    private float _highlightY;
    private float _highlightFromY;
    private float _highlightToY;
    private double _highlightT = 1.0;
    private bool _highlightVisible;
    private bool _highlightNeedsSnap = true;

    // View crossfade state
    private AiCommandPaletteView _view = AiCommandPaletteView.Search;
    private double _viewFadeT = 1.0; // 0 -> 1 entering current view

    // Answer state
    private string _question = string.Empty;
    private string _modelName = "Claude Sonnet";
    private AiCommandPaletteAnswerState _answerState = AiCommandPaletteAnswerState.Thinking;
    private string? _errorMessage;
    private double _clock;
    private double _shimmerPhase;
    private double _spinnerAngle;
    private double _chipsFadeT = 1.0;
    private double _actionsFadeT = 1.0;

    // Partner citation hover/focus lighting (1-based source number, 0 = none)
    private int _partnerNumber;

    // Copy & Regenerate header buttons in Answer view
    private Rect _copyBtnRect;
    private Rect _regenBtnRect;
    private bool _copyHovered;
    private bool _regenHovered;
    private bool _copyConfirmed;
    private double _copyHoldRemaining;

    // Invoked command notice toast in Search view
    private string? _noticeText;
    private double _noticeRemaining;

    // Scrolling
    private float _scrollY;
    private float _contentHeight;
    private float _viewportHeight = AiCommandPaletteTokens.DefaultResultsHeight;
    private bool _followBottom = true;

    public int PaintCount { get; private set; }
    public AiCommandPaletteView View => _view;
    public int ActiveIndex => GetActiveIndex(_view);
    public float HighlightY => _highlightY;
    public bool IsHighlightGliding => _highlightT < 1.0;
    public int PartnerNumber => _partnerNumber;
    public bool IsCopyConfirmed => _copyConfirmed;
    public float ScrollY => _scrollY;
    public int ShownWordCount => _shownWords.Count;
    public int SourceCount => _sources.Count;
    public int FadingWordCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < _shownWords.Count; i++)
            {
                if (_clock - _shownWords[i].BornTime < AiCommandPaletteTokens.ChunkFadeSec) count++;
            }
            return count;
        }
    }

    public int SelectableRowCount => CountSelectable(EntriesFor(_view));

    public ListEntry? ActiveRow => GetSelectableEntry(EntriesFor(_view), GetActiveIndex(_view));

    public void SetModelName(string modelName) => _modelName = modelName;

    public void SetView(AiCommandPaletteView view, ArcMotionLevel level, bool animate)
    {
        if (_view == view) return;
        _view = view;
        _scrollY = 0f;
        _followBottom = true;
        _highlightNeedsSnap = true;
        _viewFadeT = (!animate || level == ArcMotionLevel.Off) ? 1.0 : 0.0;
    }

    public void SetSearchEntries(List<ListEntry> entries, int activeIndex)
    {
        _searchEntries.Clear();
        _searchEntries.AddRange(entries);
        AssignSelectableIndices(_searchEntries);
        int count = CountSelectable(_searchEntries);
        _searchActive = count == 0 ? -1 : Math.Clamp(activeIndex, 0, count - 1);
        if (_view == AiCommandPaletteView.Search)
        {
            _scrollY = 0f;
            _highlightNeedsSnap = true;
        }
    }

    public void SetQuestionEntries(List<ListEntry> entries, int activeIndex)
    {
        _questionEntries.Clear();
        _questionEntries.AddRange(entries);
        AssignSelectableIndices(_questionEntries);
        int count = CountSelectable(_questionEntries);
        _questionActive = count == 0 ? -1 : Math.Clamp(activeIndex, 0, count - 1);
        if (_view == AiCommandPaletteView.Questions)
        {
            _scrollY = 0f;
            _highlightNeedsSnap = true;
        }
    }

    public void SetActionEntries(List<ListEntry> entries, int activeIndex, ArcMotionLevel level, bool animateIn)
    {
        _actionEntries.Clear();
        _actionEntries.AddRange(entries);
        AssignSelectableIndices(_actionEntries);
        int count = CountSelectable(_actionEntries);
        _actionActive = count == 0 ? -1 : Math.Clamp(activeIndex, -1, count - 1);
        _actionsFadeT = (animateIn && entries.Count > 0 && level == ArcMotionLevel.Full) ? 0.0 : 1.0;
        if (_view == AiCommandPaletteView.Answer)
        {
            _highlightNeedsSnap = true;
        }
    }

    public void BeginAnswer(string question)
    {
        _question = question;
        _answerState = AiCommandPaletteAnswerState.Thinking;
        _errorMessage = null;
        _sources.Clear();
        _shownWords.Clear();
        _actionEntries.Clear();
        _actionActive = -1;
        _partnerNumber = 0;
        _copyConfirmed = false;
        _copyHoldRemaining = 0.0;
        _chipsFadeT = 1.0;
        _actionsFadeT = 1.0;
        _scrollY = 0f;
        _followBottom = true;
    }

    public void SetSources(IReadOnlyList<AiCommandPaletteSource> sources, ArcMotionLevel level)
    {
        _sources.Clear();
        for (int i = 0; i < sources.Count; i++) _sources.Add(sources[i]);
        _chipsFadeT = (_sources.Count > 0 && level == ArcMotionLevel.Full) ? 0.0 : 1.0;
    }

    public void AppendWords(IReadOnlyList<AiCommandPaletteWord> words, ArcMotionLevel level)
    {
        double born = level == ArcMotionLevel.Full ? _clock : _clock - 10.0;
        for (int i = 0; i < words.Count; i++)
        {
            _shownWords.Add(new AnswerWordChunk(words[i], born));
        }
    }

    public void SetAnswerState(AiCommandPaletteAnswerState state, string? error = null)
    {
        _answerState = state;
        _errorMessage = error;
    }

    public void UpdateActionRow(AiCommandPaletteAction action, AiCommandPaletteActionState state, string title, string? meta, ArcMotionLevel level)
    {
        for (int i = 0; i < _actionEntries.Count; i++)
        {
            var e = _actionEntries[i];
            if (ReferenceEquals(e.Payload, action))
            {
                e.ActionState = state;
                e.Text = title;
                e.Meta = meta;
                e.CopyFadeProgress = level == ArcMotionLevel.Full ? 0.0 : 1.0;
                e.CheckDrawProgress = (state == AiCommandPaletteActionState.Done && level == ArcMotionLevel.Full) ? 0.0 : 1.0;
                break;
            }
        }
    }

    public void SetActive(int index, ArcMotionLevel level, bool animate)
    {
        var entries = EntriesFor(_view);
        int count = CountSelectable(entries);
        int clamped = count == 0 ? -1 : Math.Clamp(index, -1, count - 1);
        SetActiveIndex(_view, clamped);

        var row = GetSelectableEntry(entries, clamped);
        if (row is null)
        {
            _highlightVisible = false;
            _highlightT = 1.0;
            return;
        }

        if (row.Bounds.Height > 0f && !_highlightNeedsSnap)
        {
            StartHighlightGlide(row.Bounds.Y, level, animate);
        }
        else
        {
            _highlightNeedsSnap = true;
        }
        EnsureRowVisible(row);
    }

    public bool SetPartner(int number)
    {
        if (_partnerNumber == number) return false;
        _partnerNumber = number;
        return true;
    }

    public bool SetHeaderHover(bool copy, bool regen)
    {
        if (_copyHovered == copy && _regenHovered == regen) return false;
        _copyHovered = copy;
        _regenHovered = regen;
        return true;
    }

    public void TriggerCopyConfirm()
    {
        _copyConfirmed = true;
        _copyHoldRemaining = AiCommandPaletteTokens.CopyHoldSec;
    }

    public void ShowNotice(string text)
    {
        _noticeText = text;
        _noticeRemaining = Compact ? 2 : AiCommandPaletteTokens.NoticeHoldSec;
    }

    public void ScrollBy(float deltaY)
    {
        float maxScroll = MathF.Max(0f, _contentHeight - _viewportHeight);
        float next = Math.Clamp(_scrollY + deltaY, 0f, maxScroll);
        _scrollY = next;
        _followBottom = (maxScroll - _scrollY) <= 8f;
    }

    public ListEntry? GetRowAt(int selectableIndex)
        => GetSelectableEntry(EntriesFor(_view), selectableIndex);

    public AiCommandPaletteSource? GetSourceAt(int zeroBasedIndex)
        => zeroBasedIndex >= 0 && zeroBasedIndex < _sources.Count ? _sources[zeroBasedIndex] : null;

    public AiCommandPaletteHit HitTest(Point local)
    {
        if (_view == AiCommandPaletteView.Answer)
        {
            if (_copyBtnRect.Width > 0f && _copyBtnRect.Contains(local))
                return new(AiCommandPaletteHitKind.CopyAnswer, 0);
            if (_regenBtnRect.Width > 0f && _regenBtnRect.Contains(local))
                return new(AiCommandPaletteHitKind.RegenerateAnswer, 0);

            for (int i = 0; i < _chipRects.Count; i++)
            {
                if (_chipRects[i].Contains(local))
                    return new(AiCommandPaletteHitKind.SourceChip, i);
            }
            for (int i = 0; i < _citationRects.Count; i++)
            {
                if (_citationRects[i].Bounds.Contains(local))
                    return new(AiCommandPaletteHitKind.Citation, _citationRects[i].SourceNumber - 1);
            }
        }

        var entries = EntriesFor(_view);
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (e.SelectableIndex >= 0 && e.Bounds.Height > 0f)
            {
                var visualRect = new Rect(e.Bounds.X, e.Bounds.Y - _scrollY, e.Bounds.Width, e.Bounds.Height);
                if (visualRect.Contains(local))
                {
                    return new(AiCommandPaletteHitKind.Row, e.SelectableIndex);
                }
            }
        }
        return new(AiCommandPaletteHitKind.None, -1);
    }

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (_copyConfirmed && _copyHoldRemaining > 0.0) return true;
        if (_noticeRemaining > 0.0) return true;
        if (_viewFadeT < 1.0) return true;
        if (_view == AiCommandPaletteView.Answer && _answerState == AiCommandPaletteAnswerState.Thinking && level == ArcMotionLevel.Full)
            return true;
        if (level == ArcMotionLevel.Full)
        {
            if (_highlightT < 1.0) return true;
            if (_chipsFadeT < 1.0 || _actionsFadeT < 1.0) return true;
            if (FadingWordCount > 0) return true;
            for (int i = 0; i < _actionEntries.Count; i++)
            {
                var a = _actionEntries[i];
                if (a.ActionState == AiCommandPaletteActionState.Running) return true;
                if (a.CheckDrawProgress < 1.0 || a.CopyFadeProgress < 1.0) return true;
            }
        }
        return false;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        _clock += dt;
        bool dirty = false;

        if (_copyConfirmed && _copyHoldRemaining > 0.0)
        {
            _copyHoldRemaining -= dt;
            if (_copyHoldRemaining <= 0.0)
            {
                _copyConfirmed = false;
                _copyHoldRemaining = 0.0;
            }
            dirty = true;
        }

        if (_noticeRemaining > 0.0)
        {
            _noticeRemaining -= dt;
            if (_noticeRemaining <= 0.0)
            {
                _noticeRemaining = 0.0;
                _noticeText = null;
            }
            dirty = true;
        }

        if (_viewFadeT < 1.0)
        {
            double dur = level == ArcMotionLevel.Full ? AiCommandPaletteTokens.ViewInSec
                : level == ArcMotionLevel.Reduced ? AiCommandPaletteTokens.ViewReducedSec
                : 0.001;
            _viewFadeT = level == ArcMotionLevel.Off ? 1.0 : Math.Min(1.0, _viewFadeT + dt / dur);
            dirty = true;
        }

        if (_highlightT < 1.0)
        {
            if (level != ArcMotionLevel.Full)
            {
                _highlightY = _highlightToY;
                _highlightT = 1.0;
            }
            else
            {
                _highlightT = Math.Min(1.0, _highlightT + dt / AiCommandPaletteTokens.HighlightGlideSec);
                float eased = (float)AiCommandPaletteTokens.EaseStandard(_highlightT);
                _highlightY = AiCommandPaletteTokens.Lerp(_highlightFromY, _highlightToY, eased);
            }
            dirty = true;
        }

        if (_chipsFadeT < 1.0)
        {
            _chipsFadeT = level == ArcMotionLevel.Full
                ? Math.Min(1.0, _chipsFadeT + dt / AiCommandPaletteTokens.ChipsFadeSec)
                : 1.0;
            dirty = true;
        }

        if (_actionsFadeT < 1.0)
        {
            _actionsFadeT = level == ArcMotionLevel.Full
                ? Math.Min(1.0, _actionsFadeT + dt / AiCommandPaletteTokens.ActionsFadeSec)
                : 1.0;
            dirty = true;
        }

        if (_view == AiCommandPaletteView.Answer && _answerState == AiCommandPaletteAnswerState.Thinking && level == ArcMotionLevel.Full)
        {
            _shimmerPhase = (_shimmerPhase + dt / AiCommandPaletteTokens.ShimmerPeriodSec) % 1.0;
            dirty = true;
        }

        if (level == ArcMotionLevel.Full && FadingWordCount > 0)
        {
            dirty = true;
        }

        bool anyRunning = false;
        for (int i = 0; i < _actionEntries.Count; i++)
        {
            var a = _actionEntries[i];
            if (a.ActionState == AiCommandPaletteActionState.Running) anyRunning = true;
            if (a.CheckDrawProgress < 1.0)
            {
                a.CheckDrawProgress = level == ArcMotionLevel.Full
                    ? Math.Min(1.0, a.CheckDrawProgress + dt / AiCommandPaletteTokens.CheckDrawSec)
                    : 1.0;
                dirty = true;
            }
            if (a.CopyFadeProgress < 1.0)
            {
                a.CopyFadeProgress = level == ArcMotionLevel.Full
                    ? Math.Min(1.0, a.CopyFadeProgress + dt / AiCommandPaletteTokens.ActionCopyInSec)
                    : 1.0;
                dirty = true;
            }
        }
        if (anyRunning && level == ArcMotionLevel.Full)
        {
            _spinnerAngle = (_spinnerAngle + dt * Math.PI * 2.0 / AiCommandPaletteTokens.SpinnerPeriodSec) % (Math.PI * 2.0);
            dirty = true;
        }

        return dirty;
    }

    public void Paint(DrawingContext dc, Rect box, TextEngine engine, ArcDesignTokens tokens, bool isDark, ArcMotionLevel level, AiCommandPaletteLabels labels)
    {
        PaintCount++;
        if (box.Width <= 4f || box.Height <= 4f) return;
        _viewportHeight = box.Height;

        dc.Save();
        dc.ClipRect(box);
        dc.Translate(box.X, box.Y);

        float viewOpacity = (float)AiCommandPaletteTokens.EaseEnter(_viewFadeT);
        float riseY = level == ArcMotionLevel.Full ? AiCommandPaletteTokens.ViewRisePx * (1f - viewOpacity) : 0f;
        if (riseY > 0.01f)
        {
            dc.Translate(0f, riseY);
        }

        _chipRects.Clear();
        _citationRects.Clear();
        _copyBtnRect = default;
        _regenBtnRect = default;

        if (Compact)
        {
            if (viewOpacity < .999f) dc.PushLayer(new LayerOptions(viewOpacity));
            PaintCompact(dc, box.Width, engine, tokens, isDark, level, labels);
            if (viewOpacity < .999f) dc.PopLayer();
            dc.Restore();
            return;
        }

        switch (_view)
        {
            case AiCommandPaletteView.Search:
                PaintListView(dc, box.Width, box.Height, _searchEntries, _searchActive, engine, tokens, isDark, level, viewOpacity);
                PaintNoticeToast(dc, box.Width, box.Height, engine, tokens, isDark, viewOpacity);
                break;

            case AiCommandPaletteView.Questions:
                PaintListView(dc, box.Width, box.Height, _questionEntries, _questionActive, engine, tokens, isDark, level, viewOpacity);
                break;

            case AiCommandPaletteView.Answer:
                PaintAnswerView(dc, box.Width, box.Height, engine, tokens, isDark, level, labels, viewOpacity);
                break;
        }

        dc.Restore();
    }

    private void PaintListView(
        DrawingContext dc,
        float width,
        float height,
        List<ListEntry> entries,
        int activeIndex,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        ArcMotionLevel level,
        float opacity)
    {
        float padX = AiCommandPaletteTokens.ResultsPadX;
        float rowW = MathF.Max(40f, width - padX * 2f);
        float y = AiCommandPaletteTokens.ResultsPadTop;

        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            float h = e.IsHeading ? AiCommandPaletteTokens.GroupHeadingHeight
                : e.IsEmpty ? 34f
                : AiCommandPaletteTokens.RowHeight;
            e.Bounds = new Rect(padX, y, rowW, h);
            y += h;
        }
        _contentHeight = y + AiCommandPaletteTokens.ResultsPadBottom;
        ClampScroll();

        // Snap highlight if list just rebuilt or view switched
        var activeEntry = GetSelectableEntry(entries, activeIndex);
        if (activeEntry is not null)
        {
            if (_highlightNeedsSnap || !_highlightVisible)
            {
                _highlightY = activeEntry.Bounds.Y;
                _highlightFromY = _highlightY;
                _highlightToY = _highlightY;
                _highlightT = 1.0;
                _highlightVisible = true;
                _highlightNeedsSnap = false;
            }
        }
        else
        {
            _highlightVisible = false;
            _highlightNeedsSnap = false;
        }

        dc.Save();
        dc.Translate(0f, -_scrollY);

        // Gliding highlight pill behind active row
        if (_highlightVisible && activeEntry is not null)
        {
            var hlColor = ArcSpecialAiParts.WithAlpha(
                AiCommandPaletteTokens.RowHighlightFill(tokens, isDark),
                AiCommandPaletteTokens.RowHighlightFill(tokens, isDark).A * opacity);
            dc.FillRoundRect(
                new RoundRect(new Rect(padX, _highlightY, rowW, AiCommandPaletteTokens.RowHeight), AiCommandPaletteTokens.RowRadius),
                hlColor);
        }

        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            float visualTop = e.Bounds.Y - _scrollY;
            if (visualTop + e.Bounds.Height < -8f || visualTop > height + 8f) continue;

            if (e.IsHeading)
            {
                PaintGroupHeading(dc, e, engine, tokens, opacity);
            }
            else if (e.IsEmpty)
            {
                PaintEmptyLine(dc, e, engine, tokens, opacity);
            }
            else
            {
                bool isActive = e.SelectableIndex == activeIndex;
                PaintRow(dc, e, isActive, engine, tokens, isDark, opacity);
            }
        }

        dc.Restore();
    }

    private void PaintAnswerView(
        DrawingContext dc,
        float width,
        float height,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        ArcMotionLevel level,
        AiCommandPaletteLabels labels,
        float opacity)
    {
        float padX = AiCommandPaletteTokens.AnswerPadX;
        float contentW = MathF.Max(80f, width - padX * 2f);
        float y = AiCommandPaletteTokens.AnswerPadTop;

        dc.Save();
        dc.Translate(0f, -_scrollY);

        // 1. Question header + right-aligned Copy / Regenerate action buttons
        float actionBtnsW = (_answerState is AiCommandPaletteAnswerState.Done or AiCommandPaletteAnswerState.Failed) ? 62f : 0f;
        var qPara = MakePara(AiCommandPaletteTokens.QuestionFontSize, FontWeight.SemiBold,
            ArcSpecialAiParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * opacity), maxLines: 2);
        var qLayout = engine.CreateLayout(_question, qPara, MathF.Max(60f, contentW - actionBtnsW));
        qLayout.Paint(dc, new Point(padX, y));

        if (_answerState is AiCommandPaletteAnswerState.Done or AiCommandPaletteAnswerState.Failed)
        {
            float btnSize = 26f;
            float regenX = padX + contentW - btnSize;
            float copyX = regenX - btnSize - 4f;
            float btnY = y - 2f;

            if (_answerState == AiCommandPaletteAnswerState.Done)
            {
                _copyBtnRect = new Rect(copyX, btnY - _scrollY, btnSize, btnSize);
                if (_copyHovered || _copyConfirmed)
                {
                    dc.FillRoundRect(new RoundRect(new Rect(copyX, btnY, btnSize, btnSize), 6f),
                        _copyConfirmed
                            ? ArcSpecialAiParts.WithAlpha(tokens.Success, isDark ? 0.20f : 0.12f)
                            : AiCommandPaletteTokens.RowHighlightFill(tokens, isDark));
                }
                var copyCol = _copyConfirmed ? tokens.Success : (_copyHovered ? tokens.Foreground : tokens.TextMuted);
                AiCommandPaletteGlyphs.Paint(dc, _copyConfirmed ? ArcIcons.Check : ArcIcons.Copy,
                    copyX + 6f, btnY + 6f, 14f, ArcSpecialAiParts.WithAlpha(copyCol, copyCol.A * opacity), 1.6f);
            }

            _regenBtnRect = new Rect(regenX, btnY - _scrollY, btnSize, btnSize);
            if (_regenHovered)
            {
                dc.FillRoundRect(new RoundRect(new Rect(regenX, btnY, btnSize, btnSize), 6f),
                    AiCommandPaletteTokens.RowHighlightFill(tokens, isDark));
            }
            var regenCol = _regenHovered ? tokens.Foreground : tokens.TextMuted;
            AiCommandPaletteGlyphs.Paint(dc, ArcIcons.RotateCcw,
                regenX + 6f, btnY + 6f, 14f, ArcSpecialAiParts.WithAlpha(regenCol, regenCol.A * opacity), 1.6f);
        }

        y += MathF.Max(AiCommandPaletteTokens.QuestionLineHeight, qLayout.Height) + 6f;

        // 2. Model meta row + Thinking shimmer
        float metaX = padX;
        AiCommandPaletteGlyphs.Paint(dc, ArcIcons.Sparkles, metaX, y + 2f, 13f,
            ArcSpecialAiParts.WithAlpha(tokens.Accent, tokens.Accent.A * opacity), 1.6f);
        metaX += 18f;

        if (!string.IsNullOrEmpty(_modelName))
        {
            var mLayout = engine.CreateLayout(_modelName, MakePara(12f, FontWeight.Medium,
                ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * opacity), maxLines: 1), float.PositiveInfinity);
            mLayout.Paint(dc, new Point(metaX, y));
            metaX += mLayout.Width + 6f;
        }

        if (_answerState == AiCommandPaletteAnswerState.Thinking)
        {
            var dotLayout = engine.CreateLayout("·", MakePara(12f, FontWeight.Normal,
                ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * opacity * 0.7f), maxLines: 1), float.PositiveInfinity);
            dotLayout.Paint(dc, new Point(metaX, y));
            metaX += dotLayout.Width + 6f;

            PaintThinkingShimmer(dc, labels.Thinking, metaX, y, engine, tokens, isDark, level, opacity);
        }

        y += 22f;

        // 3. Numbered source chips (160 ms fade-in)
        if (_sources.Count > 0)
        {
            float chipAlpha = opacity * (float)AiCommandPaletteTokens.EaseStandard(_chipsFadeT);
            y = PaintSourceChips(dc, padX, y + 4f, contentW, engine, tokens, isDark, chipAlpha);
            y += AiCommandPaletteTokens.SectionGap;
        }
        else
        {
            y += 6f;
        }

        // 4. Streamed answer text with 140 ms per-batch fades & inline [n] citations
        if (_shownWords.Count > 0)
        {
            y = PaintAnswerText(dc, padX, y, contentW, engine, tokens, isDark, level, opacity);
            y += AiCommandPaletteTokens.SectionGap;
        }

        // 5. Error well (if Failed)
        if (_answerState == AiCommandPaletteAnswerState.Failed)
        {
            float wellH = string.IsNullOrEmpty(_errorMessage) ? 44f : 62f;
            var wellRect = new Rect(padX, y, contentW, wellH);
            dc.FillRoundRect(new RoundRect(wellRect, 10f), ArcSpecialAiParts.WithAlpha(tokens.Danger, isDark ? 0.14f : 0.08f));
            dc.StrokeRoundRect(new RoundRect(wellRect, 10f), ArcSpecialAiParts.WithAlpha(tokens.Danger, isDark ? 0.35f : 0.25f), new Stroke(1f));
            AiCommandPaletteGlyphs.Paint(dc, ArcIcons.CircleAlert, padX + 12f, y + 13f, 16f,
                ArcSpecialAiParts.WithAlpha(tokens.Danger, opacity), 1.6f);

            var errTitle = engine.CreateLayout(labels.AnswerFailed, MakePara(13f, FontWeight.SemiBold,
                ArcSpecialAiParts.WithAlpha(tokens.Danger, opacity), maxLines: 1), contentW - 44f);
            errTitle.Paint(dc, new Point(padX + 36f, y + 12f));

            if (!string.IsNullOrEmpty(_errorMessage))
            {
                var errSub = engine.CreateLayout(_errorMessage, MakePara(12f, FontWeight.Normal,
                    ArcSpecialAiParts.WithAlpha(tokens.TextMuted, opacity), maxLines: 1), contentW - 44f);
                errSub.Paint(dc, new Point(padX + 36f, y + 32f));
            }
            y += wellH + 10f;
        }

        // 6. Suggested actions / Retry row list
        if (_actionEntries.Count > 0)
        {
            float actAlpha = opacity * (float)AiCommandPaletteTokens.EaseStandard(_actionsFadeT);
            float listPadX = AiCommandPaletteTokens.ResultsPadX;
            float rowW = MathF.Max(40f, width - listPadX * 2f);

            for (int i = 0; i < _actionEntries.Count; i++)
            {
                var e = _actionEntries[i];
                float h = e.IsHeading ? AiCommandPaletteTokens.GroupHeadingHeight : AiCommandPaletteTokens.RowHeight;
                e.Bounds = new Rect(listPadX, y, rowW, h);
                y += h;
            }

            var activeEntry = GetSelectableEntry(_actionEntries, _actionActive);
            if (activeEntry is not null)
            {
                if (_highlightNeedsSnap || !_highlightVisible)
                {
                    _highlightY = activeEntry.Bounds.Y;
                    _highlightFromY = _highlightY;
                    _highlightToY = _highlightY;
                    _highlightT = 1.0;
                    _highlightVisible = true;
                    _highlightNeedsSnap = false;
                }
                var hl = AiCommandPaletteTokens.RowHighlightFill(tokens, isDark);
                dc.FillRoundRect(
                    new RoundRect(new Rect(listPadX, _highlightY, rowW, AiCommandPaletteTokens.RowHeight), AiCommandPaletteTokens.RowRadius),
                    ArcSpecialAiParts.WithAlpha(hl, hl.A * actAlpha));
            }

            for (int i = 0; i < _actionEntries.Count; i++)
            {
                var e = _actionEntries[i];
                if (e.IsHeading)
                {
                    PaintGroupHeading(dc, e, engine, tokens, actAlpha);
                }
                else
                {
                    PaintRow(dc, e, e.SelectableIndex == _actionActive, engine, tokens, isDark, actAlpha);
                }
            }
        }

        _contentHeight = y + AiCommandPaletteTokens.AnswerPadBottom + 8f;
        float maxScroll = MathF.Max(0f, _contentHeight - height);
        if (_followBottom && _answerState == AiCommandPaletteAnswerState.Streaming && maxScroll > _scrollY)
        {
            _scrollY = maxScroll;
        }
        else
        {
            ClampScroll();
        }

        dc.Restore();
    }

    private void PaintThinkingShimmer(
        DrawingContext dc,
        string text,
        float x,
        float y,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        ArcMotionLevel level,
        float opacity)
    {
        var baseCol = AiCommandPaletteTokens.ShimmerBase(tokens, isDark);
        if (level != ArcMotionLevel.Full)
        {
            var lay = engine.CreateLayout(text, MakePara(12f, FontWeight.Medium,
                ArcSpecialAiParts.WithAlpha(baseCol, baseCol.A * opacity), maxLines: 1), float.PositiveInfinity);
            lay.Paint(dc, new Point(x, y));
            return;
        }

        var hiCol = AiCommandPaletteTokens.ShimmerHighlight(tokens, isDark);
        float sweepCenter = (float)(_shimmerPhase * (text.Length + 8) - 4.0);
        float curX = x;
        for (int i = 0; i < text.Length; i++)
        {
            float dist = MathF.Abs(i - sweepCenter);
            float weight = Math.Clamp(1f - dist / 4.2f, 0f, 1f);
            weight = weight * weight * (3f - 2f * weight);
            var col = AiCommandPaletteTokens.LerpColor(baseCol, hiCol, weight);
            col = ArcSpecialAiParts.WithAlpha(col, col.A * opacity);
            var chLay = engine.CreateLayout(text[i].ToString(), MakePara(12f, FontWeight.Medium, col, maxLines: 1), float.PositiveInfinity);
            chLay.Paint(dc, new Point(curX, y));
            curX += chLay.Width;
        }
    }

    private float PaintSourceChips(
        DrawingContext dc,
        float startX,
        float startY,
        float maxWidth,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        float opacity)
    {
        float x = startX;
        float y = startY;
        float chipH = AiCommandPaletteTokens.ChipHeight;
        float gap = AiCommandPaletteTokens.ChipGap;

        for (int i = 0; i < _sources.Count; i++)
        {
            var src = _sources[i];
            int num = i + 1;
            bool partner = _partnerNumber == num;

            var titleLay = engine.CreateLayout(src.Title, MakePara(AiCommandPaletteTokens.ChipFontSize, FontWeight.Medium,
                ArcSpecialAiParts.WithAlpha(partner ? tokens.Accent : tokens.Foreground, opacity), maxLines: 1), float.PositiveInfinity);
            float chipW = AiCommandPaletteTokens.ChipPadLeft + AiCommandPaletteTokens.ChipNumberSize + 5f
                + AiCommandPaletteTokens.ChipMarkSize + 5f + titleLay.Width + AiCommandPaletteTokens.ChipPadRight;
            chipW = MathF.Min(chipW, maxWidth);

            if (x > startX && x + chipW > startX + maxWidth)
            {
                x = startX;
                y += chipH + gap;
            }

            var rect = new Rect(x, y, chipW, chipH);
            _chipRects.Add(new Rect(x, y - _scrollY, chipW, chipH));

            var bg = partner
                ? AiCommandPaletteTokens.PartnerFill(tokens, isDark)
                : tokens.SurfaceMuted;
            var border = partner
                ? AiCommandPaletteTokens.PartnerBorder(tokens, isDark)
                : tokens.Border;

            dc.FillRoundRect(new RoundRect(rect, chipH * 0.5f), ArcSpecialAiParts.WithAlpha(bg, bg.A * opacity));
            dc.StrokeRoundRect(new RoundRect(rect, chipH * 0.5f), ArcSpecialAiParts.WithAlpha(border, border.A * opacity), new Stroke(1f));

            // Number circle badge
            float numSize = AiCommandPaletteTokens.ChipNumberSize;
            float numX = x + AiCommandPaletteTokens.ChipPadLeft;
            float numY = y + (chipH - numSize) * 0.5f;
            var numBg = partner ? tokens.Accent : tokens.Surface;
            var numFg = partner ? Color.White : tokens.TextMuted;
            dc.FillRoundRect(new RoundRect(new Rect(numX, numY, numSize, numSize), numSize * 0.5f),
                ArcSpecialAiParts.WithAlpha(numBg, numBg.A * opacity));
            var numLay = engine.CreateLayout(num.ToString(CultureInfo.InvariantCulture),
                MakePara(10.5f, FontWeight.SemiBold, ArcSpecialAiParts.WithAlpha(numFg, opacity), maxLines: 1, tabular: true),
                float.PositiveInfinity);
            numLay.Paint(dc, new Point(numX + (numSize - numLay.Width) * 0.5f, numY + (numSize - numLay.Height) * 0.5f));

            // Source mark
            float markX = numX + numSize + 5f;
            float markY = y + (chipH - AiCommandPaletteTokens.ChipMarkSize) * 0.5f;
            var markCol = partner ? tokens.Accent : tokens.TextMuted;
            AiCommandPaletteGlyphs.Paint(dc, src.Mark ?? ArcIcons.FileText, markX, markY, AiCommandPaletteTokens.ChipMarkSize,
                ArcSpecialAiParts.WithAlpha(markCol, markCol.A * opacity), 1.5f);

            // Title
            titleLay.Paint(dc, new Point(markX + AiCommandPaletteTokens.ChipMarkSize + 5f, y + (chipH - titleLay.Height) * 0.5f));

            x += chipW + gap;
        }
        return y + chipH;
    }

    private readonly record struct LayoutCacheKey(string Text, int SizeTenths, FontWeight Weight, int WidthPx, bool Mono, bool Tabular);
    private static readonly object s_layoutCacheLock = new();
    private static TextEngine? s_layoutCacheEngine;
    private static readonly Dictionary<LayoutCacheKey, TextLayout> s_layoutCache = new(128);
    private static readonly Stroke s_chipBorderStroke = new(1f);
    private static readonly Stroke s_keycapBorderStroke = new(0.75f);
    private static readonly Stroke s_checkStroke = new(1.9f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_toastCheckStroke = new(1.8f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly string[] s_smallNumbers =
    [
        "0", "1", "2", "3", "4", "5", "6", "7", "8", "9",
        "10", "11", "12", "13", "14", "15", "16",
    ];

    internal static string IntString(int n)
        => (uint)n < (uint)s_smallNumbers.Length ? s_smallNumbers[n] : n.ToString(CultureInfo.InvariantCulture);

    internal static TextLayout GetCachedLayout(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        float maxWidth,
        bool mono = false,
        bool tabular = false)
    {
        int sizeTenths = (int)MathF.Round(fontSize * 10f);
        int widthPx = float.IsFinite(maxWidth) ? (int)MathF.Round(maxWidth) : -1;
        var key = new LayoutCacheKey(text, sizeTenths, weight, widthPx, mono, tabular);
        lock (s_layoutCacheLock)
        {
            if (!ReferenceEquals(s_layoutCacheEngine, engine))
            {
                s_layoutCacheEngine = engine;
                s_layoutCache.Clear();
            }
            if (s_layoutCache.TryGetValue(key, out var cached))
            {
                return cached;
            }
        }

        var lay = engine.CreateLayout(text, MakePara(fontSize, weight, Color.Black, maxLines: 1, mono: mono, tabular: tabular), maxWidth);
        lock (s_layoutCacheLock)
        {
            if (ReferenceEquals(s_layoutCacheEngine, engine))
            {
                if (s_layoutCache.Count >= 512) s_layoutCache.Clear();
                s_layoutCache[key] = lay;
            }
        }
        return lay;
    }

    private float PaintAnswerText(
        DrawingContext dc,
        float startX,
        float startY,
        float maxWidth,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        ArcMotionLevel level,
        float viewOpacity)
    {
        float x = startX;
        float y = startY;
        float lineH = Compact ? 20.15f : AiCommandPaletteTokens.AnswerLineHeight;
        float wordGap = Compact ? 3.25f : AiCommandPaletteTokens.AnswerWordGap;
        float fontSize = Compact ? 13f : AiCommandPaletteTokens.AnswerFontSize;
        float citationMinWidth = Compact ? 15f : AiCommandPaletteTokens.CitationMinWidth;
        float citationPad = Compact ? 3f : AiCommandPaletteTokens.CitationPadX;
        bool lineUsed = false;

        for (int i = 0; i < _shownWords.Count; i++)
        {
            var chunk = _shownWords[i];
            if (chunk.Word.IsBreak)
            {
                if (lineUsed)
                {
                    y += lineH + AiCommandPaletteTokens.AnswerParagraphGap;
                }
                x = startX;
                lineUsed = false;
                continue;
            }

            float wordFade = level == ArcMotionLevel.Full
                ? (float)AiCommandPaletteTokens.EaseStandard((_clock - chunk.BornTime) / AiCommandPaletteTokens.ChunkFadeSec)
                : 1f;
            float alpha = viewOpacity * wordFade;

            var parts = AiCommandPaletteCitations.Split(chunk.Word.Text, _sources.Count);
            float wordWidth = 0f;
            for (int p = 0; p < parts.Count; p++)
            {
                var part = parts[p];
                if (part.Number == 0)
                {
                    var lay = GetCachedLayout(engine, part.Text, fontSize, FontWeight.Normal, float.PositiveInfinity);
                    wordWidth += lay.Width;
                }
                else
                {
                    var numLay = GetCachedLayout(engine, IntString(part.Number), AiCommandPaletteTokens.CitationFontSize, FontWeight.SemiBold, float.PositiveInfinity, tabular: true);
                    wordWidth += AiCommandPaletteTokens.CitationMarginLeft
                        + MathF.Max(citationMinWidth, numLay.Width + citationPad * 2f);
                }
            }

            float gap = lineUsed ? wordGap : 0f;
            if (lineUsed && x + gap + wordWidth > startX + maxWidth)
            {
                y += lineH;
                x = startX;
                gap = 0f;
            }
            x += gap;

            for (int p = 0; p < parts.Count; p++)
            {
                var part = parts[p];
                if (part.Number == 0)
                {
                    var lay = GetCachedLayout(engine, part.Text, fontSize, FontWeight.Normal, float.PositiveInfinity);
                    lay.Paint(dc, new Point(x, y + (lineH - lay.Height) * 0.5f), new Paint(ArcSpecialAiParts.WithAlpha(tokens.Foreground, alpha)));
                    x += lay.Width;
                }
                else
                {
                    bool partner = _partnerNumber == part.Number;
                    string numStr = IntString(part.Number);
                    var numCol = Compact ? (partner ? tokens.Accent : tokens.TextSecondary)
                        : partner ? Color.White : tokens.Accent;
                    var numLay = GetCachedLayout(engine, numStr, AiCommandPaletteTokens.CitationFontSize, FontWeight.SemiBold, float.PositiveInfinity, tabular: true);

                    float citW = MathF.Max(citationMinWidth, numLay.Width + citationPad * 2f);
                    float citH = Compact ? 15f : AiCommandPaletteTokens.CitationHeight;
                    float citX = x + AiCommandPaletteTokens.CitationMarginLeft;
                    float citY = y + (lineH - citH) * 0.5f;
                    var citRect = new Rect(citX, citY, citW, citH);
                    _citationRects.Add((new Rect(citX, citY - _scrollY, citW, citH), part.Number));

                    var bg = Compact ? (partner ? AiCommandPaletteTokens.AccentHighlightFill(tokens, isDark) : tokens.SurfaceMuted)
                        : partner ? tokens.Accent : AiCommandPaletteTokens.AccentHighlightFill(tokens, isDark);
                    dc.FillRoundRect(new RoundRect(citRect, citH * 0.5f), ArcSpecialAiParts.WithAlpha(bg, bg.A * alpha));
                    numLay.Paint(dc, new Point(citX + (citW - numLay.Width) * 0.5f, citY + (citH - numLay.Height) * 0.5f),
                        new Paint(ArcSpecialAiParts.WithAlpha(numCol, alpha)));
                    x = citX + citW;
                }
            }
            lineUsed = true;
        }

        return lineUsed ? y + lineH : y;
    }

    private void PaintGroupHeading(DrawingContext dc, ListEntry e, TextEngine engine, ArcDesignTokens tokens, float opacity)
    {
        var lay = GetCachedLayout(engine, e.Text, 11.5f, FontWeight.SemiBold, e.Bounds.Width - 20f);
        lay.Paint(dc, new Point(e.Bounds.X + AiCommandPaletteTokens.GroupHeadingPadX, e.Bounds.Y + AiCommandPaletteTokens.GroupHeadingPadTop),
            new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * opacity)));
    }

    private void PaintEmptyLine(DrawingContext dc, ListEntry e, TextEngine engine, ArcDesignTokens tokens, float opacity)
    {
        var lay = GetCachedLayout(engine, e.Text, 13f, FontWeight.Normal, e.Bounds.Width - 20f);
        lay.Paint(dc, new Point(e.Bounds.X + AiCommandPaletteTokens.EmptyPadX, e.Bounds.Y + 8f),
            new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * opacity)));
    }

    private void PaintRow(
        DrawingContext dc,
        ListEntry e,
        bool isActive,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        float opacity)
    {
        float rowAlpha = opacity * (float)AiCommandPaletteTokens.EaseStandard(e.CopyFadeProgress);
        float x = e.Bounds.X + AiCommandPaletteTokens.RowPadX;
        float rightX = e.Bounds.X + e.Bounds.Width - AiCommandPaletteTokens.RowPadX;
        float cy = e.Bounds.Y + e.Bounds.Height * 0.5f;

        // Trailing: either action status icon or shortcut keycaps
        float trailingW = 0f;
        if (e.Kind == AiCommandPaletteRowKind.Action && e.ActionState != AiCommandPaletteActionState.Idle)
        {
            trailingW = 22f;
            float iconSize = 15f;
            float ix = rightX - iconSize;
            float iy = cy - iconSize * 0.5f;
            switch (e.ActionState)
            {
                case AiCommandPaletteActionState.Running:
                    AiCommandPaletteGlyphs.PaintSpinner(dc, ix, iy, iconSize,
                        ArcSpecialAiParts.WithAlpha(tokens.TextMuted, opacity), _spinnerAngle);
                    break;
                case AiCommandPaletteActionState.Done:
                    AiCommandPaletteGlyphs.PaintCheck(dc, ix, iy, iconSize,
                        ArcSpecialAiParts.WithAlpha(tokens.Success, opacity),
                        s_checkStroke, (float)e.CheckDrawProgress);
                    break;
                case AiCommandPaletteActionState.Failed:
                    AiCommandPaletteGlyphs.Paint(dc, ArcIcons.CircleAlert, ix, iy, iconSize,
                        ArcSpecialAiParts.WithAlpha(tokens.Danger, opacity), 1.7f);
                    break;
            }
        }
        else if (!string.IsNullOrWhiteSpace(e.Shortcut))
        {
            trailingW = PaintKeycaps(dc, e.Shortcut, rightX, cy, engine, tokens, isDark, opacity) + 8f;
        }

        // Leading 16px icon
        var iconColor = e.ActionState == AiCommandPaletteActionState.Done ? tokens.Success
            : e.ActionState == AiCommandPaletteActionState.Failed ? tokens.Danger
            : e.IsAccent ? tokens.Accent
            : isActive ? tokens.Foreground
            : tokens.TextMuted;

        AiCommandPaletteGlyphs.Paint(dc, e.Icon, x, cy - AiCommandPaletteTokens.RowIconSize * 0.5f,
            AiCommandPaletteTokens.RowIconSize, ArcSpecialAiParts.WithAlpha(iconColor, iconColor.A * opacity), 1.6f);
        x += AiCommandPaletteTokens.RowIconSize + AiCommandPaletteTokens.RowIconGap;

        float availTextW = MathF.Max(24f, rightX - trailingW - x);

        // Label (with optional query match highlight spans)
        var titleColor = e.ActionState == AiCommandPaletteActionState.Done ? tokens.Success
            : e.ActionState == AiCommandPaletteActionState.Failed ? tokens.Danger
            : e.IsAccent ? tokens.Accent
            : tokens.Foreground;
        var titleLay = GetCachedLayout(engine, e.Text, 13.5f, FontWeight.Medium, availTextW);
        float titleY = cy - titleLay.Height * 0.5f;

        if (e.MatchSpans is { Count: > 0 } spans && !e.IsAccent)
        {
            var hlBg = AiCommandPaletteTokens.AccentHighlightFill(tokens, isDark);
            hlBg = ArcSpecialAiParts.WithAlpha(hlBg, hlBg.A * rowAlpha);
            for (int s = 0; s < spans.Count; s++)
            {
                var sp = spans[s];
                _rectsScratch.Clear();
                titleLay.GetSelectionRects(new TextRange(sp.Start, sp.Start + sp.Length), _rectsScratch);
                for (int r = 0; r < _rectsScratch.Count; r++)
                {
                    var rr = _rectsScratch[r];
                    dc.FillRoundRect(new RoundRect(new Rect(x + rr.X - 1f, titleY + rr.Y, rr.Width + 2f, rr.Height), 3f), hlBg);
                }
            }
        }
        titleLay.Paint(dc, new Point(x, titleY), new Paint(ArcSpecialAiParts.WithAlpha(titleColor, titleColor.A * rowAlpha)));

        // Quiet meta text (truncates before label does)
        if (!string.IsNullOrEmpty(e.Meta))
        {
            float metaX = x + MathF.Min(titleLay.Width, availTextW) + AiCommandPaletteTokens.RowMetaGap;
            float metaAvail = rightX - trailingW - metaX;
            if (metaAvail > 24f)
            {
                var metaLay = GetCachedLayout(engine, e.Meta, 12f, FontWeight.Normal, metaAvail);
                metaLay.Paint(dc, new Point(metaX, cy - metaLay.Height * 0.5f),
                    new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * rowAlpha)));
            }
        }
    }

    private void PaintNoticeToast(
        DrawingContext dc,
        float width,
        float height,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        float opacity)
    {
        if (string.IsNullOrEmpty(_noticeText) || _noticeRemaining <= 0.0) return;
        float fade = (float)Math.Clamp(_noticeRemaining / 0.25, 0.0, 1.0) * opacity;
        var lay = GetCachedLayout(engine, _noticeText, 12f, FontWeight.Medium, width - 56f);
        float pillW = lay.Width + 36f;
        float pillH = 28f;
        float px = width - pillW - 12f;
        float py = height - pillH - 10f;
        var rect = new Rect(px, py, pillW, pillH);
        dc.FillRoundRect(new RoundRect(rect, 8f), ArcSpecialAiParts.WithAlpha(tokens.Success, (isDark ? 0.20f : 0.12f) * fade));
        dc.StrokeRoundRect(new RoundRect(rect, 8f), ArcSpecialAiParts.WithAlpha(tokens.Success, 0.35f * fade), s_chipBorderStroke);
        AiCommandPaletteGlyphs.PaintCheck(dc, px + 10f, py + 7f, 14f, ArcSpecialAiParts.WithAlpha(tokens.Success, fade),
            s_toastCheckStroke, 1f);
        lay.Paint(dc, new Point(px + 28f, py + (pillH - lay.Height) * 0.5f), new Paint(ArcSpecialAiParts.WithAlpha(tokens.Success, fade)));
    }

    internal static float PaintKeycaps(
        DrawingContext dc,
        string keys,
        float rightEdgeX,
        float centerY,
        TextEngine engine,
        ArcDesignTokens tokens,
        bool isDark,
        float opacity)
    {
        var parts = keys.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return 0f;

        float totalW = 0f;
        float h = AiCommandPaletteTokens.KeycapHeight;
        var fill = ArcSpecialAiParts.WithAlpha(AiCommandPaletteTokens.KeycapFill(tokens, isDark),
            AiCommandPaletteTokens.KeycapFill(tokens, isDark).A * opacity);
        var border = ArcSpecialAiParts.WithAlpha(AiCommandPaletteTokens.KeycapBorder(tokens, isDark),
            AiCommandPaletteTokens.KeycapBorder(tokens, isDark).A * opacity);
        var fg = ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * opacity);
        var fgPaint = new Paint(fg);

        float cursorRight = rightEdgeX;
        for (int i = parts.Length - 1; i >= 0; i--)
        {
            var lay = GetCachedLayout(engine, parts[i], AiCommandPaletteTokens.KeycapFontSize, FontWeight.Medium, float.PositiveInfinity, mono: true, tabular: true);
            float capW = MathF.Max(AiCommandPaletteTokens.KeycapMinWidth, lay.Width + AiCommandPaletteTokens.KeycapPadX * 2f);
            float capX = cursorRight - capW;
            float capY = centerY - h * 0.5f;
            var rect = new Rect(capX, capY, capW, h);
            dc.FillRoundRect(new RoundRect(rect, AiCommandPaletteTokens.KeycapRadius), fill);
            dc.StrokeRoundRect(new RoundRect(rect, AiCommandPaletteTokens.KeycapRadius), border, s_keycapBorderStroke);
            lay.Paint(dc, new Point(capX + (capW - lay.Width) * 0.5f, capY + (h - lay.Height) * 0.5f), fgPaint);

            totalW += capW + (i > 0 ? AiCommandPaletteTokens.KeycapGap : 0f);
            cursorRight = capX - AiCommandPaletteTokens.KeycapGap;
        }
        return totalW;
    }

    private void StartHighlightGlide(float targetY, ArcMotionLevel level, bool animate)
    {
        if (!animate || level != ArcMotionLevel.Full || !_highlightVisible)
        {
            _highlightY = targetY;
            _highlightFromY = targetY;
            _highlightToY = targetY;
            _highlightT = 1.0;
            _highlightVisible = true;
            return;
        }
        _highlightFromY = _highlightY;
        _highlightToY = targetY;
        _highlightT = Math.Abs(_highlightFromY - _highlightToY) < 0.25f ? 1.0 : 0.0;
        _highlightVisible = true;
    }

    private void EnsureRowVisible(ListEntry row)
    {
        if (row.Bounds.Height <= 0f) return;
        if (row.Bounds.Y < _scrollY + 4f)
        {
            _scrollY = MathF.Max(0f, row.Bounds.Y - 4f);
        }
        else if (row.Bounds.Y + row.Bounds.Height > _scrollY + _viewportHeight - 4f)
        {
            _scrollY = MathF.Max(0f, row.Bounds.Y + row.Bounds.Height - _viewportHeight + 4f);
        }
        ClampScroll();
    }

    private void ClampScroll()
    {
        float maxScroll = MathF.Max(0f, _contentHeight - _viewportHeight);
        _scrollY = Math.Clamp(_scrollY, 0f, maxScroll);
    }

    private List<ListEntry> EntriesFor(AiCommandPaletteView view) => view switch
    {
        AiCommandPaletteView.Search => _searchEntries,
        AiCommandPaletteView.Questions => _questionEntries,
        _ => _actionEntries,
    };

    private int GetActiveIndex(AiCommandPaletteView view) => view switch
    {
        AiCommandPaletteView.Search => _searchActive,
        AiCommandPaletteView.Questions => _questionActive,
        _ => _actionActive,
    };

    private void SetActiveIndex(AiCommandPaletteView view, int value)
    {
        switch (view)
        {
            case AiCommandPaletteView.Search: _searchActive = value; break;
            case AiCommandPaletteView.Questions: _questionActive = value; break;
            default: _actionActive = value; break;
        }
    }

    private static void AssignSelectableIndices(List<ListEntry> entries)
    {
        int idx = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            e.SelectableIndex = (e.IsHeading || e.IsEmpty) ? -1 : idx++;
        }
    }

    private static int CountSelectable(List<ListEntry> entries)
    {
        int count = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].SelectableIndex >= 0) count++;
        }
        return count;
    }

    private static ListEntry? GetSelectableEntry(List<ListEntry> entries, int selectableIndex)
    {
        if (selectableIndex < 0) return null;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].SelectableIndex == selectableIndex) return entries[i];
        }
        return null;
    }

    internal static ParagraphStyle MakePara(
        float fontSize,
        FontWeight weight,
        Color color,
        int maxLines = 1,
        bool mono = false,
        bool tabular = false) => new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = mono ? s_monoFonts : s_uiFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = color,
            Features = tabular ? s_tabular : null,
        },
        MaxLines = maxLines,
        WhiteSpace = maxLines == 1 ? WhiteSpace.NoWrap : WhiteSpace.Normal,
    };
}

/// <summary>
/// Retained zero-DOM-rebuild footer bar engine: left model mark + name, right responsive context-sensitive
/// keyboard shortcut hints (<c>&lt; 540 px</c> hides Navigate) with 100 ms / 160 ms crossfade.
/// </summary>
internal sealed class AiCommandPaletteFooterEngine
{
    public bool Compact { get; set; }
    private readonly AiGlyphCache _marks = new();
    private string? _notice;
    public bool SetNotice(string? notice)
    {
        if (_notice == notice) return false;
        _notice = notice;
        return true;
    }

    private readonly List<(string Keys, string Label)> _hints = new(4);
    private string _modelName = "Claude Sonnet";
    private string _hintsKey = string.Empty;
    private double _fadeT = 1.0;

    public int PaintCount { get; private set; }
    public string HintsKey => _hintsKey;
    public bool IsNarrow { get; private set; }

    public void SetModelName(string modelName) => _modelName = modelName;

    public void SetHints(List<(string Keys, string Label)> hints, string key, ArcMotionLevel level)
    {
        if (string.Equals(_hintsKey, key, StringComparison.Ordinal)) return;
        _hintsKey = key;
        _hints.Clear();
        _hints.AddRange(hints);
        _fadeT = level == ArcMotionLevel.Full ? 0.0 : 1.0;
    }

    public bool IsAnimating(ArcMotionLevel level)
        => level == ArcMotionLevel.Full && _fadeT < 1.0;

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (_fadeT >= 1.0) return false;
        _fadeT = level == ArcMotionLevel.Full
            ? Math.Min(1.0, _fadeT + dt / AiCommandPaletteTokens.HintsInSec)
            : 1.0;
        return true;
    }

    public void Paint(DrawingContext dc, Rect box, TextEngine engine, ArcDesignTokens tokens, bool isDark)
    {
        PaintCount++;
        if (box.Width <= 4f || box.Height <= 4f) return;

        IsNarrow = box.Width < AiCommandPaletteTokens.NarrowWidth;
        float cy = box.Y + box.Height * 0.5f;

        if (Compact)
        {
            _marks.Draw(dc, AiMarks.Claude, new Rect(box.X + 17, cy - 7, 14, 14), tokens.Foreground);
            float right = box.Right - 12;
            float fade = (float)AiCommandPaletteTokens.EaseStandard(_fadeT);
            for (int i = _hints.Count - 1; i >= 0; i--)
            {
                var (keys, label) = _hints[i];
                if (IsNarrow && keys == "↑ ↓") continue;
                var title = AiCommandPaletteResultsEngine.GetCachedLayout(engine, label, 12, FontWeight.Normal, float.PositiveInfinity);
                if (right - title.Width < box.X + 130) break;
                right -= title.Width;
                title.Paint(dc, new Point(right, cy - title.Height * .5f), new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextSecondary, fade)));
                right = AiCommandPaletteResultsEngine.CompactKeys(dc, engine, tokens, keys, right - 5, cy, fade) - 10;
            }
            var model = AiCommandPaletteResultsEngine.GetCachedLayout(engine, _notice ?? _modelName, 12, FontWeight.Normal, MathF.Max(16f, right - box.X - 42));
            dc.Save();
            dc.ClipRect(new Rect(box.X + 41, box.Y, MathF.Max(0f, right - box.X - 41), box.Height));
            model.Paint(dc, new Point(box.X + 42, cy - model.Height * .5f), new Paint(tokens.TextSecondary));
            dc.Restore();
            return;
        }

        // Left: Model Sparkles mark + ModelName
        float leftX = box.X + AiCommandPaletteTokens.FooterPadLeft;
        AiCommandPaletteGlyphs.Paint(dc, ArcIcons.Sparkles, leftX, cy - AiCommandPaletteTokens.FooterMarkSize * 0.5f,
            AiCommandPaletteTokens.FooterMarkSize, tokens.Accent, 1.5f);
        leftX += AiCommandPaletteTokens.FooterMarkSize + 6f;

        if (!string.IsNullOrEmpty(_modelName))
        {
            var mLay = AiCommandPaletteResultsEngine.GetCachedLayout(engine, _modelName, 11.5f, FontWeight.Medium, MathF.Max(40f, box.Width * 0.35f));
            mLay.Paint(dc, new Point(leftX, cy - mLay.Height * 0.5f), new Paint(tokens.TextMuted));
        }

        // Right: Keyboard shortcut hints (right-to-left)
        float alpha = (float)AiCommandPaletteTokens.EaseStandard(_fadeT);
        var lblPaint = new Paint(ArcSpecialAiParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * alpha));
        float cursorRight = box.X + box.Width - AiCommandPaletteTokens.FooterPadRight;
        for (int i = _hints.Count - 1; i >= 0; i--)
        {
            var (keys, label) = _hints[i];
            if (IsNarrow && string.Equals(keys, "↑ ↓", StringComparison.Ordinal))
            {
                continue;
            }
            var lblLay = AiCommandPaletteResultsEngine.GetCachedLayout(engine, label, 11.5f, FontWeight.Normal, float.PositiveInfinity);
            float lblX = cursorRight - lblLay.Width;
            if (lblX < leftX + 60f) break;

            lblLay.Paint(dc, new Point(lblX, cy - lblLay.Height * 0.5f), lblPaint);
            float keysW = AiCommandPaletteResultsEngine.PaintKeycaps(
                dc, keys, lblX - AiCommandPaletteTokens.HintGap, cy, engine, tokens, isDark, alpha);
            cursorRight = lblX - AiCommandPaletteTokens.HintGap - keysW - AiCommandPaletteTokens.FooterHintGap;
        }
    }
}
