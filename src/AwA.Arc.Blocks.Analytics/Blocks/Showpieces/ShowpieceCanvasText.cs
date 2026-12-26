using System;
using System.Collections.Generic;
using AwAUI.Graphics;
using AwAUI;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Bounded per-surface <see cref="TextLayout"/> cache (two-generation LRU to prevent clear cliffs)
/// and GPU/Software fast-path vector helpers for Showpiece canvases.
/// Uses <see cref="TextLayout.PaintDirect"/> (inline <c>DrawOp.DrawGlyphRunInline</c> with zero
/// <c>Save/Translate/Restore</c> overhead) and <see cref="DrawingContext.StrokeRoundRect"/>
/// (<c>QuadShape.Ring</c> analytic GPU SDF with hollow-strip overdraw skipping) for circular strokes.
/// </summary>
internal sealed class ShowpieceCanvasText
{
    private static readonly string[] s_sansFonts = ["-apple-system", "SF Pro Text", "Inter", "Segoe UI", "Helvetica Neue", "Arial", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new("tnum", 1)];

    // Shared zero-allocation strokes for Showpiece canvases
    internal static readonly Stroke Stroke1 = new(1f);
    internal static readonly Stroke Stroke12 = new(1.2f);
    internal static readonly Stroke Stroke125 = new(1.25f);
    internal static readonly Stroke Stroke14 = new(1.4f);
    internal static readonly Stroke Stroke15 = new(1.5f);
    internal static readonly Stroke Stroke2 = new(2f);
    internal static readonly Stroke Stroke22 = new(2.2f);
    // Round-cap strokes hit AwAUI GPU QuadShape.Capsule hardware fast path (zero CPU MaskAtlas!)
    internal static readonly Stroke StrokeRound1 = new(1f, StrokeCap.Round, StrokeJoin.Round);
    internal static readonly Stroke StrokeRound125 = new(1.25f, StrokeCap.Round, StrokeJoin.Round);
    internal static readonly Stroke StrokeRound14 = new(1.4f, StrokeCap.Round, StrokeJoin.Round);
    internal static readonly Stroke StrokeRound15 = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    internal static readonly Stroke StrokeRound16 = new(1.6f, StrokeCap.Round, StrokeJoin.Round);
    internal static readonly Stroke StrokeRound2 = new(2f, StrokeCap.Round, StrokeJoin.Round);
    internal static readonly Stroke StrokeXrayDashed = new(1.25f, join: StrokeJoin.Round, dashes: [3f, 3f]);

    private const int GenerationLimit = 512;

    private TextEngine? _lastEngine;
    private Dictionary<(string Text, float Size, FontWeight Weight, bool Tabular, float MaxWidth), TextLayout>? _cache;
    private Dictionary<(string Text, float Size, FontWeight Weight, bool Tabular, float MaxWidth), TextLayout>? _prevCache;
    private List<PathBuilder>? _framePaths;
    private int _framePathCursor;
    private DrawingContext? _retainedRecorder;

    /// <summary>Resets the per-frame pooled <see cref="PathBuilder"/> cursor. Call once at the start of <c>Paint</c>.</summary>
    public void BeginFrame() => _framePathCursor = 0;

    /// <summary>
    /// Begins recording a retained sub-<see cref="DisplayList"/> using a reused <see cref="DrawingContext"/>
    /// and AwAUI's <see cref="DrawingContext.ResetForRetained"/> zero-copy ownership transfer.
    /// Pair with <see cref="EndRetained"/>.
    /// </summary>
    public DrawingContext BeginRetained(int expectedBytes)
    {
        var rec = _retainedRecorder ??= new DrawingContext(Math.Max(256, expectedBytes));
        rec.ResetForRetained(expectedBytes);
        return rec;
    }

    /// <summary>Finishes the current retained recording started by <see cref="BeginRetained"/>.</summary>
    public DisplayList EndRetained()
    {
        var rec = _retainedRecorder!;
        return rec.FinishKeepingBuffer(0);
    }

    /// <summary>Rents a cleared <see cref="PathBuilder"/> valid for the current frame's <c>ToPathShared()</c> draw call.</summary>
    public PathBuilder RentPath()
    {
        var paths = _framePaths ??= new List<PathBuilder>(16);
        if (_framePathCursor < paths.Count)
        {
            var pb = paths[_framePathCursor++];
            pb.Clear();
            return pb;
        }
        var created = new PathBuilder();
        paths.Add(created);
        _framePathCursor++;
        return created;
    }

    public TextLayout? Get(
        TextEngine? engine,
        string text,
        float fontSize,
        FontWeight? weight = null,
        bool tabular = false,
        float maxWidth = float.PositiveInfinity)
    {
        if (engine is null || string.IsNullOrEmpty(text)) return null;
        FontWeight w = weight ?? FontWeight.Normal;

        var cache = _cache ??= new Dictionary<(string, float, FontWeight, bool, float), TextLayout>(32);
        var prevCache = _prevCache ??= new Dictionary<(string, float, FontWeight, bool, float), TextLayout>(32);

        if (!ReferenceEquals(_lastEngine, engine))
        {
            _lastEngine = engine;
            cache.Clear();
            prevCache.Clear();
        }
        else if (cache.Count >= GenerationLimit)
        {
            // Rotate generations instead of cliff-clearing all warm entries at once.
            prevCache.Clear();
            (_cache, _prevCache) = (prevCache, cache);
            cache = _cache;
        }

        float qSize = MathF.Round(fontSize * 2f) * 0.5f;

        if (float.IsInfinity(maxWidth))
        {
            var naturalKey = (text, qSize, w, tabular, float.PositiveInfinity);
            if (TryGetCached(naturalKey) is { } cachedNat) return cachedNat;
            var created = CreateLayout(engine, text, qSize, w, tabular, float.PositiveInfinity);
            cache[naturalKey] = created;
            return created;
        }

        // Check truncated entry first if already cached at this quantized width, else check/populate
        // unconstrained layout so non-truncating strings hit O(1) across continuously varying zoom widths!
        float quantizedW = MathF.Max(8f, MathF.Round(maxWidth * 0.125f) * 8f);
        var naturalKey2 = (text, qSize, w, tabular, float.PositiveInfinity);
        var natHit = TryGetCached(naturalKey2);
        if (natHit is not null && natHit.Width <= maxWidth)
            return natHit;

        var truncKey = (text, qSize, w, tabular, quantizedW);
        if (TryGetCached(truncKey) is { } cachedTrunc) return cachedTrunc;

        if (natHit is null)
        {
            natHit = CreateLayout(engine, text, qSize, w, tabular, float.PositiveInfinity);
            cache[naturalKey2] = natHit;
            if (natHit.Width <= maxWidth) return natHit;
        }

        var truncated = CreateLayout(engine, text, qSize, w, tabular, quantizedW);
        cache[truncKey] = truncated;
        return truncated;
    }

    private TextLayout? TryGetCached((string Text, float Size, FontWeight Weight, bool Tabular, float MaxWidth) key)
    {
        if (_cache is not null && _cache.TryGetValue(key, out var cached)) return cached;
        if (_prevCache is not null && _prevCache.TryGetValue(key, out cached))
        {
            _cache![key] = cached;
            return cached;
        }
        return null;
    }

    private static TextLayout CreateLayout(TextEngine engine, string text, float fontSize, FontWeight w, bool tabular, float maxWidth)
    {
        var style = new TextStyle
        {
            FontFamilies = s_sansFonts,
            FontSize = fontSize,
            FontWeight = w,
            Color = Color.Black,
            Features = tabular ? s_tabularFeatures : [],
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Left,
            MaxLines = 1,
            Ellipsis = float.IsInfinity(maxWidth) ? null : ParagraphStyle.HorizontalEllipsis,
        };
        return engine.CreateLayout(text, para, maxWidth);
    }

    public void Draw(
        DrawingContext dc,
        TextEngine? engine,
        string text,
        Point origin,
        Color color,
        float fontSize,
        FontWeight? weight = null,
        bool tabular = false,
        float maxWidth = float.PositiveInfinity,
        float alignX = 0f,
        float alignY = 0f)
    {
        if (color.IsTransparent) return;
        var layout = Get(engine, text, fontSize, weight, tabular, maxWidth);
        if (layout is null) return;

        float x = origin.X - layout.Width * alignX;
        float y = origin.Y - layout.Height * alignY;
        layout.PaintDirect(dc, new Point(x, y), new Paint(color));
    }

    /// <summary>Draws a small hint caption on a translucent surface pill anchored to the stage's bottom-left corner.</summary>
    public void DrawHintPill(DrawingContext dc, TextEngine? engine, Rect bounds, string text, ArcDesignTokens tokens)
    {
        var layout = Get(engine, text, 9.5f, FontWeight.Normal, tabular: false, maxWidth: MathF.Max(60f, bounds.Width - 40f));
        if (layout is null) return;
        const float padX = 8f;
        const float padY = 4f;
        var pill = new Rect(bounds.Left + 10f, bounds.Bottom - 10f - layout.Height - padY * 2f, layout.Width + padX * 2f, layout.Height + padY * 2f);
        dc.FillRoundRect(new RoundRect(pill, pill.Height * 0.5f), ArcColor.WithOpacity(tokens.Surface, 0.9));
        dc.StrokeRoundRect(new RoundRect(pill, pill.Height * 0.5f), ArcColor.WithOpacity(tokens.Border, 0.8), Stroke1);
        layout.PaintDirect(dc, new Point(pill.Left + padX, pill.Top + padY), new Paint(tokens.TextMuted));
    }

    /// <summary>Draws a crisp floating tooltip card clamped within <paramref name="bounds"/>.</summary>
    public void DrawTooltipCard(
        DrawingContext dc,
        TextEngine? engine,
        Rect bounds,
        Point anchor,
        string title,
        string subtitle,
        Color accent,
        ArcDesignTokens tokens,
        string? badge = null)
    {
        var titleLayout = Get(engine, title, 11.5f, FontWeight.SemiBold, tabular: false, maxWidth: 210f);
        var subLayout = Get(engine, subtitle, 10.5f, FontWeight.Normal, tabular: true, maxWidth: 210f);
        var badgeLayout = !string.IsNullOrEmpty(badge) ? Get(engine, badge, 10f, FontWeight.SemiBold, tabular: true, maxWidth: 90f) : null;

        float padX = 10f;
        float padY = 7f;
        float dotW = 12f;
        float row1W = dotW + (titleLayout?.Width ?? 0f) + (badgeLayout is not null ? badgeLayout.Width + 14f : 0f);
        float row2W = subLayout?.Width ?? 0f;
        float cardW = MathF.Max(110f, MathF.Max(row1W, row2W) + padX * 2f);
        float cardH = padY * 2f + (titleLayout?.Height ?? 14f) + (subLayout is not null ? 3f + subLayout.Height : 0f);

        float x = anchor.X + 12f;
        float y = anchor.Y - cardH - 10f;
        if (x + cardW > bounds.Right - 8f) x = anchor.X - cardW - 12f;
        if (x < bounds.Left + 8f) x = bounds.Left + 8f;
        if (y < bounds.Top + 8f) y = anchor.Y + 14f;
        if (y + cardH > bounds.Bottom - 8f) y = bounds.Bottom - cardH - 8f;

        var cardRect = new Rect(x, y, cardW, cardH);
        var shadowRect = new Rect(x, y + 2f, cardW, cardH);
        dc.FillRoundRect(new RoundRect(shadowRect, 8f), Color.FromRgba(0, 0, 0, 34));
        dc.FillRoundRect(new RoundRect(cardRect, 8f), ArcColor.WithOpacity(tokens.Surface, 0.96));
        dc.StrokeRoundRect(new RoundRect(cardRect, 8f), ArcColor.WithOpacity(tokens.BorderStrong, 0.85), Stroke1);

        float ty = y + padY;
        float titleH = titleLayout?.Height ?? 14f;
        dc.FillCircle(new Point(x + padX + 3.5f, ty + titleH * 0.5f), 3.5f, accent);
        titleLayout?.PaintDirect(dc, new Point(x + padX + dotW, ty), new Paint(tokens.Foreground));

        if (badgeLayout is not null)
        {
            float bx = x + cardW - padX - badgeLayout.Width - 6f;
            var pillRect = new Rect(bx, ty - 1f, badgeLayout.Width + 8f, titleH + 2f);
            dc.FillRoundRect(new RoundRect(pillRect, 4f), ArcColor.WithOpacity(accent, 0.14));
            badgeLayout.PaintDirect(dc, new Point(bx + 4f, ty + (titleH - badgeLayout.Height) * 0.5f), new Paint(accent));
        }

        if (subLayout is not null)
        {
            subLayout.PaintDirect(dc, new Point(x + padX, ty + titleH + 3f), new Paint(tokens.TextSecondary));
        }
    }

    public void FillQuadPooled(DrawingContext dc, Point a, Point b, Point c, Point d, Color fill)
    {
        var pb = RentPath();
        pb.MoveTo(a);
        pb.LineTo(b);
        pb.LineTo(c);
        pb.LineTo(d);
        pb.Close();
        dc.FillPath(pb.ToPathShared(), fill);
    }

    public VectorPath BuildQuadPooled(Point a, Point b, Point c, Point d)
    {
        var pb = RentPath();
        pb.MoveTo(a);
        pb.LineTo(b);
        pb.LineTo(c);
        pb.LineTo(d);
        pb.Close();
        return pb.ToPathShared();
    }

    /// <summary>
    /// Strokes a circle using AwAUI's analytic <see cref="DrawingContext.StrokeRoundRect"/> (<c>QuadShape.Ring</c>
    /// with automatic hollow-strip overdraw skipping on GPU, zero <c>PathBuilder</c>/MaskAtlas!) whenever possible.
    /// </summary>
    public void StrokeCirclePooled(DrawingContext dc, Point center, float radius, Color stroke, Stroke style)
    {
        if (radius <= 0.1f || stroke.IsTransparent) return;
        float d = radius * 2f;
        if (style.Dashes is null && style.Width < d)
        {
            dc.StrokeRoundRect(new RoundRect(new Rect(center.X - radius, center.Y - radius, d, d), radius), stroke, style);
            return;
        }
        var pb = RentPath();
        pb.AddCircle(center, radius);
        dc.StrokePath(pb.ToPathShared(), stroke, style);
    }

    public static void FillQuad(DrawingContext dc, Point a, Point b, Point c, Point d, Color fill, Color? stroke = null, float strokeWidth = 0.7f)
    {
        var pb = new PathBuilder();
        pb.MoveTo(a);
        pb.LineTo(b);
        pb.LineTo(c);
        pb.LineTo(d);
        pb.Close();
        var path = pb.ToPath();
        dc.FillPath(path, fill);
        if (stroke is { IsTransparent: false } s && strokeWidth > 0f)
        {
            dc.StrokePath(path, s, new Stroke(strokeWidth));
        }
    }

    public static void StrokeQuad(DrawingContext dc, Point a, Point b, Point c, Point d, Color stroke, float strokeWidth = 1f)
    {
        var pb = new PathBuilder();
        pb.MoveTo(a);
        pb.LineTo(b);
        pb.LineTo(c);
        pb.LineTo(d);
        pb.Close();
        dc.StrokePath(pb.ToPath(), stroke, new Stroke(strokeWidth));
    }

    public static void StrokeCircle(DrawingContext dc, Point center, float radius, Color stroke, float strokeWidth = 1f)
    {
        if (radius <= 0.1f || stroke.IsTransparent) return;
        float d = radius * 2f;
        if (strokeWidth < d)
        {
            dc.StrokeRoundRect(new RoundRect(new Rect(center.X - radius, center.Y - radius, d, d), radius), stroke, new Stroke(strokeWidth));
            return;
        }
        var pb = new PathBuilder();
        pb.AddCircle(center, radius);
        dc.StrokePath(pb.ToPath(), stroke, new Stroke(strokeWidth));
    }
}
