using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Bounded per-<see cref="TextEngine"/> layout cache for <see cref="PromptCachePainter"/> so steady-state
/// 60fps animation frames perform zero redundant text shaping.
/// </summary>
internal sealed class PromptCacheTextCache
{
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private readonly record struct SingleKey(string Text, int SizeTenths, FontWeight Weight, bool Tabular);
    private readonly record struct WrapKey(string Text, int SizeTenths, int LineHeightTenths, int MaxWidthPx, FontWeight Weight, bool Tabular);

    private TextEngine? _engine;
    private readonly Dictionary<SingleKey, TextLayout> _single = new(128);
    private readonly Dictionary<WrapKey, TextLayout> _wrapped = new(64);

    public void EnsureEngine(TextEngine engine)
    {
        if (ReferenceEquals(_engine, engine)) return;
        _engine = engine;
        _single.Clear();
        _wrapped.Clear();
    }

    public TextLayout Get(TextEngine engine, string text, float fontSize, FontWeight? weight = null, bool tabular = false)
    {
        EnsureEngine(engine);
        if (_single.Count > 512) _single.Clear();
        var w = weight ?? FontWeight.Normal;
        var key = new SingleKey(text, (int)MathF.Round(fontSize * 10f), w, tabular);
        if (_single.TryGetValue(key, out var cached)) return cached;

        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = fontSize,
            FontWeight = w,
            Color = Color.Black,
            Features = tabular ? s_tabularFeatures : [],
        };
        var layout = engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
        _single[key] = layout;
        return layout;
    }

    public TextLayout GetWrapped(
        TextEngine engine,
        string text,
        float fontSize,
        float lineHeight,
        float maxWidth,
        FontWeight? weight = null,
        bool tabular = false)
    {
        EnsureEngine(engine);
        if (_wrapped.Count > 256) _wrapped.Clear();
        var w = weight ?? FontWeight.Normal;
        int maxPx = Math.Max(16, (int)MathF.Floor(maxWidth));
        var key = new WrapKey(text, (int)MathF.Round(fontSize * 10f), (int)MathF.Round(lineHeight * 10f), maxPx, w, tabular);
        if (_wrapped.TryGetValue(key, out var cached)) return cached;

        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = fontSize,
            FontWeight = w,
            Color = Color.Black,
            Features = tabular ? s_tabularFeatures : [],
        };
        var paragraph = new ParagraphStyle
        {
            TextStyle = style,
            LineHeight = new LineHeight(new PixelLineHeight(lineHeight)),
        };
        var layout = engine.CreateLayout(text, paragraph, maxPx);
        _wrapped[key] = layout;
        return layout;
    }
}

/// <summary>
/// Cached color palette for <see cref="PromptCache"/> matching official <c>TKCode.Arc.PromptCachePalette</c> 1:1:
/// segment series order [Series3, Series2, Series4, Series1], OKLab-mixed cached fills (28% into Surface),
/// 55% alpha 1px outlines, 80% OKLab-mixed luminance bands, and 76% OKLab-mixed message ink.
/// </summary>
internal sealed class PromptCachePalette
{
    public static readonly int[] SeriesOrder = [2, 1, 3, 0];

    public Color Surface { get; }
    public Color Track { get; }
    public Color Message { get; }
    public Color Warning { get; }
    public Color KeySolid { get; }
    public Color KeyCached { get; }
    public Color KeyOutline { get; }
    public Color[] Solid { get; }
    public Color[] CachedFill { get; }
    public Color[] CachedOutline { get; }
    public Color[] BandPeak { get; }

    public PromptCachePalette(ArcDesignTokens tokens, IReadOnlyList<PromptCacheSegment> segments)
    {
        Surface = tokens.Surface;
        Track = tokens.SurfaceMuted;
        Message = Oklch.MixOklab(tokens.Surface, tokens.Foreground, 0.76);
        Warning = tokens.Warning;
        KeySolid = tokens.TextSecondary;
        KeyCached = Oklch.MixOklab(tokens.Surface, KeySolid, 0.20);
        KeyOutline = Oklch.WithAlpha(KeySolid, 0.50);

        Color[] series = [tokens.Series1, tokens.Series2, tokens.Series3, tokens.Series4];
        int count = segments.Count;
        Solid = new Color[count];
        CachedFill = new Color[count];
        CachedOutline = new Color[count];
        BandPeak = new Color[count];

        for (int i = 0; i < count; i++)
        {
            Color c = segments[i].Color ?? series[SeriesOrder[i % SeriesOrder.Length]];
            Solid[i] = c;
            CachedFill[i] = Oklch.MixOklab(tokens.Surface, c, 0.28);
            CachedOutline[i] = Oklch.WithAlpha(c, 0.55);
            BandPeak[i] = Oklch.MixOklab(tokens.Surface, c, 0.80);
        }
    }

    public Color SolidOf(int i) => Solid.Length == 0 ? Track : Solid[i % Solid.Length];
    public Color CachedOf(int i) => CachedFill.Length == 0 ? Track : CachedFill[i % CachedFill.Length];
    public Color OutlineOf(int i) => CachedOutline.Length == 0 ? Track : CachedOutline[i % CachedOutline.Length];
    public Color BandPeakOf(int i) => BandPeak.Length == 0 ? Track : BandPeak[i % BandPeak.Length];
}

/// <summary>Hit-test record for interactive pointer hover over a request row bar or cache panel bar segment.</summary>
internal readonly record struct PromptCacheSegmentHitBox(int RowIndex, int SegmentIndex, Rect Bounds);

/// <summary>
/// Pixel-exact vector &amp; typography renderer for <see cref="PromptCache"/> painting the Legend, Split
/// (Request Table + Cache Panel with TTL Ring, dashed/solid frame, and Pricing), Crossfading Caption,
/// Flying Segment Overlay, Hover Inspector, and Footer Rolling Statistics via <see cref="DrawingSurface"/>
/// with ZERO per-frame DOM rebuilds.
/// </summary>
internal sealed class PromptCachePainter
{
    public const float SectionGap = 20f;
    public const float PanelWidth = 192f;
    public const float PanelGap = 24f;
    public const float PanelPadding = 16f;
    public const float PanelRadius = 22f;
    public const float RingSlot = 36f;
    public const float RingDiameter = 33f;
    public const float RingThickness = 3f;
    public const float BarHeight = 10f;
    public const float BarGap = 2f;
    public const float BarRadius = 3f;
    public const float MarkWidth = 2f;
    public const float MarkOverhang = 5f;
    public const float ColumnGap = 12f;
    public const float HeaderLine = 16.8f;
    public const float HeaderPad = 8f;
    public const float HeaderGap = 12f;
    public const float RowGap = 16f;
    public const float RowLineHeight = 20f;
    public const float BarTop = 26f;
    public const float KeySize = 10f;
    public const float KeyGap = 6f;
    public const float KeySpacing = 14f;
    public const float StatWidth = 192f;
    public const float StatGap = 24f;
    public const string Dash = "–";

    private static readonly float[] s_dashPattern = [3f, 3f];
    private static readonly Stroke s_outlineStroke = new(1f);
    private static readonly Stroke s_dashedFrameStroke = new(1f, StrokeCap.Butt, StrokeJoin.Miter, 4f, s_dashPattern);
    private static readonly Stroke s_ringTrackStroke = new(RingThickness);
    private static readonly Stroke s_ringArcStroke = new(RingThickness, StrokeCap.Round, StrokeJoin.Round);

    private readonly PromptCacheTextCache _text = new();
    private readonly List<PromptCacheSegmentHitBox> _hitBoxes = new(24);
    private readonly Rect[] _scratchSegments = new Rect[32];
    private readonly Rect[] _cacheSegments = new Rect[32];
    private readonly Rect[][] _rowSegments =
    [
        new Rect[32],
        new Rect[32],
        new Rect[32],
        new Rect[32],
    ];
    private readonly Rect[] _rowMessageRects = new Rect[4];
    private readonly Rect[] _rowBarRects = new Rect[4];
    private Rect _cacheBarRect;

    private PromptCachePalette? _palette;
    private ArcDesignTokens? _paletteTokens;
    private PromptCacheSegment[]? _paletteSegments;

    // Cached formatted legend counts, column sizers, prices, SVG DisplayLists, and rolling readout strings
    private readonly record struct IconKey(SvgDocument Doc, Color Color, int SizeTenths);
    private readonly Dictionary<IconKey, DisplayList> _iconCache = new(16);
    private PromptCacheSegment[]? _legendSegmentsRef;
    private string[] _legendTokenStrings = [];

    private TextEngine? _colCacheEngine;
    private PromptCacheSegment[]? _colCacheSegments;
    private PromptCacheRequest[]? _colCacheRequests;
    private PromptCachePricing? _colCachePricing;
    private PromptCacheFirstTokenEstimator? _colCacheEstimator;
    private PromptCacheLabels? _colCacheLabels;
    private float _colW0, _colW1, _colW2;

    private PromptCachePricing? _priceCacheRef;
    private string _priceInputStr = "";
    private string _priceWriteStr = "";
    private string _priceReadStr = "";

    private long _cachedPanelTokKey = long.MinValue;
    private PromptCacheLabels? _cachedPanelTokLabels;
    private string _cachedPanelTokStr = "";

    private string? _cachedCostStr, _cachedUncachedStr, _cachedCostDetailStr;
    private PromptCacheLabels? _cachedCostDetailLabels;
    private string? _cachedAvgFirstStr, _cachedAvgUncachedStr, _cachedSpeedDetailStr;
    private PromptCacheLabels? _cachedSpeedDetailLabels;

    private string[] GetLegendTokenStrings(PromptCacheSegment[] segments)
    {
        if (ReferenceEquals(_legendSegmentsRef, segments)) return _legendTokenStrings;
        _legendSegmentsRef = segments;
        _legendTokenStrings = new string[segments.Length];
        for (int i = 0; i < segments.Length; i++)
        {
            _legendTokenStrings[i] = PromptCacheMath.FormatTokens(segments[i].Tokens);
        }
        return _legendTokenStrings;
    }

    private PromptCacheLabels? _cachedReqTitleLabels;
    private string[] _cachedReqTitles = [];
    private double[] _cachedRowClockVal = [];
    private string[] _cachedRowClockStr = [];
    private double[] _cachedRowProcVal = [];
    private string[] _cachedRowProcStr = [];
    private double[] _cachedRowCostVal = [];
    private string[] _cachedRowCostStr = [];
    private double[] _cachedRowFtVal = [];
    private string[] _cachedRowFtStr = [];

    private string GetRequestTitle(PromptCacheLabels labels, int index, int rowCount)
    {
        if (!ReferenceEquals(_cachedReqTitleLabels, labels) || _cachedReqTitles.Length < rowCount)
        {
            _cachedReqTitleLabels = labels;
            _cachedReqTitles = new string[rowCount];
            for (int k = 0; k < rowCount; k++)
            {
                _cachedReqTitles[k] = labels.RequestTitle(k + 1);
            }
        }
        return _cachedReqTitles[index];
    }

    private void EnsureRowStringCaches(int count)
    {
        if (_cachedRowClockVal.Length >= count) return;
        _cachedRowClockVal = new double[count];
        _cachedRowClockStr = new string[count];
        _cachedRowProcVal = new double[count];
        _cachedRowProcStr = new string[count];
        _cachedRowCostVal = new double[count];
        _cachedRowCostStr = new string[count];
        _cachedRowFtVal = new double[count];
        _cachedRowFtStr = new string[count];
        Array.Fill(_cachedRowClockVal, double.NaN);
        Array.Fill(_cachedRowProcVal, double.NaN);
        Array.Fill(_cachedRowCostVal, double.NaN);
        Array.Fill(_cachedRowFtVal, double.NaN);
    }

    private void DrawIconCached(DrawingContext dc, SvgDocument icon, Rect rect, Color color)
    {
        int sizeTenths = (int)MathF.Round(rect.Width * 10f);
        var key = new IconKey(icon, color, sizeTenths);
        if (!_iconCache.TryGetValue(key, out var list))
        {
            if (_iconCache.Count > 64) _iconCache.Clear();
            list = icon.ToDisplayList(
                new Rect(0f, 0f, rect.Width, rect.Height),
                new SvgRenderOptions { CurrentColor = color, ClipToViewport = false });
            _iconCache[key] = list;
        }
        dc.Save();
        dc.Translate(rect.X, rect.Y);
        dc.DrawDisplayList(list);
        dc.Restore();
    }

    public PromptCacheWidthMode LastMode { get; private set; } = PromptCacheWidthMode.Wide;
    public float LastStageHeight { get; private set; } = 360f;
    public float LastStatsHeight { get; private set; } = 68f;
    public IReadOnlyList<PromptCacheSegmentHitBox> HitBoxes => _hitBoxes;

    private PromptCachePalette EnsurePalette(ArcDesignTokens tokens, PromptCacheSegment[] segments)
    {
        if (_palette is not null && ReferenceEquals(_paletteTokens, tokens) && ReferenceEquals(_paletteSegments, segments))
        {
            return _palette;
        }
        _paletteTokens = tokens;
        _paletteSegments = segments;
        _palette = new PromptCachePalette(tokens, segments);
        return _palette;
    }

    public float PaintStage(
        DrawingContext dc,
        Rect bounds,
        TextEngine textEngine,
        PromptCacheEngine engine,
        ArcDesignTokens tokens)
    {
        if (bounds.Width <= 4f || bounds.Height <= 4f) return LastStageHeight;

        float width = bounds.Width;
        var mode = PromptCacheMath.ModeForContentWidth(width);
        LastMode = mode;

        var palette = EnsurePalette(tokens, engine.Segments);
        _hitBoxes.Clear();

        dc.Save();
        dc.Translate(bounds.X, bounds.Y);

        // 1. Legend (wrapping items with 10x10 swatches, labels, and tabular token counts)
        float y = PaintLegend(dc, textEngine, width, engine, palette, tokens);
        y += SectionGap;

        // 2. Split: Wide = Table (left) + CachePanel (right 192px); Narrow/Compact = CachePanel (top) + Table (bottom)
        if (mode == PromptCacheWidthMode.Wide)
        {
            float tableW = MathF.Max(120f, width - PanelWidth - PanelGap);
            float panelX = width - PanelWidth;
            float tableH = PaintTable(dc, textEngine, 0f, y, tableW, mode, engine, palette, tokens);
            float panelH = PaintCachePanel(dc, textEngine, panelX, y, PanelWidth, mode, engine, palette, tokens);
            y += MathF.Max(tableH, panelH);
        }
        else
        {
            float panelH = PaintCachePanel(dc, textEngine, 0f, y, width, mode, engine, palette, tokens);
            y += panelH + SectionGap;
            float tableH = PaintTable(dc, textEngine, 0f, y, width, mode, engine, palette, tokens);
            y += tableH;
        }

        // 3. Caption (crossfading wrapped text, 2 lines reserved wide/narrow, 3 lines compact)
        y += SectionGap;
        float captionH = PaintCaption(dc, textEngine, 0f, y, width, mode, engine, tokens);
        y += captionH;

        // 4. Flight overlay (lifted segments gliding from active request row bar into cache panel bar)
        PaintFlight(dc, engine, palette);

        // 5. Hover inspector pill (subtle floating tooltip when hovering a bar segment or request row)
        PaintHoverTooltip(dc, textEngine, width, engine, palette, tokens);

        dc.Restore();

        LastStageHeight = MathF.Ceiling(y);
        return LastStageHeight;
    }

    public float MeasureStageHeight(TextEngine? textEngine, float width, PromptCacheEngine engine)
    {
        var mode = PromptCacheMath.ModeForContentWidth(width);
        float legendH = textEngine is not null
            ? MeasureLegendHeight(textEngine, width, engine)
            : (width < 460f ? 42f : 18f);

        float tableH = EstimateTableHeight(engine.Rows.Length, mode);
        float panelH = EstimatePanelHeight(textEngine, mode == PromptCacheWidthMode.Wide ? PanelWidth : width, mode, engine);
        float splitH = mode == PromptCacheWidthMode.Wide
            ? MathF.Max(tableH, panelH)
            : panelH + SectionGap + tableH;

        float captionMinH = mode == PromptCacheWidthMode.Compact ? 58.8f : 39.2f;
        return MathF.Ceiling(legendH + SectionGap + splitH + SectionGap + captionMinH);
    }

    // ------------------------------------------------------------------ 1. Legend

    private float MeasureLegendHeight(TextEngine textEngine, float width, PromptCacheEngine engine)
    {
        float x = 0f;
        float y = 0f;
        float lineH = 16.8f;
        var segments = engine.Segments;
        for (int i = 0; i <= segments.Length; i++)
        {
            float itemW;
            if (i < segments.Length)
            {
                var lbl = _text.Get(textEngine, segments[i].Label, 12f);
                var cnt = _text.Get(textEngine, PromptCacheMath.FormatTokens(segments[i].Tokens), 12f, tabular: true);
                itemW = 10f + 6f + lbl.Width + 6f + cnt.Width;
            }
            else
            {
                var lbl = _text.Get(textEngine, engine.Labels.MessageLabel, 12f);
                itemW = 10f + 6f + lbl.Width;
            }
            if (x > 0f && x + itemW > width + 0.5f)
            {
                x = 0f;
                y += lineH + 6f;
            }
            x += itemW + 16f;
        }
        return y + lineH;
    }

    private float PaintLegend(
        DrawingContext dc,
        TextEngine textEngine,
        float width,
        PromptCacheEngine engine,
        PromptCachePalette palette,
        ArcDesignTokens tokens)
    {
        float x = 0f;
        float y = 0f;
        const float lineH = 16.8f;
        var segments = engine.Segments;
        var legendCounts = GetLegendTokenStrings(segments);

        for (int i = 0; i <= segments.Length; i++)
        {
            bool isMsg = i == segments.Length;
            string labelText = isMsg ? engine.Labels.MessageLabel : segments[i].Label;
            string? countText = isMsg ? null : legendCounts[i];
            Color swatchColor = isMsg ? palette.Message : palette.SolidOf(i);

            var lblLayout = _text.Get(textEngine, labelText, 12f);
            TextLayout? cntLayout = countText is not null ? _text.Get(textEngine, countText, 12f, tabular: true) : null;
            float itemW = 10f + 6f + lblLayout.Width + (cntLayout is not null ? 6f + cntLayout.Width : 0f);

            if (x > 0f && x + itemW > width + 0.5f)
            {
                x = 0f;
                y += lineH + 6f;
            }

            float swatchY = y + (lineH - 10f) * 0.5f;
            dc.FillRoundRect(new RoundRect(new Rect(x, swatchY, 10f, 10f), 3f), swatchColor);

            float lx = x + 16f;
            lblLayout.Paint(dc, new Point(lx, y + (lineH - lblLayout.Height) * 0.5f), new Paint(tokens.TextSecondary));
            if (cntLayout is not null)
            {
                cntLayout.Paint(dc, new Point(lx + lblLayout.Width + 6f, y + (lineH - cntLayout.Height) * 0.5f), new Paint(tokens.TextMuted));
            }

            x += itemW + 16f;
        }

        return y + lineH;
    }

    // ------------------------------------------------------------------ 2A. Request Table

    private static float EstimateTableHeight(int rowCount, PromptCacheWidthMode mode)
    {
        if (mode == PromptCacheWidthMode.Compact)
        {
            float h = HeaderLine + HeaderPad + HeaderLine + HeaderPad + 1f + HeaderGap;
            h += rowCount * (BarTop + BarHeight + 6.2f + 19.6f) + Math.Max(0, rowCount - 1) * RowGap;
            return h;
        }
        else
        {
            float h = HeaderLine + HeaderPad + 1f + HeaderGap;
            h += rowCount * (BarTop + BarHeight) + Math.Max(0, rowCount - 1) * RowGap;
            return h;
        }
    }

    private float PaintTable(
        DrawingContext dc,
        TextEngine textEngine,
        float originX,
        float originY,
        float width,
        PromptCacheWidthMode mode,
        PromptCacheEngine engine,
        PromptCachePalette palette,
        ArcDesignTokens tokens)
    {
        var labels = engine.Labels;
        var rows = engine.Rows;

        // Header fill keys: [solid] Processed   [cached] From cache
        float keyY = originY + (HeaderLine - KeySize) * 0.5f;
        var keySolidRect = new Rect(originX, keyY, KeySize, KeySize);
        dc.FillRoundRect(new RoundRect(keySolidRect, 3f), palette.KeySolid);

        float kx = originX + KeySize + KeyGap;
        var keyProc = _text.Get(textEngine, labels.ProcessedKey, 12f);
        keyProc.Paint(dc, new Point(kx, originY + (HeaderLine - keyProc.Height) * 0.5f), new Paint(tokens.TextMuted));
        kx += keyProc.Width + KeySpacing;

        var keyCachedRect = new Rect(kx, keyY, KeySize, KeySize);
        dc.FillRoundRect(new RoundRect(keyCachedRect, 3f), palette.KeyCached);
        dc.StrokeRoundRect(new RoundRect(keyCachedRect.Inflate(-0.5f), 2.5f), palette.KeyOutline, s_outlineStroke);

        kx += KeySize + KeyGap;
        var keyCachedLbl = _text.Get(textEngine, labels.CachedKey, 12f);
        keyCachedLbl.Paint(dc, new Point(kx, originY + (HeaderLine - keyCachedLbl.Height) * 0.5f), new Paint(tokens.TextMuted));

        // Column headings
        var headProc = _text.Get(textEngine, labels.ProcessedColumn, 12f);
        var headCost = _text.Get(textEngine, labels.CostColumn, 12f);
        var headFirst = _text.Get(textEngine, labels.FirstTokenColumn, 12f);

        float separatorY;
        float firstColWidth;
        Span<float> colWidths = stackalloc float[3];
        Span<float> colLefts = stackalloc float[3];

        if (mode == PromptCacheWidthMode.Compact)
        {
            float third = width / 3f;
            float headY = originY + HeaderLine + HeaderPad;
            headProc.Paint(dc, new Point(originX, headY + (HeaderLine - headProc.Height) * 0.5f), new Paint(tokens.TextMuted));
            headCost.Paint(dc, new Point(originX + third, headY + (HeaderLine - headCost.Height) * 0.5f), new Paint(tokens.TextMuted));
            headFirst.Paint(dc, new Point(originX + third * 2f, headY + (HeaderLine - headFirst.Height) * 0.5f), new Paint(tokens.TextMuted));
            separatorY = headY + HeaderLine + HeaderPad;
            firstColWidth = width;
        }
        else
        {
            ComputeColumns(textEngine, width, engine, headProc, headCost, headFirst, colWidths, out firstColWidth);
            float cx = originX + firstColWidth + ColumnGap;
            colLefts[0] = cx;
            headProc.Paint(dc, new Point(cx + colWidths[0] - headProc.Width, originY + (HeaderLine - headProc.Height) * 0.5f), new Paint(tokens.TextMuted));
            cx += colWidths[0] + ColumnGap;
            colLefts[1] = cx;
            headCost.Paint(dc, new Point(cx + colWidths[1] - headCost.Width, originY + (HeaderLine - headCost.Height) * 0.5f), new Paint(tokens.TextMuted));
            cx += colWidths[1] + ColumnGap;
            colLefts[2] = cx;
            headFirst.Paint(dc, new Point(cx + colWidths[2] - headFirst.Width, originY + (HeaderLine - headFirst.Height) * 0.5f), new Paint(tokens.TextMuted));
            separatorY = originY + HeaderLine + HeaderPad;
        }

        // Hairline under header
        dc.FillRect(new Rect(originX, separatorY, width, 1f), tokens.BorderSubtle);

        float y = separatorY + 1f + HeaderGap;
        double now = engine.StoryTime;
        double wall = engine.WallTime;
        bool full = engine.IsFullMotion;

        EnsureRowStringCaches(rows.Length);

        for (int i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            float fade = row.PendingReset
                ? (float)(1.0 - Math.Clamp((now - row.FadeFrom) / PromptCacheTimeline.RowFadeSeconds, 0.0, 1.0))
                : 1f;

            var plan = row.Plan;
            bool started = row.Started && plan is not null;
            float titleIn = !started ? 0f : full ? (float)Math.Clamp((now - plan!.Start) / 0.24, 0.0, 1.0) : 1f;
            float timeIn = !started ? 0f : full ? (float)Math.Clamp((now - plan!.Start) / PromptCacheTimeline.CachedFadeSeconds, 0.0, 1.0) : 1f;

            // Top line: Request N + simulated clock (left), Status (right)
            string titleText = GetRequestTitle(labels, i, rows.Length);
            var titleLayout = _text.Get(textEngine, titleText, 14f, FontWeight.Medium);
            float titleY = y + (RowLineHeight - titleLayout.Height) * 0.5f;

            titleLayout.Paint(dc, new Point(originX, titleY), new Paint(tokens.TextMuted));
            float fgAlpha = titleIn * fade;
            if (fgAlpha > 0.005f)
            {
                Color fgCol = fgAlpha >= 0.995f ? tokens.Foreground : Oklch.WithAlpha(tokens.Foreground, tokens.Foreground.A * fgAlpha);
                titleLayout.Paint(dc, new Point(originX, titleY), new Paint(fgCol));
            }

            if (row.Result is { } res && started && timeIn * fade > 0.005f)
            {
                if (_cachedRowClockVal[i] != res.Time || _cachedRowClockStr[i] is null)
                {
                    _cachedRowClockVal[i] = res.Time;
                    _cachedRowClockStr[i] = PromptCacheMath.FormatClock(res.Time);
                }
                var timeLayout = _text.Get(textEngine, _cachedRowClockStr[i], 14f, tabular: true);
                float ta = timeIn * fade;
                Color timeCol = ta >= 0.995f ? tokens.TextMuted : Oklch.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * ta);
                timeLayout.Paint(dc, new Point(originX + titleLayout.Width + 8f, y + (RowLineHeight - timeLayout.Height) * 0.5f), new Paint(timeCol));
            }

            // Right-aligned row status
            if (started || row.Status.IsAnimating(wall))
            {
                PaintStatus(
                    dc,
                    textEngine,
                    new Rect(originX, y, firstColWidth, RowLineHeight),
                    row.Status,
                    alignRight: true,
                    fade,
                    tokens,
                    wall,
                    full);
            }

            // Bar
            var barRect = new Rect(originX, y + BarTop, firstColWidth, BarHeight);
            if (i < _rowBarRects.Length) _rowBarRects[i] = barRect;
            PaintRowBar(dc, barRect, i, started ? plan : null, fade, engine, palette, tokens);

            // Three rolling numbers (cached per row so steady-state frames allocate zero strings)
            string num0;
            string num1;
            string num2;
            if (row.Done)
            {
                double v0 = row.Processed.Value(now);
                if (_cachedRowProcVal[i] != v0 || _cachedRowProcStr[i] is null)
                {
                    _cachedRowProcVal[i] = v0;
                    _cachedRowProcStr[i] = PromptCacheMath.FormatTokens(v0);
                }
                num0 = _cachedRowProcStr[i];

                double v1 = row.Cost.Value(now);
                if (_cachedRowCostVal[i] != v1 || _cachedRowCostStr[i] is null)
                {
                    _cachedRowCostVal[i] = v1;
                    _cachedRowCostStr[i] = PromptCacheMath.FormatCost(v1);
                }
                num1 = _cachedRowCostStr[i];

                double v2 = row.FirstToken.Value(now);
                if (_cachedRowFtVal[i] != v2 || _cachedRowFtStr[i] is null)
                {
                    _cachedRowFtVal[i] = v2;
                    _cachedRowFtStr[i] = PromptCacheMath.FormatSeconds(v2);
                }
                num2 = _cachedRowFtStr[i];
            }
            else
            {
                num0 = Dash;
                num1 = Dash;
                num2 = Dash;
            }
            float numAlpha = row.Done ? fade : 1f;
            Color numCol = numAlpha >= 0.995f ? tokens.Foreground : Oklch.WithAlpha(tokens.Foreground, tokens.Foreground.A * numAlpha);
            var numPaint = new Paint(numCol);

            var l0 = _text.Get(textEngine, num0, 14f, tabular: true);
            var l1 = _text.Get(textEngine, num1, 14f, tabular: true);
            var l2 = _text.Get(textEngine, num2, 14f, tabular: true);

            if (mode == PromptCacheWidthMode.Compact)
            {
                float third = width / 3f;
                float numbersY = y + BarTop + BarHeight + 6.2f;
                l0.Paint(dc, new Point(originX, numbersY + (19.6f - l0.Height) * 0.5f), numPaint);
                l1.Paint(dc, new Point(originX + third, numbersY + (19.6f - l1.Height) * 0.5f), numPaint);
                l2.Paint(dc, new Point(originX + third * 2f, numbersY + (19.6f - l2.Height) * 0.5f), numPaint);
                y = numbersY + 19.6f + RowGap;
            }
            else
            {
                const float rowHeight = BarTop + BarHeight;
                l0.Paint(dc, new Point(colLefts[0] + colWidths[0] - l0.Width, y + (rowHeight - l0.Height) * 0.5f), numPaint);
                l1.Paint(dc, new Point(colLefts[1] + colWidths[1] - l1.Width, y + (rowHeight - l1.Height) * 0.5f), numPaint);
                l2.Paint(dc, new Point(colLefts[2] + colWidths[2] - l2.Width, y + (rowHeight - l2.Height) * 0.5f), numPaint);
                y += rowHeight + RowGap;
            }
        }

        if (rows.Length > 0) y -= RowGap;
        return y - originY;
    }

    private void ComputeColumns(
        TextEngine textEngine,
        float width,
        PromptCacheEngine engine,
        TextLayout headProc,
        TextLayout headCost,
        TextLayout headFirst,
        Span<float> colWidths,
        out float firstColWidth)
    {
        if (!ReferenceEquals(_colCacheEngine, textEngine)
            || !ReferenceEquals(_colCacheSegments, engine.Segments)
            || !ReferenceEquals(_colCacheRequests, engine.Requests)
            || !ReferenceEquals(_colCachePricing, engine.Pricing)
            || !ReferenceEquals(_colCacheEstimator, engine.FirstTokenEstimator)
            || !ReferenceEquals(_colCacheLabels, engine.Labels))
        {
            _colCacheEngine = textEngine;
            _colCacheSegments = engine.Segments;
            _colCacheRequests = engine.Requests;
            _colCachePricing = engine.Pricing;
            _colCacheEstimator = engine.FirstTokenEstimator;
            _colCacheLabels = engine.Labels;

            string sampleProc = "0";
            string sampleCost = PromptCacheMath.FormatCost(0);
            string sampleFirst = PromptCacheMath.FormatSeconds(0);

            int[] segTokens = new int[engine.Segments.Length];
            for (int i = 0; i < segTokens.Length; i++) segTokens[i] = Math.Max(0, engine.Segments[i].Tokens);

            foreach (var req in engine.Requests)
            {
                var rWrite = PromptCacheMath.Compute(segTokens, req.Tokens, PromptCacheRequestKind.Write, null, engine.Pricing, engine.FirstTokenEstimator);
                var rHit = PromptCacheMath.Compute(segTokens, req.Tokens, PromptCacheRequestKind.Hit, null, engine.Pricing, engine.FirstTokenEstimator);
                sampleProc = Longer(sampleProc, PromptCacheMath.FormatTokens(rWrite.ProcessedTokens));
                sampleProc = Longer(sampleProc, PromptCacheMath.FormatTokens(rHit.ProcessedTokens));
                sampleCost = Longer(sampleCost, PromptCacheMath.FormatCost(rWrite.Cost));
                sampleCost = Longer(sampleCost, PromptCacheMath.FormatCost(rHit.Cost));
                sampleFirst = Longer(sampleFirst, PromptCacheMath.FormatSeconds(rWrite.FirstToken));
                sampleFirst = Longer(sampleFirst, PromptCacheMath.FormatSeconds(rHit.FirstToken));
            }

            var sizer0 = _text.Get(textEngine, ReplaceDigitsWithZero(sampleProc), 14f, tabular: true);
            var sizer1 = _text.Get(textEngine, ReplaceDigitsWithZero(sampleCost), 14f, tabular: true);
            var sizer2 = _text.Get(textEngine, ReplaceDigitsWithZero(sampleFirst), 14f, tabular: true);

            _colW0 = MathF.Ceiling(MathF.Max(headProc.Width, sizer0.Width));
            _colW1 = MathF.Ceiling(MathF.Max(headCost.Width, sizer1.Width));
            _colW2 = MathF.Ceiling(MathF.Max(headFirst.Width, sizer2.Width));
        }

        colWidths[0] = _colW0;
        colWidths[1] = _colW1;
        colWidths[2] = _colW2;
        firstColWidth = MathF.Max(0f, width - (_colW0 + _colW1 + _colW2) - 3f * ColumnGap);
    }

    private static string Longer(string a, string b) => b.Length > a.Length ? b : a;

    private static string ReplaceDigitsWithZero(string text)
    {
        char[] chars = text.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            if (char.IsDigit(chars[i])) chars[i] = '0';
        }
        return new string(chars);
    }

    private void PaintRowBar(
        DrawingContext dc,
        Rect barRect,
        int rowIndex,
        PromptCacheRequestPlan? plan,
        float contentOpacity,
        PromptCacheEngine engine,
        PromptCachePalette palette,
        ArcDesignTokens tokens)
    {
        int n = Math.Min(engine.Grows.Length, 32);
        if (n == 0 && engine.MessageGrow <= 0) return;

        Span<Rect> segs = rowIndex < _rowSegments.Length
            ? _rowSegments[rowIndex].AsSpan(0, n)
            : _scratchSegments.AsSpan(0, n);
        Rect msgRect = PromptCacheTimeline.Layout(
            engine.Grows, 0, n, engine.MessageGrow,
            barRect.X, barRect.Y, barRect.Width, BarHeight, BarGap, segs);
        if (rowIndex < _rowMessageRects.Length) _rowMessageRects[rowIndex] = msgRect;

        // Register hit boxes for hover inspection
        for (int i = 0; i < n; i++)
        {
            _hitBoxes.Add(new PromptCacheSegmentHitBox(rowIndex, i, segs[i].Inflate(0f, 4f)));
        }
        if (msgRect.Width > 0.5f)
        {
            _hitBoxes.Add(new PromptCacheSegmentHitBox(rowIndex, n, msgRect.Inflate(0f, 4f)));
        }

        // Tracks
        for (int i = 0; i < n; i++)
        {
            if (segs[i].Width > 0.1f)
            {
                dc.FillRoundRect(new RoundRect(segs[i], BarRadius), palette.Track);
            }
        }
        if (msgRect.Width > 0.1f)
        {
            dc.FillRoundRect(new RoundRect(msgRect, BarRadius), palette.Track);
        }

        if (plan is null) return;

        double now = engine.StoryTime;
        bool full = engine.IsFullMotion;
        float op = Math.Clamp(contentOpacity, 0f, 1f);
        bool pushedLayer = op < 0.995f;
        if (pushedLayer)
        {
            dc.PushLayer(new LayerOptions(op, BlendMode.SrcOver, barRect.Inflate(4f, 8f)));
        }

        Rect prefixSpan = SpanRect(segs, 0, n);
        double band = engine.BandAt(plan, now);
        double bandWidth = prefixSpan.Width * PromptCacheTimeline.BandWidth;

        for (int i = 0; i < n; i++)
        {
            var r = segs[i];
            if (r.Width <= 0.1f) continue;

            if (i < plan.CachedTo)
            {
                double cached = now < plan.Start
                    ? 0
                    : full
                        ? PromptCacheTimeline.EaseArcStandard(Math.Clamp((now - plan.Start) / PromptCacheTimeline.CachedFadeSeconds, 0, 1))
                        : 1;
                if (cached > 0.001)
                {
                    Color fill = cached >= 0.995 ? palette.CachedOf(i) : Oklch.WithAlpha(palette.CachedOf(i), palette.CachedOf(i).A * cached);
                    dc.FillRoundRect(new RoundRect(r, BarRadius), fill);
                    if (r.Width > 1.5f)
                    {
                        Color outCol = palette.OutlineOf(i);
                        if (cached < 0.995) outCol = Oklch.WithAlpha(outCol, outCol.A * cached);
                        dc.StrokeRoundRect(new RoundRect(r.Inflate(-0.5f), BarRadius - 0.5f), outCol, s_outlineStroke);
                    }
                }
            }
            else
            {
                double start = i < plan.SweepStarts.Length ? plan.SweepStarts[i] : double.NaN;
                double duration = i < plan.SweepDurations.Length ? plan.SweepDurations[i] : 0;
                double processed = double.IsNaN(start) || now < start
                    ? 0
                    : duration <= 0 ? 1 : Math.Clamp((now - start) / duration, 0, 1);
                if (processed > 0.001)
                {
                    float w = (float)(r.Width * processed);
                    float rad = MathF.Min(BarRadius, w * 0.5f);
                    dc.FillRoundRect(new RoundRect(new Rect(r.X, r.Y, w, r.Height), rad), palette.SolidOf(i));
                }
            }

            if (!double.IsNaN(band) && i < plan.CachedTo && bandWidth > 0.5)
            {
                PaintReadBand(dc, r, prefixSpan, band, bandWidth, palette.BandPeakOf(i));
            }

            // Subtle hover ring on hovered segment
            if (engine.HoveredRow == rowIndex && engine.HoveredSegment == i && engine.HoverOpacity > 0.02)
            {
                Color hi = Oklch.WithAlpha(tokens.Foreground, 0.45 * engine.HoverOpacity);
                dc.StrokeRoundRect(new RoundRect(r.Inflate(0.5f), BarRadius + 0.5f), hi, s_outlineStroke);
            }
        }

        // Message fill
        double msgProg = now < plan.MessageStart
            ? 0
            : plan.MessageDuration <= 0 ? 1 : Math.Clamp((now - plan.MessageStart) / plan.MessageDuration, 0, 1);
        if (msgRect.Width > 0.1f && msgProg > 0.001)
        {
            float w = (float)(msgRect.Width * msgProg);
            float rad = MathF.Min(BarRadius, w * 0.5f);
            dc.FillRoundRect(new RoundRect(new Rect(msgRect.X, msgRect.Y, w, msgRect.Height), rad), palette.Message);
        }
        if (engine.HoveredRow == rowIndex && engine.HoveredSegment == n && engine.HoverOpacity > 0.02 && msgRect.Width > 0.5f)
        {
            Color hi = Oklch.WithAlpha(tokens.Foreground, 0.45 * engine.HoverOpacity);
            dc.StrokeRoundRect(new RoundRect(msgRect.Inflate(0.5f), BarRadius + 0.5f), hi, s_outlineStroke);
        }

        if (pushedLayer)
        {
            dc.PopLayer();
        }

        // Partial hit 2x20 warning break marker
        if (plan.Kind == PromptCacheRequestKind.Partial && plan.Break is { } k && k > 0 && k < n)
        {
            double markP = now < plan.MarkStart
                ? 0
                : full
                    ? PromptCacheTimeline.EaseArcStandard(Math.Clamp((now - plan.MarkStart) / PromptCacheTimeline.MarkSeconds, 0, 1))
                    : 1;
            if (markP > 0.001)
            {
                float mx = segs[k].X - MarkWidth;
                float fullH = BarHeight + 2f * MarkOverhang;
                float h = (float)(fullH * markP);
                float my = barRect.Y - MarkOverhang + (fullH - h) * 0.5f;
                Color warnCol = markP >= 0.995 ? palette.Warning : Oklch.WithAlpha(palette.Warning, palette.Warning.A * markP);
                dc.FillRoundRect(new RoundRect(new Rect(mx, my, MarkWidth, h), 1f), warnCol);
            }
        }
    }

    // ------------------------------------------------------------------ 2B. Cache Panel

    private float EstimatePanelHeight(TextEngine? textEngine, float width, PromptCacheWidthMode mode, PromptCacheEngine engine)
    {
        float innerW = MathF.Max(80f, width - 2f * PanelPadding);
        float pricesH = textEngine is not null
            ? MeasurePricesHeight(textEngine, innerW, mode, engine)
            : (mode == PromptCacheWidthMode.Wide ? 4f * 16.8f + 3f * 4f : mode == PromptCacheWidthMode.Narrow ? 16.8f : 37.6f);
        // Header (max(36, 39.2) + 4) + 12 + Bar (10) + 12 + Tokens (16.8) + 12 + Divider (1) + 12 + Prices + 2*Padding
        return 2f * PanelPadding + 39.2f + 4f + 12f + BarHeight + 12f + 16.8f + 12f + 1f + 12f + pricesH;
    }

    private float PaintCachePanel(
        DrawingContext dc,
        TextEngine textEngine,
        float x,
        float y,
        float width,
        PromptCacheWidthMode mode,
        PromptCacheEngine engine,
        PromptCachePalette palette,
        ArcDesignTokens tokens)
    {
        float innerX = x + PanelPadding;
        float innerW = MathF.Max(60f, width - 2f * PanelPadding);
        float pricesH = MeasurePricesHeight(textEngine, innerW, mode, engine);
        float headerH = 39.2f; // two 19.6px lines beside 36px ring
        float panelH = 2f * PanelPadding + headerH + 4f + 12f + BarHeight + 12f + 16.8f + 12f + 1f + 12f + pricesH;

        var frameRect = new Rect(x, y, width, panelH);

        // Frame border: dashed BorderStrong when Empty/Expired, solid Border when Writing/Reading/Warm
        bool isDashed = engine.CacheState is PromptCacheState.Empty or PromptCacheState.Expired;
        Color frameColor = ArcSpecialParts.LerpColor(tokens.BorderStrong, tokens.Border, (float)engine.PanelSolidMix);
        dc.StrokeRoundRect(
            new RoundRect(frameRect.Inflate(-0.5f), MathF.Max(0f, PanelRadius - 0.5f)),
            frameColor,
            isDashed ? s_dashedFrameStroke : s_outlineStroke);

        float cy = y + PanelPadding;

        // Top DockPanel: 33x33 ring inside 36x36 slot + 12px gap + "Cache" over status
        float ringCenterX = innerX + RingSlot * 0.5f;
        float ringCenterY = cy + headerH * 0.5f;
        PaintTtlRing(dc, new Point(ringCenterX, ringCenterY), engine, tokens);

        float textX = innerX + RingSlot + 12f;
        float textW = MathF.Max(40f, innerW - RingSlot - 12f);
        var cacheTitle = _text.Get(textEngine, engine.Labels.CacheName, 14f, FontWeight.Medium);
        cacheTitle.Paint(dc, new Point(textX, cy + (19.6f - cacheTitle.Height) * 0.5f), new Paint(tokens.Foreground));

        PaintStatus(
            dc,
            textEngine,
            new Rect(textX, cy + 19.6f, textW, 19.6f),
            engine.CacheStatus,
            alignRight: false,
            1f,
            tokens,
            engine.WallTime,
            engine.IsFullMotion);

        cy += headerH + 4f + 12f;

        // Cache bar (prefix segments only, no message slot)
        _cacheBarRect = new Rect(innerX, cy, innerW, BarHeight);
        PaintCacheBar(dc, _cacheBarRect, engine, palette, tokens);
        cy += BarHeight + 12f;

        // "{tokens} tokens cached"
        long panelTokKey = (long)Math.Round(engine.PanelTokensShown);
        if (panelTokKey != _cachedPanelTokKey || !ReferenceEquals(_cachedPanelTokLabels, engine.Labels))
        {
            _cachedPanelTokKey = panelTokKey;
            _cachedPanelTokLabels = engine.Labels;
            _cachedPanelTokStr = engine.Labels.TokensCached(PromptCacheMath.FormatTokens(engine.PanelTokensShown));
        }
        var cachedLayout = _text.Get(textEngine, _cachedPanelTokStr, 12f, tabular: true);
        cachedLayout.Paint(dc, new Point(innerX, cy + (16.8f - cachedLayout.Height) * 0.5f), new Paint(tokens.TextSecondary));
        cy += 16.8f + 12f;

        // 1px BorderSubtle divider
        dc.FillRect(new Rect(innerX, cy, innerW, 1f), tokens.BorderSubtle);
        cy += 1f + 12f;

        // Prices
        PaintPrices(dc, textEngine, innerX, cy, innerW, mode, engine, tokens);

        return panelH;
    }

    private static void PaintTtlRing(DrawingContext dc, Point center, PromptCacheEngine engine, ArcDesignTokens tokens)
    {
        float opacity = (float)engine.RingOpacity;
        if (opacity <= 0.005f) return;

        float radius = (RingDiameter - RingThickness) * 0.5f;
        Color trackCol = opacity >= 0.995f ? tokens.Border : Oklch.WithAlpha(tokens.Border, tokens.Border.A * opacity);
        ArcSpecialParts.StrokeCircle(dc, center.X, center.Y, radius, trackCol, s_ringTrackStroke);

        double val = Math.Clamp(engine.RingShown, 0.0, 1.0);
        if (val <= 0.001) return;

        Color arcBase = ArcSpecialParts.LerpColor(tokens.Accent, tokens.Warning, (float)engine.RingLowMix);
        Color arcCol = opacity >= 0.995f ? arcBase : Oklch.WithAlpha(arcBase, arcBase.A * opacity);

        if (val >= 0.999)
        {
            ArcSpecialParts.StrokeCircle(dc, center.X, center.Y, radius, arcCol, s_ringTrackStroke);
            return;
        }

        double sweepDeg = val * 360.0;
        DrawClockwiseArc(dc, center.X, center.Y, radius, -90.0, sweepDeg, 40, arcCol, s_ringArcStroke);
    }

    private void PaintCacheBar(
        DrawingContext dc,
        Rect barRect,
        PromptCacheEngine engine,
        PromptCachePalette palette,
        ArcDesignTokens tokens)
    {
        int n = Math.Min(engine.Grows.Length, 32);
        if (n == 0) return;

        Span<Rect> segs = _cacheSegments.AsSpan(0, n);
        PromptCacheTimeline.Layout(engine.Grows, 0, n, 0, barRect.X, barRect.Y, barRect.Width, BarHeight, BarGap, segs);

        for (int i = 0; i < n; i++)
        {
            _hitBoxes.Add(new PromptCacheSegmentHitBox(-2, i, segs[i].Inflate(0f, 4f)));
            if (segs[i].Width > 0.1f)
            {
                dc.FillRoundRect(new RoundRect(segs[i], BarRadius), palette.Track);
            }
        }

        double now = engine.StoryTime;
        var open = engine.PanelOpen;
        var closeAt = engine.PanelCloseAt;
        Rect prefixSpan = SpanRect(segs, 0, n);
        double band = engine.PanelBand is { } pb ? engine.BandAt(pb, now) : double.NaN;
        double bandWidth = prefixSpan.Width * PromptCacheTimeline.BandWidth;

        for (int i = 0; i < n && i < open.Length; i++)
        {
            var r = segs[i];
            if (r.Width <= 0.1f) continue;

            double o;
            if (open[i])
            {
                o = 1.0;
            }
            else if (!double.IsNaN(closeAt[i]))
            {
                o = now < closeAt[i]
                    ? 1.0
                    : 1.0 - PromptCacheTimeline.EaseArcStandard(Math.Clamp((now - closeAt[i]) / PromptCacheTimeline.CloseSeconds, 0, 1));
            }
            else
            {
                o = 0.0;
            }

            if (o > 0.001)
            {
                Color fill = o >= 0.995 ? palette.CachedOf(i) : Oklch.WithAlpha(palette.CachedOf(i), palette.CachedOf(i).A * o);
                dc.FillRoundRect(new RoundRect(r, BarRadius), fill);
                if (r.Width > 1.5f)
                {
                    Color outCol = palette.OutlineOf(i);
                    if (o < 0.995) outCol = Oklch.WithAlpha(outCol, outCol.A * o);
                    dc.StrokeRoundRect(new RoundRect(r.Inflate(-0.5f), BarRadius - 0.5f), outCol, s_outlineStroke);
                }
            }

            if (!double.IsNaN(band) && bandWidth > 0.5)
            {
                PaintReadBand(dc, r, prefixSpan, band, bandWidth, palette.BandPeakOf(i));
            }

            if (engine.HoveredRow == -2 && engine.HoveredSegment == i && engine.HoverOpacity > 0.02)
            {
                Color hi = Oklch.WithAlpha(tokens.Foreground, 0.45 * engine.HoverOpacity);
                dc.StrokeRoundRect(new RoundRect(r.Inflate(0.5f), BarRadius + 0.5f), hi, s_outlineStroke);
            }
        }
    }

    private float MeasurePricesHeight(TextEngine textEngine, float width, PromptCacheWidthMode mode, PromptCacheEngine engine)
    {
        return LayoutPrices(null, textEngine, 0f, 0f, width, mode, engine, null);
    }

    private void PaintPrices(
        DrawingContext dc,
        TextEngine textEngine,
        float x,
        float y,
        float width,
        PromptCacheWidthMode mode,
        PromptCacheEngine engine,
        ArcDesignTokens tokens)
    {
        LayoutPrices(dc, textEngine, x, y, width, mode, engine, tokens);
    }

    private float LayoutPrices(
        DrawingContext? dc,
        TextEngine textEngine,
        float originX,
        float originY,
        float width,
        PromptCacheWidthMode mode,
        PromptCacheEngine engine,
        ArcDesignTokens? tokens)
    {
        const float rowGap = 4f;
        const float pairGap = 6f;
        const float itemGap = 16f;
        const float lineH = 16.8f;

        var labels = engine.Labels;
        var pricing = engine.Pricing;
        if (!ReferenceEquals(_priceCacheRef, pricing))
        {
            _priceCacheRef = pricing;
            _priceInputStr = PromptCacheMath.FormatPrice(pricing.InputPrice);
            _priceWriteStr = PromptCacheMath.FormatPrice(pricing.CacheWritePrice);
            _priceReadStr = PromptCacheMath.FormatPrice(pricing.CacheReadPrice);
        }

        var l0 = _text.Get(textEngine, labels.InputPrice, 12f);
        var v0 = _text.Get(textEngine, _priceInputStr, 12f, tabular: true);
        var l1 = _text.Get(textEngine, labels.WritePrice, 12f);
        var v1 = _text.Get(textEngine, _priceWriteStr, 12f, tabular: true);
        var l2 = _text.Get(textEngine, labels.ReadPrice, 12f);
        var v2 = _text.Get(textEngine, _priceReadStr, 12f, tabular: true);
        var unit = _text.Get(textEngine, labels.PriceUnit, 12f);

        if (mode == PromptCacheWidthMode.Wide)
        {
            float y = 0f;
            if (dc is not null && tokens is not null)
            {
                l0.Paint(dc, new Point(originX, originY + y + (lineH - l0.Height) * 0.5f), new Paint(tokens.TextSecondary));
                v0.Paint(dc, new Point(originX + width - v0.Width, originY + y + (lineH - v0.Height) * 0.5f), new Paint(tokens.Foreground));
            }
            y += lineH + rowGap;
            if (dc is not null && tokens is not null)
            {
                l1.Paint(dc, new Point(originX, originY + y + (lineH - l1.Height) * 0.5f), new Paint(tokens.TextSecondary));
                v1.Paint(dc, new Point(originX + width - v1.Width, originY + y + (lineH - v1.Height) * 0.5f), new Paint(tokens.Foreground));
            }
            y += lineH + rowGap;
            if (dc is not null && tokens is not null)
            {
                l2.Paint(dc, new Point(originX, originY + y + (lineH - l2.Height) * 0.5f), new Paint(tokens.TextSecondary));
                v2.Paint(dc, new Point(originX + width - v2.Width, originY + y + (lineH - v2.Height) * 0.5f), new Paint(tokens.Foreground));
            }
            y += lineH + rowGap;
            if (dc is not null && tokens is not null)
            {
                unit.Paint(dc, new Point(originX, originY + y + (lineH - unit.Height) * 0.5f), new Paint(tokens.TextMuted));
            }
            return y + lineH;
        }

        // Narrow / Compact horizontal wrapping pairs
        float x = 0f;
        float top = 0f;
        bool unitBeside = mode == PromptCacheWidthMode.Narrow;
        float limit = unitBeside ? width - unit.Width - itemGap : width;
        int lines = 1;

        for (int i = 0; i < 3; i++)
        {
            var pLbl = i == 0 ? l0 : i == 1 ? l1 : l2;
            var pVal = i == 0 ? v0 : i == 1 ? v1 : v2;
            float w = pLbl.Width + pairGap + pVal.Width;
            if (x > 0f && x + w > limit)
            {
                top += lineH + rowGap;
                x = 0f;
                lines++;
                limit = width;
            }
            if (dc is not null && tokens is not null)
            {
                pLbl.Paint(dc, new Point(originX + x, originY + top + (lineH - pLbl.Height) * 0.5f), new Paint(tokens.TextSecondary));
                pVal.Paint(dc, new Point(originX + x + pLbl.Width + pairGap, originY + top + (lineH - pVal.Height) * 0.5f), new Paint(tokens.Foreground));
            }
            x += w + itemGap;
        }

        if (unitBeside && lines == 1)
        {
            if (dc is not null && tokens is not null)
            {
                unit.Paint(dc, new Point(originX + width - unit.Width, originY + (lineH - unit.Height) * 0.5f), new Paint(tokens.TextMuted));
            }
            return lineH;
        }

        float unitTop = top + lineH + rowGap;
        if (dc is not null && tokens is not null)
        {
            unit.Paint(dc, new Point(originX, originY + unitTop + (lineH - unit.Height) * 0.5f), new Paint(tokens.TextMuted));
        }
        return unitTop + lineH;
    }

    // ------------------------------------------------------------------ 3. Caption

    private float PaintCaption(
        DrawingContext dc,
        TextEngine textEngine,
        float x,
        float y,
        float width,
        PromptCacheWidthMode mode,
        PromptCacheEngine engine,
        ArcDesignTokens tokens)
    {
        float minH = mode == PromptCacheWidthMode.Compact ? 58.8f : 39.2f;
        var swap = engine.CaptionSwap;
        double elapsed = engine.WallTime - swap.SwapStart;

        var currLayout = _text.GetWrapped(textEngine, swap.Current, 14f, 19.6f, width);
        float height = MathF.Max(minH, currLayout.Height);

        if (swap.Previous is not null && elapsed >= 0 && elapsed < 0.16 && engine.IsFullMotion)
        {
            float outAlpha = (float)(1.0 - Math.Clamp(elapsed / 0.10, 0.0, 1.0));
            float inAlpha = (float)Math.Clamp(elapsed / 0.16, 0.0, 1.0);
            if (outAlpha > 0.01f)
            {
                var prevLayout = _text.GetWrapped(textEngine, swap.Previous, 14f, 19.6f, width);
                prevLayout.Paint(dc, new Point(x, y), new Paint(Oklch.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * outAlpha)));
            }
            if (inAlpha > 0.01f)
            {
                currLayout.Paint(dc, new Point(x, y), new Paint(Oklch.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * inAlpha)));
            }
        }
        else
        {
            currLayout.Paint(dc, new Point(x, y), new Paint(tokens.TextSecondary));
        }

        return height;
    }

    // ------------------------------------------------------------------ 4. Flight Overlay

    private void PaintFlight(DrawingContext dc, PromptCacheEngine engine, PromptCachePalette palette)
    {
        if (!engine.IsFullMotion || engine.FlightRow < 0 || engine.FlightRow >= _rowSegments.Length || double.IsNaN(engine.FlightStart))
        {
            return;
        }
        int count = Math.Min(engine.Grows.Length, 32);
        int first = Math.Clamp(engine.FlightFrom, 0, count);
        if (first >= count) return;

        double p = Math.Clamp((engine.StoryTime - engine.FlightStart) / PromptCacheTimeline.FlightSeconds, 0.0, 1.0);
        double e = PromptCacheTimeline.EaseArcStandard(p);

        Rect a = SpanRect(_rowSegments[engine.FlightRow].AsSpan(0, count), first, count);
        Rect b = SpanRect(_cacheSegments.AsSpan(0, count), first, count);
        if (a.Width <= 0.1f || b.Width <= 0.1f) return;

        float x = (float)(a.X + (b.X - a.X) * e);
        float y = (float)(a.Y + (b.Y - a.Y) * e);
        float w = (float)(a.Width + (b.Width - a.Width) * e);
        float h = a.Height;

        int flyingCount = count - first;
        Span<Rect> rects = _scratchSegments.AsSpan(0, flyingCount);
        PromptCacheTimeline.Layout(engine.Grows, first, count, 0, x, y, w, h, BarGap, rects);

        for (int i = first; i < count; i++)
        {
            var r = rects[i - first];
            if (r.Width <= 0.1f) continue;

            dc.FillRoundRect(new RoundRect(r, BarRadius), palette.CachedOf(i));
            if (r.Width > 1.5f)
            {
                dc.StrokeRoundRect(new RoundRect(r.Inflate(-0.5f), BarRadius - 0.5f), palette.OutlineOf(i), s_outlineStroke);
            }
            if (e < 0.999)
            {
                Color solid = palette.SolidOf(i);
                Color faded = Oklch.WithAlpha(solid, solid.A * (1.0 - e));
                dc.FillRoundRect(new RoundRect(r, BarRadius), faded);
            }
        }
    }

    // ------------------------------------------------------------------ 5. Hover Tooltip

    private void PaintHoverTooltip(
        DrawingContext dc,
        TextEngine textEngine,
        float stageWidth,
        PromptCacheEngine engine,
        PromptCachePalette palette,
        ArcDesignTokens tokens)
    {
        float op = (float)engine.HoverOpacity;
        if (op <= 0.01f || engine.HoveredRow == -1) return;

        int rowIdx = engine.HoveredRow;
        int segIdx = engine.HoveredSegment;
        int segCount = engine.Segments.Length;
        Rect targetRect = default;
        string summary;
        Color swatchColor;

        if (rowIdx == -2 && segIdx >= 0 && segIdx < segCount)
        {
            targetRect = _cacheSegments[segIdx];
            var seg = engine.Segments[segIdx];
            bool cached = segIdx < engine.PanelOpen.Length && engine.PanelOpen[segIdx];
            swatchColor = palette.SolidOf(segIdx);
            summary = FormattableString.Invariant($"{seg.Label} · {PromptCacheMath.FormatTokens(seg.Tokens)} tok · {(cached ? "In cache" : "Empty")}");
        }
        else if (rowIdx >= 0 && rowIdx < engine.Rows.Length)
        {
            var row = engine.Rows[rowIdx];
            if (segIdx >= 0 && segIdx < segCount)
            {
                targetRect = _rowSegments[rowIdx][segIdx];
                var seg = engine.Segments[segIdx];
                swatchColor = palette.SolidOf(segIdx);
                string segStatus = !row.Started || row.Plan is null
                    ? "Queued"
                    : segIdx < row.Plan.CachedTo ? "Cached hit" : "Processed";
                summary = FormattableString.Invariant($"{seg.Label} · {PromptCacheMath.FormatTokens(seg.Tokens)} tok · {segStatus}");
            }
            else if (segIdx == segCount)
            {
                targetRect = _rowMessageRects[rowIdx];
                swatchColor = palette.Message;
                var req = engine.Requests[rowIdx];
                string msg = string.IsNullOrWhiteSpace(req.Prompt) ? engine.Labels.MessageLabel : req.Prompt;
                if (msg.Length > 34) msg = msg[..33].TrimEnd() + "…";
                summary = FormattableString.Invariant($"{PromptCacheMath.FormatTokens(req.Tokens)} new tok · “{msg}”");
            }
            else
            {
                return;
            }
        }
        else
        {
            return;
        }

        if (targetRect.Width <= 0.5f) return;

        var layout = _text.Get(textEngine, summary, 11.5f, FontWeight.Medium, tabular: true);
        float pillW = 8f + 8f + 6f + layout.Width + 10f;
        float pillH = 24f;
        float px = Math.Clamp(targetRect.Center.X - pillW * 0.5f, 2f, MathF.Max(2f, stageWidth - pillW - 2f));
        float py = targetRect.Top - pillH - 8f;
        if (py < 2f) py = targetRect.Bottom + 8f;

        var pillRect = new Rect(px, py, pillW, pillH);
        var pillShape = new RoundRect(pillRect, 8f);

        dc.PushLayer(new LayerOptions(op, BlendMode.SrcOver, pillRect.Inflate(10f)));
        dc.DrawBoxShadow(pillShape, new BoxShadow(0f, 4f, 12f, 0f, new Color(0f, 0f, 0f, tokens.IsDark ? 0.34f : 0.11f)));
        dc.FillRoundRect(pillShape, tokens.SurfaceRaised);
        dc.StrokeRoundRect(new RoundRect(pillRect.Inflate(-0.5f), 7.5f), tokens.BorderStrong, s_outlineStroke);
        dc.FillRoundRect(new RoundRect(new Rect(pillRect.X + 8f, pillRect.Center.Y - 4f, 8f, 8f), 2.5f), swatchColor);
        layout.Paint(dc, new Point(pillRect.X + 22f, pillRect.Center.Y - layout.Height * 0.5f), new Paint(tokens.Foreground));
        dc.PopLayer();
    }

    // ------------------------------------------------------------------ 6. Footer Rolling Stats

    public float PaintStats(
        DrawingContext dc,
        Rect bounds,
        TextEngine textEngine,
        PromptCacheEngine engine,
        ArcDesignTokens tokens,
        PromptCacheWidthMode mode)
    {
        if (bounds.Width <= 4f || bounds.Height <= 4f) return LastStatsHeight;

        var labels = engine.Labels;
        string costVal = engine.HasCost ? PromptCacheMath.FormatPercent(engine.PercentShown) : Dash;
        string costDetail;
        if (engine.HasCost)
        {
            string c1 = PromptCacheMath.FormatCost(engine.CostSumShown);
            string c2 = PromptCacheMath.FormatCost(engine.UncachedSumShown);
            if (!ReferenceEquals(_cachedCostDetailLabels, labels)
                || !string.Equals(_cachedCostStr, c1, StringComparison.Ordinal)
                || !string.Equals(_cachedUncachedStr, c2, StringComparison.Ordinal))
            {
                _cachedCostDetailLabels = labels;
                _cachedCostStr = c1;
                _cachedUncachedStr = c2;
                _cachedCostDetailStr = labels.CostDetail(c1, c2);
            }
            costDetail = _cachedCostDetailStr!;
        }
        else
        {
            costDetail = labels.NoRequests;
        }

        string speedVal = engine.HasHits ? PromptCacheMath.FormatSpeedup(engine.SpeedupShown) : Dash;
        string speedDetail;
        if (engine.HasHits)
        {
            string s1 = PromptCacheMath.FormatSeconds(engine.AvgFirstShown);
            string s2 = PromptCacheMath.FormatSeconds(engine.AvgUncachedShown);
            if (!ReferenceEquals(_cachedSpeedDetailLabels, labels)
                || !string.Equals(_cachedAvgFirstStr, s1, StringComparison.Ordinal)
                || !string.Equals(_cachedAvgUncachedStr, s2, StringComparison.Ordinal))
            {
                _cachedSpeedDetailLabels = labels;
                _cachedAvgFirstStr = s1;
                _cachedAvgUncachedStr = s2;
                _cachedSpeedDetailStr = labels.SpeedDetail(s1, s2);
            }
            speedDetail = _cachedSpeedDetailStr!;
        }
        else
        {
            speedDetail = labels.NoHits;
        }

        dc.Save();
        dc.Translate(bounds.X, bounds.Y);

        float totalH;
        if (mode == PromptCacheWidthMode.Compact)
        {
            float h1 = PaintStatBlock(dc, textEngine, 0f, 0f, bounds.Width, costVal, engine.CostLabelSwap, null, costDetail, engine, tokens);
            float h2 = PaintStatBlock(dc, textEngine, 0f, h1 + 16f, bounds.Width, speedVal, null, labels.FasterFirstToken, speedDetail, engine, tokens);
            totalH = h1 + 16f + h2;
        }
        else
        {
            float colW = MathF.Min(StatWidth, MathF.Max(120f, (bounds.Width - StatGap) * 0.5f));
            float h1 = PaintStatBlock(dc, textEngine, 0f, 0f, colW, costVal, engine.CostLabelSwap, null, costDetail, engine, tokens);
            float h2 = PaintStatBlock(dc, textEngine, colW + StatGap, 0f, colW, speedVal, null, labels.FasterFirstToken, speedDetail, engine, tokens);
            totalH = MathF.Max(h1, h2);
        }

        dc.Restore();

        LastStatsHeight = MathF.Ceiling(totalH);
        return LastStatsHeight;
    }

    public static float EstimateStatsHeight(PromptCacheWidthMode mode)
        => mode == PromptCacheWidthMode.Compact ? (66.8f + 16f + 66.8f) : 68f;

    private float PaintStatBlock(
        DrawingContext dc,
        TextEngine textEngine,
        float x,
        float y,
        float maxWidth,
        string valueText,
        PromptCacheTextSwap? labelSwap,
        string? staticLabel,
        string detailText,
        PromptCacheEngine engine,
        ArcDesignTokens tokens)
    {
        var valLayout = _text.Get(textEngine, valueText, 22f, FontWeight.Medium, tabular: true);
        valLayout.Paint(dc, new Point(x, y + (26.4f - valLayout.Height) * 0.5f), new Paint(tokens.Foreground));
        float cy = y + 26.4f + 2f;

        if (labelSwap is not null)
        {
            double elapsed = engine.WallTime - labelSwap.SwapStart;
            var curr = _text.Get(textEngine, labelSwap.Current, 14f);
            if (labelSwap.Previous is not null && elapsed >= 0 && elapsed < 0.16 && engine.IsFullMotion)
            {
                float outAlpha = (float)(1.0 - Math.Clamp(elapsed / 0.10, 0.0, 1.0));
                float inAlpha = (float)Math.Clamp(elapsed / 0.16, 0.0, 1.0);
                if (outAlpha > 0.01f)
                {
                    var prev = _text.Get(textEngine, labelSwap.Previous, 14f);
                    prev.Paint(dc, new Point(x, cy + (19.6f - prev.Height) * 0.5f), new Paint(Oklch.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * outAlpha)));
                }
                if (inAlpha > 0.01f)
                {
                    curr.Paint(dc, new Point(x, cy + (19.6f - curr.Height) * 0.5f), new Paint(Oklch.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * inAlpha)));
                }
            }
            else
            {
                curr.Paint(dc, new Point(x, cy + (19.6f - curr.Height) * 0.5f), new Paint(tokens.TextSecondary));
            }
        }
        else if (staticLabel is not null)
        {
            var lbl = _text.Get(textEngine, staticLabel, 14f);
            lbl.Paint(dc, new Point(x, cy + (19.6f - lbl.Height) * 0.5f), new Paint(tokens.TextSecondary));
        }
        cy += 19.6f + 2f;

        var detailLayout = _text.GetWrapped(textEngine, detailText, 12f, 16.8f, maxWidth, tabular: true);
        detailLayout.Paint(dc, new Point(x, cy), new Paint(tokens.TextMuted));
        return (cy + MathF.Max(16.8f, detailLayout.Height)) - y;
    }

    // ------------------------------------------------------------------ Shared Primitives

    private void PaintStatus(
        DrawingContext dc,
        TextEngine textEngine,
        Rect slot,
        PromptCacheStatusState state,
        bool alignRight,
        float outerOpacity,
        ArcDesignTokens tokens,
        double wall,
        bool fullMotion)
    {
        if (outerOpacity <= 0.005f) return;
        double elapsed = wall - state.SwapStart;

        if (fullMotion && elapsed >= 0 && elapsed < 0.16 && state.PrevText is not null)
        {
            float outAlpha = (float)(1.0 - Math.Clamp(elapsed / 0.10, 0.0, 1.0)) * outerOpacity;
            float inAlpha = (float)Math.Clamp(elapsed / 0.16, 0.0, 1.0) * outerOpacity;
            if (outAlpha > 0.01f)
            {
                PaintStatusItem(dc, textEngine, slot, state.PrevText, state.PrevIcon, state.PrevTone, state.PrevBusy, alignRight, outAlpha, tokens, wall, fullMotion);
            }
            if (inAlpha > 0.01f && state.Text is not null)
            {
                PaintStatusItem(dc, textEngine, slot, state.Text, state.Icon, state.Tone, state.IsBusy, alignRight, inAlpha, tokens, wall, fullMotion);
            }
            return;
        }

        if (state.Text is not null)
        {
            PaintStatusItem(dc, textEngine, slot, state.Text, state.Icon, state.Tone, state.IsBusy, alignRight, outerOpacity, tokens, wall, fullMotion);
        }
    }

    private void PaintStatusItem(
        DrawingContext dc,
        TextEngine textEngine,
        Rect slot,
        string text,
        SvgDocument? icon,
        PromptCacheStatusTone tone,
        bool busy,
        bool alignRight,
        float opacity,
        ArcDesignTokens tokens,
        double wall,
        bool fullMotion)
    {
        var layout = _text.Get(textEngine, text, 14f, tabular: true);
        const float iconSize = 14f;
        const float gap = 6f;
        float totalW = (icon is not null ? iconSize + gap : 0f) + layout.Width;
        float startX = alignRight ? slot.Right - totalW : slot.X;
        float cy = slot.Center.Y;

        bool pushed = opacity < 0.995f;
        if (pushed)
        {
            dc.PushLayer(new LayerOptions(opacity, BlendMode.SrcOver, slot.Inflate(4f)));
        }

        float textX = startX;
        if (icon is not null)
        {
            Color toneCol = tone switch
            {
                PromptCacheStatusTone.Accent => tokens.Accent,
                PromptCacheStatusTone.Success => tokens.Success,
                PromptCacheStatusTone.Warning => tokens.Warning,
                PromptCacheStatusTone.Muted => tokens.TextMuted,
                _ => tokens.TextSecondary,
            };
            var iconRect = new Rect(startX, cy - iconSize * 0.5f, iconSize, iconSize);
            DrawIconCached(dc, icon, iconRect, toneCol);
            textX += iconSize + gap;
        }

        var textOrigin = new Point(textX, cy - layout.Height * 0.5f);
        if (busy && fullMotion)
        {
            PaintShimmerText(dc, layout, textOrigin, tokens.TextSecondary, tokens.Foreground, wall);
        }
        else
        {
            layout.Paint(dc, textOrigin, new Paint(tokens.TextSecondary));
        }

        if (pushed)
        {
            dc.PopLayer();
        }
    }

    private static void PaintReadBand(DrawingContext dc, Rect segRect, Rect prefixSpan, double band, double bandWidth, Color peakColor)
    {
        float left = (float)(prefixSpan.X + band * prefixSpan.Width);
        var bandRect = new Rect(left, segRect.Y, (float)bandWidth, segRect.Height);
        if (bandRect.Right <= segRect.Left || bandRect.Left >= segRect.Right) return;

        dc.Save();
        dc.ClipRoundRect(new RoundRect(segRect, BarRadius));
        var brush = new LinearGradientBrush(
            new Point(bandRect.Left, bandRect.Center.Y),
            new Point(bandRect.Right, bandRect.Center.Y),
            [
                new GradientStop(0f, Oklch.WithAlpha(peakColor, 0.0)),
                new GradientStop(0.5f, peakColor),
                new GradientStop(1f, Oklch.WithAlpha(peakColor, 0.0)),
            ]);
        dc.FillRect(bandRect, new Paint(brush));
        dc.Restore();
    }

    private static void PaintShimmerText(
        DrawingContext dc,
        TextLayout layout,
        Point origin,
        Color baseColor,
        Color highlightColor,
        double wall)
    {
        float w = MathF.Max(12f, layout.Width);
        double cycle = (wall % 2.15) / 1.80;
        if (cycle >= 1.0)
        {
            layout.Paint(dc, origin, new Paint(baseColor));
            return;
        }
        float bandCenter = (float)(-0.25 * w + cycle * 1.50 * w);
        float bandHalf = MathF.Max(18f, w * 0.28f);
        var brush = new LinearGradientBrush(
            new Point(origin.X + bandCenter - bandHalf, origin.Y),
            new Point(origin.X + bandCenter + bandHalf, origin.Y),
            [
                new GradientStop(0f, baseColor),
                new GradientStop(0.5f, highlightColor),
                new GradientStop(1f, baseColor),
            ]);
        layout.Paint(dc, origin, new Paint(brush));
    }

    private static Rect SpanRect(ReadOnlySpan<Rect> segments, int from, int to)
    {
        if (segments.Length == 0 || from >= to || from >= segments.Length) return default;
        var a = segments[Math.Clamp(from, 0, segments.Length - 1)];
        var b = segments[Math.Clamp(to - 1, 0, segments.Length - 1)];
        return new Rect(a.X, a.Y, MathF.Max(0f, b.Right - a.X), a.Height);
    }

    private static void DrawClockwiseArc(DrawingContext dc, float cx, float cy, float radius, double startDeg, double sweepDeg, int steps, Color color, Stroke stroke)
    {
        int segs = Math.Max(4, (int)Math.Ceiling(steps * Math.Abs(sweepDeg) / 360.0));
        Span<Point> pts = stackalloc Point[segs + 1];
        for (int i = 0; i <= segs; i++)
        {
            double rad = (startDeg + sweepDeg * i / segs) * (Math.PI / 180.0);
            pts[i] = new Point(cx + (float)(Math.Cos(rad) * radius), cy + (float)(Math.Sin(rad) * radius));
        }
        dc.DrawPolyline(pts, new Paint(color), stroke);
    }
}
