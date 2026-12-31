using System;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Shared horizontal measurements for the labels, plot, hit targets, and legend.</summary>
internal readonly record struct AgentTimelineColumns(
    bool Narrow, double LabelWidth, double Padding, double TrackRight, double MinimumPlot, double TickSpacing)
{
    internal static AgentTimelineColumns Resolve(double width, bool fit)
    {
        if (fit)
        {
            // These queries use the space between the card's two borders.
            if (width < 443) return new(true, 112, 8, 8, 180, 56);
            if (width < 523) return new(true, 132, 16, 16, 300, 56);
            return new(false, 176, 20, 20, 320, 56);
        }
        bool narrow = width < AgentTimelineLayout.NarrowWidth;
        return new(narrow, AgentTimelineLayout.LabelWidth(narrow),
            narrow ? AgentTimelineLayout.NarrowLabelLeftPadding : AgentTimelineLayout.LabelLeftPadding,
            AgentTimelineLayout.TrackRight(narrow), AgentTimelineLayout.MinPlotWidth, AgentTimelineMath.MinTickSpacing);
    }
}

/// <summary>
/// Exact measured geometry, layout helpers, and spring presets of <see cref="AgentTimeline"/>
/// (1:1 port of official <c>TKCode.Arc.AgentTimelineLayout</c> &amp; <c>AgentTimelineToken</c>).
/// </summary>
internal static class AgentTimelineLayout
{
    public const double RowHeight = 44;
    public const double TopPadding = 6;
    public const double BarTop = 14;
    public const double BarHeight = 16;
    public const double AxisHeight = 30;
    public const double SpanInset = 0.75;
    public const double SpanRadius = 5;
    public const double ActiveEdgeRadius = 1.5;
    public const double LeadingEdgeWidth = 2;
    public const double ConnectorRadius = 7;
    public const double PortRadius = 3.5;
    public const double PortRing = 1.5;
    public const double KnobRadius = 4.5;
    public const double KnobRing = 2;
    public const double KnobFocusScale = 1.3;
    public const double TickLabelTop = 9;
    public const double TickFontSize = 12;
    public const double IconSize = 11;
    public const double LabelColumnWidth = 176;
    public const double NarrowLabelColumnWidth = 132;
    public const double LabelLeftPadding = 20;
    public const double NarrowLabelLeftPadding = 16;
    public const double TrackLeftPadding = 12;
    public const double TrackRightPadding = 24;
    public const double NarrowTrackRightPadding = 16;
    public const double MinPlotWidth = 300;
    public const double NarrowWidth = 520;
    public const double MaxCardWidth = 744;
    public const double ShineWidth = 28;
    public const double ShinePeriod = 1.5;
    public const double ShineSweep = 1.05;
    public const double CardGap = 8;
    public const double CardOffset = 12.75;
    public const double CardMargin = 8;
    public const double HoverCardWidth = 280;
    public const double HoverCardPadX = 14;
    public const double HoverCardPadY = 12;
    public const double HoverCardRowGap = 3;
    public const double HoverCardRadius = 18;
    public const double FollowMargin = 80;
    public const double FollowCooldown = 2.5;

    // Cubic Bezier approximation constant for 90-degree circular arcs
    private const float Kappa = 0.5522847498f;

    /// <summary>Smooth critically-damped spring for axis growth &amp; card height (VisualDuration=0.4s, Bounce=0).</summary>
    public static readonly SpringSpec SmoothSpring = ArcMotionPresets.Smooth;

    /// <summary>Critically-damped glide spring for card repositioning between spans (VisualDuration=0.26s, Bounce=0).</summary>
    public static readonly SpringSpec GlideSpring = SpringSpec.FromVisual(0.26, 0);

    public static readonly string[] UiFonts = ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    public static readonly string[] DisplayFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    public static double RowTop(int row) => TopPadding + row * RowHeight;

    public static double BarY(int row) => RowTop(row) + BarTop;

    public static double BarBottom(int row) => BarY(row) + BarHeight;

    public static double BarCenter(int row) => BarY(row) + BarHeight * 0.5;

    /// <summary>The height of the rows (where the axis starts).</summary>
    public static double RowsHeight(int rows) => TopPadding + Math.Max(0, rows) * RowHeight;

    public static double PlotHeight(int rows) => RowsHeight(rows) + AxisHeight;

    /// <summary>A span's drawn box from <paramref name="start"/> to <paramref name="end"/> seconds.</summary>
    public static Rect SpanRect(double start, double end, double scale, int row)
    {
        double x = start * scale + SpanInset;
        double w = Math.Max(0.0, (end - start) * scale - 2.0 * SpanInset);
        return new Rect((float)x, (float)BarY(row), (float)w, (float)BarHeight);
    }

    /// <summary>The label column's width.</summary>
    public static double LabelWidth(bool narrow) => narrow ? NarrowLabelColumnWidth : LabelColumnWidth;

    /// <summary>The track's right padding.</summary>
    public static double TrackRight(bool narrow) => narrow ? NarrowTrackRightPadding : TrackRightPadding;

    /// <summary>The space the plot has inside a container whose inner width is <paramref name="inner"/> (before the 300 px floor).</summary>
    public static double AvailablePlotWidth(double inner, bool narrow)
        => inner - LabelWidth(narrow) - TrackLeftPadding - TrackRight(narrow);

    /// <summary>The plot's width: what the container leaves, but never under 300 px (the plot scrolls then).</summary>
    public static double PlotWidth(double inner, bool narrow) => Math.Max(MinPlotWidth, AvailablePlotWidth(inner, narrow));

    /// <summary>
    /// Where the shine's 28 px band starts relative to the span's left edge, <paramref name="phase"/> seconds into its
    /// 1.5 s cycle: sweeps from -28 px to width in the first 1.05 s on InOut ease, then rests for 0.45 s.
    /// </summary>
    public static double ShineOffset(double phase, double width)
    {
        double p = phase % ShinePeriod;
        if (p < 0.0) p += ShinePeriod;
        if (p >= ShineSweep) return width;
        double eased = AgentTimelineMath.EaseInOut(p / ShineSweep);
        return -ShineWidth + eased * (width + ShineWidth);
    }

    /// <summary>
    /// Writes a handoff's rounded elbow into <paramref name="pb"/>:
    /// dispatch drops from (x, top) and turns right with a 7 px quarter-arc into the lower span's start;
    /// result leaves the lower span's end and turns up with a 7 px quarter-arc to (x, top).
    /// </summary>
    public static VectorPath BuildElbowPath(PathBuilder pb, bool dispatch, double x, double top, double middle, double end)
    {
        pb.Clear();
        double radius = ConnectorRadius;
        if (dispatch)
        {
            double right = double.IsFinite(end) ? Math.Max(end, x) : x + radius;
            radius = Math.Max(0.0, Math.Min(radius, Math.Min(right - x, middle - top)));
            float fx = (float)x;
            float ftop = (float)top;
            float fmid = (float)middle;
            float fr = (float)radius;
            float fright = (float)right;

            pb.MoveTo(fx, ftop);
            pb.LineTo(fx, fmid - fr);
            if (fr > 0.01f)
            {
                float k = fr * Kappa;
                pb.CubicTo(
                    new Point(fx, fmid - fr + k),
                    new Point(fx + fr - k, fmid),
                    new Point(fx + fr, fmid));
            }
            pb.LineTo(fright, fmid);
            return pb.ToPath();
        }
        else
        {
            double left = double.IsFinite(end) ? Math.Min(end, x) : x - radius;
            radius = Math.Max(0.0, Math.Min(radius, Math.Min(x - left, middle - top)));
            float fx = (float)x;
            float ftop = (float)top;
            float fmid = (float)middle;
            float fr = (float)radius;
            float fleft = (float)left;

            pb.MoveTo(fleft, fmid);
            pb.LineTo(fx - fr, fmid);
            if (fr > 0.01f)
            {
                float k = fr * Kappa;
                pb.CubicTo(
                    new Point(fx - fr + k, fmid),
                    new Point(fx, fmid - fr + k),
                    new Point(fx, fmid - fr));
            }
            pb.LineTo(fx, ftop);
            return pb.ToPath();
        }
    }
}

/// <summary>Pre-computed OKLab/OKLCH colors for one agent row (zero allocations on paint).</summary>
internal sealed class AgentTimelineRowPalette
{
    public AgentTimelineRowPalette(Color color, Color surface, Color foreground, double tint, double hoverTint)
    {
        Solid = color;
        Thinking = Oklch.MixOklab(surface, color, tint);
        ThinkingHover = Oklch.MixOklab(surface, color, hoverTint);
        ToolHover = Oklch.MixOklab(color, foreground, 0.14);
        ToolEdge = Oklch.MixOklab(color, foreground, 0.30);
        WaitingFill = Oklch.MixOklab(surface, color, 0.05);
        Hatch = Oklch.WithAlpha(color, 0.30);
        WaitingInset = Oklch.WithAlpha(color, 0.24);
        Connector = color;
    }

    public Color Solid { get; }
    public Color Thinking { get; }
    public Color ThinkingHover { get; }
    public Color ToolHover { get; }
    public Color ToolEdge { get; }
    public Color WaitingFill { get; }
    public Color Hatch { get; }
    public Color WaitingInset { get; }
    public Color Connector { get; }
}

/// <summary>
/// Full OKLCH/OKLab theme palette for <see cref="AgentTimeline"/>, computed once per theme change.
/// </summary>
internal sealed class AgentTimelinePalette
{
    public static readonly Stroke Stroke1 = new(1f);
    public static readonly Stroke ConnectorStroke = new(1f, StrokeCap.Round, StrokeJoin.Round);
    public static readonly Stroke ConnectorHighlightStroke = new(1.4f, StrokeCap.Round, StrokeJoin.Round);
    public static readonly Stroke FocusStroke = new(2f, StrokeCap.Round, StrokeJoin.Round);
    public static readonly Stroke IconStroke24 = new(2f, StrokeCap.Round, StrokeJoin.Round);
    public static readonly Stroke PlaySolidStroke24 = new(1.75f, StrokeCap.Round, StrokeJoin.Round);

    public AgentTimelinePalette(ArcDesignTokens tokens)
    {
        IsDark = tokens.IsDark;
        Surface = tokens.Surface;
        CardSurface = tokens.IsDark ? tokens.SurfaceRaised : tokens.Surface;
        Foreground = tokens.Foreground;
        Neutral = tokens.TextSecondary;
        Muted = tokens.TextMuted;
        Border = tokens.Border;
        Grid = tokens.BorderSubtle;
        Danger = tokens.Danger;
        Success = tokens.Success;
        Accent = tokens.Accent;
        Focus = tokens.FocusRing;
        Series = [tokens.Series1, tokens.Series2, tokens.Series3, tokens.Series4];
        ThinkingTint = tokens.IsDark ? 0.34 : 0.24;
        ThinkingHoverTint = tokens.IsDark ? 0.44 : 0.34;

        FailedFill = Oklch.MixOklab(Surface, Danger, 0.14);
        FailedInset = Oklch.WithAlpha(Danger, 0.55);
        LegendThinking = Oklch.MixOklab(Surface, Neutral, 0.28);
        LegendHatch = Oklch.WithAlpha(Neutral, 0.40);
        LegendInset = Oklch.WithAlpha(Neutral, 0.30);
        CardShadowColor = Oklch.WithAlpha(Color.Black, tokens.IsDark ? 0.42 : 0.12);

        ShineStops =
        [
            new GradientStop(0f, new Color(1f, 1f, 1f, 0f)),
            new GradientStop(0.5f, new Color(1f, 1f, 1f, 0.62f)),
            new GradientStop(1f, new Color(1f, 1f, 1f, 0f)),
        ];
        ShinePaint = new Paint(new LinearGradientBrush(new Point(0f, 0f), new Point((float)AgentTimelineLayout.ShineWidth, 0f), ShineStops));
    }

    public bool IsDark { get; }
    public Color Surface { get; }
    public Color CardSurface { get; }
    public Color Foreground { get; }
    public Color Neutral { get; }
    public Color Muted { get; }
    public Color Border { get; }
    public Color Grid { get; }
    public Color Danger { get; }
    public Color Success { get; }
    public Color Accent { get; }
    public Color Focus { get; }
    public Color[] Series { get; }
    public double ThinkingTint { get; }
    public double ThinkingHoverTint { get; }

    public Color FailedFill { get; }
    public Color FailedInset { get; }
    public Color LegendThinking { get; }
    public Color LegendHatch { get; }
    public Color LegendInset { get; }
    public Color CardShadowColor { get; }
    public GradientStop[] ShineStops { get; }
    public Paint ShinePaint { get; }

    /// <summary>Default color of row: neutral for orchestrator (row 0), then series 1..4 cycling.</summary>
    public Color DefaultColor(int row)
        => row <= 0 || Series.Length == 0 ? Neutral : Series[(row - 1) % Series.Length];

    /// <summary>Builds the OKLab/OKLCH palette for one agent row.</summary>
    public AgentTimelineRowPalette Row(int row, AgentTimelineAgent agent)
        => new(agent.Color ?? DefaultColor(row), Surface, Foreground, ThinkingTint, ThinkingHoverTint);
}

/// <summary>Cached vector glyphs and SVG documents for <see cref="AgentTimeline"/> (zero allocations on paint).</summary>
internal static class AgentTimelineIcons
{
    private const string CornerUpLeftPathData = "M20 20v-7a4 4 0 0 0-4-4H4 M9 14 4 9l5-5";

    /// <summary>Lucide corner-up-left (24x24, stroked): work handed back to another agent.</summary>
    public static SvgDocument CornerUpLeft { get; } = SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"" + CornerUpLeftPathData + "\"/></svg>");

    /// <summary>24x24 CircleX vector path for failed tool spans (drawn at 11 px inside span bars).</summary>
    public static VectorPath CircleX24 { get; } = BuildCircleX24();

    /// <summary>24x24 RotateCw vector path for retried tool spans (drawn at 11 px inside span bars).</summary>
    public static VectorPath RotateCw24 { get; } = BuildRotateCw24();

    /// <summary>24x24 solid Play triangle path (filled + 1.75 px round stroke, 1:1 with AgentTimelineSolidGlyph).</summary>
    public static VectorPath PlaySolid24 { get; } = BuildPlaySolid24();

    /// <summary>24x24 solid Pause bars path (filled + 1.75 px round stroke, 1:1 with AgentTimelineSolidGlyph).</summary>
    public static VectorPath PauseSolid24 { get; } = BuildPauseSolid24();

    private static VectorPath BuildCircleX24()
    {
        var pb = new PathBuilder();
        pb.AddEllipse(new Rect(2f, 2f, 20f, 20f));
        pb.MoveTo(15f, 9f);
        pb.LineTo(9f, 15f);
        pb.MoveTo(9f, 9f);
        pb.LineTo(15f, 15f);
        return pb.ToPath();
    }

    private static VectorPath BuildRotateCw24()
    {
        var pb = new PathBuilder();
        // 300-degree clockwise arc centered at (12, 12), radius 9, ending near (21, 8)
        const int segs = 24;
        float startAngle = 0f; // 3 o'clock (21, 12)
        float sweep = MathF.PI * 1.78f;
        for (int i = 0; i <= segs; i++)
        {
            float a = startAngle + sweep * (i / (float)segs);
            float x = 12f + MathF.Cos(a) * 9f;
            float y = 12f + MathF.Sin(a) * 9f;
            if (i == 0) pb.MoveTo(x, y);
            else pb.LineTo(x, y);
        }
        // Arrowhead at top-right (21, 3 -> 21, 8 -> 16, 8)
        pb.MoveTo(21f, 3f);
        pb.LineTo(21f, 8f);
        pb.LineTo(16f, 8f);
        return pb.ToPath();
    }

    private static VectorPath BuildPlaySolid24()
    {
        var pb = new PathBuilder();
        pb.MoveTo(6f, 4.5f);
        pb.LineTo(19.5f, 12f);
        pb.LineTo(6f, 19.5f);
        pb.Close();
        return pb.ToPath();
    }

    private static VectorPath BuildPauseSolid24()
    {
        var pb = new PathBuilder();
        pb.AddRoundRect(new RoundRect(new Rect(6f, 4f, 4f, 16f), 1f));
        pb.AddRoundRect(new RoundRect(new Rect(14f, 4f, 4f, 16f), 1f));
        return pb.ToPath();
    }
}
