using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Zero-DOM-rebuild vector &amp; typography renderer for <see cref="ActivityHeatmap"/> on AwAUI's
/// <see cref="DrawingSurface"/>, ported 1:1 from TKCode.Arc (<c>ActivityHeatmapGrid.cs</c> + <c>ActivityHeatmapLegend.cs</c>).
/// </summary>
internal sealed class ActivityHeatmapRenderer
{
    private static readonly string[] s_fonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private static readonly Stroke s_cellInnerStroke = new(0.75f);
    private static readonly Stroke s_outlineStroke = new(1.5f);
    private static readonly Stroke s_ringStroke = new(1.5f);
    private static readonly Stroke s_tipBorderStroke = new(1.0f);
    private static readonly Stroke s_focusStroke = new(2.0f);

    // Shadows matching ArcDesignTokens.ShadowRaised for inverted tooltip bubble
    private static readonly BoxShadow s_tipShadowLight1 = new(0f, 8f, 20f, -4f, Color.FromRgba(0, 0, 0, 34));
    private static readonly BoxShadow s_tipShadowLight2 = new(0f, 2f, 6f, 0f, Color.FromRgba(0, 0, 0, 16));
    private static readonly BoxShadow s_tipShadowDark1 = new(0f, 10f, 24f, -4f, Color.FromRgba(0, 0, 0, 110));
    private static readonly BoxShadow s_tipShadowDark2 = new(0f, 2f, 8f, 0f, Color.FromRgba(0, 0, 0, 60));

    public const double SwatchWidth = 15.0;
    public const double SwatchHeight = 20.0;

    // Text caches for grid headers
    private TextEngine? _lastGridEngine;
    private int _lastGridTextKey = -1;
    private readonly List<(string Key, TextLayout Layout, int Column)> _months = new();
    private readonly TextLayout?[] _weekdays = new TextLayout?[7];
    private readonly List<(Color Color, float Radius, List<Rect> Rects)> _cellFillBuckets = new(8);
    private readonly List<List<Rect>> _rectPool = new(8);
    private readonly List<(Rect InnerRect, Color BorderCol, float InnerRadius)> _cellBorderBatch = new(400);

    // Tooltip text cache (supports smooth vertical crossfade roll between adjacent cells)
    private TextEngine? _lastTipEngine;
    private int _lastTipThemeKey = -1;
    private string? _tipPrimaryText;
    private string? _tipSecondaryText;
    private TextLayout? _tipPrimary;
    private TextLayout? _tipSecondary;
    private TextLayout? _tipOldPrimary;
    private TextLayout? _tipOldSecondary;
    public double MeasuredTooltipTextWidth { get; private set; }

    // Legend rolling caption cache
    private TextEngine? _lastCaptionEngine;
    private int _lastCaptionThemeKey = -1;
    private string _captionText = string.Empty;
    private TextLayout? _captionLayout;
    private TextLayout? _oldCaptionLayout;

    public readonly struct GridPaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required ActivityHeatmapModel Model { get; init; }
        public required ActivityHeatmapMath.CellTrack[] Tracks { get; init; }
        public required double ClockTime { get; init; }
        public required double[] Dim { get; init; }
        public required IReadOnlyDictionary<string, double> MonthX { get; init; }
        public required double Cell { get; init; }
        public required double Gap { get; init; }
        public required double WeekdayColumn { get; init; }
        public required bool ShowMonths { get; init; }
        public required bool ShowWeekdays { get; init; }
        public required DayOfWeek FirstDayOfWeek { get; init; }
        public required CultureInfo Culture { get; init; }
        public required double Scroll { get; init; }
        public required double ScrollMax { get; init; }
        public required int HoverIndex { get; init; }
        public required int? FocusIndex { get; init; }
        public required bool ShowKeyboardFocus { get; init; }
        public required double RingX { get; init; }
        public required double RingY { get; init; }
        public required double RingOpacity { get; init; }
        public required double TipX { get; init; }
        public required double TipY { get; init; }
        public required double TipWidth { get; init; }
        public required double TipOpacity { get; init; }
        public required double TipScale { get; init; }
        public required double TipRoll { get; init; }
        public required int TipDirection { get; init; }
        public required string? TipPrimary { get; init; }
        public required string? TipSecondary { get; init; }
        public required bool HasHeaderAbove { get; init; }
        public required int TextStamp { get; init; }
    }

    public readonly struct LegendCaptionState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required string Caption { get; init; }
        public required double Roll { get; init; }
    }

    public readonly struct LegendSwatchesState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required Color[] LevelColors { get; init; }
        public required int? PinnedLevel { get; init; }
        public required int HoverLevel { get; init; }
        public required int FocusLevel { get; init; }
        public required bool ShowKeyboardFocus { get; init; }
    }

    public void InvalidateText()
    {
        _lastGridTextKey = -1;
        _lastTipThemeKey = -1;
        _lastCaptionThemeKey = -1;
    }

    /// <summary>Updates tooltip layouts and returns the exact text width needed for spring-gliding bubble sizing.</summary>
    public double PrepareTooltip(
        TextEngine? engine,
        ArcDesignTokens tokens,
        string primary,
        string secondary,
        bool preservePreviousForRoll)
    {
        if (engine is null)
        {
            double est = Math.Max(primary.Length * tokens.TypeSM * 0.56, secondary.Length * tokens.TypeXS * 0.54);
            MeasuredTooltipTextWidth = Math.Ceiling(est);
            return MeasuredTooltipTextWidth;
        }

        int themeKey = HashCode.Combine(tokens.IsDark, tokens.TypeSM, tokens.TypeXS, tokens.Background, tokens.Foreground);
        bool themeChanged = themeKey != _lastTipThemeKey || !ReferenceEquals(_lastTipEngine, engine);
        bool copyChanged = !string.Equals(primary, _tipPrimaryText, StringComparison.Ordinal)
            || !string.Equals(secondary, _tipSecondaryText, StringComparison.Ordinal);

        if (!themeChanged && !copyChanged && _tipPrimary is not null && _tipSecondary is not null)
        {
            return MeasuredTooltipTextWidth;
        }

        if (preservePreviousForRoll && !themeChanged && _tipPrimary is not null && _tipSecondary is not null)
        {
            _tipOldPrimary = _tipPrimary;
            _tipOldSecondary = _tipSecondary;
        }
        else
        {
            _tipOldPrimary = null;
            _tipOldSecondary = null;
        }

        _lastTipEngine = engine;
        _lastTipThemeKey = themeKey;
        _tipPrimaryText = primary;
        _tipSecondaryText = secondary;

        Color secondaryColor = ActivityHeatmapMath.MixIn(tokens.Background, 0.68, tokens.Foreground);
        _tipPrimary = CreateSingleLine(engine, primary, (float)tokens.TypeSM, FontWeight.Medium, tokens.Background, float.PositiveInfinity, tabular: true);
        _tipSecondary = CreateSingleLine(engine, secondary, (float)tokens.TypeXS, FontWeight.Normal, secondaryColor, float.PositiveInfinity, tabular: false);
        MeasuredTooltipTextWidth = Math.Ceiling(Math.Max(_tipPrimary.Width, _tipSecondary.Width));
        return MeasuredTooltipTextWidth;
    }

    public void ClearPreviousTooltipCopy()
    {
        _tipOldPrimary = null;
        _tipOldSecondary = null;
    }

    public void PrepareLegendCaption(TextEngine? engine, ArcDesignTokens tokens, string caption, bool preservePrevious)
    {
        if (engine is null)
        {
            _captionText = caption;
            return;
        }

        int themeKey = HashCode.Combine(tokens.IsDark, tokens.TypeXS, tokens.TextSecondary);
        bool themeChanged = themeKey != _lastCaptionThemeKey || !ReferenceEquals(_lastCaptionEngine, engine);
        if (!themeChanged && string.Equals(caption, _captionText, StringComparison.Ordinal))
        {
            return;
        }

        _oldCaptionLayout = preservePrevious && !themeChanged ? _captionLayout : null;
        _lastCaptionEngine = engine;
        _lastCaptionThemeKey = themeKey;
        _captionText = caption;
        _captionLayout = string.IsNullOrEmpty(caption)
            ? null
            : CreateSingleLine(engine, caption, (float)tokens.TypeXS, FontWeight.Normal, tokens.TextSecondary, float.PositiveInfinity, tabular: true);
    }

    public void RenderGrid(DrawingContext dc, TextEngine textEngine, Rect bounds, in GridPaintState state)
    {
        RenderGridBase(dc, textEngine, bounds, in state);
        RenderGridOverlay(dc, textEngine, bounds, in state);
    }

    public void RenderGridBase(DrawingContext dc, TextEngine textEngine, Rect bounds, in GridPaintState state)
    {
        double width = bounds.Width;
        double height = bounds.Height;
        if (width <= 2.0 || height <= 2.0)
        {
            return;
        }

        var tokens = state.Tokens;
        var model = state.Model;
        EnsureGridText(textEngine, in state);

        double cell = state.Cell;
        double gap = state.Gap;
        double step = cell + gap;
        double left = state.ShowWeekdays ? state.WeekdayColumn + gap : 0.0;
        double top = state.ShowMonths ? ActivityHeatmapMath.MonthsHeight + ActivityHeatmapMath.RowGap : 0.0;
        bool scrolling = state.ScrollMax > 0.0;

        dc.Save();
        dc.Translate(bounds.Left, bounds.Top);
        try
        {
            // 1. Month headers + Day squares
            if (scrolling)
            {
                dc.Save();
                dc.ClipRect(new Rect((float)(left - 6.0), -6f, (float)(width - left + 12.0), (float)(height + 12.0)));
            }
            try
            {
                if (state.ShowMonths)
                {
                    for (int i = 0; i < _months.Count; i++)
                    {
                        var (key, layout, column) = _months[i];
                        double colX = state.MonthX.TryGetValue(key, out double mx) ? mx : column;
                        double x = left + colX * step - state.Scroll;
                        float y = (float)((ActivityHeatmapMath.MonthsHeight - layout.Height) * 0.5);
                        layout.Paint(dc, new Point((float)x, y), new Paint(tokens.TextMuted));
                    }
                }

                int count = Math.Min(state.Tracks.Length, model.Weeks * 7);
                int firstColumn = Math.Max(0, (int)Math.Floor(state.Scroll / step) - 1);
                int lastColumn = Math.Min(model.Weeks - 1, (int)Math.Ceiling((state.Scroll + width) / step) + 1);
                double innerBorderBaseAlpha = tokens.IsDark ? 0.085 : 0.055;

                for (int b = 0; b < _cellFillBuckets.Count; b++)
                {
                    var list = _cellFillBuckets[b].Rects;
                    list.Clear();
                    _rectPool.Add(list);
                }
                _cellFillBuckets.Clear();
                _cellBorderBatch.Clear();

                for (int column = firstColumn; column <= lastColumn; column++)
                {
                    for (int row = 0; row < 7; row++)
                    {
                        int p = column * 7 + row;
                        if (p >= count)
                        {
                            break;
                        }

                        var (color, scale, opacity) = state.Tracks[p].Evaluate(state.ClockTime);
                        int index = model.IndexAt(column, row);
                        if (index >= 0)
                        {
                            int lvl = model.Levels[index];
                            opacity *= 1.0 - 0.8 * state.Dim[lvl];
                        }

                        if (scale <= 0.01 || opacity <= 0.002)
                        {
                            continue;
                        }

                        double rx = left + column * step - state.Scroll;
                        double ry = top + row * step;
                        double drawnSize = scale >= 0.999 ? cell : cell * scale;
                        double dx = rx + (cell - drawnSize) * 0.5;
                        double dy = ry + (cell - drawnSize) * 0.5;
                        float drawnRadius = (float)(drawnSize * 0.28);

                        var cellRect = new Rect((float)dx, (float)dy, (float)drawnSize, (float)drawnSize);
                        if (cellRect.IsEmpty || !cellRect.IsFinite) continue;
                        Color fill = opacity < 0.999 ? ArcColor.WithOpacity(color, opacity) : color;
                        if (fill.IsTransparent) continue;

                        List<Rect>? bucketList = null;
                        for (int b = 0; b < _cellFillBuckets.Count; b++)
                        {
                            var bucket = _cellFillBuckets[b];
                            if (bucket.Color == fill && MathF.Abs(bucket.Radius - drawnRadius) <= 0.01f)
                            {
                                bucketList = bucket.Rects;
                                break;
                            }
                        }
                        if (bucketList is null)
                        {
                            if (_rectPool.Count > 0)
                            {
                                int lastIdx = _rectPool.Count - 1;
                                bucketList = _rectPool[lastIdx];
                                _rectPool.RemoveAt(lastIdx);
                            }
                            else
                            {
                                bucketList = new List<Rect>(64);
                            }
                            _cellFillBuckets.Add((fill, drawnRadius, bucketList));
                        }
                        bucketList.Add(cellRect);

                        // Subtle 0.75px inner border for crisp tactile cell separation (especially level 0)
                        if (drawnSize >= 6.0)
                        {
                            float inset = 0.375f;
                            var innerRect = new Rect(
                                cellRect.Left + inset,
                                cellRect.Top + inset,
                                MathF.Max(1f, cellRect.Width - inset * 2f),
                                MathF.Max(1f, cellRect.Height - inset * 2f));
                            Color borderCol = ArcColor.WithOpacity(tokens.Foreground, innerBorderBaseAlpha * opacity);
                            _cellBorderBatch.Add((innerRect, borderCol, MathF.Max(0.5f, drawnRadius - inset)));
                        }
                    }
                }

                for (int b = 0; b < _cellFillBuckets.Count; b++)
                {
                    var (fill, radiusVal, rects) = _cellFillBuckets[b];
                    if (rects.Count > 0)
                    {
                        dc.FillRoundRects(CollectionsMarshal.AsSpan(rects), radiusVal, fill);
                    }
                }
                for (int b = 0; b < _cellBorderBatch.Count; b++)
                {
                    var item = _cellBorderBatch[b];
                    dc.StrokeRoundRect(new RoundRect(item.InnerRect, item.InnerRadius), item.BorderCol, s_cellInnerStroke);
                }
            }
            finally
            {
                if (scrolling)
                {
                    dc.Restore();
                }
            }

            // 2. Pinned weekday column (stays fixed while a narrow/multi-year grid scrolls underneath)
            if (state.ShowWeekdays)
            {
                if (scrolling && state.Scroll > 0.0)
                {
                    dc.FillRect(new Rect(-6f, (float)(top - 6.0), (float)(left + 3.0), (float)(7.0 * step + 6.0)), tokens.Surface);
                }

                for (int row = 0; row < 7; row++)
                {
                    if (_weekdays[row] is { } wd)
                    {
                        float wy = (float)(top + row * step + (cell - wd.Height) * 0.5);
                        wd.Paint(dc, new Point(0f, wy), new Paint(tokens.TextMuted));
                    }
                }
            }
        }
        finally
        {
            dc.Restore();
        }
    }

    public void RenderGridOverlay(DrawingContext dc, TextEngine textEngine, Rect bounds, in GridPaintState state)
    {
        double width = bounds.Width;
        double height = bounds.Height;
        if (width <= 2.0 || height <= 2.0)
        {
            return;
        }

        bool hasHover = state.HoverIndex >= 0 && state.HoverIndex < state.Model.Length;
        bool hasFocus = state.ShowKeyboardFocus && state.FocusIndex is { } focusedIdx && focusedIdx != state.HoverIndex && focusedIdx >= 0 && focusedIdx < state.Model.Length;
        bool hasRing = state.RingOpacity > 0.001;
        bool hasTip = state.TipOpacity > 0.001 && !string.IsNullOrEmpty(state.TipPrimary) && !string.IsNullOrEmpty(state.TipSecondary);
        if (!hasHover && !hasFocus && !hasRing && !hasTip)
        {
            return;
        }

        var tokens = state.Tokens;
        var model = state.Model;
        double cell = state.Cell;
        double gap = state.Gap;
        double step = cell + gap;
        double left = state.ShowWeekdays ? state.WeekdayColumn + gap : 0.0;
        double top = state.ShowMonths ? ActivityHeatmapMath.MonthsHeight + ActivityHeatmapMath.RowGap : 0.0;
        double radius = cell * 0.28;
        bool scrolling = state.ScrollMax > 0.0;

        dc.Save();
        dc.Translate(bounds.Left, bounds.Top);
        try
        {
            if (hasHover || hasFocus || hasRing)
            {
                if (scrolling)
                {
                    dc.Save();
                    float clipLeft = state.ShowWeekdays && state.Scroll > 0.0
                        ? (float)(left - 3.0)
                        : (float)(left - 6.0);
                    dc.ClipRect(new Rect(clipLeft, -6f, (float)(width - clipLeft + 6.0), (float)(height + 12.0)));
                }
                try
                {
                    // Hover (mouse) and keyboard cursor: 1.5px outline 1px outside the square (exact TKCode.Arc)
                    Color outlineColor = ArcColor.WithOpacity(tokens.Foreground, 0.45);
                    DrawOutline(dc, outlineColor, state.HoverIndex, model, cell, step, left, top, radius, state.Scroll);
                    if (hasFocus && state.FocusIndex is { } focused)
                    {
                        DrawOutline(dc, outlineColor, focused, model, cell, step, left, top, radius, state.Scroll);
                    }

                    // Gliding selection ring (1.5px Foreground, deflated 0.75px from 3px-expanded rect)
                    if (hasRing)
                    {
                        float rx = (float)(left + state.RingX * step - state.Scroll - 3.0 + 0.75);
                        float ry = (float)(top + state.RingY * step - 3.0 + 0.75);
                        float rw = (float)(cell + 6.0 - 1.5);
                        float rh = (float)(cell + 6.0 - 1.5);
                        Color ringCol = ArcColor.WithOpacity(tokens.Foreground, state.RingOpacity);
                        dc.StrokeRoundRect(new RoundRect(new Rect(rx, ry, rw, rh), (float)(radius + 2.25)), ringCol, s_ringStroke);
                    }
                }
                finally
                {
                    if (scrolling)
                    {
                        dc.Restore();
                    }
                }
            }

            // Single shared floating inverted tooltip bubble
            if (hasTip)
            {
                DrawTooltip(dc, textEngine, tokens, width, height, in state);
            }
        }
        finally
        {
            dc.Restore();
        }
    }

    public void RenderLegendCaption(DrawingContext dc, TextEngine textEngine, Rect bounds, in LegendCaptionState state)
    {
        if (bounds.Width <= 2f || bounds.Height <= 2f)
        {
            return;
        }

        if (!string.Equals(state.Caption, _captionText, StringComparison.Ordinal) || !ReferenceEquals(_lastCaptionEngine, textEngine))
        {
            PrepareLegendCaption(textEngine, state.Tokens, state.Caption, preservePrevious: false);
        }

        if (_captionLayout is null && (_oldCaptionLayout is null || state.Roll >= 0.999))
        {
            return;
        }

        dc.Save();
        dc.Translate(bounds.Left, bounds.Top);
        dc.ClipRect(new Rect(0f, -4f, bounds.Width, bounds.Height + 8f));
        try
        {
            double roll = ActivityHeatmapMath.Clamp(state.Roll, 0.0, 1.0);
            double shift = state.Tokens.TypeXS * 0.3;
            double h = bounds.Height;

            if (roll < 0.999 && _oldCaptionLayout is { } old)
            {
                double exitAlpha = 1.0 - ActivityHeatmapMath.Clamp(roll * 2.0, 0.0, 1.0);
                if (exitAlpha > 0.002)
                {
                    float oy = (float)((h - old.Height) * 0.5 - shift * roll);
                    old.Paint(dc, new Point(0f, oy), new Paint(ArcColor.WithOpacity(state.Tokens.TextSecondary, exitAlpha)));
                }
            }

            if (_captionLayout is { } cur && roll > 0.002)
            {
                float cy = (float)((h - cur.Height) * 0.5 + shift * (1.0 - roll));
                cur.Paint(dc, new Point(0f, cy), new Paint(ArcColor.WithOpacity(state.Tokens.TextSecondary, roll)));
            }
        }
        finally
        {
            dc.Restore();
        }
    }

    public void RenderLegendSwatches(DrawingContext dc, Rect bounds, in LegendSwatchesState state)
    {
        if (bounds.Width <= 2f || bounds.Height <= 2f || state.LevelColors.Length < 5)
        {
            return;
        }

        var tokens = state.Tokens;
        double innerBorderAlpha = tokens.IsDark ? 0.10 : 0.06;

        dc.Save();
        dc.Translate(bounds.Left, bounds.Top);
        try
        {
            float boxTop = (float)((bounds.Height - SwatchHeight) * 0.5);
            for (int level = 0; level < 5; level++)
            {
                float bx = (float)(level * SwatchWidth);
                float sx = bx + (float)((SwatchWidth - 11.0) * 0.5);
                float sy = boxTop + (float)((SwatchHeight - 11.0) * 0.5);
                var swatchRect = new Rect(sx, sy, 11f, 11f);
                var swatchRr = new RoundRect(swatchRect, 3f);

                dc.FillRoundRect(swatchRr, state.LevelColors[level]);
                dc.StrokeRoundRect(
                    new RoundRect(new Rect(sx + 0.375f, sy + 0.375f, 10.25f, 10.25f), 2.625f),
                    ArcColor.WithOpacity(tokens.Foreground, innerBorderAlpha),
                    s_cellInnerStroke);

                if (state.PinnedLevel == level)
                {
                    var pinRect = new Rect(bx + 0.75f, boxTop + 0.75f, (float)(SwatchWidth - 1.5), (float)(SwatchHeight - 1.5));
                    dc.StrokeRoundRect(new RoundRect(pinRect, 3.25f), tokens.Foreground, s_ringStroke);
                }
                else if (state.HoverLevel == level)
                {
                    var hovRect = new Rect(bx + 0.75f, boxTop + 0.75f, (float)(SwatchWidth - 1.5), (float)(SwatchHeight - 1.5));
                    dc.StrokeRoundRect(new RoundRect(hovRect, 3.25f), ArcColor.WithOpacity(tokens.Foreground, 0.35), s_ringStroke);
                }

                if (state.ShowKeyboardFocus && state.FocusLevel == level)
                {
                    var focusRect = new Rect(bx - 2f, boxTop - 2f, (float)(SwatchWidth + 4.0), (float)(SwatchHeight + 4.0));
                    dc.StrokeRoundRect(new RoundRect(focusRect, 6f), tokens.FocusRing, s_focusStroke);
                }
            }
        }
        finally
        {
            dc.Restore();
        }
    }

    private static void DrawOutline(
        DrawingContext dc,
        Color color,
        int index,
        ActivityHeatmapModel model,
        double cell,
        double step,
        double left,
        double top,
        double radius,
        double scroll)
    {
        if (index < 0 || index >= model.Length)
        {
            return;
        }
        var (column, row) = model.PositionOf(index);
        float x = (float)(left + column * step - scroll - 1.75);
        float y = (float)(top + row * step - 1.75);
        float size = (float)(cell + 3.5);
        dc.StrokeRoundRect(new RoundRect(new Rect(x, y, size, size), (float)(radius + 1.75)), color, s_outlineStroke);
    }

    private void DrawTooltip(DrawingContext dc, TextEngine textEngine, ArcDesignTokens tokens, double gridWidth, double gridHeight, in GridPaintState state)
    {
        double opacity = state.TipOpacity;
        if (opacity <= 0.001 || string.IsNullOrEmpty(state.TipPrimary) || string.IsNullOrEmpty(state.TipSecondary))
        {
            return;
        }

        if (_tipPrimary is null || _tipSecondary is null || !ReferenceEquals(_lastTipEngine, textEngine))
        {
            PrepareTooltip(textEngine, tokens, state.TipPrimary, state.TipSecondary, preservePreviousForRoll: false);
        }
        if (_tipPrimary is null || _tipSecondary is null)
        {
            return;
        }

        double textWidth = Math.Max(state.TipWidth, MeasuredTooltipTextWidth);
        double lineOne = tokens.TypeSM * 1.3;
        double lineTwo = tokens.TypeXS * 1.35;
        double bubbleW = textWidth + 24.0 + 2.0;
        double bubbleH = 7.0 + 8.0 + 2.0 + lineOne + lineTwo;

        double half = bubbleW * 0.5;
        double anchorX = ActivityHeatmapMath.Clamp(state.TipX, half + 2.0, Math.Max(half + 2.0, gridWidth - half - 2.0));
        double aboveTop = state.TipY - 8.0 - bubbleH;
        double belowTop = state.TipY + state.Cell + 8.0;

        // Float above when there is room inside the surface; flip below for top rows (0..2) so the bubble never clips!
        bool flipBelow = aboveTop < 2.0;
        double bubbleLeft = anchorX - half;
        double bubbleTop = flipBelow ? belowTop : aboveTop;
        if (flipBelow && bubbleTop + bubbleH > gridHeight - 2.0)
        {
            // Compact cell height where row 2 cannot fit cleanly above OR below: dock horizontally beside the cell.
            double cellRight = state.TipX + state.Cell * 0.5;
            double cellLeft = state.TipX - state.Cell * 0.5;
            bool placeRight = cellRight + 10.0 + bubbleW <= gridWidth - 2.0;
            bubbleLeft = placeRight
                ? cellRight + 10.0
                : Math.Max(2.0, cellLeft - 10.0 - bubbleW);
            bubbleTop = ActivityHeatmapMath.Clamp(
                state.TipY + (state.Cell - bubbleH) * 0.5,
                2.0,
                Math.Max(2.0, gridHeight - bubbleH - 2.0));
        }

        var bubble = new Rect((float)bubbleLeft, (float)bubbleTop, (float)bubbleW, (float)bubbleH);

        float scale = (float)state.TipScale;
        float originX = bubble.Left + bubble.Width * 0.5f;
        float originY = flipBelow ? bubble.Top : bubble.Bottom;

        dc.Save();
        if (Math.Abs(scale - 1.0f) > 0.001f)
        {
            var m = Matrix3x2.CreateTranslation(-originX, -originY)
                * Matrix3x2.CreateScale(scale, scale)
                * Matrix3x2.CreateTranslation(originX, originY);
            dc.Transform(in m);
        }

        bool pushedLayer = opacity < 0.999;
        if (pushedLayer)
        {
            dc.PushLayer(new LayerOptions((float)opacity));
        }

        try
        {
            float cornerRadius = MathF.Min((float)tokens.RadiusControl, 12f);
            var cardRect = new Rect(bubble.Left + 0.5f, bubble.Top + 0.5f, MathF.Max(1f, bubble.Width - 1f), MathF.Max(1f, bubble.Height - 1f));
            var rr = new RoundRect(cardRect, cornerRadius);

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

            Color borderColor = ActivityHeatmapMath.MixIn(tokens.Background, 0.14, tokens.Foreground);
            dc.FillRoundRect(rr, tokens.Foreground);
            dc.StrokeRoundRect(rr, borderColor, s_tipBorderStroke);

            var innerClip = new Rect(bubble.Left + 1f, bubble.Top + 1f, MathF.Max(1f, bubble.Width - 2f), MathF.Max(1f, bubble.Height - 2f));
            double bodyX = bubble.Left + 13.0;
            double bodyY = bubble.Top + 8.0;

            dc.Save();
            dc.ClipRect(innerClip);
            try
            {
                double roll = ActivityHeatmapMath.Clamp(state.TipRoll, 0.0, 1.0);
                double shift = tokens.TypeSM * 0.3 * (state.TipDirection == 0 ? 1 : state.TipDirection);
                Color primaryBase = tokens.Background;
                Color secondaryBase = ActivityHeatmapMath.MixIn(tokens.Background, 0.68, tokens.Foreground);

                if (roll < 0.999 && _tipOldPrimary is not null && _tipOldSecondary is not null)
                {
                    double exit = ActivityHeatmapMath.Clamp(roll * 2.0, 0.0, 1.0);
                    double exitAlpha = 1.0 - exit;
                    if (exitAlpha > 0.002)
                    {
                        DrawTooltipLines(
                            dc,
                            _tipOldPrimary,
                            _tipOldSecondary,
                            bodyX,
                            bodyY,
                            -shift * exit,
                            lineOne,
                            ArcColor.WithOpacity(primaryBase, exitAlpha),
                            ArcColor.WithOpacity(secondaryBase, exitAlpha));
                    }
                }

                if (roll > 0.002)
                {
                    DrawTooltipLines(
                        dc,
                        _tipPrimary,
                        _tipSecondary,
                        bodyX,
                        bodyY,
                        shift * (1.0 - roll),
                        lineOne,
                        ArcColor.WithOpacity(primaryBase, roll),
                        ArcColor.WithOpacity(secondaryBase, roll));
                }
            }
            finally
            {
                dc.Restore();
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

    private static void DrawTooltipLines(
        DrawingContext dc,
        TextLayout primary,
        TextLayout secondary,
        double bodyX,
        double bodyY,
        double offset,
        double lineOne,
        Color primaryColor,
        Color secondaryColor)
    {
        float py = (float)(bodyY + offset + (lineOne - primary.Height) * 0.5);
        float sy = (float)(bodyY + lineOne + offset);
        primary.Paint(dc, new Point((float)bodyX, py), new Paint(primaryColor));
        secondary.Paint(dc, new Point((float)bodyX, sy), new Paint(secondaryColor));
    }

    private void EnsureGridText(TextEngine engine, in GridPaintState state)
    {
        var tokens = state.Tokens;
        int key = HashCode.Combine(
            state.TextStamp,
            tokens.IsDark,
            tokens.TypeXS,
            tokens.TextMuted,
            state.FirstDayOfWeek,
            state.Culture.Name);

        if (ReferenceEquals(_lastGridEngine, engine) && _lastGridTextKey == key)
        {
            return;
        }

        _lastGridEngine = engine;
        _lastGridTextKey = key;

        float xs = (float)tokens.TypeXS;
        _months.Clear();
        var seen = new Dictionary<int, int>();
        var months = state.Model.Months;
        for (int i = 0; i < months.Count; i++)
        {
            var (month, column, label) = months[i];
            int m12 = month % 12;
            int occurrence = seen.TryGetValue(m12, out int n) ? n : 0;
            seen[m12] = occurrence + 1;
            string monthKey = $"{m12}-{(occurrence == 0 ? 0 : 1)}";
            _months.Add((monthKey, CreateSingleLine(engine, label, xs, FontWeight.Normal, tokens.TextMuted, float.PositiveInfinity), column));
        }

        for (int row = 0; row < 7; row++)
        {
            int weekday = (row + (int)state.FirstDayOfWeek) % 7;
            if (weekday % 2 == 1)
            {
                string abbr = state.Culture.DateTimeFormat.GetAbbreviatedDayName((DayOfWeek)weekday);
                if (abbr.Length > 3) abbr = abbr[..3];
                _weekdays[row] = CreateSingleLine(engine, abbr, xs, FontWeight.Normal, tokens.TextMuted, float.PositiveInfinity);
            }
            else
            {
                _weekdays[row] = null;
            }
        }
    }

    private static TextLayout CreateSingleLine(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        Color color,
        float maxWidth,
        bool tabular = false)
    {
        var style = new TextStyle
        {
            FontFamilies = s_fonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = color,
            Features = tabular ? s_tabularFeatures : null,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        return engine.CreateLayout(text ?? string.Empty, para, maxWidth);
    }
}
