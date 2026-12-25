using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// High-performance retained vector &amp; typography renderer for <see cref="DonutChart"/> and
/// <see cref="DonutChartLegend"/> on AwAUI's <see cref="DrawingSurface"/>, reproducing official
/// <c>TKCode.Arc/Charts/DonutChart</c> 1:1 with zero per-frame allocations or DOM rebuilds.
/// </summary>
internal sealed class DonutChartRenderer
{
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly string[] s_displayFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private static readonly Stroke s_focusStroke = new(2.0f, StrokeCap.Butt, StrokeJoin.Round);
    private static readonly Stroke s_dotStroke = new(1.5f, StrokeCap.Butt, StrokeJoin.Round);

    private readonly record struct TextCacheKey(
        string Text,
        float Size,
        FontWeight Weight,
        bool Tabular,
        bool Display,
        int MaxWidth,
        bool Ellipsis);

    private TextEngine? _lastTextEngine;
    private readonly Dictionary<TextCacheKey, TextLayout> _textCache = new(64);

    // Cached static ring paths rebuilt only when dimensions change
    private VectorPath? _trackPath;
    private (float C, float Radius) _trackPathKey;
    private VectorPath? _focusPath;
    private (float C, float Radius) _focusPathKey;
    private VectorPath? _dotCirclePath;

    public void PaintRing(
        DrawingContext dc,
        TextEngine? textEngine,
        Rect contentBox,
        DonutChartEngine engine,
        ArcDesignTokens tokens,
        double diameter,
        double thickness,
        bool showFocusRing)
    {
        if (contentBox.Width <= 1f || contentBox.Height <= 1f)
        {
            return;
        }

        SyncTextEngine(textEngine);

        var geom = DonutChartMath.ComputeRingGeometry(contentBox.Width, contentBox.Height, diameter, thickness);
        float c = (float)geom.CenterCoord;
        var center = new Point(c, c);

        dc.Save();
        dc.Transform(
            Matrix3x2.CreateScale((float)geom.Scale)
            * Matrix3x2.CreateTranslation(contentBox.X + (float)geom.OffsetX, contentBox.Y + (float)geom.OffsetY));

        // 1. Background / empty-state track ring (SurfaceMuted, faded by TrackOpacity)
        double trackAlpha = Math.Clamp(engine.TrackOpacity, 0.0, 1.0);
        if (trackAlpha > 0.002)
        {
            float midRadius = (float)((geom.Outer + geom.Inner) * 0.5);
            float strokeWidth = (float)Math.Max(1.0, geom.Outer - geom.Inner);
            var trackPath = GetTrackPath(c, midRadius);
            Color trackColor = Oklch.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * trackAlpha);
            dc.StrokePath(trackPath, trackColor, new Stroke(strokeWidth, StrokeCap.Butt, StrokeJoin.Round));
        }

        // 2. Segmented circular ring with parallel gaps, rounded fillets, radial pop-out, and sibling dimming
        var drawn = engine.Drawn;
        for (int i = 0; i < drawn.Count; i++)
        {
            var item = drawn[i];
            if (!engine.TryGetSegment(item.Key, out var seg))
            {
                continue;
            }

            double start = seg.Start.Value;
            double end = seg.End.Value;
            if (end - start <= 1e-6)
            {
                continue;
            }

            double lift = Math.Max(0.0, seg.Lift.Value);
            double rOuter = geom.Outer + lift * DonutChartMath.GrowBy;
            double rInner = Math.Max(6.0, geom.Inner - lift * DonutChartMath.GrowBy * 0.5);

            var pathKey = (
                Math.Round(start, 5),
                Math.Round(end, 5),
                Math.Round(lift, 4),
                Math.Round(geom.Outer, 2),
                Math.Round(geom.Inner, 2),
                Math.Round(geom.Corner, 2));

            if (seg.CachedPath is null || seg.GeometryKey != pathKey)
            {
                seg.CachedPath = DonutChartMath.BuildSectorPath(
                    center,
                    rOuter,
                    rInner,
                    start,
                    end,
                    DonutChartMath.Gap,
                    geom.Corner);
                seg.GeometryKey = pathKey;
            }

            if (seg.CachedPath is null)
            {
                continue;
            }

            double breadth = Math.Clamp((DonutChartMath.SectorBreadth(rOuter, start, end, DonutChartMath.Gap) - 1.0) / 3.0, 0.0, 1.0);
            double dim = Math.Clamp(seg.Dim.Value, 0.0, 1.0);
            double alpha = breadth * (1.0 - DonutChartMath.DimAlphaReduction * dim);
            if (alpha <= 0.004)
            {
                continue;
            }

            Color baseColor = engine.SliceColor(item, tokens);
            Color fill = alpha >= 0.999 ? baseColor : Oklch.WithAlpha(baseColor, baseColor.A * alpha);

            double dist = lift * DonutChartMath.Lift;
            if (dist > 0.005)
            {
                double middle = (start + end) * 0.5 * DonutChartMath.Tau - Math.PI * 0.5;
                float dx = (float)(Math.Cos(middle) * dist);
                float dy = (float)(Math.Sin(middle) * dist);
                dc.Save();
                dc.Transform(Matrix3x2.CreateTranslation(dx, dy));
                dc.FillPath(seg.CachedPath, fill);
                dc.Restore();
            }
            else
            {
                dc.FillPath(seg.CachedPath, fill);
            }
        }

        // 3. Keyboard focus ring on outer circumference when the ring itself is keyboard-focused
        if (showFocusRing)
        {
            var focusPath = GetFocusPath(c, MathF.Max(4f, c - 1f));
            dc.StrokePath(focusPath, tokens.FocusRing, s_focusStroke);
        }

        // 4. Centered live metric readout with rolling-drum typography (Total <-> hovered/selected slice)
        if (textEngine is not null)
        {
            DrawCenterReadout(dc, textEngine, center, in geom, engine, tokens);
        }

        dc.Restore();
    }

    public Size MeasureLegend(TextEngine? textEngine, DonutChartEngine engine, ArcDesignTokens tokens, float availableWidth)
    {
        SyncTextEngine(textEngine);
        var rows = engine.LegendRows;
        if (rows.Count == 0)
        {
            return default;
        }

        float sizeXS = ResolveTypeXS(tokens);
        float sizeSM = ResolveTypeSM(tokens);
        float w = float.IsFinite(availableWidth) && availableWidth > 120f
            ? Math.Clamp(availableWidth, 220f, 360f)
            : 268f;
        double y = 0.0;

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            double rowH = ComputeRowHeight(row.Slice, sizeSM, sizeXS);
            double presence = Math.Clamp(row.Presence.Value, 0.0, 1.0);
            double slotH = rowH * presence;
            row.Bounds = new Rect(0f, (float)y, w, (float)Math.Max(0.0, slotH));
            y += (rowH + DonutChartMath.LegendRowGap) * presence;
        }

        double h = Math.Max(0.0, y - DonutChartMath.LegendRowGap);
        return new Size(w, (float)Math.Ceiling(h));
    }

    public void PaintLegend(
        DrawingContext dc,
        TextEngine? textEngine,
        Rect contentBox,
        DonutChartEngine engine,
        ArcDesignTokens tokens,
        int focusedRowIndex,
        bool focusVisible)
    {
        if (contentBox.Width <= 1f || contentBox.Height <= 1f)
        {
            return;
        }

        SyncTextEngine(textEngine);

        var rows = engine.LegendRows;
        if (rows.Count == 0)
        {
            return;
        }

        float sizeXS = ResolveTypeXS(tokens);
        float sizeSM = ResolveTypeSM(tokens);
        string? currentKey = engine.CurrentKey;
        string? activeKey = engine.ActiveKey;

        double y = 0.0;
        double width = contentBox.Width;
        int interactiveIdx = 0;

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            double rowH = ComputeRowHeight(row.Slice, sizeSM, sizeXS);
            double presence = Math.Clamp(row.Presence.Value, 0.0, 1.0);
            double slotH = rowH * presence;

            bool isInteractive = !row.IsLeaving;
            bool isRowFocused = isInteractive && focusVisible && interactiveIdx == focusedRowIndex;
            if (isInteractive)
            {
                interactiveIdx++;
            }

            row.Bounds = new Rect(0f, (float)y, (float)width, (float)Math.Max(0.0, slotH));

            if (presence <= 0.005 || slotH <= 0.5)
            {
                y += (rowH + DonutChartMath.LegendRowGap) * presence;
                continue;
            }

            float ox = contentBox.X;
            float oy = contentBox.Y + (float)y;
            var rowRect = new Rect(ox, oy, (float)width, (float)rowH);

            dc.Save();
            if (presence < 0.999)
            {
                dc.ClipRect(new Rect(ox - 3f, oy - 3f, (float)width + 6f, (float)slotH + 6.5f));
            }

            double pressScale = row.Press.Value;
            if (Math.Abs(pressScale - 1.0) > 0.0005)
            {
                float cx = ox + (float)(width * 0.5);
                float cy = oy + (float)(rowH * 0.5);
                dc.Transform(
                    Matrix3x2.CreateTranslation(-cx, -cy)
                    * Matrix3x2.CreateScale((float)pressScale)
                    * Matrix3x2.CreateTranslation(cx, cy));
            }

            // 1. Hover / active rounded wash (12px radius, Foreground @ 5% * wash)
            bool isHighlighted = string.Equals(currentKey, row.Slice.Key, StringComparison.Ordinal)
                || string.Equals(activeKey, row.Slice.Key, StringComparison.Ordinal);
            double wash = Math.Max(row.Hover.Value, isHighlighted ? 1.0 : 0.0) * presence;
            if (wash > 0.002)
            {
                dc.FillRoundRect(
                    new RoundRect(rowRect, 12f),
                    Oklch.WithAlpha(tokens.Foreground, 0.05 * wash));
            }

            // 2. Keyboard focus ring (2px FocusRing inset 1px so it never clips)
            if (isRowFocused)
            {
                var focusRect = new Rect(ox + 1f, oy + 1f, MathF.Max(1f, (float)width - 2f), MathF.Max(1f, (float)rowH - 2f));
                dc.StrokeRoundRect(new RoundRect(focusRect, 11f), tokens.FocusRing, s_focusStroke);
            }

            // 3. Swatch dot: solid filled when visible, smoothly hollows to an outline ring when hidden
            double hidden = DonutChartMath.Step(row.Hidden.Value);
            Color sliceColor = engine.SliceColor(row.Slice, tokens);
            var dotCenter = new Point(ox + 15f, oy + (float)(rowH * 0.5));
            double dotFillAlpha = (1.0 - hidden) * presence;
            if (dotFillAlpha > 0.005)
            {
                dc.FillCircle(dotCenter, 4.25f, Oklch.WithAlpha(sliceColor, sliceColor.A * dotFillAlpha));
            }
            var dotPath = GetDotCirclePath();
            dc.Save();
            dc.Transform(Matrix3x2.CreateTranslation(dotCenter.X, dotCenter.Y));
            dc.StrokePath(dotPath, Oklch.WithAlpha(sliceColor, sliceColor.A * presence), s_dotStroke);
            dc.Restore();

            // 4. Right-aligned share (tabular Medium), value (tabular Regular), and left truncated label + members subtitle
            if (textEngine is not null)
            {
                DrawLegendRowText(dc, textEngine, ox, oy, width, rowH, row, engine, tokens, sizeSM, sizeXS, hidden, presence);
            }

            dc.Restore();
            y += (rowH + DonutChartMath.LegendRowGap) * presence;
        }
    }

    private void DrawCenterReadout(
        DrawingContext dc,
        TextEngine textEngine,
        Point center,
        in DonutChartMath.RingGeometry geom,
        DonutChartEngine engine,
        ArcDesignTokens tokens)
    {
        float maxW = (float)Math.Max(20.0, geom.Inner * 2.0 - 16.0);
        float xsSize = ResolveTypeXS(tokens);
        float labelH = xsSize * 1.4f;
        float metaH = xsSize * 1.4f;
        float valSize = (float)Math.Clamp(geom.Inner * 0.38, 16.0, 28.0);
        float valH = valSize * 1.18f;
        const float gap = 2f;

        bool hasValue = !string.IsNullOrEmpty(engine.CenterValueLine.CurrentText)
            || !string.IsNullOrEmpty(engine.CenterValueLine.PreviousText);
        bool hasMeta = !string.IsNullOrEmpty(engine.CenterMetaLine.CurrentText)
            || !string.IsNullOrEmpty(engine.CenterMetaLine.PreviousText);

        float totalH = labelH + (hasValue ? gap + valH : 0f) + (hasMeta ? gap + metaH : 0f);
        float top = center.Y - totalH * 0.5f;

        // Line 1: Label (Total or hovered/selected slice name)
        DrawDrumLine(
            dc,
            textEngine,
            in engine.CenterLabelLine,
            center.X,
            top,
            maxW,
            labelH,
            xsSize,
            FontWeight.Normal,
            tabular: false,
            display: false,
            tokens.TextSecondary,
            scaleToFit: false);

        float cursorY = top + labelH;

        // Line 2: Metric Value (tabular display numeral, auto-scaled to fit tight rings without clipping)
        if (hasValue)
        {
            cursorY += gap;
            DrawDrumLine(
                dc,
                textEngine,
                in engine.CenterValueLine,
                center.X,
                cursorY,
                maxW,
                valH,
                valSize,
                FontWeight.Medium,
                tabular: true,
                display: true,
                tokens.Foreground,
                scaleToFit: true);
            cursorY += valH;
        }

        // Line 3: Meta (Unit at rest, or "{share} of {totalLabel}" when active)
        if (hasMeta)
        {
            cursorY += gap;
            DrawDrumLine(
                dc,
                textEngine,
                in engine.CenterMetaLine,
                center.X,
                cursorY,
                maxW,
                metaH,
                xsSize,
                FontWeight.Normal,
                tabular: false,
                display: false,
                tokens.TextMuted,
                scaleToFit: false);
        }
    }

    private void DrawDrumLine(
        DrawingContext dc,
        TextEngine textEngine,
        in DonutChartMath.DrumLine line,
        float centerX,
        float slotTop,
        float maxWidth,
        float slotHeight,
        float fontSize,
        FontWeight weight,
        bool tabular,
        bool display,
        Color color,
        bool scaleToFit)
    {
        double p = Math.Clamp(line.Progress.Value, 0.0, 1.0);
        bool transitioning = p < 0.999 && !string.IsNullOrEmpty(line.PreviousText);
        float slidePx = line.Slide ? slotHeight * 0.62f : 0f;

        if (!transitioning)
        {
            if (string.IsNullOrEmpty(line.CurrentText))
            {
                return;
            }
            DrawCenteredText(dc, textEngine, line.CurrentText, centerX, slotTop, maxWidth, slotHeight, fontSize, weight, tabular, display, color, scaleToFit);
            return;
        }

        dc.Save();
        dc.ClipRect(new Rect(centerX - maxWidth * 0.5f - 2f, slotTop - 1f, maxWidth + 4f, slotHeight + 2f));

        // Outgoing text rolls away in -Direction
        double outAlpha = Math.Clamp(1.0 - p, 0.0, 1.0);
        if (outAlpha > 0.01 && !string.IsNullOrEmpty(line.PreviousText))
        {
            float outOffset = (float)(-line.Direction * slidePx * p);
            Color outColor = Oklch.WithAlpha(color, color.A * outAlpha);
            DrawCenteredText(dc, textEngine, line.PreviousText, centerX, slotTop + outOffset, maxWidth, slotHeight, fontSize, weight, tabular, display, outColor, scaleToFit);
        }

        // Incoming text rolls in from +Direction
        double inAlpha = Math.Clamp(p, 0.0, 1.0);
        if (inAlpha > 0.01 && !string.IsNullOrEmpty(line.CurrentText))
        {
            float inOffset = (float)(line.Direction * slidePx * (1.0 - p));
            Color inColor = Oklch.WithAlpha(color, color.A * inAlpha);
            DrawCenteredText(dc, textEngine, line.CurrentText, centerX, slotTop + inOffset, maxWidth, slotHeight, fontSize, weight, tabular, display, inColor, scaleToFit);
        }

        dc.Restore();
    }

    private void DrawCenteredText(
        DrawingContext dc,
        TextEngine textEngine,
        string text,
        float centerX,
        float slotTop,
        float maxWidth,
        float slotHeight,
        float fontSize,
        FontWeight weight,
        bool tabular,
        bool display,
        Color color,
        bool scaleToFit)
    {
        if (scaleToFit)
        {
            var layout = GetLayout(textEngine, text, fontSize, weight, tabular, display, float.PositiveInfinity, ellipsis: false);
            float scale = layout.Width > maxWidth && layout.Width > 0.5f ? maxWidth / layout.Width : 1f;
            float y = slotTop + (slotHeight - layout.Height * scale) * 0.5f;
            if (scale < 0.999f)
            {
                dc.Save();
                dc.Transform(
                    Matrix3x2.CreateScale(scale)
                    * Matrix3x2.CreateTranslation(centerX - layout.Width * scale * 0.5f, y));
                layout.Paint(dc, default, new Paint(color));
                dc.Restore();
            }
            else
            {
                layout.Paint(dc, new Point(centerX - layout.Width * 0.5f, y), new Paint(color));
            }
            return;
        }

        var bounded = GetLayout(textEngine, text, fontSize, weight, tabular, display, maxWidth, ellipsis: true);
        float drawW = MathF.Min(bounded.Width, maxWidth);
        float drawX = centerX - drawW * 0.5f;
        float drawY = slotTop + (slotHeight - bounded.Height) * 0.5f;
        bounded.Paint(dc, new Point(drawX, drawY), new Paint(color));
    }

    private void DrawLegendRowText(
        DrawingContext dc,
        TextEngine textEngine,
        float ox,
        float oy,
        double width,
        double rowH,
        DonutChartEngine.LegendRowState row,
        DonutChartEngine engine,
        ArcDesignTokens tokens,
        float sizeSM,
        float sizeXS,
        double hiddenStep,
        double presence)
    {
        // Update per-row dynamic share & value text layouts only when the displayed string changes
        double shareVal = row.Share.Value;
        if (double.IsNaN(row.ShareShown) || Math.Abs(shareVal - row.ShareShown) > 1e-5)
        {
            row.ShareShown = shareVal;
            string nextShare = DonutChartMath.Share(shareVal);
            if (!string.Equals(row.ShareText, nextShare, StringComparison.Ordinal))
            {
                row.ShareText = nextShare;
                row.ShareLayout = null;
            }
        }

        double rawVal = row.Value.Value;
        double roundedVal = Math.Abs(row.Slice.Value - Math.Round(row.Slice.Value)) < 1e-9
            ? Math.Round(rawVal)
            : rawVal;
        if (double.IsNaN(row.ValueShown) || Math.Abs(roundedVal - row.ValueShown) > 1e-6)
        {
            row.ValueShown = roundedVal;
            string nextVal = engine.FormatValue(roundedVal);
            if (!string.Equals(row.ValueText, nextVal, StringComparison.Ordinal))
            {
                row.ValueText = nextVal;
                row.ValueLayout = null;
            }
        }

        if (!ReferenceEquals(row.CachedEngine, textEngine) || MathF.Abs(row.CachedFontSize - sizeSM) > 0.05f)
        {
            row.CachedEngine = textEngine;
            row.CachedFontSize = sizeSM;
            row.ShareLayout = null;
            row.ValueLayout = null;
        }

        row.ShareLayout ??= CreateDynamicLayout(textEngine, row.ShareText, sizeSM, FontWeight.Medium, tabular: true);
        row.ValueLayout ??= CreateDynamicLayout(textEngine, row.ValueText, sizeSM, FontWeight.Normal, tabular: true);

        Color shareColor = ApplyPresence(DonutChartMath.LerpColor(tokens.Foreground, tokens.TextMuted, hiddenStep), presence);
        Color valueColor = ApplyPresence(DonutChartMath.LerpColor(tokens.TextSecondary, tokens.TextMuted, hiddenStep), presence);
        Color labelColor = ApplyPresence(DonutChartMath.LerpColor(tokens.Foreground, tokens.TextMuted, hiddenStep), presence);
        Color mutedColor = ApplyPresence(tokens.TextMuted, presence);

        float midY = oy + (float)(rowH * 0.5);
        float shareRight = ox + (float)width - 10f;
        float shareWidth = sizeSM * 3.25f;

        row.ShareLayout.Paint(
            dc,
            new Point(shareRight - row.ShareLayout.Width, midY - row.ShareLayout.Height * 0.5f),
            new Paint(shareColor));

        float valueRight = shareRight - shareWidth - 10f;
        row.ValueLayout.Paint(
            dc,
            new Point(valueRight - row.ValueLayout.Width, midY - row.ValueLayout.Height * 0.5f),
            new Paint(valueColor));

        float textLeft = ox + 30f;
        float textWidth = MathF.Max(16f, valueRight - row.ValueLayout.Width - 10f - textLeft);

        var labelLayout = GetLayout(textEngine, row.Slice.Label, sizeSM, FontWeight.Normal, tabular: false, display: false, textWidth, ellipsis: true);
        string? members = DonutChartMath.MembersText(row.Slice.Members);
        if (string.IsNullOrEmpty(members))
        {
            labelLayout.Paint(dc, new Point(textLeft, midY - labelLayout.Height * 0.5f), new Paint(labelColor));
        }
        else
        {
            var membersLayout = GetLayout(textEngine, members, sizeXS, FontWeight.Normal, tabular: false, display: false, textWidth, ellipsis: true);
            float top = midY - (labelLayout.Height + membersLayout.Height) * 0.5f;
            labelLayout.Paint(dc, new Point(textLeft, top), new Paint(labelColor));
            membersLayout.Paint(dc, new Point(textLeft, top + labelLayout.Height), new Paint(mutedColor));
        }
    }

    private static double ComputeRowHeight(DonutChartSlice slice, float sizeSM, float sizeXS)
    {
        double lineH = sizeSM * 1.4;
        double h = 12.0 + lineH + (slice.Members is { Count: > 0 } ? sizeXS * 1.4 : 0.0);
        return Math.Max(DonutChartMath.MinLegendRowHeight, h);
    }

    private static Color ApplyPresence(Color color, double presence)
        => presence >= 0.999 ? color : Oklch.WithAlpha(color, color.A * presence);

    private static float ResolveTypeXS(ArcDesignTokens tokens)
        => (float)(tokens.TypeXS > 0.0 ? tokens.TypeXS : 12.0);

    private static float ResolveTypeSM(ArcDesignTokens tokens)
        => (float)(tokens.TypeSM > 0.0 ? tokens.TypeSM : 14.0);

    private void SyncTextEngine(TextEngine? engine)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
        }
    }

    private VectorPath GetTrackPath(float c, float radius)
    {
        var key = (c, radius);
        if (_trackPath is null || _trackPathKey != key)
        {
            _trackPathKey = key;
            _trackPath = new PathBuilder().AddCircle(new Point(c, c), radius).ToPath();
        }
        return _trackPath;
    }

    private VectorPath GetFocusPath(float c, float radius)
    {
        var key = (c, radius);
        if (_focusPath is null || _focusPathKey != key)
        {
            _focusPathKey = key;
            _focusPath = new PathBuilder().AddCircle(new Point(c, c), radius).ToPath();
        }
        return _focusPath;
    }

    private VectorPath GetDotCirclePath()
        => _dotCirclePath ??= new PathBuilder().AddCircle(default, 4.25f).ToPath();

    private TextLayout GetLayout(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        bool tabular,
        bool display,
        float maxWidth,
        bool ellipsis)
    {
        int maxWKey = float.IsFinite(maxWidth) ? Math.Max(1, (int)MathF.Floor(maxWidth)) : 0;
        var key = new TextCacheKey(text, fontSize, weight, tabular, display, maxWKey, ellipsis && maxWKey > 0);
        if (_textCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        if (_textCache.Count > 512)
        {
            _textCache.Clear();
        }

        var style = new TextStyle
        {
            FontFamilies = display ? s_displayFonts : s_bodyFonts,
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
