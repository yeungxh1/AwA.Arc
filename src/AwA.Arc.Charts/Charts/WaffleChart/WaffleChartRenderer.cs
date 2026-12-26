using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Zero-allocation retained vector &amp; typography renderer for <see cref="WaffleChart"/> on AwAUI's
/// <see cref="DrawingSurface"/>, reproducing official <c>TKCode.Arc/Charts/WaffleChart</c> (<c>WaffleGrid</c>,
/// <c>WaffleLegendItem</c>, <c>ChartsBTooltip</c>) 1:1 with zero per-frame allocations or DOM rebuilds.
/// </summary>
internal sealed class WaffleChartRenderer
{
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private static readonly Stroke s_cursorGapStroke = new(2.0f, StrokeCap.Butt, StrokeJoin.Round);
    private static readonly Stroke s_cursorRingStroke = new(1.5f, StrokeCap.Butt, StrokeJoin.Round);
    private static readonly Stroke s_focusStroke = new(2.0f, StrokeCap.Butt, StrokeJoin.Round);
    private static readonly Stroke s_tipBorderStroke = new(1.0f, StrokeCap.Butt, StrokeJoin.Round);
    private static readonly Stroke s_swatchFrameStroke = new(1.0f, StrokeCap.Butt, StrokeJoin.Round);
    private static readonly Stroke s_framedCellStroke = new(0.75f, StrokeCap.Butt, StrokeJoin.Round);
    private float _cachedFramedStrokeWidth = 0.75f;
    private Stroke _cachedFramedStroke = s_framedCellStroke;

    // Floating tooltip shadows calibrated for Light & Dark modes
    private static readonly BoxShadow s_tipShadowLight1 = new(0f, 10f, 24f, -4f, Color.FromRgba(0, 0, 0, 28));
    private static readonly BoxShadow s_tipShadowLight2 = new(0f, 2f, 6f, 0f, Color.FromRgba(0, 0, 0, 14));
    private static readonly BoxShadow s_tipShadowDark1 = new(0f, 12f, 28f, -4f, Color.FromRgba(0, 0, 0, 115));
    private static readonly BoxShadow s_tipShadowDark2 = new(0f, 2f, 8f, 0f, Color.FromRgba(0, 0, 0, 60));

    private readonly record struct TextCacheKey(
        string Text,
        float Size,
        FontWeight Weight,
        bool Tabular,
        int MaxWidth,
        bool Ellipsis);

    private TextEngine? _lastTextEngine;
    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new(128);
    private readonly List<Rect> _flatCellBatch = new(128);

    // Cached tooltip layouts (rebuilt only when copy/theme changes)
    private string? _tipCachedLabel;
    private string? _tipCachedShare;
    private string? _tipCachedValue;
    private float _tipCachedSm;
    private float _tipCachedXs;
    private TextLayout? _tipLabelLayout;
    private TextLayout? _tipShareLayout;
    private TextLayout? _tipValueLayout;
    private double _tipWidth = WaffleChartMath.TooltipMinWidth;
    private double _tipHeight = 52.0;

    public double LegendRowHeight(ArcDesignTokens tokens)
        => Math.Max(WaffleChartMath.LegendRowMinHeight, tokens.TypeBase * 1.5 + 8.0);

    public double MeasureLegendHeight(int categoryCount, ArcDesignTokens tokens)
    {
        if (categoryCount <= 0) return 0.0;
        double rowH = LegendRowHeight(tokens);
        return categoryCount * rowH + Math.Max(0, categoryCount - 1) * WaffleChartMath.LegendRowGap;
    }

    public (double Width, double Height) MeasureTooltip(TextEngine? textEngine, WaffleChartEngine engine, ArcDesignTokens tokens)
    {
        EnsureTooltipLayouts(textEngine, engine, tokens);
        return (_tipWidth, _tipHeight);
    }

    public void PaintGrid(
        DrawingContext dc,
        TextEngine? textEngine,
        Rect contentBox,
        WaffleChartEngine engine,
        ArcDesignTokens tokens,
        double cellSize,
        double cellGap,
        string emptyLabel,
        bool showGridFocusRing)
    {
        if (contentBox.Width <= 1f || contentBox.Height <= 1f)
        {
            return;
        }

        SyncTextEngine(textEngine);

        dc.Save();
        dc.Translate(contentBox.Left, contentBox.Top);
        try
        {
            if (engine.IsEmpty)
            {
                if (textEngine is not null && !string.IsNullOrEmpty(emptyLabel))
                {
                    var layout = GetCachedLayout(textEngine, emptyLabel, (float)tokens.TypeSM, FontWeight.Normal, tabular: false, float.PositiveInfinity, ellipsis: false);
                    float tx = (contentBox.Width - layout.Width) * 0.5f;
                    float ty = (contentBox.Height - layout.Height) * 0.5f;
                    layout.Paint(dc, new Point(tx, ty), new Paint(tokens.TextMuted));
                }
                return;
            }

            if (!engine.IsRevealed || cellSize <= 0.0)
            {
                return;
            }

            double step = cellSize + cellGap;
            double t = engine.ClockTime;
            bool clockRunning = engine.IsClockRunning;
            Color surface = tokens.Surface;
            int? pointerSlot = engine.PointerSlot;
            int hoverPopSlot = engine.HoverPopSlot;
            double hoverPopVal = engine.HoverCellPop;
            double maxExtraScale = Math.Min(0.08, cellGap / Math.Max(4.0, cellSize) * 0.45);

            Rect? cursorRect = null;
            var cells = engine.Cells;
            var tracks = engine.Tracks;
            _flatCellBatch.Clear();
            Color batchColor = default;
            float batchRadius = 0f;

            for (int id = 0; id < cells.Length; id++)
            {
                ref readonly var cell = ref cells[id];
                var pose = WaffleChartEngine.EvaluateTrack(in tracks[id], t);
                double dim = engine.CategoryDimAt(cell.CategoryIndex);
                double opacity = WaffleChartMath.Mix(pose.Opacity, WaffleChartMath.GridDimOpacity, dim);
                if (pose.Color.A == 0 || opacity <= 0.002 || pose.Scale <= 0.01)
                {
                    continue;
                }

                double x = pose.Col * step;
                double y = pose.Row * step;
                var rect = new Rect((float)x, (float)y, (float)cellSize, (float)cellSize);

                bool isCursorCell = pointerSlot.HasValue && pointerSlot.Value == cell.Slot && cell.Key is not null;
                if (isCursorCell)
                {
                    cursorRect = rect;
                }

                // Subtle spotlight & hover scale pop (clamped so cells never collide across CellGap)
                double spotlight = engine.CategorySpotlightAt(cell.CategoryIndex);
                double popBoost = 0.0;
                if (!clockRunning)
                {
                    popBoost += spotlight * WaffleChartMath.SpotlightCategoryPopScale;
                    if (hoverPopSlot == cell.Slot && hoverPopVal > 0.001)
                    {
                        popBoost += hoverPopVal * WaffleChartMath.HoverCellPopScale;
                    }
                    if (popBoost > maxExtraScale) popBoost = maxExtraScale;
                }

                double totalScale = pose.Scale * (1.0 + popBoost);
                Rect scaled = Math.Abs(totalScale - 1.0) <= 0.001
                    ? rect
                    : CenterScaledRect(rect, totalScale);

                // Subtle luminance lift when spotlighted on hover/pin
                Color drawColor = pose.Color;
                if (spotlight > 0.01 && dim < 0.01)
                {
                    Color sheenTarget = tokens.IsDark ? Color.White : tokens.SurfaceRaised;
                    drawColor = WaffleChartMath.MixIn(sheenTarget, 0.08 * spotlight, drawColor);
                }

                float radius = (float)(scaled.Width * pose.Round);

                if (pose.Frame > 0.01)
                {
                    if (_flatCellBatch.Count > 0)
                    {
                        dc.FillRoundRects(CollectionsMarshal.AsSpan(_flatCellBatch), batchRadius, batchColor);
                        _flatCellBatch.Clear();
                    }
                    // Framed cell: overlapping fill + surface ring uses a layer push when translucent so they blend cleanly
                    bool pushLayer = opacity < 0.995;
                    if (pushLayer)
                    {
                        dc.PushLayer(new LayerOptions((float)opacity));
                    }
                    try
                    {
                        dc.FillRoundRect(new RoundRect(scaled, radius), drawColor);

                        // Exact TKCode.Arc framed channel: 0.75px surface ring inset 2.875px inside edge
                        float inset = (float)(2.875 * totalScale);
                        float ringW = scaled.Width - inset * 2f;
                        float ringH = scaled.Height - inset * 2f;
                        if (ringW > 0.5f && ringH > 0.5f)
                        {
                            var ringRect = new Rect(scaled.X + inset, scaled.Y + inset, ringW, ringH);
                            float ringRadius = MathF.Max(0f, (float)(ringW * pose.Round));
                            Color ringColor = WaffleChartMath.WithAlpha(surface, pose.Frame);
                            float strokeWidth = (float)(0.75 * totalScale);
                            Stroke ringStroke;
                            if (MathF.Abs(strokeWidth - 0.75f) <= 0.001f)
                            {
                                ringStroke = s_framedCellStroke;
                            }
                            else if (MathF.Abs(strokeWidth - _cachedFramedStrokeWidth) <= 0.001f)
                            {
                                ringStroke = _cachedFramedStroke;
                            }
                            else
                            {
                                _cachedFramedStrokeWidth = strokeWidth;
                                _cachedFramedStroke = ringStroke = new Stroke(strokeWidth, StrokeCap.Butt, StrokeJoin.Round);
                            }
                            dc.StrokeRoundRect(new RoundRect(ringRect, ringRadius), ringColor, ringStroke);
                        }
                    }
                    finally
                    {
                        if (pushLayer)
                        {
                            dc.PopLayer();
                        }
                    }
                }
                else
                {
                    // Flat square or round disc: fold opacity directly into color (zero layer pushes!)
                    Color finalFill = opacity < 0.995 ? WaffleChartMath.WithAlpha(drawColor, opacity) : drawColor;
                    if (_flatCellBatch.Count > 0 && (finalFill != batchColor || MathF.Abs(radius - batchRadius) > 0.001f))
                    {
                        dc.FillRoundRects(CollectionsMarshal.AsSpan(_flatCellBatch), batchRadius, batchColor);
                        _flatCellBatch.Clear();
                    }
                    batchColor = finalFill;
                    batchRadius = radius;
                    _flatCellBatch.Add(scaled);
                }
            }

            if (_flatCellBatch.Count > 0)
            {
                dc.FillRoundRects(CollectionsMarshal.AsSpan(_flatCellBatch), batchRadius, batchColor);
                _flatCellBatch.Clear();
            }

            // Cursor highlight ring on hovered / keyboard-focused cell (1:1 TKCode.Arc)
            if (cursorRect is { } c)
            {
                float r = c.Width * 0.22f;
                var gapRect = InflateRect(c, 1.0f);
                var ringRect = InflateRect(c, 2.75f);
                dc.StrokeRoundRect(new RoundRect(gapRect, r + 1.0f), surface, s_cursorGapStroke);
                dc.StrokeRoundRect(new RoundRect(ringRect, r + 2.75f), WaffleChartMath.WithAlpha(tokens.Foreground, 0.55), s_cursorRingStroke);
            }
            else if (showGridFocusRing)
            {
                var focusRect = InflateRect(new Rect(0f, 0f, contentBox.Width, contentBox.Height), 3.0f);
                dc.StrokeRoundRect(new RoundRect(focusRect, 8f), tokens.FocusRing, s_focusStroke);
            }

            // Floating spring-gliding tooltip bubble (1:1 TKCode.Arc ChartsBTooltip)
            PaintTooltip(dc, textEngine, contentBox, engine, tokens);
        }
        finally
        {
            dc.Restore();
        }
    }

    public void PaintLegend(
        DrawingContext dc,
        TextEngine? textEngine,
        Rect contentBox,
        WaffleChartEngine engine,
        ArcDesignTokens tokens,
        int focusedRowIndex,
        bool showFocusRing)
    {
        if (contentBox.Width <= 1f || contentBox.Height <= 1f || engine.IsEmpty)
        {
            return;
        }

        SyncTextEngine(textEngine);

        var cats = engine.Categories;
        double rowH = LegendRowHeight(tokens);
        double rowGap = WaffleChartMath.LegendRowGap;
        double pad = WaffleChartMath.LegendPaddingX;
        float width = contentBox.Width;
        float valueSize = (float)tokens.TypeBase;
        float labelSize = (float)tokens.TypeSM;

        dc.Save();
        dc.Translate(contentBox.Left, contentBox.Top);
        try
        {
            double y = 0.0;
            for (int i = 0; i < cats.Count; i++)
            {
                var cat = cats[i];
                var rowRect = new Rect(0f, (float)y, width, (float)rowH);
                cat.LegendBounds = rowRect;

                double press = cat.LegendPress.Value;
                double dim = cat.LegendDim.Value;
                double on = cat.LegendOn.Value;
                double emphasis = cat.LegendEmphasis.Value;

                double scale = 1.0 - WaffleChartMath.LegendPressScaleDelta * press;
                double rowOpacity = 1.0 - WaffleChartMath.LegendDimReduction * dim;

                dc.Save();
                if (Math.Abs(scale - 1.0) > 0.0005)
                {
                    float cx = rowRect.X + rowRect.Width * 0.5f;
                    float cy = rowRect.Y + rowRect.Height * 0.5f;
                    var m = Matrix3x2.CreateTranslation(-cx, -cy)
                        * Matrix3x2.CreateScale((float)scale, (float)scale)
                        * Matrix3x2.CreateTranslation(cx, cy);
                    dc.Transform(in m);
                }

                bool pushedLayer = rowOpacity < 0.995;
                if (pushedLayer)
                {
                    dc.PushLayer(new LayerOptions((float)rowOpacity));
                }

                try
                {
                    // Focus / hover pill background (Foreground @ 5% * on, radius 12)
                    if (on > 0.001)
                    {
                        Color pillFill = WaffleChartMath.WithAlpha(tokens.Foreground, 0.05 * on);
                        dc.FillRoundRect(new RoundRect(rowRect, 12f), pillFill);
                    }

                    // 10px swatch with exact color-free second shape channel
                    var swatchRect = new Rect((float)pad, (float)(y + (rowH - 10.0) * 0.5), 10f, 10f);
                    DrawSwatch(dc, tokens, swatchRect, cat.Color, cat.Shape);

                    // Rolling share percentage (per-row cache so rolling spring values never bloat shared dictionary)
                    double shareVal = cat.LegendShare.Value;
                    string shareText;
                    if (!double.IsNaN(cat.CachedShareValue)
                        && cat.CachedShareDecimals == engine.Decimals
                        && Math.Abs(shareVal - cat.CachedShareValue) < 1e-6)
                    {
                        shareText = cat.CachedShareText;
                    }
                    else
                    {
                        shareText = WaffleChartMath.ShareText(shareVal, engine.Decimals);
                        cat.CachedShareValue = shareVal;
                        cat.CachedShareDecimals = engine.Decimals;
                    }
                    TextLayout? shareLayout = null;
                    double valueWidth = valueSize * 3.2;

                    if (textEngine is not null)
                    {
                        if (cat.CachedShareLayout is null
                            || !ReferenceEquals(cat.CachedShareEngine, textEngine)
                            || MathF.Abs(cat.CachedShareSize - valueSize) > 0.1f
                            || !string.Equals(cat.CachedShareText, shareText, StringComparison.Ordinal))
                        {
                            cat.CachedShareEngine = textEngine;
                            cat.CachedShareSize = valueSize;
                            cat.CachedShareText = shareText;
                            cat.CachedShareLayout = CreateDynamicLayout(textEngine, shareText, valueSize, FontWeight.Medium, tabular: true);
                        }
                        shareLayout = cat.CachedShareLayout;
                        valueWidth = Math.Max(shareLayout.Width, valueSize * 3.2);
                    }

                    double labelRoom = Math.Max(12.0, width - pad * 2.0 - 20.0 - 10.0 - valueWidth);

                    if (textEngine is not null)
                    {
                        // Emphasis is a pure paint color swap on the laid-out label (zero relayout!)
                        var labelLayout = GetCachedLayout(textEngine, cat.Label, labelSize, FontWeight.Normal, tabular: false, (float)labelRoom, ellipsis: true);
                        Color labelColor = WaffleChartMath.LerpSrgb(tokens.TextSecondary, tokens.Foreground, emphasis);
                        float labelY = (float)(y + (rowH - labelLayout.Height) * 0.5);
                        labelLayout.Paint(dc, new Point((float)(pad + 20.0), labelY), new Paint(labelColor));

                        if (shareLayout is not null)
                        {
                            float shareX = (float)(width - pad - shareLayout.Width);
                            float shareY = (float)(y + (rowH - shareLayout.Height) * 0.5);
                            shareLayout.Paint(dc, new Point(shareX, shareY), new Paint(tokens.Foreground));
                        }
                    }
                }
                finally
                {
                    if (pushedLayer)
                    {
                        dc.PopLayer();
                    }
                    dc.Restore();
                }

                // Keyboard focus-visible ring (exact TKCode.Arc: 2px FocusRing, inflated 2px, radius 14)
                if (showFocusRing && focusedRowIndex == i)
                {
                    var focusRect = InflateRect(rowRect, 2.0f);
                    dc.StrokeRoundRect(new RoundRect(focusRect, 14f), tokens.FocusRing, s_focusStroke);
                }

                y += rowH + rowGap;
            }
        }
        finally
        {
            dc.Restore();
        }
    }

    private void PaintTooltip(
        DrawingContext dc,
        TextEngine? textEngine,
        Rect contentBox,
        WaffleChartEngine engine,
        ArcDesignTokens tokens)
    {
        double presence = engine.TooltipPresence;
        if (presence <= 0.001 || string.IsNullOrEmpty(engine.TooltipLabel))
        {
            return;
        }

        EnsureTooltipLayouts(textEngine, engine, tokens);

        double tipW = _tipWidth;
        double tipH = _tipHeight;
        var rect = new Rect((float)engine.TooltipX, (float)engine.TooltipY, (float)tipW, (float)tipH);
        double scale = 0.96 + 0.04 * presence;
        float cx = rect.X + rect.Width * 0.5f;
        float cy = rect.Y + rect.Height * 0.5f;

        dc.Save();
        if (Math.Abs(scale - 1.0) > 0.0005)
        {
            var m = Matrix3x2.CreateTranslation(-cx, -cy)
                * Matrix3x2.CreateScale((float)scale, (float)scale)
                * Matrix3x2.CreateTranslation(cx, cy);
            dc.Transform(in m);
        }

        bool pushedLayer = presence < 0.995;
        if (pushedLayer)
        {
            dc.PushLayer(new LayerOptions((float)presence));
        }

        try
        {
            var cardRect = new Rect(rect.X + 0.5f, rect.Y + 0.5f, MathF.Max(1f, rect.Width - 1f), MathF.Max(1f, rect.Height - 1f));
            var rr = new RoundRect(cardRect, (float)WaffleChartMath.TooltipRadius);

            if (tokens.IsDark)
            {
                dc.DrawBoxShadow(rr, s_tipShadowDark1);
                dc.DrawBoxShadow(rr, s_tipShadowDark2);
            }
            else
            {
                dc.DrawBoxShadow(rr, s_tipShadowLight1);
                dc.DrawBoxShadow(rr, s_tipShadowLight2);
            }

            dc.FillRoundRect(rr, tokens.SurfaceRaised);
            dc.StrokeRoundRect(rr, tokens.Border, s_tipBorderStroke);

            float padX = (float)WaffleChartMath.TooltipPaddingX;
            float padY = (float)WaffleChartMath.TooltipPaddingY;
            float right = rect.X + rect.Width - padX;
            float row1H = MathF.Max((float)(tokens.TypeSM * 1.3), MathF.Max(_tipLabelLayout?.Height ?? 0f, _tipShareLayout?.Height ?? 0f));
            float row2H = MathF.Max((float)(tokens.TypeXS * 1.5), _tipValueLayout?.Height ?? 0f);

            // Row 1: Swatch + Category Label + Share percentage
            float y1 = rect.Y + padY;
            float x1 = rect.X + padX;
            DrawSwatch(dc, tokens, new Rect(x1, y1 + (row1H - 10f) * 0.5f, 10f, 10f), engine.TooltipSwatch, engine.TooltipShape);
            x1 += 18f;

            if (_tipLabelLayout is not null)
            {
                _tipLabelLayout.Paint(dc, new Point(x1, y1 + (row1H - _tipLabelLayout.Height) * 0.5f), new Paint(tokens.TextSecondary));
            }
            if (_tipShareLayout is not null)
            {
                _tipShareLayout.Paint(dc, new Point(right - _tipShareLayout.Width, y1 + (row1H - _tipShareLayout.Height) * 0.5f), new Paint(tokens.Foreground));
            }

            // Row 2: Indented raw value + unit
            float y2 = y1 + row1H + (float)WaffleChartMath.TooltipRowGap;
            if (_tipValueLayout is not null)
            {
                _tipValueLayout.Paint(dc, new Point(rect.X + padX + 18f, y2 + (row2H - _tipValueLayout.Height) * 0.5f), new Paint(tokens.TextMuted));
            }
        }
        finally
        {
            if (pushedLayer)
            {
                dc.PopLayer();
            }
            dc.Restore();
        }
    }

    private void EnsureTooltipLayouts(TextEngine? textEngine, WaffleChartEngine engine, ArcDesignTokens tokens)
    {
        string label = engine.TooltipLabel;
        string share = engine.TooltipShare;
        string value = engine.TooltipValue;
        float sm = (float)tokens.TypeSM;
        float xs = (float)tokens.TypeXS;

        if (textEngine is null)
        {
            double est1 = 18.0 + label.Length * sm * 0.56 + WaffleChartMath.TooltipColumnGap + share.Length * sm * 0.62;
            double est2 = 18.0 + value.Length * xs * 0.55;
            _tipWidth = Math.Clamp(Math.Max(est1, est2) + WaffleChartMath.TooltipPaddingX * 2.0, WaffleChartMath.TooltipMinWidth, WaffleChartMath.TooltipMaxWidth);
            _tipHeight = sm * 1.3 + xs * 1.5 + WaffleChartMath.TooltipRowGap + WaffleChartMath.TooltipPaddingY * 2.0;
            return;
        }

        SyncTextEngine(textEngine);

        if (_tipLabelLayout is not null
            && string.Equals(_tipCachedLabel, label, StringComparison.Ordinal)
            && string.Equals(_tipCachedShare, share, StringComparison.Ordinal)
            && string.Equals(_tipCachedValue, value, StringComparison.Ordinal)
            && MathF.Abs(_tipCachedSm - sm) < 0.1f
            && MathF.Abs(_tipCachedXs - xs) < 0.1f)
        {
            return;
        }

        _tipCachedLabel = label;
        _tipCachedShare = share;
        _tipCachedValue = value;
        _tipCachedSm = sm;
        _tipCachedXs = xs;

        double innerMax = WaffleChartMath.TooltipMaxWidth - WaffleChartMath.TooltipPaddingX * 2.0;
        _tipShareLayout = GetCachedLayout(textEngine, share, sm, FontWeight.Medium, tabular: true, float.PositiveInfinity, ellipsis: false);
        double maxLabelW = Math.Max(20.0, innerMax - 18.0 - WaffleChartMath.TooltipColumnGap - _tipShareLayout.Width);
        _tipLabelLayout = GetCachedLayout(textEngine, label, sm, FontWeight.Normal, tabular: false, (float)maxLabelW, ellipsis: true);
        _tipValueLayout = GetCachedLayout(textEngine, value, xs, FontWeight.Normal, tabular: true, (float)Math.Max(20.0, innerMax - 18.0), ellipsis: true);

        double row1W = 18.0 + _tipLabelLayout.Width + WaffleChartMath.TooltipColumnGap + _tipShareLayout.Width;
        double row2W = 18.0 + _tipValueLayout.Width;
        double row1H = Math.Max(sm * 1.3, Math.Max(_tipLabelLayout.Height, _tipShareLayout.Height));
        double row2H = Math.Max(xs * 1.5, _tipValueLayout.Height);

        _tipWidth = Math.Clamp(Math.Max(row1W, row2W) + WaffleChartMath.TooltipPaddingX * 2.0, WaffleChartMath.TooltipMinWidth, WaffleChartMath.TooltipMaxWidth);
        _tipHeight = row1H + WaffleChartMath.TooltipRowGap + row2H + WaffleChartMath.TooltipPaddingY * 2.0;
    }

    /// <summary>10px swatch matching official TKCode.Arc <c>ChartsBTooltip.DrawSwatch</c>.</summary>
    private static void DrawSwatch(DrawingContext dc, ArcDesignTokens tokens, Rect rect, Color color, WaffleSwatchShape shape)
    {
        float radius = shape == WaffleSwatchShape.Round ? rect.Width * 0.5f : 3f;
        dc.FillRoundRect(new RoundRect(rect, radius), color);
        if (shape == WaffleSwatchShape.Framed)
        {
            var inner = new Rect(rect.X + 2.5f, rect.Y + 2.5f, MathF.Max(1f, rect.Width - 5f), MathF.Max(1f, rect.Height - 5f));
            dc.StrokeRoundRect(new RoundRect(inner, 1.5f), tokens.Surface, s_swatchFrameStroke);
        }
    }

    private static Rect CenterScaledRect(Rect rect, double scale)
    {
        float w = (float)(rect.Width * scale);
        float h = (float)(rect.Height * scale);
        float dx = (rect.Width - w) * 0.5f;
        float dy = (rect.Height - h) * 0.5f;
        return new Rect(rect.X + dx, rect.Y + dy, w, h);
    }

    private static Rect InflateRect(Rect rect, float amount)
        => new(rect.X - amount, rect.Y - amount, rect.Width + amount * 2f, rect.Height + amount * 2f);

    private void SyncTextEngine(TextEngine? engine)
    {
        if (engine is not null && !ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
            _tipLabelLayout = null;
            _tipShareLayout = null;
            _tipValueLayout = null;
        }
    }

    private TextLayout GetCachedLayout(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        bool tabular,
        float maxWidth,
        bool ellipsis)
    {
        int maxWKey = float.IsFinite(maxWidth) ? Math.Max(1, (int)MathF.Floor(maxWidth)) : 0;
        var key = new TextCacheKey(text, fontSize, weight, tabular, maxWKey, ellipsis && maxWKey > 0);
        if (_textCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        if (_textCache.Count > 256)
        {
            _textCache.Clear();
        }

        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
            Features = tabular ? s_tabularFeatures : Array.Empty<FontFeature>(),
        };
        float limit = maxWKey > 0 ? maxWKey : float.PositiveInfinity;
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            Ellipsis = ellipsis && maxWKey > 0 ? ParagraphStyle.HorizontalEllipsis : null,
        };
        var layout = engine.CreateLayout(text, para, limit);
        _textCache[key] = layout;
        return layout;
    }

    private static TextLayout CreateDynamicLayout(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        bool tabular)
    {
        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
            Features = tabular ? s_tabularFeatures : Array.Empty<FontFeature>(),
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
        };
        return engine.CreateLayout(text, para, float.PositiveInfinity);
    }
}
