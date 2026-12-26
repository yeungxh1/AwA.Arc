using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Special;

/// <summary>
/// Paints the complete <see cref="WindowRange"/> surface (rolling readouts, monotone area chart,
/// muted/active clip split, selection frame with rounded edge handles and tactile grips, live pulse dot,
/// focus rings, and axis tick labels) with zero per-frame DOM rebuilds.
/// </summary>
internal sealed class WindowRangePainter
{
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly Stroke s_lineStroke = new(WindowRangeTokens.LineThickness, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_ringStroke = new(WindowRangeTokens.RingThickness, StrokeCap.Round, StrokeJoin.Round);

    private readonly Dictionary<string, TextLayout> _tickLayouts = new(StringComparer.Ordinal);
    private readonly PathBuilder _lineBuilder = new();
    private readonly PathBuilder _areaBuilder = new();
    private TextEngine? _cachedTickEngine;
    private VectorPath? _cachedLine;
    private VectorPath? _cachedArea;
    private int _builtShapeVersion = -1;
    private Rect _builtPlotRect;

    public readonly record struct PaintState(
        double[] ShownData,
        double ShownScaleTop,
        int ShapeVersion,
        double ShownStartUnits,
        double ShownEndUnits,
        double PanPress,
        double StartGripScale,
        double EndGripScale,
        WindowRangePart HoverPart,
        WindowRangePart ActivePart,
        WindowRangePart FocusRingPart,
        bool ShowSpan,
        bool IsLive,
        double PulseScale,
        double PulseOpacity,
        bool Disabled,
        float ChartHeight,
        Color? AccentOverride,
        WindowRangeTick[] Ticks,
        Func<double, double> UnitsOfValue,
        WindowRangeReadoutEngine StartReadout,
        WindowRangeReadoutEngine SpanReadout,
        WindowRangeReadoutEngine EndReadout);

    public static float ComputeTotalHeight(float chartHeight, bool hasTicks)
    {
        float h = WindowRangeTokens.ReadoutLineHeight + WindowRangeTokens.RowGap + chartHeight;
        if (hasTicks)
        {
            h += WindowRangeTokens.RowGap + WindowRangeTokens.TickLineHeight;
        }
        return MathF.Ceiling(h);
    }

    public static Rect ComputePlotRect(Rect contentBox, float chartHeight)
    {
        float top = contentBox.Top + WindowRangeTokens.ReadoutLineHeight + WindowRangeTokens.RowGap;
        return new Rect(contentBox.Left, top, MathF.Max(1f, contentBox.Width), chartHeight);
    }

    public void Paint(DrawingSurfacePaintContext ctx, in PaintState state)
    {
        var dc = ctx.DrawingContext;
        var box = ctx.ContentBox;
        if (box.Width <= 1f || box.Height <= 1f)
        {
            return;
        }

        var tokens = ArcThemeManager.PeekTokens();
        Color lineColor = state.AccentOverride ?? tokens.Series1;
        Color frameColor = state.AccentOverride ?? tokens.ControlOn;
        Color gripColor = tokens.ControlThumbOn;
        Color focusColor = tokens.FocusRing;

        if (state.Disabled)
        {
            dc.PushLayer(new LayerOptions(WindowRangeTokens.DisabledOpacity));
        }

        // 1. Row 1: Rolling readouts (Start | Span | End)
        var readoutRow = new Rect(box.Left, box.Top, box.Width, WindowRangeTokens.ReadoutLineHeight);
        state.StartReadout.Paint(dc, ctx.TextEngine, readoutRow, tokens.Foreground);
        if (state.ShowSpan)
        {
            state.SpanReadout.Paint(dc, ctx.TextEngine, readoutRow, tokens.TextMuted);
        }
        state.EndReadout.Paint(dc, ctx.TextEngine, readoutRow, tokens.Foreground);

        // 2. Row 2: Plot (chart, window frame, edge handles, tactile grips, live dot)
        var plotRect = ComputePlotRect(box, state.ChartHeight);
        float edge = WindowRangeTokens.EdgeWidth;
        float chartWidth = MathF.Max(1f, plotRect.Width - 2f * edge);
        float chartLeft = plotRect.Left + edge;
        float chartRight = plotRect.Right - edge;
        float chartTop = plotRect.Top + WindowRangeTokens.ChartTopInset;
        float chartBottom = plotRect.Bottom - WindowRangeTokens.ChartBottomInset;

        EnsureGeometry(state.ShownData, state.ShownScaleTop, state.ShapeVersion, plotRect, chartLeft, chartRight, chartTop, chartBottom);

        float startX = chartLeft + (float)(state.ShownStartUnits / WindowRangeTokens.Units) * chartWidth;
        float endX = MathF.Max(startX, chartLeft + (float)(state.ShownEndUnits / WindowRangeTokens.Units) * chartWidth);

        // Clipped plot interior (rounded 12px corners)
        dc.Save();
        dc.ClipRoundRect(new RoundRect(plotRect, WindowRangeTokens.PlotCornerRadius));

        if (_cachedLine is { } line && _cachedArea is { } area && state.ShownData.Length > 0)
        {
            // Faded full-series chart outside the window (MutedOpacity = 0.32, MutedAreaOpacity = 0.10)
            dc.FillPath(area, ArcSpecialParts.WithAlpha(lineColor, WindowRangeTokens.MutedAreaOpacity * WindowRangeTokens.MutedOpacity));
            dc.StrokePath(line, ArcSpecialParts.WithAlpha(lineColor, WindowRangeTokens.MutedOpacity), s_lineStroke);

            // Full-color chart clipped to the active window [startX, endX]
            if (endX > startX)
            {
                dc.Save();
                dc.ClipRect(new Rect(startX, plotRect.Top, endX - startX, plotRect.Height));
                dc.FillPath(area, ArcSpecialParts.WithAlpha(lineColor, WindowRangeTokens.AreaOpacity));
                dc.StrokePath(line, lineColor, s_lineStroke);
                dc.Restore();
            }
        }

        // Frame bands, press tint, edge handles, and tactile grips
        DrawFrame(dc, plotRect, startX, endX, frameColor, gripColor, state);

        // Live dot on the latest data point
        if (state.IsLive && state.ShownData.Length > 0)
        {
            DrawLiveDot(dc, chartRight, chartTop, chartBottom, lineColor, state);
        }

        dc.Restore();

        // Focus rings drawn outside the plot clip (DrawingSurface.ClipToBounds = false)
        if (state.FocusRingPart != WindowRangePart.None)
        {
            DrawFocusRing(dc, plotRect, startX, endX, focusColor, state.FocusRingPart);
        }

        // 3. Row 3: Axis tick labels
        if (state.Ticks.Length > 0)
        {
            DrawTicks(dc, ctx.TextEngine, plotRect, chartLeft, chartWidth, tokens.TextMuted, state);
        }

        if (state.Disabled)
        {
            dc.PopLayer();
        }
    }

    private void EnsureGeometry(
        double[] shownData,
        double scaleTop,
        int shapeVersion,
        Rect plotRect,
        float chartLeft,
        float chartRight,
        float chartTop,
        float chartBottom)
    {
        if (_builtShapeVersion == shapeVersion && _builtPlotRect == plotRect && _cachedLine is not null)
        {
            return;
        }

        _builtShapeVersion = shapeVersion;
        _builtPlotRect = plotRect;
        (_cachedLine, _cachedArea) = WindowRangeChart.BuildPaths(
            shownData,
            scaleTop,
            chartLeft,
            chartRight,
            chartTop,
            chartBottom,
            _lineBuilder,
            _areaBuilder);
    }

    private static void DrawFrame(
        DrawingContext dc,
        Rect plotRect,
        float startX,
        float endX,
        Color frameColor,
        Color gripColor,
        in PaintState state)
    {
        float band = WindowRangeTokens.BandThickness;
        float edge = WindowRangeTokens.EdgeWidth;
        float r = WindowRangeTokens.EdgeRadius;

        if (endX > startX)
        {
            float spanW = endX - startX;
            dc.FillRect(new Rect(startX, plotRect.Top, spanW, band), frameColor);
            dc.FillRect(new Rect(startX, plotRect.Bottom - band, spanW, band), frameColor);

            float tint = WindowRangeTokens.TintOpacity * (float)Math.Clamp(state.PanPress, 0.0, 1.5);
            if (tint > 0.001f)
            {
                float innerH = MathF.Max(0f, plotRect.Height - 2f * band);
                dc.FillRect(new Rect(startX, plotRect.Top + band, spanW, innerH), ArcSpecialParts.WithAlpha(frameColor, Math.Min(1f, tint)));
            }
        }

        var startRect = new Rect(startX - edge, plotRect.Top, edge, plotRect.Height);
        var endRect = new Rect(endX, plotRect.Top, edge, plotRect.Height);
        dc.FillRoundRect(new RoundRect(startRect, r, 0f, 0f, r), frameColor);
        dc.FillRoundRect(new RoundRect(endRect, 0f, r, r, 0f), frameColor);

        DrawGrip(dc, startRect, gripColor, state.StartGripScale,
            highlighted: state.HoverPart == WindowRangePart.Start || state.ActivePart == WindowRangePart.Start);
        DrawGrip(dc, endRect, gripColor, state.EndGripScale,
            highlighted: state.HoverPart == WindowRangePart.End || state.ActivePart == WindowRangePart.End);
    }

    private static void DrawGrip(DrawingContext dc, Rect edgeRect, Color gripColor, double scale, bool highlighted)
    {
        float w = WindowRangeTokens.GripWidth;
        float h = WindowRangeTokens.GripHeight * (float)scale;
        var rect = new Rect(edgeRect.Center.X - w * 0.5f, edgeRect.Center.Y - h * 0.5f, w, h);
        float alpha = highlighted ? 1f : WindowRangeTokens.GripOpacity;
        dc.FillRoundRect(new RoundRect(rect, w * 0.5f), ArcSpecialParts.WithAlpha(gripColor, gripColor.A * alpha));
    }

    private static void DrawLiveDot(
        DrawingContext dc,
        float dotX,
        float chartTop,
        float chartBottom,
        Color lineColor,
        in PaintState state)
    {
        float dotY = (float)WindowRangeChart.YOf(state.ShownData[^1], state.ShownScaleTop, chartTop, chartBottom);
        float radius = WindowRangeTokens.DotDiameter * 0.5f;

        if (state.PulseOpacity > 0.001)
        {
            float pulseR = radius * (float)state.PulseScale;
            ArcSpecialParts.DrawCircle(dc, dotX, dotY, pulseR, ArcSpecialParts.WithAlpha(lineColor, (float)state.PulseOpacity));
        }

        ArcSpecialParts.DrawCircle(dc, dotX, dotY, radius, lineColor);
    }

    private static void DrawFocusRing(
        DrawingContext dc,
        Rect plotRect,
        float startX,
        float endX,
        Color focusColor,
        WindowRangePart part)
    {
        float edge = WindowRangeTokens.EdgeWidth;
        float r = WindowRangeTokens.EdgeRadius;
        float o = WindowRangeTokens.RingOffset;

        switch (part)
        {
            case WindowRangePart.Start:
            {
                var startRect = new Rect(startX - edge, plotRect.Top, edge, plotRect.Height).Inflate(o);
                dc.StrokeRoundRect(new RoundRect(startRect, r + o, 0f, 0f, r + o), focusColor, s_ringStroke);
                break;
            }
            case WindowRangePart.End:
            {
                var endRect = new Rect(endX, plotRect.Top, edge, plotRect.Height).Inflate(o);
                dc.StrokeRoundRect(new RoundRect(endRect, 0f, r + o, r + o, 0f), focusColor, s_ringStroke);
                break;
            }
            case WindowRangePart.Window:
            {
                var frameRect = new Rect(startX - edge, plotRect.Top, (endX - startX) + 2f * edge, plotRect.Height).Inflate(o);
                dc.StrokeRoundRect(new RoundRect(frameRect, r + o), focusColor, s_ringStroke);
                break;
            }
        }
    }

    private void DrawTicks(
        DrawingContext dc,
        TextEngine engine,
        Rect plotRect,
        float chartLeft,
        float chartWidth,
        Color color,
        in PaintState state)
    {
        if (!ReferenceEquals(_cachedTickEngine, engine))
        {
            _cachedTickEngine = engine;
            _tickLayouts.Clear();
        }

        float axisTop = plotRect.Bottom + WindowRangeTokens.RowGap;
        float axisHeight = WindowRangeTokens.TickLineHeight;
        var paint = new Paint(color);

        for (int i = 0; i < state.Ticks.Length; i++)
        {
            var tick = state.Ticks[i];
            if (string.IsNullOrEmpty(tick.Label))
            {
                continue;
            }

            var layout = GetTickLayout(engine, tick.Label);
            double units = state.UnitsOfValue(tick.Value);
            float x = chartLeft + (float)(units / WindowRangeTokens.Units) * chartWidth - layout.Width * 0.5f;
            float y = axisTop + (axisHeight - layout.Height) * 0.5f;
            layout.Paint(dc, new Point(x, y), paint);
        }
    }

    private TextLayout GetTickLayout(TextEngine engine, string label)
    {
        if (_tickLayouts.TryGetValue(label, out var layout))
        {
            return layout;
        }

        if (_tickLayouts.Count > 128)
        {
            _tickLayouts.Clear();
        }

        var style = new TextStyle
        {
            FontFamilies = s_bodyFonts,
            FontSize = WindowRangeTokens.TickFontSize,
            FontWeight = FontWeight.Normal,
            LetterSpacing = -0.01f * WindowRangeTokens.TickFontSize,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
        };
        layout = engine.CreateLayout(label, para, float.PositiveInfinity);
        _tickLayouts[label] = layout;
        return layout;
    }
}
