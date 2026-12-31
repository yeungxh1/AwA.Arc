using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>One region on the design canvas: its region metadata, reveal state, 160 ms fade opacity, and last tag rect.</summary>
internal sealed class DesignToCodeRegionView
{
    public DesignToCodeRegionView(DesignToCodeRegion region)
    {
        Region = region;
    }

    public DesignToCodeRegion Region { get; set; }
    public bool IsRevealed { get; set; }
    public double Opacity { get; set; }
    public double FadeElapsed { get; set; }
    public bool Fading { get; set; }
    public Rect TagRect { get; set; }
}

/// <summary>
/// Retained zero-DOM-rebuild canvas engine for the Design pane of <see cref="DesignToCode"/>
/// (1:1 port of official <c>TKCode.Arc.DesignToCodeShot</c>, <c>DesignToCodeCanvas</c>, <c>DesignToCodeOverlay</c>,
/// and <c>DesignToCodeRegionTag</c>):
/// <list type="bullet">
///   <item>Fits the bitmap image or theme-aware <see cref="DesignToCodeSketch"/> inside <c>24 px</c> padding preserving aspect ratio.</item>
///   <item>Draws the 1 px Accent scan line + 28 px trailing linear gradient band clipped to <see cref="ShotRect"/> while Analyzing.</item>
///   <item>Draws detected region callout boxes (6 px radius, rest 1 px @ 50%, highlighted/active 1.5 px @ 100% + 14% fill) with 160 ms fade-in.</item>
///   <item>Draws positioned region tags (18 px height, 6 px radius, left margin level with box top or inside top-left corner when narrow) with cached <see cref="TextLayout"/>s and hover/active inversion.</item>
///   <item>Handles pointer hit-testing for tags and smallest revealed box (<see cref="RegionAt"/>).</item>
/// </list>
/// </summary>
internal sealed class DesignToCodeCanvasEngine
{
    private static readonly Stroke s_restStroke = new(DesignToCodeToken.BoxStrokeThickness);
    private static readonly Stroke s_highlightStroke = new(DesignToCodeToken.BoxHighlightStrokeThickness);
    private static readonly Stroke s_frameStroke = new(1f);

    private readonly List<DesignToCodeRegionView> _views = new(8);
    private readonly Dictionary<(string Label, uint ColorKey), TextLayout> _tagLayouts = new(16);
    private TextEngine? _tagTextEngine;

    private DesignToCodeSource? _source;
    private string? _highlighted;
    private string? _active;
    private double _scanPosition = double.NaN;
    private Rect _shotRect;
    private Size _lastBounds;

    // Cached scan gradient paint (rebuilt only when accent color changes)
    private Color _cachedScanAccent;
    private bool _hasScanPaint;
    private float _cachedBandHeight;
    private Paint _scanBandPaint;

    public IReadOnlyList<DesignToCodeRegionView> Views => _views;
    public Rect ShotRect => _shotRect;
    public Size LastBounds => _lastBounds;
    public int PaintCount { get; private set; }

    public DesignToCodeSource? Source
    {
        get => _source;
        set
        {
            if (ReferenceEquals(_source, value)) return;
            _source = value;
            UpdateShotRect(_lastBounds);
        }
    }

    public string? Highlighted
    {
        get => _highlighted;
        set => _highlighted = value;
    }

    public string? Active
    {
        get => _active;
        set => _active = value;
    }

    public double ScanPosition
    {
        get => _scanPosition;
        set => _scanPosition = value;
    }

    public float AspectRatio
    {
        get
        {
            if (_source?.Image is { } img && img.Height > 0)
            {
                return (float)img.Width / img.Height;
            }
            if (_source is { SketchSize: { Width: > 0f, Height: > 0f } size })
            {
                return size.Width / size.Height;
            }
            return DesignToCodeSimulation.DefaultSketchWidth / DesignToCodeSimulation.DefaultSketchHeight;
        }
    }

    public bool IsHighlighted(string id)
        => string.Equals(id, _highlighted, StringComparison.Ordinal)
        || string.Equals(id, _active, StringComparison.Ordinal);

    public bool IsAnimating(ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full) return false;
        for (int i = 0; i < _views.Count; i++)
        {
            if (_views[i].Fading) return true;
        }
        return false;
    }

    public DesignToCodeRegionView SetRegion(DesignToCodeRegion region)
    {
        for (int i = 0; i < _views.Count; i++)
        {
            if (string.Equals(_views[i].Region.Id, region.Id, StringComparison.Ordinal))
            {
                _views[i].Region = region;
                return _views[i];
            }
        }
        var view = new DesignToCodeRegionView(region);
        _views.Add(view);
        return view;
    }

    public bool Reveal(DesignToCodeRegionView view, bool animate)
    {
        if (view.IsRevealed) return false;
        view.IsRevealed = true;
        if (!animate)
        {
            view.Opacity = 1.0;
            view.Fading = false;
            view.FadeElapsed = DesignToCodeToken.RegionFadeSeconds;
            return true;
        }
        view.Opacity = 0.0;
        view.FadeElapsed = 0.0;
        view.Fading = true;
        return true;
    }

    public bool RevealAll(bool animate)
    {
        bool changed = false;
        for (int i = 0; i < _views.Count; i++)
        {
            if (Reveal(_views[i], animate))
            {
                changed = true;
            }
        }
        return changed;
    }

    public void ClearRegions()
    {
        _views.Clear();
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool dirty = false;
        for (int i = 0; i < _views.Count; i++)
        {
            var view = _views[i];
            if (!view.Fading) continue;
            if (level != ArcMotionLevel.Full)
            {
                view.Opacity = 1.0;
                view.Fading = false;
                dirty = true;
                continue;
            }
            view.FadeElapsed += dt;
            double p = Math.Clamp(view.FadeElapsed / DesignToCodeToken.RegionFadeSeconds, 0.0, 1.0);
            view.Opacity = DesignToCodeToken.StandardEase(p);
            if (p >= 1.0)
            {
                view.Opacity = 1.0;
                view.Fading = false;
            }
            dirty = true;
        }
        return dirty;
    }

    public void UpdateShotRect(Size bounds)
    {
        _lastBounds = bounds;
        if (bounds.Width <= 0f || bounds.Height <= 0f)
        {
            _shotRect = default;
            return;
        }
        float pad = DesignToCodeToken.ShotPadding;
        var inner = new Rect(pad, pad, bounds.Width - 2f * pad, bounds.Height - 2f * pad);
        if (inner.Width <= 0f || inner.Height <= 0f)
        {
            inner = new Rect(0f, 0f, bounds.Width, bounds.Height);
        }
        float aspect = AspectRatio;
        float w = inner.Width;
        float h = w / aspect;
        if (h > inner.Height)
        {
            h = inner.Height;
            w = h * aspect;
        }
        _shotRect = new Rect(
            MathF.Round(inner.X + (inner.Width - w) * 0.5f),
            MathF.Round(inner.Y + (inner.Height - h) * 0.5f),
            MathF.Round(w),
            MathF.Round(h));
    }

    public Rect BoxOf(DesignToCodeRegion region)
    {
        var f = region.Fraction;
        return new Rect(
            _shotRect.X + f.X * _shotRect.Width,
            _shotRect.Y + f.Y * _shotRect.Height,
            f.Width * _shotRect.Width,
            f.Height * _shotRect.Height);
    }

    internal Rect MeasureTag(DesignToCodeRegion region, TextEngine engine, ArcDesignTokens tokens)
        => TagBounds(BoxOf(region), GetTagLayout(engine, region.Label, tokens.AccentStrong).Width);

    private Rect TagBounds(Rect box, float textWidth)
    {
        var size = _lastBounds;
        float tagW = MathF.Ceiling(textWidth) + DesignToCodeToken.TagPaddingX * 2f;
        float tagH = DesignToCodeToken.TagHeight;
        float x = box.X - DesignToCodeToken.TagGap - tagW;
        float y = box.Y;
        if (x < 0f)
        {
            x = box.X + DesignToCodeToken.TagGap;
            y = box.Y + DesignToCodeToken.TagGap;
        }
        x = MathF.Round(Math.Clamp(x, 0f, MathF.Max(0f, size.Width - tagW)));
        y = MathF.Round(Math.Clamp(y, 0f, MathF.Max(0f, size.Height - tagH)));

        return new Rect(x, y, tagW, tagH);
    }

    /// <summary>Hit-tests a revealed region tag first, then falls back to the smallest revealed region box.</summary>
    public string? HitTest(Point point)
    {
        for (int i = _views.Count - 1; i >= 0; i--)
        {
            var view = _views[i];
            if (view.IsRevealed && view.TagRect.Width > 0f && view.TagRect.Contains(point))
            {
                return view.Region.Id;
            }
        }
        return RegionAt(point);
    }

    /// <summary>The smallest revealed box containing <paramref name="point"/> (1:1 with <c>TKCode.Arc.DesignToCodeCanvas.RegionAt</c>).</summary>
    public string? RegionAt(Point point)
    {
        string? best = null;
        float bestArea = float.MaxValue;
        for (int i = 0; i < _views.Count; i++)
        {
            var view = _views[i];
            if (!view.IsRevealed) continue;
            var box = BoxOf(view.Region);
            if (box.Contains(point))
            {
                float area = box.Width * box.Height;
                if (area < bestArea)
                {
                    bestArea = area;
                    best = view.Region.Id;
                }
            }
        }
        return best;
    }

    public void Paint(DrawingContext dc, Rect contentBox, TextEngine textEngine, ArcDesignTokens tokens)
    {
        PaintCount++;
        var size = new Size(contentBox.Width, contentBox.Height);
        if (size.Width <= 0.5f || size.Height <= 0.5f || _source is null)
        {
            return;
        }
        if (MathF.Abs(size.Width - _lastBounds.Width) > 0.5f || MathF.Abs(size.Height - _lastBounds.Height) > 0.5f || _shotRect.Width <= 0f)
        {
            UpdateShotRect(size);
        }

        dc.Save();
        dc.Translate(contentBox.X, contentBox.Y);

        // 1. Draw screenshot bitmap or theme-aware sketch clipped to ShotCornerRadius
        var shot = _shotRect;
        var frame = new RoundRect(shot, DesignToCodeToken.ShotCornerRadius);
        if (_source.Image is { } bitmap)
        {
            dc.Save();
            dc.ClipRoundRect(frame);
            dc.DrawImage(bitmap, shot);
            dc.Restore();
            dc.StrokeRoundRect(new RoundRect(shot.Inflate(-0.5f), MathF.Max(0f, DesignToCodeToken.ShotCornerRadius - 0.5f)), tokens.Border, s_frameStroke);
        }
        else if (_source.Sketch is { } sketch)
        {
            var palette = new DesignToCodeSketchPalette(
                paper: tokens.SurfaceRaised,
                well: tokens.SurfaceMuted,
                ink: tokens.Foreground,
                mutedInk: tokens.TextMuted,
                line: tokens.Border,
                accent: tokens.Accent,
                accentSubtle: tokens.AccentSubtle,
                accentForeground: tokens.AccentForeground,
                fontFamilies: DesignToCodeToken.UiFonts,
                cornerRadius: DesignToCodeToken.ShotCornerRadius);
            dc.Save();
            dc.ClipRoundRect(frame);
            sketch(dc, shot, textEngine, palette);
            dc.Restore();
        }

        // 2. Draw revealed region boxes
        Color accent = tokens.Accent;
        for (int i = 0; i < _views.Count; i++)
        {
            var view = _views[i];
            if (!view.IsRevealed || view.Opacity <= 0.004)
            {
                view.TagRect = default;
                continue;
            }
            var box = BoxOf(view.Region);
            bool highlighted = IsHighlighted(view.Region.Id);
            float op = (float)Math.Clamp(view.Opacity, 0.0, 1.0);
            float inset = (highlighted ? DesignToCodeToken.BoxHighlightStrokeThickness : DesignToCodeToken.BoxStrokeThickness) * 0.5f;
            var rr = new RoundRect(box.Inflate(-inset), DesignToCodeToken.BoxCornerRadius);

            if (highlighted)
            {
                dc.FillRoundRect(rr, ArcSpecialAiParts.WithAlpha(accent, accent.A * DesignToCodeToken.BoxFillOpacity * op));
                dc.StrokeRoundRect(rr, ArcSpecialAiParts.WithAlpha(accent, accent.A * op), s_highlightStroke);
            }
            else
            {
                dc.StrokeRoundRect(rr, ArcSpecialAiParts.WithAlpha(accent, accent.A * DesignToCodeToken.BoxRestOpacity * op), s_restStroke);
            }
        }

        // 3. Draw scan line + 28 px trailing linear gradient band clipped to ShotRect
        if (double.IsFinite(_scanPosition))
        {
            float y = shot.Y + (float)Math.Clamp(_scanPosition, 0.0, 1.0) * shot.Height;
            float band = MathF.Min(DesignToCodeToken.ScanBandHeight, y - shot.Y);
            dc.Save();
            dc.ClipRoundRect(frame);
            if (band > 0.5f)
            {
                EnsureScanBandPaint(accent, band);
                dc.Save();
                dc.Translate(shot.X, y - band);
                dc.FillRect(new Rect(0f, 0f, shot.Width, band), _scanBandPaint);
                dc.Restore();
            }
            dc.FillRect(new Rect(shot.X, y - DesignToCodeToken.ScanLineThickness * 0.5f, shot.Width, DesignToCodeToken.ScanLineThickness), accent);
            dc.Restore();
        }

        // 4. Draw positioned region tags (left margin level with box top, or inside top-left corner when narrow)
        for (int i = 0; i < _views.Count; i++)
        {
            var view = _views[i];
            if (!view.IsRevealed || view.Opacity <= 0.004 || string.IsNullOrEmpty(view.Region.Label))
            {
                continue;
            }
            var box = BoxOf(view.Region);
            bool highlighted = IsHighlighted(view.Region.Id);
            float op = (float)Math.Clamp(view.Opacity, 0.0, 1.0);

            Color bg = highlighted ? tokens.Accent : tokens.AccentSubtle;
            Color fg = highlighted ? tokens.AccentForeground : tokens.AccentStrong;
            var layout = GetTagLayout(textEngine, view.Region.Label, fg);

            Rect tagRect = TagBounds(box, layout.Width);
            view.TagRect = tagRect;

            dc.FillRoundRect(new RoundRect(tagRect, DesignToCodeToken.TagCornerRadius), ArcSpecialAiParts.WithAlpha(bg, bg.A * op));
            float textX = tagRect.X + DesignToCodeToken.TagPaddingX;
            float textY = tagRect.Y + (tagRect.Height - layout.Height) * 0.5f;
            if (op >= 0.995f)
            {
                layout.Paint(dc, new Point(textX, textY));
            }
            else
            {
                dc.PushLayer(new LayerOptions(op));
                layout.Paint(dc, new Point(textX, textY));
                dc.PopLayer();
            }
        }

        dc.Restore();
    }

    private void EnsureScanBandPaint(Color accent, float bandHeight)
    {
        if (_hasScanPaint && _cachedScanAccent.Equals(accent) && MathF.Abs(_cachedBandHeight - bandHeight) < 0.25f)
        {
            return;
        }
        _hasScanPaint = true;
        _cachedScanAccent = accent;
        _cachedBandHeight = bandHeight;
        Span<GradientStop> stops =
        [
            new GradientStop(0f, ArcSpecialAiParts.WithAlpha(accent, 0f)),
            new GradientStop(1f, ArcSpecialAiParts.WithAlpha(accent, accent.A * (46f / 255f))),
        ];
        _scanBandPaint = new Paint(new LinearGradientBrush(new Point(0f, 0f), new Point(0f, bandHeight), stops));
    }

    private TextLayout GetTagLayout(TextEngine engine, string label, Color color)
    {
        if (!ReferenceEquals(_tagTextEngine, engine))
        {
            _tagTextEngine = engine;
            _tagLayouts.Clear();
        }
        var key = (label, DesignToCodeToken.PackRgba(color));
        if (!_tagLayouts.TryGetValue(key, out var layout))
        {
            if (_tagLayouts.Count > 64) _tagLayouts.Clear();
            var style = new TextStyle
            {
                FontFamilies = DesignToCodeToken.UiFonts,
                FontSize = DesignToCodeToken.TagFontSize,
                FontWeight = FontWeight.Medium,
                Color = color,
            };
            var para = new ParagraphStyle
            {
                TextStyle = style,
                MaxLines = 1,
                WhiteSpace = WhiteSpace.NoWrap,
            };
            layout = engine.CreateLayout(label, para, float.PositiveInfinity);
            _tagLayouts[key] = layout;
        }
        return layout;
    }
}
