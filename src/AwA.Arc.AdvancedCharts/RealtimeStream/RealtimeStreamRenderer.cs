using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using System.Runtime.InteropServices;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using Path = AwAUI.Graphics.VectorPath;

namespace AwA.Arc.AdvancedCharts;

internal sealed class RealtimeStreamTooltipRow
{
    public string? LeftText { get; init; }
    public float LeftSize { get; init; }
    public FontWeight LeftWeight { get; init; } = FontWeight.Normal;
    public Color LeftColor { get; init; }

    public string? RightText { get; init; }
    public float RightSize { get; init; }
    public FontWeight RightWeight { get; init; } = FontWeight.Medium;
    public Color RightColor { get; init; }
    public bool RightTabular { get; init; } = true;

    public Color? SwatchColor { get; init; }
    public bool SwatchRound { get; init; } = true;
    public double MarginTop { get; init; }
    public double MinHeight { get; init; }
}

internal readonly struct ExtraSeriesRenderData
{
    public ExtraSeriesRenderData(
        string key,
        string label,
        Color color,
        RealtimeStreamBuffer buffer,
        bool dashed)
    {
        Key = key;
        Label = label;
        Color = color;
        Buffer = buffer;
        Dashed = dashed;
    }

    public string Key { get; }
    public string Label { get; }
    public Color Color { get; }
    public RealtimeStreamBuffer Buffer { get; }
    public bool Dashed { get; }
}

/// <summary>
/// Zero-DOM-rebuild vector &amp; typography renderer for <see cref="RealtimeStream"/> on AwAUI's
/// <see cref="DrawingSurface"/>. Ports TKCode.Arc's <c>RealtimeStreamPlot</c> geometry caching,
/// sub-pixel right-edge clipping, min-max decimation, nice Y-ticks, clock-aligned scrolling X-ticks,
/// anomaly diamonds + non-overlapping pill chips, and <c>ChartsBTooltip</c> floating readout 1:1,
/// enriched with Fritsch-Carlson monotone splines, vertical area gradient, pulsing head halo,
/// optional threshold band/line, and smooth odometer header digits.
/// </summary>
internal sealed class RealtimeStreamRenderer
{
    public const float TopInset = 8f;
    public const float RightInset = 8f;
    public const float NarrowWidth = 420f;
    public const float DotRadius = 3.5f;

    private const double TooltipPadX = 12.0;
    private const double TooltipPadY = 10.0;
    private const double TooltipMinWidth = 120.0;
    private const double TooltipMaxWidth = 248.0;
    private const double TooltipRadius = 14.0;
    private const double TooltipRowGap = 2.0;
    private const double TooltipColumnGap = 12.0;
    private const double TooltipSwatchSize = 10.0;
    private const double TooltipSwatchIndent = 18.0;

    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly string[] s_displayFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private static readonly Stroke s_gridStroke = new(1f);
    private static readonly Stroke s_axisStroke = new(1f);
    private static readonly Stroke s_ringStroke = new(2f);
    private static readonly Stroke s_cursorStroke = new(1f);
    private static readonly Stroke s_focusStroke = new(2f);
    private static readonly Stroke s_chipStroke = new(1f);
    private static readonly Stroke s_tooltipBorderStroke = new(1f);
    private static readonly Stroke s_thresholdStroke = new(1.25f, StrokeCap.Round, StrokeJoin.Round, 4f, [5f, 4f]);
    private static readonly Stroke s_extraSolidStroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_extraDashedStroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round, 4f, [5f, 4f]);

    private static readonly BoxShadow s_floatingShadowLight1 = new(0f, 10f, 24f, -4f, new Color(0f, 0f, 0f, 0.10f));
    private static readonly BoxShadow s_floatingShadowLight2 = new(0f, 3f, 8f, -2f, new Color(0f, 0f, 0f, 0.06f));
    private static readonly BoxShadow s_floatingShadowDark = new(0f, 12f, 28f, -4f, new Color(0f, 0f, 0f, 0.45f));

    private Dictionary<(string Text, float Size, FontWeight Weight, bool Tabular, bool Display, float MaxW), TextLayout>? _textCache;
    private Dictionary<(string Text, float Size, FontWeight Weight, bool Tabular, bool Display, float MaxW), TextLayout>? _prevTextCache;
    private Dictionary<(long Ticks, long OffsetTicks), string>? _timeLabelCache;
    private int _timeLabelCacheStamp = -1;
    private readonly List<(double Value, string Text, float Width, float Height)> _valueTicks = new();

    // Scratch arrays reused across geometry builds to avoid per-build allocations (lazy to keep ctor tiny on parent rebuild)
    private float[] _splineX = [];
    private float[] _splineY = [];
    private float[] _splineM = [];
    private PathBuilder? _linePb;
    private PathBuilder? _areaPb;
    private readonly List<Point> _polyScratch = new();
    private readonly List<LineSegment> _lineScratch = new();

    private TextEngine? _lastTextEngine;

    // Cached reading-fixed geometry (scrolling frames only translate dx — ZERO geometry rebuilds!)
    private Path? _linePath;
    private Path? _areaPath;
    private long _geometryBase;
    private double _geometryScale;
    private bool _geometryDirty = true;
    private Size _geometrySize;
    private bool _geometrySmooth;
    private float _geometryLineThickness = -1f;
    private Stroke _lineStroke = new(2f, StrokeCap.Round, StrokeJoin.Bevel);

    // Cached gradient brush for area fill
    private LinearGradientBrush? _areaBrush;
    private Color _areaBrushColor;
    private float _areaBrushTop = -1f;
    private float _areaBrushBottom = -1f;
    private bool _areaBrushDark;

    // Cached diamond marker path
    private Path? _diamondPath;
    private float _diamondRadius = -1f;

    // Cached axis ticks & gutter state
    private bool _valueTicksDirty = true;
    private double _ticksLow;
    private double _ticksHigh;
    private bool _ticksNarrow;
    private int _ticksTextStamp = -1;
    private double _gutter;
    private double _timeStepSeconds = 5.0;
    private double _timeStepWidth = -1.0;

    public int GeometryBuilds { get; private set; }
    public double TimeStepSeconds => _timeStepSeconds;
    public double Gutter => _gutter;

    public void MarkGeometryDirty() => _geometryDirty = true;

    public void MarkAxisTargetChanged()
    {
        _valueTicksDirty = true;
        _geometryDirty = true;
    }

    public void MarkScaleChanged()
    {
        _timeStepWidth = -1.0;
        _geometryDirty = true;
    }

    public void ResetText()
    {
        _textCache?.Clear();
        _prevTextCache?.Clear();
        _timeLabelCache?.Clear();
        _valueTicks.Clear();
        _valueTicksDirty = true;
        _timeStepWidth = -1.0;
        _gutter = 0.0;
        _geometryDirty = true;
    }

    public void NotifyWidthChanged(double oldWidth, double newWidth)
    {
        _timeStepWidth = -1.0;
        if (Math.Abs(oldWidth - newWidth) > 0.5)
        {
            _gutter = 0.0;
            _valueTicksDirty = true;
        }
        _geometryDirty = true;
    }

    public Rect ComputePlotRect(Rect box, double plotHeight, double gutterToken, double narrowGutterToken)
    {
        bool narrow = box.Width > 0 && box.Width < NarrowWidth;
        double left = Math.Max(_gutter, narrow ? narrowGutterToken : gutterToken);
        float w = MathF.Max(1f, (float)(box.Width - left - RightInset));
        float h = MathF.Max(1f, (float)(plotHeight - TopInset));
        return new Rect((float)(box.Left + left), box.Top + TopInset, w, h);
    }

    public readonly struct PlotPaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required RealtimeStreamBuffer Buffer { get; init; }
        public required IReadOnlyList<RealtimeStreamMarker> Markers { get; init; }
        public required IReadOnlyList<ExtraSeriesRenderData> ExtraSeries { get; init; }
        public required Func<double, string> FormatValue { get; init; }
        public required Func<long, string> FormatTime { get; init; }
        public required long HeadTicks { get; init; }
        public required long WindowTicks { get; init; }
        public required long OffsetTicks { get; init; }
        public required double AxisLow { get; init; }
        public required double AxisHigh { get; init; }
        public required double TargetLow { get; init; }
        public required double TargetHigh { get; init; }
        public required double LeadingValue { get; init; }
        public required int CursorIndex { get; init; }
        public required bool IsHeld { get; init; }
        public required bool FullMotion { get; init; }
        public required double PulsePhase { get; init; }
        public required bool SmoothCurve { get; init; }
        public required double PlotHeight { get; init; }
        public required double GutterToken { get; init; }
        public required double NarrowGutterToken { get; init; }
        public required double TimeLabelGap { get; init; }
        public required double LineThickness { get; init; }
        public required double MarkerRadius { get; init; }
        public required string EmptyLabel { get; init; }
        public required Color LineColor { get; init; }
        public required double? Threshold { get; init; }
        public required string? ThresholdLabel { get; init; }
        public required double? ThresholdBandMin { get; init; }
        public required double? ThresholdBandMax { get; init; }
        public required bool KeyboardFocusVisible { get; init; }
        public required int TextStamp { get; init; }
        public required IReadOnlyList<RealtimeStreamTooltipRow> TooltipRows { get; init; }
        public required Point TooltipOrigin { get; init; }
        public required Size TooltipSize { get; init; }
        public required double TooltipPresence { get; init; }
    }

    public Size MeasureTooltip(TextEngine? textEngine, IReadOnlyList<RealtimeStreamTooltipRow> rows)
    {
        if (rows.Count == 0)
        {
            return default;
        }
        EnsureTextEngine(textEngine);

        double inner = TooltipMaxWidth - TooltipPadX * 2.0;
        double width = 0.0;
        double height = 0.0;

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            double lead = row.SwatchColor.HasValue ? TooltipSwatchIndent : 0.0;
            double rightW = 0.0;
            double rightH = 0.0;
            if (!string.IsNullOrEmpty(row.RightText))
            {
                if (textEngine is not null)
                {
                    var rl = GetLayout(textEngine, row.RightText, row.RightSize, row.RightWeight, row.RightTabular, false, float.PositiveInfinity);
                    rightW = rl.Width;
                    rightH = rl.Height;
                }
                else
                {
                    rightW = EstimateWidth(row.RightText, row.RightSize);
                    rightH = row.RightSize * 1.35;
                }
            }

            double leftAvail = Math.Max(12.0, inner - lead - (rightW > 0 ? rightW + TooltipColumnGap : 0.0));
            double leftW = 0.0;
            double leftH = 0.0;
            if (!string.IsNullOrEmpty(row.LeftText))
            {
                if (textEngine is not null)
                {
                    var ll = GetLayout(textEngine, row.LeftText, row.LeftSize, row.LeftWeight, false, false, (float)leftAvail);
                    leftW = ll.Width;
                    leftH = ll.Height;
                }
                else
                {
                    leftW = Math.Min(leftAvail, EstimateWidth(row.LeftText, row.LeftSize));
                    leftH = row.LeftSize * 1.35;
                }
            }

            double rowW = lead + leftW + (rightW > 0 ? TooltipColumnGap + rightW : 0.0);
            double rowH = Math.Max(row.MinHeight, Math.Max(leftH, rightH));
            width = Math.Max(width, rowW);
            height += (i > 0 ? TooltipRowGap : 0.0) + row.MarginTop + rowH;
        }

        return new Size(
            (float)Math.Clamp(width + TooltipPadX * 2.0, TooltipMinWidth, TooltipMaxWidth),
            (float)(height + TooltipPadY * 2.0));
    }

    public void PaintPlot(DrawingContext dc, TextEngine? textEngine, Rect box, in PlotPaintState state)
    {
        if (box.Width <= 1f || box.Height <= 1f)
        {
            return;
        }
        EnsureTextEngine(textEngine);

        var tokens = state.Tokens;
        var rect = ComputePlotRect(box, state.PlotHeight, state.GutterToken, state.NarrowGutterToken);
        float baseline = MathF.Round(rect.Bottom) + 0.5f;

        if (state.Buffer.Count == 0)
        {
            dc.DrawLine(new Point(rect.Left, baseline), new Point(rect.Right, baseline), tokens.Border, s_axisStroke);
            if (textEngine is not null && !string.IsNullOrEmpty(state.EmptyLabel))
            {
                var emptyLayout = GetLayout(textEngine, state.EmptyLabel, (float)tokens.TypeSM, FontWeight.Normal, false, false, rect.Width);
                float ex = rect.Left + (rect.Width - emptyLayout.Width) * 0.5f;
                float ey = rect.Top + (rect.Height - emptyLayout.Height) * 0.5f;
                emptyLayout.Paint(dc, new Point(ex, ey), new Paint(tokens.TextMuted));
            }
            if (state.KeyboardFocusVisible)
            {
                DrawFocusRing(dc, box, tokens);
            }
            return;
        }

        if (_valueTicksDirty || _valueTicks.Count == 0)
        {
            RebuildValueTicks(textEngine, box.Width, in state);
            rect = ComputePlotRect(box, state.PlotHeight, state.GutterToken, state.NarrowGutterToken);
            baseline = MathF.Round(rect.Bottom) + 0.5f;
        }

        // 1. Optional threshold reference band
        if (state.ThresholdBandMin is { } bandMin && state.ThresholdBandMax is { } bandMax && bandMax > bandMin)
        {
            float yTop = (float)YOf(bandMax, rect, state.AxisLow, state.AxisHigh);
            float yBot = (float)YOf(bandMin, rect, state.AxisLow, state.AxisHigh);
            float clampedTop = MathF.Max(rect.Top, MathF.Min(yTop, yBot));
            float clampedBot = MathF.Min(rect.Bottom, MathF.Max(yTop, yBot));
            if (clampedBot > clampedTop + 0.5f)
            {
                var bandColor = AdvChartParts.WithAlpha(tokens.Success, tokens.IsDark ? 0.10f : 0.08f);
                dc.FillRect(new Rect(rect.Left, clampedTop, rect.Width, clampedBot - clampedTop), bandColor);
            }
        }

        // 2. Horizontal gridlines & right-aligned value labels in left gutter
        float xs = (float)tokens.TypeXS;
        _lineScratch.Clear();
        bool gridVisible = float.IsFinite(rect.Left) && float.IsFinite(rect.Right) && !tokens.BorderSubtle.IsTransparent;
        for (int i = 0; i < _valueTicks.Count; i++)
        {
            var tick = _valueTicks[i];
            float y = (float)YOf(tick.Value, rect, state.AxisLow, state.AxisHigh);
            if (y < rect.Top - 1f || y > rect.Bottom + 1f)
            {
                continue;
            }
            float snapped = MathF.Round(y) + 0.5f;
            if (gridVisible && float.IsFinite(snapped))
            {
                _lineScratch.Add(new LineSegment(new Point(rect.Left, snapped), new Point(rect.Right, snapped)));
            }
            if (textEngine is not null)
            {
                var layout = GetLayout(textEngine, tick.Text, xs, FontWeight.Normal, tabular: true, display: false, float.PositiveInfinity);
                layout.PaintDirect(dc, new Point(rect.Left - 8f - layout.Width, y - layout.Height * 0.5f), new Paint(tokens.TextMuted));
            }
        }
        if (_lineScratch.Count > 0)
        {
            dc.DrawLines(CollectionsMarshal.AsSpan(_lineScratch), tokens.BorderSubtle, s_gridStroke);
        }

        // 3. Baseline & clock-aligned scrolling time labels
        dc.DrawLine(new Point(rect.Left, baseline), new Point(rect.Right, baseline), tokens.Border, s_axisStroke);
        DrawTimeLabels(dc, textEngine, box, rect, baseline, in state);

        // 4. Optional threshold reference line + compact label pill
        if (state.Threshold is { } thresholdVal)
        {
            float ty = (float)YOf(thresholdVal, rect, state.AxisLow, state.AxisHigh);
            if (ty >= rect.Top - 2f && ty <= rect.Bottom + 2f)
            {
                float snappedTy = MathF.Round(ty) + 0.5f;
                var threshLineColor = AdvChartParts.WithAlpha(tokens.Danger, tokens.IsDark ? 0.72f : 0.58f);
                dc.DrawLine(new Point(rect.Left, snappedTy), new Point(rect.Right, snappedTy), threshLineColor, s_thresholdStroke);

                if (textEngine is not null && !string.IsNullOrEmpty(state.ThresholdLabel))
                {
                    var tl = GetLayout(textEngine, state.ThresholdLabel, MathF.Max(10f, xs - 1f), FontWeight.Medium, tabular: true, display: false, 140f);
                    float pillW = tl.Width + 10f;
                    float pillH = tl.Height + 3f;
                    float pillX = MathF.Max(rect.Left + 4f, rect.Right - pillW - 4f);
                    bool preferBelow = state.LeadingValue >= thresholdVal && snappedTy + pillH + 5f <= rect.Bottom;
                    float pillY = preferBelow ? snappedTy + 4f : snappedTy - pillH - 4f;
                    if (pillY < rect.Top) pillY = snappedTy + 4f;
                    var pillRect = new Rect(pillX, pillY, pillW, pillH);
                    var pillRr = new RoundRect(pillRect, pillH * 0.5f);
                    dc.FillRoundRect(pillRr, tokens.SurfaceRaised);
                    dc.FillRoundRect(pillRr, AdvChartParts.WithAlpha(tokens.Danger, tokens.IsDark ? 0.18f : 0.10f));
                    dc.StrokeRoundRect(new RoundRect(pillRect.Inflate(-0.5f), pillH * 0.5f), AdvChartParts.WithAlpha(tokens.Danger, 0.35f), s_chipStroke);
                    tl.Paint(dc, new Point(pillX + 5f, pillY + 1.5f), new Paint(tokens.Danger));
                }
            }
        }

        // 5. Primary & secondary scrolling paths inside plot clip
        EnsureGeometry(rect, box.Size, in state);
        EnsureAreaBrush(rect, state.LineColor, tokens.IsDark);

        float dx = (float)(rect.Right - (state.HeadTicks - _geometryBase) * _geometryScale);
        dc.Save();
        dc.ClipRect(new Rect(rect.Left, rect.Top - 2f, rect.Width, rect.Height + 4f));

        // Optional extra comparison series (drawn behind primary series)
        if (state.ExtraSeries.Count > 0)
        {
            PaintExtraSeries(dc, rect, in state);
        }

        if (_areaPath is not null && _linePath is not null)
        {
            dc.Save();
            dc.Transform(Matrix3x2.CreateTranslation(dx, 0f));
            dc.FillPath(_areaPath, _areaBrush is not null ? new Paint(_areaBrush) : new Paint(AdvChartParts.WithAlpha(state.LineColor, 0.12f)));
            dc.StrokePath(_linePath, state.LineColor, _lineStroke);
            dc.Restore();
        }
        dc.Restore();

        // 6. Anomaly diamond markers & non-overlapping pill chips (newest first)
        DrawMarkers(dc, textEngine, rect, in state);

        // 7. Hover/keyboard crosshair OR live pulsing head dot
        bool breached = state.Threshold is { } thr && state.LeadingValue >= thr;
        var headColor = breached ? tokens.Danger : state.LineColor;
        var ringColor = tokens.Surface;

        if (state.CursorIndex >= 0 && state.CursorIndex < state.Buffer.Count)
        {
            long cursorTicks = state.Buffer.TicksAt(state.CursorIndex);
            double cursorVal = state.Buffer.ValueAt(state.CursorIndex);
            float cx = (float)XOf(cursorTicks, rect, state.HeadTicks, state.WindowTicks);
            float cy = (float)YOf(cursorVal, rect, state.AxisLow, state.AxisHigh);

            var cursorColor = AdvChartParts.WithAlpha(tokens.Foreground, 0.35f);
            dc.DrawLine(new Point(cx, rect.Top), new Point(cx, rect.Bottom), cursorColor, s_cursorStroke);

            // Secondary series dots at cursor timestamp
            for (int s = 0; s < state.ExtraSeries.Count; s++)
            {
                var extra = state.ExtraSeries[s];
                if (TrySampleBufferAt(extra.Buffer, cursorTicks, out double ev))
                {
                    float ey = (float)YOf(ev, rect, state.AxisLow, state.AxisHigh);
                    dc.FillCircle(new Point(cx, ey), DotRadius + 2f, ringColor);
                    dc.FillCircle(new Point(cx, ey), DotRadius + 0.5f, extra.Color);
                }
            }

            bool isAnomaly = state.Buffer.TagAt(state.CursorIndex) is not null;
            bool isCursorBreach = state.Threshold is { } cThr && cursorVal >= cThr;
            var dotFill = isAnomaly || isCursorBreach ? tokens.Danger : state.LineColor;
            dc.FillCircle(new Point(cx, cy), DotRadius + 2.5f, ringColor);
            dc.FillCircle(new Point(cx, cy), DotRadius + 1f, dotFill);
        }
        else
        {
            float leadY = (float)YOf(state.LeadingValue, rect, state.AxisLow, state.AxisHigh);
            var leadPt = new Point(rect.Right, leadY);

            // Soft expanding radar halo while live in Full motion
            if (!state.IsHeld && state.FullMotion)
            {
                double p = state.PulsePhase - Math.Floor(state.PulsePhase);
                float haloR = DotRadius + 2f + (float)(8.5 * p);
                float haloA = (float)(0.38 * (1.0 - p) * (1.0 - p));
                if (haloA > 0.01f)
                {
                    dc.FillCircle(leadPt, haloR, AdvChartParts.WithAlpha(headColor, haloA));
                }
            }
            // Subtle steady beacon glow
            dc.FillCircle(leadPt, DotRadius + 3.5f, AdvChartParts.WithAlpha(headColor, state.IsHeld ? 0.12f : 0.20f));
            dc.FillCircle(leadPt, DotRadius + 1.8f, ringColor);
            dc.FillCircle(leadPt, DotRadius, headColor);
        }

        // 8. Keyboard focus ring
        if (state.KeyboardFocusVisible)
        {
            DrawFocusRing(dc, box, tokens);
        }

        // 9. Floating tooltip (gliding spring + fade/scale presence)
        if (state.TooltipPresence > 0.001 && state.TooltipRows.Count > 0 && textEngine is not null)
        {
            PaintTooltip(dc, textEngine, tokens, state.TooltipOrigin, state.TooltipSize, state.TooltipPresence, state.TooltipRows);
        }
    }

    public void PaintHeaderValue(
        DrawingContext dc,
        TextEngine? textEngine,
        Rect box,
        ArcDesignTokens tokens,
        bool isEmpty,
        bool useCustomText,
        string displayText,
        string trimmedUnit,
        IReadOnlyList<DigitReelSlot> reels,
        bool alertTint)
    {
        if (textEngine is null || box.Width <= 1f || box.Height <= 1f)
        {
            return;
        }
        EnsureTextEngine(textEngine);

        float valSize = (float)tokens.TypeXL + 2f;
        float unitSize = (float)tokens.TypeSM;
        var valColor = alertTint && !isEmpty ? tokens.Danger : tokens.Foreground;

        if (isEmpty || useCustomText || reels.Count == 0)
        {
            string txt = isEmpty ? "–" : displayText;
            var layout = GetLayout(textEngine, txt, valSize, FontWeight.Medium, tabular: true, display: true, box.Width);
            float y = box.Top + MathF.Max(0f, (box.Height - layout.Height) * 0.5f);
            layout.Paint(dc, new Point(box.Left, y), new Paint(valColor));
            return;
        }

        // Draw crisp rolling-digit odometer reels with zero DOM rebuilds
        var sampleDigit = GetLayout(textEngine, "0", valSize, FontWeight.Medium, tabular: true, display: true, float.PositiveInfinity);
        float digitH = MathF.Max(valSize * 1.15f, sampleDigit.Height);
        float digitW = sampleDigit.Width;
        float baseY = box.Top + MathF.Max(0f, (box.Height - digitH) * 0.5f);
        float x = box.Left;

        dc.Save();
        dc.ClipRect(new Rect(box.Left - 1f, baseY - 1f, box.Width + 2f, digitH + 2f));
        for (int i = 0; i < reels.Count; i++)
        {
            var slot = reels[i];
            if (slot.IsDigit)
            {
                double pos = slot.Spring.Value;
                int floorD = (int)Math.Floor(pos);
                double frac = pos - floorD;

                int d0 = ((floorD % 10) + 10) % 10;
                int d1 = ((floorD + 1) % 10 + 10) % 10;

                float y0 = baseY - (float)(frac * digitH);
                var l0 = GetLayout(textEngine, DigitString(d0), valSize, FontWeight.Medium, tabular: true, display: true, float.PositiveInfinity);
                l0.Paint(dc, new Point(x + (digitW - l0.Width) * 0.5f, y0 + (digitH - l0.Height) * 0.5f), new Paint(valColor));

                if (frac > 0.002)
                {
                    float y1 = y0 + digitH;
                    var l1 = GetLayout(textEngine, DigitString(d1), valSize, FontWeight.Medium, tabular: true, display: true, float.PositiveInfinity);
                    l1.Paint(dc, new Point(x + (digitW - l1.Width) * 0.5f, y1 + (digitH - l1.Height) * 0.5f), new Paint(valColor));
                }
                x += digitW;
            }
            else
            {
                var lit = GetLayout(textEngine, slot.Literal, valSize, FontWeight.Medium, tabular: true, display: true, float.PositiveInfinity);
                lit.Paint(dc, new Point(x, baseY + (digitH - lit.Height) * 0.5f), new Paint(valColor));
                x += lit.Width;
            }
        }
        dc.Restore();

        if (!string.IsNullOrEmpty(trimmedUnit))
        {
            var unitLayout = GetLayout(textEngine, trimmedUnit, unitSize, FontWeight.Normal, tabular: false, display: false, MathF.Max(20f, box.Right - x - 4f));
            float unitY = baseY + digitH - unitLayout.Height - 3f;
            unitLayout.Paint(dc, new Point(x + 5f, unitY), new Paint(tokens.TextSecondary));
        }
    }

    public void PaintStatusFace(
        DrawingContext dc,
        TextEngine? textEngine,
        Rect box,
        ArcDesignTokens tokens,
        bool isHeld,
        bool isExplicitPaused,
        bool fullMotion,
        double pulsePhase,
        string liveLabel,
        string pausedLabel)
    {
        if (box.Width <= 1f || box.Height <= 1f)
        {
            return;
        }
        EnsureTextEngine(textEngine);

        string label = isHeld ? pausedLabel : liveLabel;
        float fontSize = (float)tokens.TypeXS;
        float cy = box.Top + box.Height * 0.5f;

        TextLayout? textLayout = textEngine is not null
            ? GetLayout(textEngine, label, fontSize, FontWeight.Medium, tabular: false, display: false, box.Width)
            : null;
        float iconW = isHeld ? 12f : 10f;
        float gap = 6f;
        float totalW = iconW + gap + (textLayout?.Width ?? (float)EstimateWidth(label, fontSize));
        float startX = box.Left + MathF.Max(0f, (box.Width - totalW) * 0.5f);

        if (isHeld)
        {
            var iconColor = isExplicitPaused ? tokens.TextSecondary : tokens.Warning;
            float barW = 2.6f;
            float barH = 9.5f;
            float top = cy - barH * 0.5f;
            dc.FillRoundRect(new RoundRect(new Rect(startX + 1.5f, top, barW, barH), 1.2f), iconColor);
            dc.FillRoundRect(new RoundRect(new Rect(startX + 6.5f, top, barW, barH), 1.2f), iconColor);
        }
        else
        {
            var dotCenter = new Point(startX + 4.5f, cy);
            if (fullMotion)
            {
                double p = pulsePhase - Math.Floor(pulsePhase);
                float ringR = 4f + (float)(4.0 * p);
                float ringA = (float)(0.40 * (1.0 - p) * (1.0 - p));
                if (ringA > 0.01f)
                {
                    dc.FillCircle(dotCenter, ringR, AdvChartParts.WithAlpha(tokens.Success, ringA));
                }
            }
            dc.FillCircle(dotCenter, 4f, tokens.Success);
        }

        if (textLayout is not null)
        {
            textLayout.PaintDirect(dc, new Point(startX + iconW + gap, cy - textLayout.Height * 0.5f), new Paint(tokens.Foreground));
        }
    }

    public void PaintStatsStrip(
        DrawingContext dc,
        TextEngine? textEngine,
        Rect box,
        ArcDesignTokens tokens,
        bool isEmpty,
        bool isHeld,
        string currentText,
        string avgText,
        string peakText,
        string hintText)
    {
        if (textEngine is null || box.Width <= 1f || box.Height <= 1f)
        {
            return;
        }
        EnsureTextEngine(textEngine);

        float xs = (float)tokens.TypeXS;
        float cy = box.Top + box.Height * 0.5f;
        float x = box.Left;

        x = DrawStatPair(dc, textEngine, x, cy, "Current", isEmpty ? "–" : currentText, xs, tokens.TextMuted, tokens.Foreground, FontWeight.SemiBold);
        x += 18f;
        x = DrawStatPair(dc, textEngine, x, cy, "Average", isEmpty ? "–" : avgText, xs, tokens.TextMuted, tokens.TextSecondary, FontWeight.Medium);
        x += 18f;
        x = DrawStatPair(dc, textEngine, x, cy, "Peak", isEmpty ? "–" : peakText, xs, tokens.TextMuted, tokens.TextSecondary, FontWeight.Medium);

        float availRight = box.Right - x - 12f;
        if (availRight > 80f && !string.IsNullOrEmpty(hintText))
        {
            var hint = GetLayout(textEngine, hintText, MathF.Max(10.5f, xs - 1f), FontWeight.Normal, tabular: false, display: false, availRight);
            hint.PaintDirect(dc, new Point(box.Right - hint.Width, cy - hint.Height * 0.5f), new Paint(isHeld ? tokens.TextSecondary : tokens.TextMuted));
        }
    }

    private float DrawStatPair(
        DrawingContext dc,
        TextEngine textEngine,
        float x,
        float cy,
        string label,
        string value,
        float size,
        Color labelColor,
        Color valueColor,
        FontWeight valueWeight)
    {
        var lbl = GetLayout(textEngine, label, size, FontWeight.Normal, tabular: false, display: false, float.PositiveInfinity);
        lbl.PaintDirect(dc, new Point(x, cy - lbl.Height * 0.5f), new Paint(labelColor));
        x += lbl.Width + 6f;

        var val = GetLayout(textEngine, value, size, valueWeight, tabular: true, display: false, float.PositiveInfinity);
        val.PaintDirect(dc, new Point(x, cy - val.Height * 0.5f), new Paint(valueColor));
        return x + val.Width;
    }

    private void RebuildValueTicks(TextEngine? textEngine, double surfaceWidth, in PlotPaintState state)
    {
        _valueTicksDirty = false;
        if (state.Buffer.Count == 0)
        {
            _valueTicks.Clear();
            return;
        }

        double low = state.TargetLow;
        double high = state.TargetHigh;
        bool narrow = surfaceWidth > 0 && surfaceWidth < NarrowWidth;
        if (_valueTicks.Count > 0 && _ticksLow == low && _ticksHigh == high
            && _ticksNarrow == narrow && _ticksTextStamp == state.TextStamp)
        {
            return;
        }

        _valueTicks.Clear();
        _ticksLow = low;
        _ticksHigh = high;
        _ticksNarrow = narrow;
        _ticksTextStamp = state.TextStamp;

        double step = RealtimeStreamMath.NiceStep(high - low, narrow ? 3 : 4);
        double widest = 0.0;
        double first = Math.Ceiling(low / step - 1e-9);
        float xs = (float)state.Tokens.TypeXS;

        for (int i = 0; i < 12; i++)
        {
            double value = (first + i) * step;
            if (value > high + step * 1e-6)
            {
                break;
            }
            double rounded = Math.Round(value * 1e6) / 1e6;
            string text = state.FormatValue(rounded == 0 ? 0 : rounded);
            float w;
            float h;
            if (textEngine is not null)
            {
                var layout = GetLayout(textEngine, text, xs, FontWeight.Normal, tabular: true, display: false, float.PositiveInfinity);
                w = layout.Width;
                h = layout.Height;
            }
            else
            {
                w = (float)EstimateWidth(text, xs);
                h = xs * 1.3f;
            }
            _valueTicks.Add((rounded, text, w, h));
            widest = Math.Max(widest, w);
        }

        // The gutter only widens until the next resize, so the plot never breathes as labels change.
        double needed = Math.Min(Math.Ceiling(widest) + 10.0, Math.Max(32.0, surfaceWidth * 0.4));
        if (needed > _gutter)
        {
            _gutter = needed;
            _geometryDirty = true;
            _timeStepWidth = -1.0;
        }
    }

    private void EnsureGeometry(Rect rect, Size surfaceSize, in PlotPaintState state)
    {
        double scale = rect.Width / (double)state.WindowTicks;
        float thickness = MathF.Max(1f, (float)state.LineThickness);
        if (MathF.Abs(_geometryLineThickness - thickness) > 0.01f)
        {
            _geometryLineThickness = thickness;
            var join = thickness <= 3f ? StrokeJoin.Bevel : StrokeJoin.Round;
            _lineStroke = new Stroke(thickness, StrokeCap.Round, join);
        }

        if (!_geometryDirty && _geometryScale == scale && _geometrySize == surfaceSize
            && _geometrySmooth == state.SmoothCurve && _linePath is not null)
        {
            return;
        }

        GeometryBuilds++;
        _geometryDirty = false;
        _geometryScale = scale;
        _geometrySize = surfaceSize;
        _geometrySmooth = state.SmoothCurve;

        var buffer = state.Buffer;
        int first = Math.Max(0, buffer.LowerBound(state.HeadTicks - state.WindowTicks) - 1);
        int count = buffer.Count;
        _geometryBase = buffer.TicksAt(first);

        double axisLow = state.AxisLow;
        double span = state.AxisHigh - axisLow;
        double yScale = span == 0 ? 0 : rect.Height / span;
        float bottom = rect.Bottom;

        int pointCount = count - first;
        double bucketWidth = Math.Max(3.0, state.LineThickness * 1.75);
        int maxDirect = Math.Max(64, (int)(rect.Width / bucketWidth));

        var linePb = _linePb ??= new PathBuilder();
        var areaPb = _areaPb ??= new PathBuilder();
        linePb.Clear();
        areaPb.Clear();

        if (pointCount <= maxDirect || rect.Width < 2f)
        {
            if (state.SmoothCurve && pointCount >= 3)
            {
                BuildMonotoneSpline(buffer, first, count, scale, axisLow, yScale, bottom, linePb, areaPb);
            }
            else
            {
                BuildDirectPolyline(buffer, first, count, scale, axisLow, yScale, bottom, linePb, areaPb);
            }
        }
        else
        {
            BuildDecimatedPolyline(buffer, first, count, scale, axisLow, yScale, bottom, bucketWidth, linePb, areaPb);
        }

        _linePath = linePb.ToPath();
        _areaPath = areaPb.ToPath();
    }

    private void BuildMonotoneSpline(
        RealtimeStreamBuffer buffer,
        int first,
        int count,
        double scale,
        double axisLow,
        double yScale,
        float bottom,
        PathBuilder linePb,
        PathBuilder areaPb)
    {
        int n = 0;
        int maxN = count - first;
        if (_splineX.Length < maxN)
        {
            int nextCap = Math.Max(maxN, _splineX.Length * 2);
            _splineX = new float[nextCap];
            _splineY = new float[nextCap];
            _splineM = new float[nextCap];
        }

        float lastX = float.NaN;
        float lastY = float.NaN;
        for (int i = first; i < count; i++)
        {
            float px = (float)((buffer.TicksAt(i) - _geometryBase) * scale);
            float py = (float)(bottom - (buffer.ValueAt(i) - axisLow) * yScale);
            if (n > 0 && i + 1 < count && MathF.Abs(px - lastX) < 0.25f && MathF.Abs(py - lastY) < 0.25f)
            {
                continue;
            }
            // Ensure strictly non-decreasing X for Hermite tangents
            if (n > 0 && px < _splineX[n - 1] + 0.001f)
            {
                px = _splineX[n - 1] + 0.001f;
            }
            _splineX[n] = px;
            _splineY[n] = py;
            lastX = px;
            lastY = py;
            n++;
        }

        if (n == 0) return;

        var xs = _splineX.AsSpan(0, n);
        var ys = _splineY.AsSpan(0, n);
        var ms = _splineM.AsSpan(0, n);
        RealtimeStreamMath.ComputeMonotoneTangents(xs, ys, ms);

        var startPt = new Point(xs[0], ys[0]);
        linePb.MoveTo(startPt);
        areaPb.MoveTo(xs[0], bottom);
        areaPb.LineTo(startPt);

        for (int i = 0; i < n - 1; i++)
        {
            float dx = xs[i + 1] - xs[i];
            float third = dx / 3f;
            var c1 = new Point(xs[i] + third, ys[i] + ms[i] * third);
            var c2 = new Point(xs[i + 1] - third, ys[i + 1] - ms[i + 1] * third);
            var p1 = new Point(xs[i + 1], ys[i + 1]);
            linePb.CubicTo(c1, c2, p1);
            areaPb.CubicTo(c1, c2, p1);
        }

        areaPb.LineTo(xs[n - 1], bottom);
        areaPb.Close();
    }

    private void BuildDirectPolyline(
        RealtimeStreamBuffer buffer,
        int first,
        int count,
        double scale,
        double axisLow,
        double yScale,
        float bottom,
        PathBuilder linePb,
        PathBuilder areaPb)
    {
        var start = new Point(0f, (float)(bottom - (buffer.ValueAt(first) - axisLow) * yScale));
        _polyScratch.Clear();
        _polyScratch.Add(start);
        areaPb.MoveTo(0f, bottom);
        areaPb.LineTo(start);
        float lastX = start.X;
        float lastY = start.Y;

        for (int i = first + 1; i < count; i++)
        {
            float px = (float)((buffer.TicksAt(i) - _geometryBase) * scale);
            float py = (float)(bottom - (buffer.ValueAt(i) - axisLow) * yScale);
            if (i + 1 < count && MathF.Abs(px - lastX) < 0.25f && MathF.Abs(py - lastY) < 0.25f)
            {
                continue;
            }
            var pt = new Point(px, py);
            _polyScratch.Add(pt);
            areaPb.LineTo(pt);
            lastX = px;
            lastY = py;
        }
        if (_polyScratch.Count >= 2)
        {
            linePb.AddPolyline(CollectionsMarshal.AsSpan(_polyScratch));
        }
        areaPb.LineTo(lastX, bottom);
        areaPb.Close();
    }

    private void BuildDecimatedPolyline(
        RealtimeStreamBuffer buffer,
        int first,
        int count,
        double scale,
        double axisLow,
        double yScale,
        float bottom,
        double bucketWidth,
        PathBuilder linePb,
        PathBuilder areaPb)
    {
        var start = new Point(0f, (float)(bottom - (buffer.ValueAt(first) - axisLow) * yScale));
        _polyScratch.Clear();
        _polyScratch.Add(start);
        areaPb.MoveTo(0f, bottom);
        areaPb.LineTo(start);
        float lastX = start.X;

        double invBucket = 1.0 / bucketWidth;
        int end = count - 1;
        int i = first + 1;
        while (i < end)
        {
            int bucket = (int)Math.Floor((buffer.TicksAt(i) - _geometryBase) * scale * invBucket);
            int minIdx = i;
            int maxIdx = i;
            double minVal = buffer.ValueAt(i);
            double maxVal = minVal;
            i++;
            while (i < end && (int)Math.Floor((buffer.TicksAt(i) - _geometryBase) * scale * invBucket) == bucket)
            {
                double v = buffer.ValueAt(i);
                if (v < minVal) { minVal = v; minIdx = i; }
                if (v > maxVal) { maxVal = v; maxIdx = i; }
                i++;
            }

            if (minIdx == maxIdx || (maxVal - minVal) * yScale < 0.75)
            {
                float px = (float)((buffer.TicksAt(maxIdx) - _geometryBase) * scale);
                float py = (float)(bottom - ((minVal + maxVal) * 0.5 - axisLow) * yScale);
                var pt = new Point(px, py);
                _polyScratch.Add(pt);
                areaPb.LineTo(pt);
                lastX = px;
            }
            else
            {
                int firstIdx = minIdx < maxIdx ? minIdx : maxIdx;
                double firstVal = minIdx < maxIdx ? minVal : maxVal;
                int secondIdx = minIdx < maxIdx ? maxIdx : minIdx;
                double secondVal = minIdx < maxIdx ? maxVal : minVal;

                var pt1 = new Point(
                    (float)((buffer.TicksAt(firstIdx) - _geometryBase) * scale),
                    (float)(bottom - (firstVal - axisLow) * yScale));
                _polyScratch.Add(pt1);
                areaPb.LineTo(pt1);

                var pt2 = new Point(
                    (float)((buffer.TicksAt(secondIdx) - _geometryBase) * scale),
                    (float)(bottom - (secondVal - axisLow) * yScale));
                _polyScratch.Add(pt2);
                areaPb.LineTo(pt2);
                lastX = pt2.X;
            }
        }

        if (end > first)
        {
            var endPt = new Point(
                (float)((buffer.TicksAt(end) - _geometryBase) * scale),
                (float)(bottom - (buffer.ValueAt(end) - axisLow) * yScale));
            _polyScratch.Add(endPt);
            areaPb.LineTo(endPt);
            lastX = endPt.X;
        }
        if (_polyScratch.Count >= 2)
        {
            linePb.AddPolyline(CollectionsMarshal.AsSpan(_polyScratch));
        }
        areaPb.LineTo(lastX, bottom);
        areaPb.Close();
    }

    private void PaintExtraSeries(DrawingContext dc, Rect rect, in PlotPaintState state)
    {
        double scale = rect.Width / (double)state.WindowTicks;
        double axisLow = state.AxisLow;
        double span = state.AxisHigh - axisLow;
        double yScale = span == 0 ? 0 : rect.Height / span;
        float bottom = rect.Bottom;
        double bucketWidth = Math.Max(3.0, state.LineThickness * 1.75);
        int maxDirect = Math.Max(64, (int)(rect.Width / bucketWidth));

        for (int s = 0; s < state.ExtraSeries.Count; s++)
        {
            var extra = state.ExtraSeries[s];
            var buf = extra.Buffer;
            if (buf.Count < 2) continue;

            int first = Math.Max(0, buf.LowerBound(state.HeadTicks - state.WindowTicks) - 1);
            int last = Math.Min(buf.Count - 1, buf.UpperBound(state.HeadTicks));
            if (last <= first) continue;

            _polyScratch.Clear();
            long head = state.HeadTicks;
            float right = rect.Right;
            float x0 = (float)(right - (head - buf.TicksAt(first)) * scale);
            float y0 = (float)(bottom - (buf.ValueAt(first) - axisLow) * yScale);
            if (float.IsFinite(x0) && float.IsFinite(y0))
            {
                _polyScratch.Add(new Point(x0, y0));
            }

            int pointCount = last - first + 1;
            if (pointCount <= maxDirect || rect.Width < 2f)
            {
                float lastX = x0;
                float lastY = y0;
                for (int i = first + 1; i <= last; i++)
                {
                    float xi = (float)(right - (head - buf.TicksAt(i)) * scale);
                    float yi = (float)(bottom - (buf.ValueAt(i) - axisLow) * yScale);
                    if (i < last && MathF.Abs(xi - lastX) < 0.25f && MathF.Abs(yi - lastY) < 0.25f)
                    {
                        continue;
                    }
                    if (float.IsFinite(xi) && float.IsFinite(yi))
                    {
                        _polyScratch.Add(new Point(xi, yi));
                    }
                    lastX = xi;
                    lastY = yi;
                }
            }
            else
            {
                long baseTicks = buf.TicksAt(first);
                double invBucket = 1.0 / bucketWidth;
                int i = first + 1;
                while (i < last)
                {
                    int bucket = (int)Math.Floor((buf.TicksAt(i) - baseTicks) * scale * invBucket);
                    int minIdx = i;
                    int maxIdx = i;
                    double minVal = buf.ValueAt(i);
                    double maxVal = minVal;
                    i++;
                    while (i < last && (int)Math.Floor((buf.TicksAt(i) - baseTicks) * scale * invBucket) == bucket)
                    {
                        double v = buf.ValueAt(i);
                        if (v < minVal) { minVal = v; minIdx = i; }
                        if (v > maxVal) { maxVal = v; maxIdx = i; }
                        i++;
                    }
                    if (minIdx == maxIdx || (maxVal - minVal) * yScale < 0.75)
                    {
                        float px = (float)(right - (head - buf.TicksAt(maxIdx)) * scale);
                        float py = (float)(bottom - ((minVal + maxVal) * 0.5 - axisLow) * yScale);
                        if (float.IsFinite(px) && float.IsFinite(py)) _polyScratch.Add(new Point(px, py));
                    }
                    else
                    {
                        int firstIdx = minIdx < maxIdx ? minIdx : maxIdx;
                        double firstVal = minIdx < maxIdx ? minVal : maxVal;
                        int secondIdx = minIdx < maxIdx ? maxIdx : minIdx;
                        double secondVal = minIdx < maxIdx ? maxVal : minVal;
                        float px1 = (float)(right - (head - buf.TicksAt(firstIdx)) * scale);
                        float py1 = (float)(bottom - (firstVal - axisLow) * yScale);
                        if (float.IsFinite(px1) && float.IsFinite(py1)) _polyScratch.Add(new Point(px1, py1));
                        float px2 = (float)(right - (head - buf.TicksAt(secondIdx)) * scale);
                        float py2 = (float)(bottom - (secondVal - axisLow) * yScale);
                        if (float.IsFinite(px2) && float.IsFinite(py2)) _polyScratch.Add(new Point(px2, py2));
                    }
                }
                float pxLast = (float)(right - (head - buf.TicksAt(last)) * scale);
                float pyLast = (float)(bottom - (buf.ValueAt(last) - axisLow) * yScale);
                if (float.IsFinite(pxLast) && float.IsFinite(pyLast)) _polyScratch.Add(new Point(pxLast, pyLast));
            }

            if (_polyScratch.Count >= 2)
            {
                var stroke = extra.Dashed ? s_extraDashedStroke : s_extraSolidStroke;
                dc.DrawPolyline(CollectionsMarshal.AsSpan(_polyScratch), AdvChartParts.WithAlpha(extra.Color, 0.78f), stroke);
            }
        }
    }

    private void DrawTimeLabels(DrawingContext dc, TextEngine? textEngine, Rect box, Rect rect, float baseline, in PlotPaintState state)
    {
        long window = state.WindowTicks;
        float xs = (float)state.Tokens.TypeXS;
        if (Math.Abs(_timeStepWidth - rect.Width) > 0.5)
        {
            _timeStepWidth = rect.Width;
            string sampleStr = state.FormatTime(state.Buffer.LastTicks);
            double sampleW = textEngine is not null
                ? GetLayout(textEngine, sampleStr, xs, FontWeight.Normal, tabular: true, display: false, float.PositiveInfinity).Width
                : EstimateWidth(sampleStr, xs);
            _timeStepSeconds = RealtimeStreamMath.ChooseTimeStep(
                (double)window / TimeSpan.TicksPerSecond,
                rect.Width,
                sampleW,
                state.TimeLabelGap);
        }

        long step = Math.Max(1L, (long)(_timeStepSeconds * TimeSpan.TicksPerSecond));
        long head = state.HeadTicks;
        long from = head - window;
        float y = baseline + 6f;
        const float fadeRoom = 24f;
        long offset = state.OffsetTicks;

        var timeCache = _timeLabelCache ??= new Dictionary<(long, long), string>();
        if (_timeLabelCacheStamp != state.TextStamp)
        {
            _timeLabelCacheStamp = state.TextStamp;
            timeCache.Clear();
        }
        else if (timeCache.Count > 128)
        {
            timeCache.Clear();
        }

        long firstTick = (from + offset) / step * step - offset + step;
        _lineScratch.Clear();
        bool tickDrawable = float.IsFinite(baseline) && !state.Tokens.Border.IsTransparent;
        for (long t = firstTick; t <= head; t += step)
        {
            float x = (float)XOf(t, rect, head, window);
            var timeKey = (t, offset);
            if (!timeCache.TryGetValue(timeKey, out string? label))
            {
                label = state.FormatTime(t);
                timeCache[timeKey] = label;
            }
            TextLayout? layout = textEngine is not null
                ? GetLayout(textEngine, label, xs, FontWeight.Normal, tabular: true, display: false, float.PositiveInfinity)
                : null;
            float lw = layout?.Width ?? (float)EstimateWidth(label, xs);
            float half = lw * 0.5f;
            float room = MathF.Min(x - half, box.Right - (x + half));
            float edge = MathF.Min(x - rect.Left, box.Right - x);
            if (room < 0f || edge < 0f)
            {
                continue;
            }

            float snappedX = MathF.Round(x) + 0.5f;
            if (tickDrawable && float.IsFinite(snappedX))
            {
                _lineScratch.Add(new LineSegment(new Point(snappedX, baseline), new Point(snappedX, baseline + 3f)));
            }

            if (layout is not null)
            {
                float fade = MathF.Min(1f, edge / fadeRoom);
                var labelColor = fade < 0.995f
                    ? AdvChartParts.WithAlpha(state.Tokens.TextMuted, state.Tokens.TextMuted.A * fade)
                    : state.Tokens.TextMuted;
                layout.PaintDirect(dc, new Point(x - half, y), new Paint(labelColor));
            }
        }
        if (_lineScratch.Count > 0)
        {
            dc.DrawLines(CollectionsMarshal.AsSpan(_lineScratch), state.Tokens.Border, s_axisStroke);
        }
    }

    private void DrawMarkers(DrawingContext dc, TextEngine? textEngine, Rect rect, in PlotPaintState state)
    {
        var buffer = state.Buffer;
        var markers = state.Markers;
        if (markers.Count == 0)
        {
            return;
        }

        float radius = MathF.Max(2f, (float)state.MarkerRadius);
        EnsureDiamondPath(radius);
        var tokens = state.Tokens;
        float xs = (float)tokens.TypeXS;
        double labelLeft = double.PositiveInfinity;

        for (int i = markers.Count - 1; i >= 0; i--)
        {
            var marker = markers[i];
            long index = marker.Sequence - buffer.Dropped;
            if (index < 0 || index >= buffer.Count)
            {
                continue;
            }
            long ticks = buffer.TicksAt((int)index);
            if (ticks > state.HeadTicks || marker.Progress <= 0)
            {
                continue;
            }
            if (ticks < state.HeadTicks - state.WindowTicks)
            {
                break;
            }

            double value = buffer.ValueAt((int)index);
            float x = (float)XOf(ticks, rect, state.HeadTicks, state.WindowTicks);
            float y = (float)YOf(value, rect, state.AxisLow, state.AxisHigh);
            float scale = (float)RealtimeStreamMath.PopScale(marker.Progress);

            dc.Save();
            dc.Transform(Matrix3x2.CreateScale(scale, scale) * Matrix3x2.CreateTranslation(x, y));
            dc.FillPath(_diamondPath!, tokens.Danger);
            dc.StrokePath(_diamondPath!, tokens.Surface, s_ringStroke);
            dc.Restore();

            string? tag = buffer.TagAt((int)index);
            if (textEngine is null || string.IsNullOrEmpty(tag))
            {
                continue;
            }

            var layout = GetLayout(textEngine, tag, xs, FontWeight.Normal, tabular: false, display: false, 120f);
            float chipW = layout.Width + 12f;
            float chipH = layout.Height + 4f;
            float chipLeft = (float)RealtimeStreamMath.Clamp(x - chipW * 0.5, rect.Left, Math.Max(rect.Left, rect.Right - chipW));
            float chipTop = y - radius - 4f - chipH;
            if (chipTop < rect.Top)
            {
                // No room above a spike: beside the marker so the chip does not cover the line.
                chipTop = MathF.Max(rect.Top, y - chipH * 0.5f);
                chipLeft = x + radius + 4f + chipW <= rect.Right
                    ? x + radius + 4f
                    : MathF.Max(rect.Left, x - radius - 4f - chipW);
            }
            if (chipLeft + chipW + 4.0 > labelLeft || chipW > rect.Width)
            {
                continue;
            }

            labelLeft = chipLeft;
            var chip = new Rect(chipLeft, chipTop, chipW, chipH);
            var center = chip.Center;

            dc.Save();
            if (MathF.Abs(scale - 1f) > 0.001f)
            {
                dc.Transform(Matrix3x2.CreateScale(scale, scale, new Vector2(center.X, center.Y)));
            }
            dc.FillRoundRect(new RoundRect(chip, chipH * 0.5f), tokens.SurfaceRaised);
            dc.StrokeRoundRect(new RoundRect(chip.Inflate(-0.5f), chipH * 0.5f), tokens.Border, s_chipStroke);
            layout.Paint(dc, new Point(chipLeft + 6f, chipTop + 2f), new Paint(tokens.Foreground));
            dc.Restore();
        }
    }

    private void PaintTooltip(
        DrawingContext dc,
        TextEngine textEngine,
        ArcDesignTokens tokens,
        Point origin,
        Size size,
        double presence,
        IReadOnlyList<RealtimeStreamTooltipRow> rows)
    {
        var rect = new Rect(origin.X, origin.Y, size.Width, size.Height);
        if (rect.Width <= 2f || rect.Height <= 2f)
        {
            return;
        }

        double clampedP = Math.Clamp(presence, 0.0, 1.0);
        float scale = (float)(0.96 + 0.04 * clampedP);
        var center = rect.Center;
        var rr = new RoundRect(rect, (float)TooltipRadius);

        bool useLayer = clampedP < 0.995;
        if (useLayer)
        {
            dc.PushLayer(new LayerOptions((float)clampedP));
        }

        bool useScale = MathF.Abs(scale - 1f) > 0.0005f;
        if (useScale)
        {
            dc.Save();
            dc.Transform(Matrix3x2.CreateScale(scale, scale, new Vector2(center.X, center.Y)));
        }

        if (tokens.IsDark)
        {
            dc.DrawBoxShadow(rr, s_floatingShadowDark);
        }
        else
        {
            dc.DrawBoxShadow(rr, s_floatingShadowLight1);
            dc.DrawBoxShadow(rr, s_floatingShadowLight2);
        }

        dc.FillRoundRect(rr, tokens.SurfaceRaised);
        dc.StrokeRoundRect(new RoundRect(rect.Inflate(-0.5f), (float)TooltipRadius), tokens.Border, s_tooltipBorderStroke);

        double y = rect.Top + TooltipPadY;
        double rightEdge = rect.Right - TooltipPadX;
        double innerMax = Math.Max(16.0, rect.Width - TooltipPadX * 2.0);

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            y += (i > 0 ? TooltipRowGap : 0.0) + row.MarginTop;

            double lead = row.SwatchColor.HasValue ? TooltipSwatchIndent : 0.0;
            TextLayout? rightLayout = !string.IsNullOrEmpty(row.RightText)
                ? GetLayout(textEngine, row.RightText, row.RightSize, row.RightWeight, row.RightTabular, false, float.PositiveInfinity)
                : null;
            double leftAvail = Math.Max(12.0, innerMax - lead - (rightLayout is not null ? rightLayout.Width + TooltipColumnGap : 0.0));
            TextLayout? leftLayout = !string.IsNullOrEmpty(row.LeftText)
                ? GetLayout(textEngine, row.LeftText, row.LeftSize, row.LeftWeight, false, false, (float)leftAvail)
                : null;

            double rowH = Math.Max(row.MinHeight, Math.Max(leftLayout?.Height ?? 0.0, rightLayout?.Height ?? 0.0));
            double x = rect.Left + TooltipPadX;

            if (row.SwatchColor is { } swColor)
            {
                var swRect = new Rect((float)x, (float)(y + (rowH - TooltipSwatchSize) * 0.5), (float)TooltipSwatchSize, (float)TooltipSwatchSize);
                dc.FillRoundRect(new RoundRect(swRect, row.SwatchRound ? (float)(TooltipSwatchSize * 0.5) : 3f), swColor);
                x += TooltipSwatchIndent;
            }

            if (leftLayout is not null)
            {
                leftLayout.Paint(dc, new Point((float)x, (float)(y + (rowH - leftLayout.Height) * 0.5)), new Paint(row.LeftColor));
            }
            if (rightLayout is not null)
            {
                rightLayout.Paint(dc, new Point((float)(rightEdge - rightLayout.Width), (float)(y + (rowH - rightLayout.Height) * 0.5)), new Paint(row.RightColor));
            }

            y += rowH;
        }

        if (useScale)
        {
            dc.Restore();
        }
        if (useLayer)
        {
            dc.PopLayer();
        }
    }

    private void DrawFocusRing(DrawingContext dc, Rect box, ArcDesignTokens tokens)
    {
        dc.StrokeRoundRect(new RoundRect(box.Inflate(2f), 10f), tokens.FocusRing, s_focusStroke);
    }

    private void EnsureAreaBrush(Rect rect, Color lineColor, bool isDark)
    {
        if (_areaBrush is not null
            && _areaBrushColor == lineColor
            && MathF.Abs(_areaBrushTop - rect.Top) < 0.5f
            && MathF.Abs(_areaBrushBottom - rect.Bottom) < 0.5f
            && _areaBrushDark == isDark)
        {
            return;
        }

        _areaBrushColor = lineColor;
        _areaBrushTop = rect.Top;
        _areaBrushBottom = rect.Bottom;
        _areaBrushDark = isDark;

        float topAlpha = isDark ? 0.24f : 0.18f;
        float midAlpha = isDark ? 0.11f : 0.08f;
        float botAlpha = 0.01f;
        _areaBrush = new LinearGradientBrush(
            new Point(0f, rect.Top),
            new Point(0f, rect.Bottom),
            [
                new GradientStop(0f, AdvChartParts.WithAlpha(lineColor, topAlpha)),
                new GradientStop(0.6f, AdvChartParts.WithAlpha(lineColor, midAlpha)),
                new GradientStop(1f, AdvChartParts.WithAlpha(lineColor, botAlpha)),
            ]);
    }

    private void EnsureDiamondPath(float radius)
    {
        if (_diamondPath is not null && MathF.Abs(_diamondRadius - radius) < 0.01f)
        {
            return;
        }
        _diamondRadius = radius;
        var pb = new PathBuilder();
        pb.MoveTo(0f, -radius);
        pb.LineTo(radius, 0f);
        pb.LineTo(0f, radius);
        pb.LineTo(-radius, 0f);
        pb.Close();
        _diamondPath = pb.ToPath();
    }

    private void EnsureTextEngine(TextEngine? engine)
    {
        if (engine is not null && !ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache?.Clear();
            _prevTextCache?.Clear();
            _valueTicksDirty = true;
            _timeStepWidth = -1.0;
        }
    }

    private TextLayout GetLayout(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        bool tabular,
        bool display,
        float maxWidth)
    {
        var cache = _textCache ??= new Dictionary<(string, float, FontWeight, bool, bool, float), TextLayout>();
        var prevCache = _prevTextCache ??= new Dictionary<(string, float, FontWeight, bool, bool, float), TextLayout>();
        float quantizedW = float.IsInfinity(maxWidth) ? float.PositiveInfinity : MathF.Round(maxWidth * 2f) * 0.5f;
        var key = (text, fontSize, weight, tabular, display, quantizedW);
        if (cache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        if (prevCache.TryGetValue(key, out cached))
        {
            cache[key] = cached;
            return cached;
        }
        if (cache.Count >= 384)
        {
            prevCache.Clear();
            (_textCache, _prevTextCache) = (prevCache, cache);
            cache = _textCache;
        }

        var style = new TextStyle
        {
            FontFamilies = display ? s_displayFonts : s_bodyFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
            Features = tabular ? s_tabularFeatures : [],
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Left,
            WhiteSpace = WhiteSpace.NoWrap,
            MaxLines = 1,
            Ellipsis = float.IsInfinity(quantizedW) ? null : ParagraphStyle.HorizontalEllipsis,
        };
        var layout = engine.CreateLayout(text, para, quantizedW);
        cache[key] = layout;
        return layout;
    }

    public static double XOf(long ticks, Rect rect, long headTicks, long windowTicks)
        => rect.Right - (double)(headTicks - ticks) / windowTicks * rect.Width;

    public static double YOf(double value, Rect rect, double axisLow, double axisHigh)
    {
        double span = axisHigh - axisLow;
        return rect.Bottom - (span == 0 ? 0 : (value - axisLow) / span) * rect.Height;
    }

    public static bool TrySampleBufferAt(RealtimeStreamBuffer buffer, long ticks, out double value)
    {
        if (buffer.Count == 0)
        {
            value = 0;
            return false;
        }
        int after = buffer.UpperBound(ticks);
        if (after == 0)
        {
            value = buffer.ValueAt(0);
            return true;
        }
        if (after >= buffer.Count)
        {
            value = buffer.ValueAt(buffer.Count - 1);
            return true;
        }
        long t0 = buffer.TicksAt(after - 1);
        long t1 = buffer.TicksAt(after);
        double frac = t1 == t0 ? 1.0 : (double)(ticks - t0) / (t1 - t0);
        value = RealtimeStreamMath.Mix(buffer.ValueAt(after - 1), buffer.ValueAt(after), frac);
        return true;
    }

    private static double EstimateWidth(string text, float fontSize)
        => string.IsNullOrEmpty(text) ? 0.0 : text.Length * fontSize * 0.58;

    private static string DigitString(int d) => d switch
    {
        0 => "0",
        1 => "1",
        2 => "2",
        3 => "3",
        4 => "4",
        5 => "5",
        6 => "6",
        7 => "7",
        8 => "8",
        _ => "9",
    };
}

/// <summary>One character slot in the header rolling-digits odometer.</summary>
internal sealed class DigitReelSlot
{
    public bool IsDigit;
    public string Literal = string.Empty;
    public StreamScalarSpring Spring;
}
