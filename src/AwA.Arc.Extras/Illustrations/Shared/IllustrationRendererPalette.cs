using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Zero-allocation cached palette, strokes, typography layouts, Lucide glyph DisplayLists, and tiled dot-grid
/// backdrop for <see cref="Illustration"/> scenes. Rebuilds caches only when <see cref="ArcDesignTokens"/>,
/// <see cref="TextEngine"/>, or canvas dimensions change.
/// </summary>
internal sealed class IllustrationRendererPalette
{
    private const int TextCacheLimit = 512;
    private const int IconCacheLimit = 256;
    private const float DotSpacing = 16f;
    private const float DotRadius = 0.9f;

    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly string[] s_monoFonts = ["Geist Mono", "JetBrains Mono", "SF Mono", "ui-monospace", "monospace"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly float[] s_dashPattern = [3f, 3f];

    // Pre-allocated strokes (zero per-frame allocations)
    public static readonly Stroke Stroke1 = new(1f, StrokeCap.Round, StrokeJoin.Round);
    public static readonly Stroke Stroke1_5 = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    public static readonly Stroke Stroke2 = new(2f, StrokeCap.Round, StrokeJoin.Round);
    public static readonly Stroke DashedStroke1 = new(1f, StrokeCap.Round, StrokeJoin.Round, 4f, s_dashPattern);
    public static readonly Stroke DashedStroke1_5 = new(1.5f, StrokeCap.Round, StrokeJoin.Round, 4f, s_dashPattern);

    private readonly record struct TextCacheKey(
        string Text,
        int SizeTenths,
        int Weight,
        bool Mono,
        bool Tabular,
        int MaxWidth,
        int MaxLines);

    private readonly record struct IconCacheKey(
        SvgDocument Icon,
        Color Color,
        int SizeTenths);

    private readonly Color[] _colors = new Color[15];
    private readonly Dictionary<TextCacheKey, TextLayout> _texts = new(128);
    private readonly Dictionary<IconCacheKey, DisplayList> _icons = new(64);

    private ArcDesignTokens? _lastTokens;
    private TextEngine? _lastTextEngine;

    // Cached static background dot grid DisplayList (TKCode.Arc c5af74c8 optimization)
    private DisplayList? _dotGridCache;
    private float _dotGridWidth;
    private float _dotGridHeight;
    private Color _dotGridColor;

    public int Version { get; private set; }

    public bool IsDark { get; private set; }

    public float SmallSize { get; private set; } = 12f;

    public float TextSize { get; private set; } = 13f;

    public BoxShadow RestingShadow { get; private set; }

    public bool Capture(ArcDesignTokens tokens, TextEngine? textEngine)
    {
        bool changed = false;
        if (!ReferenceEquals(_lastTokens, tokens))
        {
            _lastTokens = tokens;
            IsDark = tokens.IsDark;
            _colors[(int)IllustrationInk.Foreground] = tokens.Foreground;
            _colors[(int)IllustrationInk.Secondary] = tokens.TextSecondary;
            _colors[(int)IllustrationInk.Muted] = tokens.TextMuted;
            _colors[(int)IllustrationInk.Line] = tokens.Border;
            _colors[(int)IllustrationInk.SubtleLine] = tokens.BorderSubtle;
            _colors[(int)IllustrationInk.StrongLine] = tokens.BorderStrong;
            _colors[(int)IllustrationInk.Surface] = tokens.Surface;
            _colors[(int)IllustrationInk.SurfaceMuted] = tokens.SurfaceMuted;
            _colors[(int)IllustrationInk.Raised] = tokens.SurfaceRaised;
            _colors[(int)IllustrationInk.Accent] = tokens.Accent;
            _colors[(int)IllustrationInk.AccentSubtle] = tokens.AccentSubtle;
            _colors[(int)IllustrationInk.AccentForeground] = tokens.AccentForeground;
            _colors[(int)IllustrationInk.Success] = tokens.Success;
            _colors[(int)IllustrationInk.Warning] = tokens.Warning;
            _colors[(int)IllustrationInk.Danger] = tokens.Danger;

            SmallSize = tokens.TypeXS > 0 ? (float)tokens.TypeXS : 12f;
            TextSize = tokens.TypeSM > 0 ? (float)tokens.TypeSM : 13f;
            RestingShadow = tokens.IsDark
                ? new BoxShadow(0f, 1f, 2f, 0f, new Color(0f, 0f, 0f, 0.18f))
                : new BoxShadow(0f, 1f, 2f, 0f, new Color(0f, 0f, 0f, 0.045f));

            _icons.Clear();
            _dotGridCache = null;
            Version++;
            changed = true;
        }

        if (!ReferenceEquals(_lastTextEngine, textEngine))
        {
            _lastTextEngine = textEngine;
            _texts.Clear();
            changed = true;
        }

        return changed;
    }

    public Color ColorOf(IllustrationInk ink) => _colors[(int)ink];

    /// <summary>Returns <paramref name="ink"/> multiplied by <paramref name="alpha"/> in [0, 1].</summary>
    public Color Tint(IllustrationInk ink, double alpha)
    {
        Color c = _colors[(int)ink];
        double clamped = Math.Clamp(alpha, 0.0, 1.0);
        if (clamped >= 0.999)
        {
            return c;
        }
        return Oklch.WithAlpha(c, c.A * clamped);
    }

    public static Stroke GetStroke(float thickness, bool dashed = false)
    {
        if (dashed)
        {
            return thickness >= 1.25f ? DashedStroke1_5 : DashedStroke1;
        }
        if (thickness >= 1.85f) return Stroke2;
        if (thickness >= 1.25f) return Stroke1_5;
        return Stroke1;
    }

    public static IllustrationInk InkOf(IllustrationTone tone) => tone switch
    {
        IllustrationTone.Accent => IllustrationInk.Accent,
        IllustrationTone.Success => IllustrationInk.Success,
        IllustrationTone.Warning => IllustrationInk.Warning,
        IllustrationTone.Danger => IllustrationInk.Danger,
        _ => IllustrationInk.Secondary,
    };

    public static IllustrationInk NodeInkOf(IllustrationTone tone)
        => tone == IllustrationTone.Neutral ? IllustrationInk.Secondary : InkOf(tone);

    /// <summary>Returns a cached <see cref="TextLayout"/> with optional single-line ellipsis truncation.</summary>
    public TextLayout? GetText(
        TextEngine? engine,
        string text,
        bool small = true,
        bool medium = false,
        bool mono = false,
        double maxWidth = double.PositiveInfinity)
        => GetTextSized(
            engine,
            text,
            small ? SmallSize : TextSize,
            medium ? FontWeight.Medium : FontWeight.Normal,
            mono: mono,
            tabular: mono,
            maxWidth: maxWidth,
            maxLines: 1);

    /// <summary>Returns a cached <see cref="TextLayout"/> with explicit size, weight, tabular figures, and line limit.</summary>
    public TextLayout? GetTextSized(
        TextEngine? engine,
        string text,
        float fontSize,
        FontWeight? weight = null,
        bool mono = false,
        bool tabular = false,
        double maxWidth = double.PositiveInfinity,
        int maxLines = 1)
    {
        if (engine is null || string.IsNullOrEmpty(text))
        {
            return null;
        }
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _texts.Clear();
        }

        var resolvedWeight = weight ?? FontWeight.Normal;
        int sizeTenths = (int)MathF.Round(fontSize * 10f);
        int widthKey = double.IsFinite(maxWidth) ? Math.Max(1, (int)Math.Floor(maxWidth)) : 0;
        var key = new TextCacheKey(text, sizeTenths, resolvedWeight.Value, mono, tabular, widthKey, maxLines);

        if (_texts.TryGetValue(key, out var layout))
        {
            return layout;
        }

        if (_texts.Count > TextCacheLimit)
        {
            _texts.Clear();
        }

        var style = new TextStyle
        {
            FontFamilies = mono ? s_monoFonts : s_bodyFonts,
            FontSize = fontSize,
            FontWeight = resolvedWeight,
            Color = Color.Black,
            Features = (mono || tabular) ? s_tabularFeatures : Array.Empty<FontFeature>(),
        };

        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = maxLines,
            Ellipsis = (widthKey > 0 && maxLines == 1) ? ParagraphStyle.HorizontalEllipsis : null,
        };

        float limit = widthKey > 0 ? widthKey : float.PositiveInfinity;
        layout = engine.CreateLayout(text, para, limit);
        _texts[key] = layout;
        return layout;
    }

    /// <summary>Draws cached text at <paramref name="origin"/> with the requested semantic ink and opacity.</summary>
    public void DrawText(
        DrawingContext dc,
        TextLayout? layout,
        Point origin,
        IllustrationInk ink,
        double opacity = 1.0)
    {
        if (layout is null || opacity <= 0.01)
        {
            return;
        }
        Color color = opacity >= 0.995 ? ColorOf(ink) : Tint(ink, opacity);
        layout.Paint(dc, origin, new Paint(color));
    }

    /// <summary>Draws cached text at <paramref name="origin"/> using an explicit RGBA color.</summary>
    public static void DrawTextColor(DrawingContext dc, TextLayout? layout, Point origin, Color color)
    {
        if (layout is null || color.A == 0)
        {
            return;
        }
        layout.Paint(dc, origin, new Paint(color));
    }

    /// <summary>Draws a 24×24 <see cref="SvgDocument"/> into <paramref name="target"/> using an explicit RGBA color.</summary>
    public void DrawIconColor(DrawingContext dc, SvgDocument icon, Rect target, Color color)
    {
        if (color.A == 0 || target.Width <= 0.5f || target.Height <= 0.5f)
        {
            return;
        }

        int sizeTenths = (int)MathF.Round(target.Width * 10f);
        var key = new IconCacheKey(icon, color, sizeTenths);

        if (!_icons.TryGetValue(key, out var list))
        {
            if (_icons.Count > IconCacheLimit)
            {
                _icons.Clear();
            }
            list = icon.ToDisplayList(
                new Rect(0f, 0f, target.Width, target.Height),
                new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });
            _icons[key] = list;
        }

        dc.Save();
        dc.Translate(target.X, target.Y);
        dc.DrawDisplayList(list);
        dc.Restore();
    }

    /// <summary>
    /// Draws a 24×24 Lucide <see cref="SvgDocument"/> into <paramref name="target"/> using a cached origin-local
    /// <see cref="DisplayList"/> so steady-state frames incur zero SVG tree traversal or allocations.
    /// </summary>
    public void DrawIcon(
        DrawingContext dc,
        SvgDocument icon,
        Rect target,
        IllustrationInk ink,
        double opacity = 1.0)
    {
        if (opacity <= 0.01 || target.Width <= 0.5f || target.Height <= 0.5f)
        {
            return;
        }

        Color color = opacity >= 0.995 ? ColorOf(ink) : Tint(ink, opacity);
        int sizeTenths = (int)MathF.Round(target.Width * 10f);
        var key = new IconCacheKey(icon, color, sizeTenths);

        if (!_icons.TryGetValue(key, out var list))
        {
            if (_icons.Count > IconCacheLimit)
            {
                _icons.Clear();
            }
            list = icon.ToDisplayList(
                new Rect(0f, 0f, target.Width, target.Height),
                new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });
            _icons[key] = list;
        }

        dc.Save();
        dc.Translate(target.X, target.Y);
        dc.DrawDisplayList(list);
        dc.Restore();
    }

    /// <summary>
    /// Draws the official TKCode.Arc 16px dotted frame backdrop from a single cached <see cref="DisplayList"/>
    /// rebuilt only when canvas bounds or theme border color changes.
    /// </summary>
    public void DrawDotGrid(DrawingContext dc, Rect bounds)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }

        Color dotColor = ColorOf(IllustrationInk.Line);
        if (dotColor.IsTransparent)
        {
            return;
        }

        if (_dotGridCache is null
            || MathF.Abs(_dotGridWidth - bounds.Width) > 0.5f
            || MathF.Abs(_dotGridHeight - bounds.Height) > 0.5f
            || _dotGridColor != dotColor)
        {
            _dotGridWidth = bounds.Width;
            _dotGridHeight = bounds.Height;
            _dotGridColor = dotColor;
            _dotGridCache = BuildDotGridDisplayList(bounds.Width, bounds.Height, dotColor);
        }

        if (_dotGridCache is not null && !_dotGridCache.IsEmpty)
        {
            dc.Save();
            dc.Translate(bounds.X, bounds.Y);
            dc.DrawDisplayList(_dotGridCache);
            dc.Restore();
        }
    }

    private static DisplayList BuildDotGridDisplayList(float width, float height, Color dotColor)
    {
        using var rec = new DrawingContext(2048);
        var pb = new PathBuilder();
        float startX = (width % DotSpacing) * 0.5f;
        float startY = (height % DotSpacing) * 0.5f;
        if (startX < 4f) startX += DotSpacing * 0.5f;
        if (startY < 4f) startY += DotSpacing * 0.5f;

        for (float y = startY; y < height; y += DotSpacing)
        {
            for (float x = startX; x < width; x += DotSpacing)
            {
                pb.AddCircle(new Point(x, y), DotRadius);
            }
        }

        var path = pb.ToPath();
        if (!path.IsEmpty)
        {
            rec.FillPath(path, dotColor);
        }
        return rec.Finish();
    }
}
