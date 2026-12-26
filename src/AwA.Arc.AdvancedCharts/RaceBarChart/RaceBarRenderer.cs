using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.AdvancedCharts;

/// <summary>One line of the floating tooltip matching TKCode.Arc's <c>ChartsBTipRow</c>.</summary>
internal sealed class RaceBarTooltipRow
{
    public string? LeftText { get; init; }
    public float LeftSize { get; init; }
    public FontWeight LeftWeight { get; init; } = FontWeight.Normal;
    public Color LeftColor { get; init; }
    public string? RightText { get; init; }
    public float RightSize { get; init; }
    public FontWeight RightWeight { get; init; } = FontWeight.Medium;
    public Color RightColor { get; init; }
    public bool RightTabular { get; init; }
    public Color? Swatch { get; init; }
    public double MarginTop { get; init; }
    public double MinHeight { get; init; }
}

/// <summary>
/// Zero-DOM-rebuild vector &amp; typography renderer for <see cref="RaceBarChart"/>'s stage and timeline
/// on AwAUI's <see cref="DrawingSurface"/>, reproducing TKCode.Arc's <c>RaceBarStage</c>, <c>RaceBarTimeline</c>,
/// <c>PART_Period</c> watermark roll, and <c>ChartsBTooltip</c> 1:1.
/// </summary>
internal sealed class RaceBarRenderer
{
    // Stage layout constants (matching TKCode.Arc RaceBarStage)
    public const double NameGap = 8.0;
    public const double ValueGap = 8.0;
    public const double InsidePadding = 8.0;
    public const double LegendRowHeight = 20.0;
    public const double LegendBottom = 10.0;
    public const double LegendItemGap = 16.0;
    public const double BottomPadding = 4.0;
    public const double TipGap = 12.0;
    public const double LabelClearRows = 0.8;

    // Tooltip layout constants (matching TKCode.Arc ChartsBTooltip & RaceBarStage)
    public const double TooltipPadX = 12.0;
    public const double TooltipPadY = 10.0;
    public const double TooltipMinWidth = 170.0;
    public const double TooltipMaxWidth = 240.0;
    public const double TooltipRadius = 14.0;
    public const double TooltipRowGap = 2.0;
    public const double TooltipColumnGap = 12.0;
    public const double TooltipSwatchSize = 10.0;
    public const double TooltipSwatchLead = 18.0;

    // Timeline layout constants (matching TKCode.Arc RaceBarTimeline)
    public const double TimelinePadX = 9.0;
    public const double TimelineTrackHeight = 4.0;
    public const double TimelineThumbRadius = 8.0;
    public const double TimelineDotRadius = 1.5;
    public const double TimelineMinDotSpacing = 14.0;

    private const int MaxTextCache = 512;

    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly string[] s_displayFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private static readonly Stroke s_gridStroke = new(1.0f);
    private static readonly Stroke s_tooltipBorderStroke = new(1.0f);
    private static readonly Stroke s_thumbBorderStroke = new(0.75f);
    private static readonly Stroke s_focusRingStroke = new(2.0f);

    // Floating tooltip shadows (matching ArcDesignTokens.Compute)
    private static readonly BoxShadow s_floatingShadowLight1 = new(0f, 16f, 36f, 0f, Color.FromRgba(0, 0, 0, 26));
    private static readonly BoxShadow s_floatingShadowLight2 = new(0f, 3f, 10f, 0f, Color.FromRgba(0, 0, 0, 12));
    private static readonly BoxShadow s_floatingShadowDark = new(0f, 18f, 42f, 0f, Color.FromRgba(0, 0, 0, 87));

    // Timeline thumb shadows (matching ArcDesignTokens.ControlThumbShadow)
    private static readonly BoxShadow s_thumbShadowLight1 = new(0f, 1f, 2f, 0f, Color.FromRgba(0, 0, 0, 36));
    private static readonly BoxShadow s_thumbShadowLight2 = new(0f, 2f, 6f, 0f, Color.FromRgba(0, 0, 0, 15));
    private static readonly BoxShadow s_thumbShadowDark = new(0f, 1f, 3f, 0f, Color.FromRgba(0, 0, 0, 90));

    // Pre-allocated blur filters for rolling period watermark (0.5px increments)
    private static readonly Filter[] s_rollBlurs =
    [
        new Filter(FilterOperation.Blur(0.5f)),
        new Filter(FilterOperation.Blur(1.0f)),
        new Filter(FilterOperation.Blur(1.5f)),
        new Filter(FilterOperation.Blur(2.0f)),
        new Filter(FilterOperation.Blur(2.5f)),
    ];

    private sealed class RowState
    {
        public string? ValueString;
        public long ValueKey = long.MinValue;
        public bool NameInside;
    }

    private sealed class LegendEntry
    {
        public required string Label;
        public required int Hue;
        public required Color? ExplicitColor;
        public double X;
        public double Y;
    }

    private Dictionary<(string Text, float Size, FontWeight Weight, bool Tabular, bool Display, float MaxWidth), TextLayout> _textCache = new();
    private Dictionary<(string Text, float Size, FontWeight Weight, bool Tabular, bool Display, float MaxWidth), TextLayout> _prevTextCache = new();
    private readonly List<LegendEntry> _legend = new();
    private RowState[] _rows = [];
    private TextEngine? _lastTextEngine;

    // Measured column metrics
    private double _nameColumn;
    private double _valueColumn;
    private double _legendHeight;
    private double _measuredWidth = -1;
    private double _measuredNameColCap = -1;
    private int _measuredItemCount = -1;
    private int _measuredGroupCount = -1;
    private double _measuredLargest = -1;

    public double NameColumn => _nameColumn;
    public double ValueColumn => _valueColumn;
    public double LegendHeight => _legendHeight;
    public int LegendCount => _legend.Count;

    public bool NameIsInside(int item) => item >= 0 && item < _rows.Length && _rows[item].NameInside;

    public void InvalidateText()
    {
        _measuredWidth = -1;
        _measuredItemCount = -1;
        _measuredGroupCount = -1;
        _measuredLargest = -1;
        for (int i = 0; i < _rows.Length; i++)
        {
            _rows[i].ValueString = null;
            _rows[i].ValueKey = long.MinValue;
        }
    }

    /// <summary>Computes stage height and column metrics for a given width (used by both Build sizing and Paint).</summary>
    public double ComputeStageMetrics(
        TextEngine? textEngine,
        ArcDesignTokens tokens,
        RaceBarEngine engine,
        double width,
        double nameColumnWidth,
        double barHeight,
        double barGap,
        double axisHeight,
        int barCount,
        Func<double, string> formatValue)
    {
        SyncTextEngine(textEngine);
        EnsureMetrics(textEngine, tokens, engine, width, nameColumnWidth, formatValue);
        int bars = Math.Max(1, Math.Min(barCount, Math.Max(engine.ItemCount, 1)));
        double pitch = barHeight + barGap;
        return _legendHeight + axisHeight + bars * pitch - barGap + BottomPadding;
    }

    public double PlotLeftFor(double width, double narrowWidth) => width > 0 && width < narrowWidth ? 0.0 : _nameColumn;

    public double PlotTopFor(double axisHeight) => _legendHeight + axisHeight;

    public double PlotWidthFor(double width, double narrowWidth)
        => Math.Max(40.0, width - PlotLeftFor(width, narrowWidth) - _valueColumn);

    public static Color ColorOf(RaceBarEngine engine, ArcDesignTokens tokens, int item)
    {
        if (item < 0 || item >= engine.ItemCount) return tokens.Series1;
        if (engine.ExplicitColors[item] is { } explicitColor) return explicitColor;
        return HueColor(tokens, engine.Hue[item]);
    }

    public static Color HueColor(ArcDesignTokens tokens, int hue) => hue switch
    {
        0 => tokens.Series1,
        1 => tokens.Series2,
        2 => tokens.Series3,
        3 => tokens.Series4,
        _ => Oklch.MixOklab(tokens.Surface, tokens.TextMuted, 0.55),
    };

    /// <summary>Automatic dark/white text contrast for narrow inside-bar labels (exact TKCode.Arc luminance formula).</summary>
    public static Color OnBarColor(Color bar)
    {
        static double Linear(float c)
            => c <= 0.04045f ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);

        double luminance = 0.2126 * Linear(bar.R) + 0.7152 * Linear(bar.G) + 0.0722 * Linear(bar.B);
        return luminance > 0.36 ? Color.FromRgb(0x14, 0x14, 0x16) : Color.White;
    }

    /// <summary>A number that changes when the leading digits of <paramref name="value"/> change (exact bits on a whole period).</summary>
    public static long KeyOf(double value, bool exact, int digits)
    {
        if (exact)
        {
            return BitConverter.DoubleToInt64Bits(value);
        }
        double magnitude = Math.Abs(value);
        if (magnitude < 1e-12)
        {
            return 0;
        }
        int exponent = (int)Math.Floor(Math.Log10(magnitude));
        double quantum = Math.Pow(10.0, exponent - digits + 1);
        return (long)Math.Round(value / quantum) * 64 + exponent + 32;
    }

    /// <summary>
    /// Opacity of the labels at rank <paramref name="rank"/>: full unless a visible bar of a better rank,
    /// which draws over this one, is within <see cref="LabelClearRows"/> of its row.
    /// </summary>
    public static double LabelOpacity(double[] rows, double[] presence, int[] order, int rank)
    {
        int item = order[rank];
        double nearest = LabelClearRows;
        for (int k = 0; k < rank; k++)
        {
            int other = order[k];
            if (presence[other] > 0.004)
            {
                nearest = Math.Min(nearest, Math.Abs(rows[item] - rows[other]));
            }
        }
        return nearest / LabelClearRows;
    }

    public string GetRowValueString(RaceBarEngine engine, int item, bool hasCustomFormatter, Func<double, string> formatValue)
    {
        EnsureRowStates(engine.ItemCount);
        var row = _rows[item];
        double value = engine.Shown[item];
        double position = engine.Position;
        bool exact = Math.Abs(position - Math.Round(position)) < 1e-6;
        long key = KeyOf(value, exact, hasCustomFormatter ? 4 : 3);
        if (key == row.ValueKey && row.ValueString is not null)
        {
            return row.ValueString;
        }
        row.ValueKey = key;
        string text = formatValue(value);
        row.ValueString = text;
        return text;
    }

    public Size MeasureTooltip(TextEngine? textEngine, IReadOnlyList<RaceBarTooltipRow> rows)
    {
        if (rows.Count == 0) return default;
        SyncTextEngine(textEngine);

        double innerMax = TooltipMaxWidth - TooltipPadX * 2.0;
        double maxRowW = 0.0;
        double totalH = 0.0;

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            double lead = row.Swatch.HasValue ? TooltipSwatchLead : 0.0;
            double rightW = 0.0;
            double rightH = 0.0;
            if (!string.IsNullOrEmpty(row.RightText))
            {
                MeasureString(textEngine, row.RightText, row.RightSize, row.RightWeight, row.RightTabular, display: false, float.PositiveInfinity, out rightW, out rightH);
            }

            double leftAvail = Math.Max(16.0, innerMax - lead - (rightW > 0.0 ? rightW + TooltipColumnGap : 0.0));
            double leftW = 0.0;
            double leftH = 0.0;
            if (!string.IsNullOrEmpty(row.LeftText))
            {
                MeasureString(textEngine, row.LeftText, row.LeftSize, row.LeftWeight, tabular: false, display: false, (float)leftAvail, out leftW, out leftH);
                leftW = Math.Min(leftW, leftAvail);
            }

            double rowW = lead + leftW + (rightW > 0.0 ? TooltipColumnGap + rightW : 0.0);
            if (rowW > maxRowW) maxRowW = rowW;
            double rowH = Math.Max(row.MinHeight, Math.Max(leftH, rightH));
            totalH += (i > 0 ? TooltipRowGap : 0.0) + row.MarginTop + rowH;
        }

        double width = Math.Clamp(maxRowW + TooltipPadX * 2.0, TooltipMinWidth, TooltipMaxWidth);
        double height = totalH + TooltipPadY * 2.0;
        return new Size((float)width, (float)height);
    }

    public readonly struct StagePaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required RaceBarEngine Engine { get; init; }
        public required double Width { get; init; }
        public required double Height { get; init; }
        public required int BarCount { get; init; }
        public required double BarHeight { get; init; }
        public required double BarGap { get; init; }
        public required double BarRadius { get; init; }
        public required double NameColumnWidth { get; init; }
        public required double AxisHeight { get; init; }
        public required double NarrowWidth { get; init; }
        public required int HighlightItem { get; init; }
        public required int ReadingItem { get; init; }
        public required bool FullMotion { get; init; }
        public required ArcMotionLevel MotionLevel { get; init; }
        public required bool HasCustomValueFormatter { get; init; }
        public required Func<double, string> FormatValue { get; init; }
        public required Func<double, string> FormatTick { get; init; }
        public required string EmptyLabel { get; init; }
        public required bool ShowFocusRing { get; init; }
        public required IReadOnlyList<RaceBarTooltipRow> TooltipRows { get; init; }
        public required Size TooltipSize { get; init; }
    }

    public void PaintStage(DrawingContext dc, TextEngine? textEngine, in StagePaintState s)
    {
        if (s.Width <= 1.0 || s.Height <= 1.0) return;

        SyncTextEngine(textEngine);
        var tokens = s.Tokens;
        var engine = s.Engine;

        EnsureMetrics(textEngine, tokens, engine, s.Width, s.NameColumnWidth, s.FormatValue);

        if (engine.ItemCount == 0 || engine.FrameCount == 0)
        {
            if (textEngine is not null && !string.IsNullOrEmpty(s.EmptyLabel))
            {
                float sm = (float)tokens.TypeSM;
                var layout = GetLayout(textEngine, s.EmptyLabel, sm, FontWeight.Normal, tabular: false, display: false, float.PositiveInfinity);
                layout.Paint(
                    dc,
                    new Point((float)((s.Width - layout.Width) * 0.5), (float)((s.Height - layout.Height) * 0.5)),
                    new Paint(tokens.TextMuted));
            }
            return;
        }

        // 1. Group Legend (above axis)
        DrawLegend(dc, textEngine, tokens);

        // 2. Dynamic Nice-Tick Axis + Vertical Gridlines
        DrawAxis(dc, textEngine, s);

        // 3. Large Faded Rolling Period Watermark (BEHIND the bars at lower right!)
        DrawPeriodWatermark(dc, textEngine, s);

        // 4. Spring-Reordering Bars + Labels + Tabular Counters
        DrawRows(dc, textEngine, s);

        // 5. Floating Spotlight Tooltip (above everything, unclipped)
        if (textEngine is not null && engine.TooltipPresence > 0.004 && s.TooltipRows.Count > 0)
        {
            DrawTooltip(dc, textEngine, tokens, engine, s.TooltipRows, s.TooltipSize);
        }

        // 6. Keyboard Focus-Visible Ring
        if (s.ShowFocusRing)
        {
            float rad = MathF.Max(4f, (float)(tokens.RadiusControl * 0.5));
            dc.StrokeRoundRect(
                new RoundRect(new Rect(-2f, -2f, (float)s.Width + 4f, (float)s.Height + 4f), rad),
                tokens.FocusRing,
                s_focusRingStroke);
        }
    }

    public readonly struct TimelinePaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required RaceBarEngine Engine { get; init; }
        public required double Width { get; init; }
        public required double Height { get; init; }
        public required bool IsEnabled { get; init; }
        public required bool ShowFocusRing { get; init; }
    }

    /// <summary>Exact 1:1 port of TKCode.Arc's <c>RaceBarTimeline.Render</c>.</summary>
    public static void PaintTimeline(DrawingContext dc, in TimelinePaintState s)
    {
        if (s.Width <= 2.0 || s.Height <= 2.0) return;

        var tokens = s.Tokens;
        var engine = s.Engine;
        float w = (float)s.Width;
        float h = (float)s.Height;

        if (s.ShowFocusRing)
        {
            dc.StrokeRoundRect(
                new RoundRect(new Rect(1f, 1f, MathF.Max(1f, w - 2f), MathF.Max(1f, h - 2f)), h * 0.5f),
                tokens.FocusRing,
                s_focusRingStroke);
        }

        bool dimmed = !s.IsEnabled;
        if (dimmed)
        {
            dc.PushLayer(new LayerOptions(0.5f));
        }

        float trackX = (float)TimelinePadX;
        float trackW = MathF.Max(1f, w - (float)(TimelinePadX * 2.0));
        float trackH = (float)TimelineTrackHeight;
        float trackY = (h - trackH) * 0.5f;
        float trackRadius = trackH * 0.5f;

        Color trackColor = Oklch.MixOklab(tokens.Border, tokens.BorderStrong, 0.35);
        dc.FillRoundRect(new RoundRect(new Rect(trackX, trackY, trackW, trackH), trackRadius), trackColor);

        int last = Math.Max(1, engine.FrameCount - 1);
        double fraction = engine.FrameCount > 1 ? Math.Clamp(engine.Thumb / last, 0.0, 1.0) : 0.0;
        float x = trackX + (float)(fraction * trackW);

        if (x > trackX + 0.5f)
        {
            dc.FillRoundRect(new RoundRect(new Rect(trackX, trackY, x - trackX, trackH), trackRadius), tokens.Series1);
        }

        // Discrete period dots when they do not crowd each other (>= 14px apart)
        if (engine.FrameCount > 2 && trackW / last >= TimelineMinDotSpacing)
        {
            float cy = h * 0.5f;
            float dotR = (float)TimelineDotRadius;
            for (int f = 1; f < last; f++)
            {
                float dotX = trackX + trackW * f / last;
                dc.FillCircle(new Point(dotX, cy), dotR, dotX <= x ? tokens.Surface : tokens.TextMuted);
            }
        }

        // Circular thumb with ControlThumbShadow
        float thumbR = (float)TimelineThumbRadius;
        var thumbRect = new Rect(x - thumbR, h * 0.5f - thumbR, thumbR * 2f, thumbR * 2f);
        var thumbRR = new RoundRect(thumbRect, thumbR);
        if (tokens.IsDark)
        {
            dc.DrawBoxShadow(thumbRR, s_thumbShadowDark);
        }
        else
        {
            dc.DrawBoxShadow(thumbRR, s_thumbShadowLight1);
            dc.DrawBoxShadow(thumbRR, s_thumbShadowLight2);
        }
        dc.FillRoundRect(thumbRR, tokens.ControlThumb);
        dc.StrokeRoundRect(
            new RoundRect(thumbRect.Inflate(-0.375f), thumbR),
            tokens.IsDark ? tokens.Border : tokens.BorderSubtle,
            s_thumbBorderStroke);

        if (dimmed)
        {
            dc.PopLayer();
        }
    }

    // ---- Internal Stage Sub-Painters -----------------------------------------------------------------------

    private void DrawLegend(DrawingContext dc, TextEngine? textEngine, ArcDesignTokens tokens)
    {
        if (_legend.Count == 0) return;
        float xs = (float)tokens.TypeXS;
        for (int i = 0; i < _legend.Count; i++)
        {
            var entry = _legend[i];
            Color swatchColor = entry.ExplicitColor ?? HueColor(tokens, entry.Hue);
            var swRect = new Rect((float)entry.X, (float)(entry.Y + (LegendRowHeight - 10.0) * 0.5), 10f, 10f);
            dc.FillRoundRect(new RoundRect(swRect, 3f), swatchColor);

            if (textEngine is not null)
            {
                var layout = GetLayout(textEngine, entry.Label, xs, FontWeight.Normal, tabular: false, display: false, float.PositiveInfinity);
                layout.PaintDirect(
                    dc,
                    new Point((float)(entry.X + 16.0), (float)(entry.Y + (LegendRowHeight - layout.Height) * 0.5)),
                    new Paint(tokens.TextSecondary));
            }
        }
    }

    private void DrawAxis(DrawingContext dc, TextEngine? textEngine, in StagePaintState s)
    {
        var engine = s.Engine;
        double mix = s.FullMotion ? engine.TickMix : 1.0;
        DrawTickSet(dc, textEngine, s, engine.TickStep, mix, mix < 1.0 ? engine.PreviousTickStep : 0.0, current: true);
        if (mix < 1.0 && engine.PreviousTickStep > 0.0)
        {
            DrawTickSet(dc, textEngine, s, engine.PreviousTickStep, 1.0 - mix, engine.TickStep, current: false);
        }
    }

    private void DrawTickSet(
        DrawingContext dc,
        TextEngine? textEngine,
        in StagePaintState s,
        double step,
        double opacity,
        double other,
        bool current)
    {
        if (step <= 0.0) return;

        var tokens = s.Tokens;
        var engine = s.Engine;
        double plotLeft = PlotLeftFor(s.Width, s.NarrowWidth);
        double plotWidth = PlotWidthFor(s.Width, s.NarrowWidth);
        double top = PlotTopFor(s.AxisHeight);
        double bottom = s.Height - BottomPadding;
        double domain = Math.Max(1e-9, engine.Domain);
        float xs = (float)tokens.TypeXS;

        for (int k = 0; k <= 64; k++)
        {
            double value = k * step;
            if (value > domain * (1.0 + 1e-9))
            {
                break;
            }
            bool shared = other > 0.0 && Math.Abs(value / other - Math.Round(value / other)) < 1e-6;
            if (shared && !current)
            {
                continue;
            }

            double x = plotLeft + value / domain * plotWidth;
            // Right-edge fade-in over last 5% of domain so entering ticks never pop
            double edge = Math.Clamp((domain - value) / (domain * 0.05), 0.0, 1.0);
            double alpha = (shared ? 1.0 : opacity) * (k == 0 ? 1.0 : edge);
            if (alpha <= 0.01)
            {
                continue;
            }

            Color lineColor = WithAlpha(k == 0 ? tokens.BorderStrong : tokens.BorderSubtle, alpha);
            float snapped = MathF.Round((float)x) + 0.5f;
            dc.DrawLine(new Point(snapped, (float)(top - 4.0)), new Point(snapped, (float)bottom), lineColor, s_gridStroke);

            if (textEngine is not null)
            {
                double key = Math.Round(value * 1e6) / 1e6;
                string labelText = s.FormatTick(key);
                var layout = GetLayout(textEngine, labelText, xs, FontWeight.Normal, tabular: true, display: false, float.PositiveInfinity);
                double lx = Math.Clamp(x - layout.Width * 0.5, 0.0, Math.Max(0.0, s.Width - layout.Width));
                double ly = top - 6.0 - layout.Height;
                layout.PaintDirect(dc, new Point((float)lx, (float)ly), new Paint(WithAlpha(tokens.TextMuted, alpha)));
            }
        }
    }

    private void DrawPeriodWatermark(DrawingContext dc, TextEngine? textEngine, in StagePaintState s)
    {
        if (textEngine is null) return;
        var engine = s.Engine;
        if (string.IsNullOrEmpty(engine.PeriodText)) return;

        var tokens = s.Tokens;
        bool narrow = s.Width > 0.0 && s.Width < s.NarrowWidth;
        bool compact = tokens.Density == ArcDensity.Compact;
        float fontSize = narrow
            ? (compact ? 24f : 28f)
            : (compact ? 30f : 36f);

        const float baseOpacity = 0.72f;
        float rightEdge = (float)(s.Width - 4.0);
        float bottomEdge = (float)(s.Height - 8.0);

        double progress = Math.Clamp(engine.PeriodRollProgress, 0.0, 1.0);
        if (progress >= 0.999 || string.IsNullOrEmpty(engine.PreviousPeriodText))
        {
            var curr = GetLayout(textEngine, engine.PeriodText, fontSize, FontWeight.SemiBold, tabular: true, display: true, float.PositiveInfinity);
            curr.PaintDirect(
                dc,
                new Point(rightEdge - curr.Width, bottomEdge - curr.Height),
                new Paint(WithAlpha(tokens.TextMuted, baseOpacity)));
            return;
        }

        // Smooth cubic ease-out for Roll / Crossfade
        double inv = 1.0 - progress;
        double ease = 1.0 - inv * inv * inv;
        int dir = engine.PeriodDirection;
        bool roll = s.MotionLevel == ArcMotionLevel.Full;

        // Outgoing period
        var prev = GetLayout(textEngine, engine.PreviousPeriodText!, fontSize, FontWeight.SemiBold, tabular: true, display: true, float.PositiveInfinity);
        float prevAlpha = (float)((1.0 - ease) * baseOpacity);
        if (prevAlpha > 0.01f)
        {
            float dy = roll ? (float)(-dir * ease * 14.0) : 0f;
            float px = rightEdge - prev.Width;
            float py = bottomEdge - prev.Height + dy;
            PaintWatermarkRun(dc, prev, px, py, tokens.TextMuted, prevAlpha, roll ? (float)(ease * 2.5) : 0f);
        }

        // Incoming period
        var next = GetLayout(textEngine, engine.PeriodText, fontSize, FontWeight.SemiBold, tabular: true, display: true, float.PositiveInfinity);
        float nextAlpha = (float)(ease * baseOpacity);
        if (nextAlpha > 0.01f)
        {
            float dy = roll ? (float)(dir * (1.0 - ease) * 14.0) : 0f;
            float nx = rightEdge - next.Width;
            float ny = bottomEdge - next.Height + dy;
            PaintWatermarkRun(dc, next, nx, ny, tokens.TextMuted, nextAlpha, roll ? (float)((1.0 - ease) * 2.5) : 0f);
        }
    }

    private static void PaintWatermarkRun(
        DrawingContext dc,
        TextLayout layout,
        float x,
        float y,
        Color color,
        float alpha,
        float blurSigma)
    {
        if (blurSigma >= 0.4f)
        {
            int idx = Math.Clamp((int)MathF.Round(blurSigma * 2f) - 1, 0, s_rollBlurs.Length - 1);
            var bounds = new Rect(x - 4f, y - 4f, layout.Width + 8f, layout.Height + 8f);
            dc.PushLayer(new LayerOptions(alpha, BlendMode.SrcOver, bounds, s_rollBlurs[idx]));
            layout.Paint(dc, new Point(x, y), new Paint(color));
            dc.PopLayer();
        }
        else
        {
            layout.PaintDirect(dc, new Point(x, y), new Paint(WithAlpha(color, alpha)));
        }
    }

    private void DrawRows(DrawingContext dc, TextEngine? textEngine, in StagePaintState s)
    {
        var tokens = s.Tokens;
        var engine = s.Engine;
        EnsureRowStates(engine.ItemCount);

        double width = s.Width;
        double barHeight = s.BarHeight;
        double pitch = barHeight + s.BarGap;
        double plotTop = PlotTopFor(s.AxisHeight);
        double plotLeft = PlotLeftFor(width, s.NarrowWidth);
        double plotWidth = PlotWidthFor(width, s.NarrowWidth);
        bool narrow = width > 0.0 && width < s.NarrowWidth;
        double radius = s.BarRadius;
        int bars = Math.Min(s.BarCount, engine.ItemCount);
        double clipH = bars * pitch - s.BarGap + 4.0;
        float sm = (float)tokens.TypeSM;

        dc.Save();
        dc.ClipRect(new Rect(-2f, (float)(plotTop - 2.0), (float)(width + 4.0), (float)Math.Max(0.0, clipH)));

        var order = engine.Order;
        // Draw bottom rank first so a climbing bar slides OVER the ones it passes
        for (int r = order.Length - 1; r >= 0; r--)
        {
            int item = order[r];
            double opacity = engine.Presence[item] * engine.Dim[item];
            if (opacity <= 0.004)
            {
                continue;
            }
            double y = plotTop + engine.Row[item] * pitch;
            if (y >= plotTop + bars * pitch)
            {
                continue;
            }

            double ratio = engine.Domain > 0.0 ? engine.Shown[item] / engine.Domain : 0.0;
            double barWidth = Math.Clamp(ratio, 0.0, 1.0) * plotWidth;
            Color color = ColorOf(engine, tokens, item);

            if (barWidth >= 0.5)
            {
                float end = (float)Math.Min(radius, barWidth);
                var barRR = new RoundRect(new Rect((float)plotLeft, (float)y, (float)barWidth, (float)barHeight), 0f, end, end, 0f);
                dc.FillRoundRect(barRR, WithAlpha(color, opacity));
            }

            // While another bar slides past, this row's labels step back smoothly
            double labelAlpha = opacity * LabelOpacity(engine.Row, engine.Presence, order, r);
            if (labelAlpha <= 0.004 || textEngine is null)
            {
                continue;
            }

            var rowState = _rows[item];
            bool strong = item == s.HighlightItem || item == s.ReadingItem;
            Color nameColor = WithAlpha(strong ? tokens.Foreground : tokens.TextSecondary, labelAlpha);
            FontWeight nameWeight = strong ? FontWeight.SemiBold : FontWeight.Normal;
            Color valueColor = WithAlpha(strong ? tokens.Foreground : tokens.TextSecondary, labelAlpha);
            FontWeight valueWeight = strong ? FontWeight.SemiBold : FontWeight.Medium;

            float nameMaxW = narrow
                ? (float)Math.Max(40.0, width * 0.6)
                : (float)Math.Max(20.0, _nameColumn - NameGap);

            var nameLayout = GetLayout(textEngine, engine.Items[item].Label, sm, nameWeight, tabular: false, display: false, nameMaxW);
            string valueStr = GetRowValueString(engine, item, s.HasCustomValueFormatter, s.FormatValue);
            var valueLayout = GetLayout(textEngine, valueStr, sm, valueWeight, tabular: true, display: false, float.PositiveInfinity);

            float nameY = (float)(y + (barHeight - nameLayout.Height) * 0.5);
            float valueY = (float)(y + (barHeight - valueLayout.Height) * 0.5);

            if (narrow)
            {
                double nameW = nameLayout.Width;
                // Hysteresis (±4px) so names near the edge never flicker in and out
                bool fits = barWidth >= nameW + InsidePadding * 2.0 + (rowState.NameInside ? -4.0 : 4.0);
                rowState.NameInside = fits;
                if (fits)
                {
                    Color onBar = WithAlpha(OnBarColor(color), labelAlpha);
                    var onBarLayout = GetLayout(
                        textEngine,
                        engine.Items[item].Label,
                        sm,
                        strong ? FontWeight.SemiBold : FontWeight.Medium,
                        tabular: false,
                        display: false,
                        nameMaxW);
                    onBarLayout.PaintDirect(dc, new Point((float)(plotLeft + InsidePadding), nameY), new Paint(onBar));
                    float vx = ClampValueX(plotLeft + barWidth + ValueGap, valueLayout.Width, width);
                    valueLayout.PaintDirect(dc, new Point(vx, valueY), new Paint(valueColor));
                }
                else
                {
                    double nx = plotLeft + barWidth + ValueGap;
                    nameLayout.PaintDirect(dc, new Point((float)nx, nameY), new Paint(nameColor));
                    float vx = ClampValueX(nx + nameW + ValueGap, valueLayout.Width, width);
                    valueLayout.PaintDirect(dc, new Point(vx, valueY), new Paint(valueColor));
                }
            }
            else
            {
                float nx = (float)(plotLeft - NameGap - nameLayout.Width);
                nameLayout.PaintDirect(dc, new Point(nx, nameY), new Paint(nameColor));
                float vx = ClampValueX(plotLeft + barWidth + ValueGap, valueLayout.Width, width);
                valueLayout.PaintDirect(dc, new Point(vx, valueY), new Paint(valueColor));
            }
        }

        dc.Restore();
    }

    private void DrawTooltip(
        DrawingContext dc,
        TextEngine textEngine,
        ArcDesignTokens tokens,
        RaceBarEngine engine,
        IReadOnlyList<RaceBarTooltipRow> rows,
        Size size)
    {
        double presence = Math.Clamp(engine.TooltipPresence, 0.0, 1.0);
        var rect = new Rect((float)engine.TooltipX, (float)engine.TooltipY, size.Width, size.Height);
        if (rect.Width <= 2f || rect.Height <= 2f) return;

        var rr = new RoundRect(rect, (float)TooltipRadius);
        float scale = (float)(0.96 + 0.04 * presence);
        var center = rect.Center;

        bool useLayer = presence < 0.995;
        if (useLayer)
        {
            dc.PushLayer(new LayerOptions((float)presence));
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
            if (i > 0) y += TooltipRowGap;
            y += row.MarginTop;

            TextLayout? rightLayout = !string.IsNullOrEmpty(row.RightText)
                ? GetLayout(textEngine, row.RightText, row.RightSize, row.RightWeight, row.RightTabular, display: false, float.PositiveInfinity)
                : null;

            double lead = row.Swatch.HasValue ? TooltipSwatchLead : 0.0;
            double leftAvail = Math.Max(16.0, innerMax - lead - (rightLayout is not null ? rightLayout.Width + TooltipColumnGap : 0.0));
            TextLayout? leftLayout = !string.IsNullOrEmpty(row.LeftText)
                ? GetLayout(textEngine, row.LeftText, row.LeftSize, row.LeftWeight, tabular: false, display: false, (float)leftAvail)
                : null;

            double rowH = Math.Max(row.MinHeight, Math.Max(leftLayout?.Height ?? 0.0, rightLayout?.Height ?? 0.0));
            double x = rect.Left + TooltipPadX;

            if (row.Swatch is { } swatch)
            {
                float sw = (float)TooltipSwatchSize;
                var swRect = new Rect((float)x, (float)(y + (rowH - sw) * 0.5), sw, sw);
                dc.FillRoundRect(new RoundRect(swRect, 3f), swatch);
                x += TooltipSwatchLead;
            }

            if (leftLayout is not null)
            {
                leftLayout.Paint(dc, new Point((float)x, (float)(y + (rowH - leftLayout.Height) * 0.5)), new Paint(row.LeftColor));
            }

            if (rightLayout is not null)
            {
                rightLayout.Paint(
                    dc,
                    new Point((float)(rightEdge - rightLayout.Width), (float)(y + (rowH - rightLayout.Height) * 0.5)),
                    new Paint(row.RightColor));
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

    // ---- Measurement & Text Caching ------------------------------------------------------------------------

    private void SyncTextEngine(TextEngine? textEngine)
    {
        if (!ReferenceEquals(_lastTextEngine, textEngine))
        {
            _lastTextEngine = textEngine;
            _textCache.Clear();
            _prevTextCache.Clear();
            InvalidateText();
        }
    }

    private void EnsureRowStates(int itemCount)
    {
        if (_rows.Length != itemCount)
        {
            _rows = new RowState[itemCount];
            for (int i = 0; i < itemCount; i++)
            {
                _rows[i] = new RowState();
            }
        }
    }

    private void EnsureMetrics(
        TextEngine? textEngine,
        ArcDesignTokens tokens,
        RaceBarEngine engine,
        double width,
        double nameColumnWidth,
        Func<double, string> formatValue)
    {
        EnsureRowStates(engine.ItemCount);
        double largest = engine.LargestValue();
        bool same = Math.Abs(width - _measuredWidth) <= 0.5
            && Math.Abs(nameColumnWidth - _measuredNameColCap) <= 0.5
            && engine.ItemCount == _measuredItemCount
            && engine.Groups.Length == _measuredGroupCount
            && Math.Abs(largest - _measuredLargest) <= 1e-6;
        if (same)
        {
            return;
        }

        _measuredWidth = width;
        _measuredNameColCap = nameColumnWidth;
        _measuredItemCount = engine.ItemCount;
        _measuredGroupCount = engine.Groups.Length;
        _measuredLargest = largest;

        float sm = (float)tokens.TypeSM;
        float xs = (float)tokens.TypeXS;

        double widestName = 0.0;
        for (int i = 0; i < engine.ItemCount; i++)
        {
            MeasureString(textEngine, engine.Items[i].Label, sm, FontWeight.SemiBold, tabular: false, display: false, float.PositiveInfinity, out double nw, out _);
            if (nw > widestName) widestName = nw;
        }
        _nameColumn = Math.Ceiling(Math.Min(Math.Min(nameColumnWidth, width * 0.34), widestName) + NameGap);

        string largestStr = formatValue(largest);
        MeasureString(textEngine, largestStr, sm, FontWeight.SemiBold, tabular: true, display: false, float.PositiveInfinity, out double vw, out _);
        _valueColumn = Math.Ceiling(vw + ValueGap + 4.0);

        // Wrapping group legend layout
        _legend.Clear();
        double lx = 0.0;
        double ly = 0.0;
        for (int g = 0; g < engine.Groups.Length; g++)
        {
            var grp = engine.Groups[g];
            MeasureString(textEngine, grp.Label, xs, FontWeight.Normal, tabular: false, display: false, float.PositiveInfinity, out double lw, out _);
            double itemW = 16.0 + lw;
            if (lx > 0.0 && lx + itemW > width)
            {
                lx = 0.0;
                ly += LegendRowHeight;
            }
            _legend.Add(new LegendEntry
            {
                Label = grp.Label,
                Hue = g < 4 ? g : -1,
                ExplicitColor = grp.Color,
                X = lx,
                Y = ly,
            });
            lx += itemW + LegendItemGap;
        }
        _legendHeight = _legend.Count == 0 ? 0.0 : ly + LegendRowHeight + LegendBottom;
    }

    private void MeasureString(
        TextEngine? textEngine,
        string text,
        float fontSize,
        FontWeight weight,
        bool tabular,
        bool display,
        float maxWidth,
        out double width,
        out double height)
    {
        if (textEngine is not null)
        {
            var layout = GetLayout(textEngine, text, fontSize, weight, tabular, display, maxWidth);
            width = layout.Width;
            height = layout.Height;
        }
        else
        {
            width = Math.Min(text.Length * fontSize * 0.56, maxWidth);
            height = fontSize * 1.3;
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
        float quantizedW = float.IsInfinity(maxWidth) ? float.PositiveInfinity : MathF.Round(maxWidth * 2f) * 0.5f;
        var key = (text, fontSize, weight, tabular, display, quantizedW);
        if (_textCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        if (_prevTextCache.TryGetValue(key, out cached))
        {
            _textCache[key] = cached;
            return cached;
        }
        if (_textCache.Count >= MaxTextCache)
        {
            _prevTextCache.Clear();
            (_textCache, _prevTextCache) = (_prevTextCache, _textCache);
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
            MaxLines = 1,
            Ellipsis = float.IsInfinity(quantizedW) ? null : ParagraphStyle.HorizontalEllipsis,
        };
        var layout = engine.CreateLayout(text, para, quantizedW);
        _textCache[key] = layout;
        return layout;
    }

    private static float ClampValueX(double x, double valueWidth, double width)
        => (float)Math.Min(x, Math.Max(0.0, width - valueWidth));

    private static Color WithAlpha(Color color, double alpha)
        => new(color.R, color.G, color.B, (float)Math.Clamp(color.A * alpha, 0.0, 1.0));
}
