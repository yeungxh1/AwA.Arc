using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.AdvancedCharts;

/// <summary>A node as drawn on the canvas: morph endpoints and current-frame pose.</summary>
internal sealed class SankeyNodeDrawItem
{
    public required string Id;
    public required string Label;
    public int Column;
    public Color? ExplicitColor;
    public SankeyNodePose From;
    public SankeyNodePose To;
    public SankeyNodePose Drawn;
}

/// <summary>A ribbon as drawn on the canvas, with cached vector paths and particle plan.</summary>
internal sealed class SankeyLinkDrawItem
{
    public required string Key;
    public int SourceColumn;
    public int TargetColumn;
    public Color? SourceExplicitColor;
    public Color? TargetExplicitColor;
    public SankeyLinkPose From;
    public SankeyLinkPose To;
    public SankeyLinkPose Drawn;
    public VectorPath? FillPath;
    public int FillStamp = -1;
    public VectorPath? BandPath;
    public int BandStamp = -1;
    public int Particles;
    public double Speed;
    public double Seed;
}

/// <summary>One row of the floating tabular tooltip matching <c>TKCode.Arc</c>'s <c>ChartsBTooltip</c>.</summary>
internal sealed class SankeyTooltipRow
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
    public double MarginTop { get; init; }
    public double MinHeight { get; init; }
}

/// <summary>
/// Zero-allocation per-frame vector, particle &amp; typography renderer for <see cref="SankeyFlow"/>
/// on AwAUI's <see cref="DrawingSurface"/>, reproducing <c>TKCode.Arc</c>'s <c>SankeyFlow.Render.cs</c>
/// and <c>ChartsBTooltip.cs</c> 1:1.
/// </summary>
internal sealed class SankeyFlowRenderer
{
    public const double DimmedOpacity = 0.3;
    public const double LabelGap = 8.0;
    public const double RibbonAlpha = 0.34;
    public const double BandAlpha = 0.36;
    public const int ParticleLevels = 3;
    public const double ParticleTextMargin = 3.0;
    public const double GoldenRatio = 0.6180339887498949;
    public const double PlasticRatio = 0.7548776662466927;
    public const double Inset = 3.0;

    public const double TooltipPadX = 12.0;
    public const double TooltipPadY = 10.0;
    public const double TooltipMinWidth = 170.0;
    public const double TooltipMaxWidth = 240.0;
    public const double TooltipRadius = 14.0;
    public const double TooltipRowGap = 2.0;
    public const double TooltipColumnGap = 12.0;

    private static readonly double[] s_particleAlpha = [0.3, 0.65, 0.95];
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly Stroke s_focusRingStroke = new(2.0f);
    private static readonly Stroke s_tooltipBorderStroke = new(1.0f);

    // ShadowFloating tokens matching ArcDesignTokens (light & dark)
    private static readonly BoxShadow s_floatingShadowLight1 = new(0f, 16f, 36f, 0f, Color.FromRgba(0, 0, 0, 26));
    private static readonly BoxShadow s_floatingShadowLight2 = new(0f, 3f, 10f, 0f, Color.FromRgba(0, 0, 0, 12));
    private static readonly BoxShadow s_floatingShadowDark = new(0f, 18f, 42f, 0f, Color.FromRgba(0, 0, 0, 87));

    private TextEngine? _lastTextEngine;
    private readonly Dictionary<(string Text, float FontSize, FontWeight Weight, bool Tabular, float MaxWidth), TextLayout> _textCache = new();
    private readonly List<Rect> _particleKeepOut = [];
    private readonly List<Rect> _headerKeepOut = [];
    private readonly List<PreparedLabel> _preparedLabels = [];
    private CircleInstance[] _particleScratch = [];

    private readonly record struct FlowCacheKey(
        int PoseStamp,
        int TraceStamp,
        float Width,
        float Height,
        ArcDesignTokens Tokens,
        double NodeRadius,
        bool Upright,
        double Dim,
        double Pour,
        bool HasTrace);

    private readonly record struct LabelPrepKey(
        int PoseStamp,
        float Width,
        float Height,
        ArcDesignTokens Tokens,
        bool Upright,
        double NodeThickness,
        SankeyFlowModel Model,
        IReadOnlyList<string>? Columns,
        Func<double, string> FormatValue);

    private readonly record struct LabelDisplayCacheKey(
        int PoseStamp,
        int TraceStamp,
        float Width,
        float Height,
        ArcDesignTokens Tokens,
        bool Upright,
        double Dim,
        bool HasTrace,
        SankeyFlowModel Model,
        IReadOnlyList<string>? Columns,
        Func<double, string> FormatValue);

    private DisplayList? _flowCache;
    private FlowCacheKey _flowCacheKey;
    private DisplayList? _labelDisplayCache;
    private LabelDisplayCacheKey _labelDisplayCacheKey;
    private bool _hasLabelPrepCache;
    private LabelPrepKey _labelPrepKey;

    public void ReleaseCaches()
    {
        _flowCache = null;
        _labelDisplayCache = null;
        _hasLabelPrepCache = false;
    }

    private readonly record struct PreparedLabel(
        int NodeIndex,
        TextLayout Name,
        Point NameAt,
        TextLayout? Value,
        Point ValueAt);

    public int ParticleKeepOutCount => _particleKeepOut.Count;
    public int HeaderKeepOutCount => _headerKeepOut.Count;

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required SankeyFlowModel Model { get; init; }
        public required SankeyFlowPlacement? Placement { get; init; }
        public required IReadOnlyList<SankeyNodeDrawItem> NodeItems { get; init; }
        public required IReadOnlyList<SankeyLinkDrawItem> LinkItems { get; init; }
        public required IReadOnlyList<string>? Columns { get; init; }
        public required Func<double, string> FormatValue { get; init; }
        public required string EmptyLabel { get; init; }
        public required Rect SurfaceBox { get; init; }
        public required bool Upright { get; init; }
        public required double NodeThickness { get; init; }
        public required double NodeRadius { get; init; }
        public required double ParticleRadius { get; init; }
        public required int PoseStamp { get; init; }
        public required int TraceStamp { get; init; }
        public required SankeyFlowTrace? ActiveTrace { get; init; }
        public required bool HasTracedTarget { get; init; }
        public required double Dim { get; init; }
        public required double Pour { get; init; }
        public required bool IsAnimatingFlow { get; init; }
        public required bool DrawParticles { get; init; }
        public required double ParticleClock { get; init; }
        public required bool ShowFocusRing { get; init; }
        public required int KeyNode { get; init; }
        public required IReadOnlyList<SankeyTooltipRow> TooltipRows { get; init; }
        public required Point TooltipOrigin { get; init; }
        public required Size TooltipSize { get; init; }
        public required double TooltipPresence { get; init; }
    }

    public static Color SeriesColor(ArcDesignTokens tokens, int index) => ((((index % 4) + 4) % 4)) switch
    {
        0 => tokens.Series1,
        1 => tokens.Series2,
        2 => tokens.Series3,
        _ => tokens.Series4,
    };

    public static Color ResolveNodeColor(ArcDesignTokens tokens, int column, Color? explicitColor)
        => explicitColor ?? SeriesColor(tokens, column);

    public static Point At(bool upright, double main, double cross)
        => upright ? new Point((float)cross, (float)main) : new Point((float)main, (float)cross);

    public static Rect RectOf(bool upright, in SankeyNodePose pose)
        => upright
            ? new Rect((float)pose.Cross, (float)pose.Main, (float)pose.Extent, (float)pose.Thickness)
            : new Rect((float)pose.Main, (float)pose.Cross, (float)pose.Thickness, (float)pose.Extent);

    public static void SampleParticle(
        in SankeyLinkPose pose,
        double seed,
        double speed,
        int particle,
        double clock,
        double spread,
        out double main,
        out double cross,
        out int level)
    {
        double t = (seed + particle * GoldenRatio + clock * speed) % 1.0;
        if (t < 0.0) t += 1.0;
        double latRaw = (seed * 7.0 + particle * PlasticRatio) % 1.0;
        if (latRaw < 0.0) latRaw += 1.0;
        double lateral = (latRaw - 0.5) * spread;
        main = pose.MainAt(t);
        cross = pose.CrossAt(t) + lateral;
        double edge = Math.Min(t, 1.0 - t);
        level = edge < 0.04 ? 0 : edge < 0.1 ? 1 : 2;
    }

    public static bool IsKeptOut(List<Rect> keepOut, Point point)
    {
        for (int i = 0; i < keepOut.Count; i++)
        {
            if (keepOut[i].Contains(point))
            {
                return true;
            }
        }
        return false;
    }

    public static VectorPath BuildRibbonPath(bool upright, in SankeyLinkPose pose, double thick)
    {
        double half = thick * 0.5;
        double reach = pose.Reach;
        var pb = new PathBuilder();
        pb.MoveTo(At(upright, pose.M0, pose.C0 - half));
        pb.CubicTo(
            At(upright, pose.M0 + reach, pose.C0 - half),
            At(upright, pose.M1 - reach, pose.C1 - half),
            At(upright, pose.M1, pose.C1 - half));
        pb.LineTo(At(upright, pose.M1, pose.C1 + half));
        pb.CubicTo(
            At(upright, pose.M1 - reach, pose.C1 + half),
            At(upright, pose.M0 + reach, pose.C0 + half),
            At(upright, pose.M0, pose.C0 + half));
        pb.Close();
        return pb.ToPath();
    }

    public Size MeasureTooltip(TextEngine? textEngine, IReadOnlyList<SankeyTooltipRow> rows)
    {
        if (rows.Count == 0)
        {
            return default;
        }
        double innerMax = TooltipMaxWidth - TooltipPadX * 2.0;
        double maxRowW = 0.0;
        double totalH = 0.0;

        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            double rightW = 0.0;
            double rightH = 0.0;
            if (!string.IsNullOrEmpty(row.RightText))
            {
                if (textEngine is not null)
                {
                    var rl = GetLayout(textEngine, row.RightText, row.RightSize, row.RightWeight, row.RightTabular, float.PositiveInfinity);
                    rightW = rl.Width;
                    rightH = rl.Height;
                }
                else
                {
                    rightW = row.RightText.Length * row.RightSize * 0.56;
                    rightH = row.RightSize * 1.3;
                }
            }

            double leftAvail = Math.Max(16.0, innerMax - (rightW > 0.0 ? rightW + TooltipColumnGap : 0.0));
            double leftW = 0.0;
            double leftH = 0.0;
            if (!string.IsNullOrEmpty(row.LeftText))
            {
                if (textEngine is not null)
                {
                    var ll = GetLayout(textEngine, row.LeftText, row.LeftSize, row.LeftWeight, tabular: false, (float)leftAvail);
                    leftW = Math.Min(ll.Width, leftAvail);
                    leftH = ll.Height;
                }
                else
                {
                    leftW = Math.Min(row.LeftText.Length * row.LeftSize * 0.54, leftAvail);
                    leftH = row.LeftSize * 1.3;
                }
            }

            double rowW = leftW + (rightW > 0.0 ? TooltipColumnGap + rightW : 0.0);
            if (rowW > maxRowW) maxRowW = rowW;
            double rowH = Math.Max(row.MinHeight, Math.Max(leftH, rightH));
            totalH += (i > 0 ? TooltipRowGap : 0.0) + row.MarginTop + rowH;
        }

        double width = Math.Clamp(maxRowW + TooltipPadX * 2.0, TooltipMinWidth, TooltipMaxWidth);
        double height = totalH + TooltipPadY * 2.0;
        return new Size((float)width, (float)height);
    }

    public void Render(DrawingContext dc, TextEngine textEngine, in PaintState state)
    {
        if (!ReferenceEquals(_lastTextEngine, textEngine))
        {
            _lastTextEngine = textEngine;
            _textCache.Clear();
            ReleaseCaches();
        }

        float width = state.SurfaceBox.Width;
        float height = state.SurfaceBox.Height;
        if (width <= 1f || height <= 1f)
        {
            return;
        }

        if (state.Model.IsEmpty && state.LinkItems.Count == 0)
        {
            ReleaseCaches();
            _headerKeepOut.Clear();
            _particleKeepOut.Clear();
            _preparedLabels.Clear();
            if (!string.IsNullOrEmpty(state.EmptyLabel))
            {
                var emptyLayout = GetLayout(textEngine, state.EmptyLabel, (float)state.Tokens.TypeSM, FontWeight.Normal, tabular: false, MathF.Max(20f, width - 16f));
                emptyLayout.Paint(
                    dc,
                    new Point((width - emptyLayout.Width) * 0.5f, (height - emptyLayout.Height) * 0.5f),
                    new Paint(state.Tokens.TextMuted));
            }
            return;
        }

        if (state.Placement is null)
        {
            return;
        }

        double dim = Math.Clamp(state.Dim, 0.0, 1.0);
        double pour = Math.Clamp(state.Pour, 0.0, 1.0);
        var trace = dim > 0.001 ? state.ActiveTrace : null;

        // 1. Prepare node labels & keep-out rects (cached across settled 60fps particle frames).
        var prepKey = new LabelPrepKey(
            state.PoseStamp,
            width,
            height,
            state.Tokens,
            state.Upright,
            state.NodeThickness,
            state.Model,
            state.Columns,
            state.FormatValue);
        if (state.IsAnimatingFlow || !_hasLabelPrepCache || _labelPrepKey != prepKey)
        {
            _headerKeepOut.Clear();
            _particleKeepOut.Clear();
            _preparedLabels.Clear();
            PrepareNodeLabels(textEngine, state);
            if (state.Upright)
            {
                CollectUprightHeaderKeepOuts(textEngine, state);
            }
            _labelPrepKey = prepKey;
            _hasLabelPrepCache = !state.IsAnimatingFlow;
            _labelDisplayCache = null;
        }

        // 2-5. Base gradient ribbons + poured accent trace bands + rounded node bars.
        // Cached in a DPI-independent DisplayList when settled so 60fps particle frames do zero gradient allocations.
        if (!TryDrawCachedFlow(dc, state, trace, dim, pour, width, height))
        {
            DrawFlowContent(dc, state, trace, dim, pour);
        }

        // 6. Continuous drifting particles along ribbons, skipping every text keep-out rectangle.
        if (state.DrawParticles)
        {
            DrawParticles(dc, state);
        }

        // 7-8. Crisp stage headers + in-diagram node labels & values (cached in a DisplayList when settled so
        // 60fps particle frames replay all glyph runs in O(1) without growing the frame command buffer!).
        if (!TryDrawCachedLabels(dc, textEngine, state, trace, dim, width, height))
        {
            DrawHeaders(dc, textEngine, state);
            DrawPreparedNodeLabels(dc, state, trace, dim);
        }

        // 9. Keyboard focus ring on the currently focused node bar.
        if (state.ShowFocusRing && state.KeyNode >= 0 && state.KeyNode < state.NodeItems.Count)
        {
            var ringRect = RectOf(state.Upright, state.NodeItems[state.KeyNode].Drawn).Inflate(3f);
            dc.StrokeRoundRect(new RoundRect(ringRect, (float)(state.NodeRadius + 3.0)), state.Tokens.FocusRing, s_focusRingStroke);
        }

        // 10. Floating tabular tooltip with ShadowFloating on top of everything.
        if (state.TooltipPresence > 0.001 && state.TooltipRows.Count > 0)
        {
            DrawTooltip(dc, textEngine, state);
        }
    }

    private void DrawFlowContent(DrawingContext dc, in PaintState state, SankeyFlowTrace? trace, double dim, double pour)
    {
        DrawRibbons(dc, state, dim);
        if (trace is not null)
        {
            DrawTraceBands(dc, state, trace, dim, pour);
        }
        DrawNodes(dc, state, trace, dim, pour);
    }

    private bool TryDrawCachedFlow(
        DrawingContext dc,
        in PaintState state,
        SankeyFlowTrace? trace,
        double dim,
        double pour,
        float width,
        float height)
    {
        if (state.IsAnimatingFlow)
        {
            _flowCache = null;
            return false;
        }

        var key = new FlowCacheKey(
            state.PoseStamp,
            state.TraceStamp,
            width,
            height,
            state.Tokens,
            state.NodeRadius,
            state.Upright,
            dim,
            pour,
            trace is not null);
        if (_flowCache is null || _flowCacheKey != key)
        {
            using var rec = new DrawingContext(2048);
            DrawFlowContent(rec, state, trace, dim, pour);
            _flowCache = rec.Finish();
            _flowCacheKey = key;
        }

        dc.DrawDisplayList(_flowCache);
        return true;
    }

    private bool TryDrawCachedLabels(
        DrawingContext dc,
        TextEngine textEngine,
        in PaintState state,
        SankeyFlowTrace? trace,
        double dim,
        float width,
        float height)
    {
        if (state.IsAnimatingFlow)
        {
            _labelDisplayCache = null;
            return false;
        }

        var key = new LabelDisplayCacheKey(
            state.PoseStamp,
            state.TraceStamp,
            width,
            height,
            state.Tokens,
            state.Upright,
            dim,
            trace is not null,
            state.Model,
            state.Columns,
            state.FormatValue);
        if (_labelDisplayCache is null || _labelDisplayCacheKey != key)
        {
            using var rec = new DrawingContext(2048);
            DrawHeaders(rec, textEngine, state);
            DrawPreparedNodeLabels(rec, state, trace, dim);
            _labelDisplayCache = rec.Finish();
            _labelDisplayCacheKey = key;
        }

        dc.DrawDisplayList(_labelDisplayCache);
        return true;
    }

    private void DrawHeaders(DrawingContext dc, TextEngine textEngine, in PaintState state)
    {
        var names = state.Columns;
        var placement = state.Placement;
        if (names is null || names.Count == 0 || placement is null || state.Model.ColumnCount == 0)
        {
            return;
        }

        var tokens = state.Tokens;
        int columnCount = state.Model.ColumnCount;
        float width = state.SurfaceBox.Width;
        double run = Math.Max(0.0, width - Inset * 2.0 - state.NodeThickness);
        double spacing = columnCount > 1
            ? Math.Max(40.0, (width - state.NodeThickness) / (columnCount - 1) - state.NodeThickness - LabelGap * 2.0)
            : width * 0.5;
        float maxW = (float)(state.Upright ? Math.Max(20.0, width - Inset * 2.0) : Math.Max(40.0, spacing + LabelGap));
        var paint = new Paint(tokens.TextSecondary);
        float fontSize = (float)Math.Max(10.0, tokens.TypeXS);

        int count = Math.Min(names.Count, columnCount);
        for (int c = 0; c < count; c++)
        {
            string header = names[c];
            if (string.IsNullOrEmpty(header))
            {
                continue;
            }
            var layout = GetLayout(textEngine, header, fontSize, FontWeight.Normal, tabular: false, maxW);
            if (state.Upright)
            {
                double row = c < placement.Columns.Length && placement.Columns[c].Length > 0
                    ? placement.Nodes[placement.Columns[c][0]].Main
                    : 0.0;
                var at = new Point((float)Inset, (float)(row - layout.Height - 2.0));
                layout.PaintDirect(dc, at, paint);
                continue;
            }

            double main = Inset + (columnCount == 1 ? run * 0.5 : run * c / (columnCount - 1));
            double x = c == 0
                ? main
                : c == columnCount - 1
                    ? main + state.NodeThickness - layout.Width
                    : main + state.NodeThickness * 0.5 - layout.Width * 0.5;
            x = Math.Clamp(x, 0.0, Math.Max(0.0, width - layout.Width));
            layout.PaintDirect(dc, new Point((float)x, 0f), paint);
        }
    }

    private void CollectUprightHeaderKeepOuts(TextEngine textEngine, in PaintState state)
    {
        var names = state.Columns;
        var placement = state.Placement;
        if (names is null || names.Count == 0 || placement is null || state.Model.ColumnCount == 0)
        {
            return;
        }
        float width = state.SurfaceBox.Width;
        float maxW = (float)Math.Max(20.0, width - Inset * 2.0);
        float fontSize = (float)Math.Max(10.0, state.Tokens.TypeXS);
        int count = Math.Min(names.Count, state.Model.ColumnCount);
        for (int c = 0; c < count; c++)
        {
            string header = names[c];
            if (string.IsNullOrEmpty(header)) continue;
            var layout = GetLayout(textEngine, header, fontSize, FontWeight.Normal, tabular: false, maxW);
            double row = c < placement.Columns.Length && placement.Columns[c].Length > 0
                ? placement.Nodes[placement.Columns[c][0]].Main
                : 0.0;
            var rect = new Rect((float)Inset, (float)(row - layout.Height - 2.0), layout.Width, layout.Height);
            _headerKeepOut.Add(rect.Inflate((float)ParticleTextMargin));
        }
    }

    private void DrawRibbons(DrawingContext dc, in PaintState state, double dim)
    {
        var tokens = state.Tokens;
        double ribbonOpacity = 1.0 - (1.0 - DimmedOpacity) * dim;
        double alpha = RibbonAlpha * ribbonOpacity;
        if (alpha <= 0.002)
        {
            return;
        }

        int count = state.LinkItems.Count;
        for (int i = 0; i < count; i++)
        {
            var item = state.LinkItems[i];
            if (item.Drawn.Thick <= 0.01)
            {
                continue;
            }
            if (item.FillStamp != state.PoseStamp || item.FillPath is null)
            {
                item.FillPath = BuildRibbonPath(state.Upright, item.Drawn, item.Drawn.Thick);
                item.FillStamp = state.PoseStamp;
            }

            Color fromColor = ResolveNodeColor(tokens, item.SourceColumn, item.SourceExplicitColor);
            Color toColor = ResolveNodeColor(tokens, item.TargetColumn, item.TargetExplicitColor);
            Color c0 = Oklch.WithAlpha(fromColor, alpha);
            Color c1 = Oklch.WithAlpha(toColor, alpha);

            var startPt = At(state.Upright, item.Drawn.M0, (item.Drawn.C0 + item.Drawn.C1) * 0.5);
            var endPt = At(state.Upright, item.Drawn.M1, (item.Drawn.C0 + item.Drawn.C1) * 0.5);
            if (MathF.Abs(endPt.X - startPt.X) + MathF.Abs(endPt.Y - startPt.Y) < 0.5f)
            {
                dc.FillPath(item.FillPath, new Paint(c0));
            }
            else
            {
                var brush = new LinearGradientBrush(
                    startPt,
                    endPt,
                    [
                        new GradientStop(0f, c0),
                        new GradientStop(1f, c1),
                    ]);
                dc.FillPath(item.FillPath, new Paint(brush));
            }
        }
    }

    private void DrawTraceBands(DrawingContext dc, in PaintState state, SankeyFlowTrace trace, double dim, double pour)
    {
        var tokens = state.Tokens;
        double front = pour * trace.MaxHop;
        int stamp = state.PoseStamp + (state.TraceStamp << 16);
        int linkCount = Math.Min(state.Model.Links.Count, Math.Min(state.LinkItems.Count, trace.LinkFlow.Length));

        for (int i = 0; i < linkCount; i++)
        {
            double flow = trace.LinkFlow[i];
            if (flow <= 0.0)
            {
                continue;
            }
            var item = state.LinkItems[i];
            if (item.Drawn.Thick <= 0.01)
            {
                continue;
            }
            int hop = trace.LinkHop[i];
            double local = hop == 0 ? 1.0 : Math.Clamp(front - (hop - 1), 0.0, 1.0);
            if (local <= 0.001)
            {
                continue;
            }

            if (item.BandStamp != stamp || item.BandPath is null)
            {
                double frac = Math.Min(1.0, flow / Math.Max(1e-9, state.Model.Links[i].Value));
                item.BandPath = BuildRibbonPath(state.Upright, item.Drawn, item.Drawn.Thick * frac);
                item.BandStamp = stamp;
            }

            var pose = item.Drawn;
            if (local >= 0.999 || pose.M1 < pose.M0)
            {
                double bandOpacity = pose.M1 < pose.M0 ? local : 1.0;
                double finalAlpha = BandAlpha * dim * bandOpacity;
                if (finalAlpha > 0.002)
                {
                    dc.FillPath(item.BandPath, new Paint(Oklch.WithAlpha(tokens.Accent, finalAlpha)));
                }
                continue;
            }

            // Clipped along the flow so a partly poured ribbon needs no new geometry.
            double span = pose.M1 - pose.M0;
            double clipStart = trace.LinkUpstream[i] ? pose.M1 - span * local : pose.M0;
            double clipEnd = trace.LinkUpstream[i] ? pose.M1 : pose.M0 + span * local;
            double clipLen = Math.Max(0.0, clipEnd - clipStart);
            if (clipLen <= 0.1)
            {
                continue;
            }
            var clip = state.Upright
                ? new Rect(-1e4f, (float)clipStart, 2e4f, (float)clipLen)
                : new Rect((float)clipStart, -1e4f, (float)clipLen, 2e4f);
            dc.Save();
            dc.ClipRect(clip);
            dc.FillPath(item.BandPath, new Paint(Oklch.WithAlpha(tokens.Accent, BandAlpha * dim)));
            dc.Restore();
        }
    }

    private void DrawNodes(DrawingContext dc, in PaintState state, SankeyFlowTrace? trace, double dim, double pour)
    {
        var tokens = state.Tokens;
        float radius = (float)state.NodeRadius;
        double front = trace is null ? 0.0 : pour * trace.MaxHop;

        for (int i = 0; i < state.NodeItems.Count; i++)
        {
            var item = state.NodeItems[i];
            var pose = item.Drawn;
            if (pose.Extent <= 0.01)
            {
                continue;
            }

            var rect = RectOf(state.Upright, pose);
            double flow = trace is not null && i < trace.NodeFlow.Length ? trace.NodeFlow[i] : 0.0;
            double opacity = trace is not null && flow <= 0.0 ? 1.0 - (1.0 - DimmedOpacity) * dim : 1.0;
            Color baseColor = ResolveNodeColor(tokens, item.Column, item.ExplicitColor);

            dc.FillRoundRect(new RoundRect(rect, radius), new Paint(Oklch.WithAlpha(baseColor, opacity)));

            if (trace is not null && flow > 0.0 && i < state.Model.Nodes.Count)
            {
                double fraction = Math.Min(1.0, flow / Math.Max(1e-9, state.Model.Nodes[i].Value));
                DrawNodeBand(dc, tokens, state.Upright, trace, pose, fraction, i, front, dim, radius);
            }
        }
    }

    private static void DrawNodeBand(
        DrawingContext dc,
        ArcDesignTokens tokens,
        bool upright,
        SankeyFlowTrace trace,
        in SankeyNodePose pose,
        double fraction,
        int index,
        double front,
        double dim,
        float radius)
    {
        int hop = trace.NodeHop[index];
        double local = hop == 0 ? 1.0 : Math.Clamp(front - (hop - 1), 0.0, 1.0);
        if (local <= 0.001)
        {
            return;
        }
        var band = pose;
        band.Extent = pose.Extent * Math.Min(1.0, fraction);
        band.Cross = pose.CrossCenter - band.Extent * 0.5;
        double alpha = dim * local;
        if (alpha > 0.002)
        {
            dc.FillRoundRect(new RoundRect(RectOf(upright, band), radius), new Paint(Oklch.WithAlpha(tokens.Accent, alpha)));
        }
    }

    private void PrepareNodeLabels(TextEngine textEngine, in PaintState state)
    {
        var placement = state.Placement;
        if (placement is null || state.Model.IsEmpty)
        {
            return;
        }

        var tokens = state.Tokens;
        float fontSize = (float)Math.Max(10.0, tokens.TypeXS);
        double nameHeight = Math.Ceiling(fontSize * 1.4);
        var columns = placement.Columns;
        float width = state.SurfaceBox.Width;
        double spacing = columns.Length > 1
            ? Math.Max(40.0, (width - state.NodeThickness) / (columns.Length - 1) - state.NodeThickness - LabelGap * 2.0)
            : width * 0.5;

        for (int c = 0; c < columns.Length; c++)
        {
            var members = columns[c];
            double lastBottom = double.NegativeInfinity;
            for (int i = 0; i < members.Length; i++)
            {
                int n = members[i];
                if (n >= state.NodeItems.Count || n >= state.Model.Nodes.Count)
                {
                    continue;
                }

                var targetPose = placement.Nodes[n];
                var drawnPose = state.NodeItems[n].Drawn;
                var node = state.Model.Nodes[n];

                if (state.Upright)
                {
                    double room = targetPose.Extent + 4.0;
                    if (room < 24.0)
                    {
                        continue;
                    }
                    var nameLayout = GetLayout(textEngine, node.Label, fontSize, FontWeight.Medium, tabular: false, (float)room);
                    TextLayout? valueLayout = room >= 48.0
                        ? GetLayout(textEngine, state.FormatValue(node.Value), fontSize, FontWeight.Normal, tabular: true, (float)room)
                        : null;

                    double center = drawnPose.CrossCenter;
                    double y = drawnPose.Main + drawnPose.Thickness + 3.0;
                    var nameAt = new Point((float)Math.Clamp(center - nameLayout.Width * 0.5, 0.0, Math.Max(0.0, width - nameLayout.Width)), (float)y);
                    Point valueAt = default;
                    _particleKeepOut.Add(new Rect(nameAt.X, nameAt.Y, nameLayout.Width, nameLayout.Height).Inflate((float)ParticleTextMargin));
                    if (valueLayout is not null)
                    {
                        valueAt = new Point((float)Math.Clamp(center - valueLayout.Width * 0.5, 0.0, Math.Max(0.0, width - valueLayout.Width)), (float)(y + nameLayout.Height));
                        _particleKeepOut.Add(new Rect(valueAt.X, valueAt.Y, valueLayout.Width, valueLayout.Height).Inflate((float)ParticleTextMargin));
                    }
                    _preparedLabels.Add(new PreparedLabel(n, nameLayout, nameAt, valueLayout, valueAt));
                    continue;
                }

                // Horizontal mode: beside the bar, 2 lines when neighbours leave room, 1 line when tight, skip on collision.
                double centerY = targetPose.CrossCenter;
                double nextTop = i + 1 < members.Length ? placement.Nodes[members[i + 1]].CrossCenter - nameHeight * 0.5 : double.PositiveInfinity;
                if (centerY - nameHeight * 0.5 < lastBottom)
                {
                    continue;
                }

                var hName = GetLayout(textEngine, node.Label, fontSize, FontWeight.Medium, tabular: false, (float)spacing);
                bool two = centerY - nameHeight >= lastBottom && centerY + nameHeight <= nextTop;
                TextLayout? hVal = two
                    ? GetLayout(textEngine, state.FormatValue(node.Value), fontSize, FontWeight.Normal, tabular: true, (float)spacing)
                    : null;
                lastBottom = centerY + (two ? nameHeight : nameHeight * 0.5);

                double totalH = hName.Height + (hVal?.Height ?? 0f);
                bool lastCol = state.Model.ColumnCount > 1 && node.Column == state.Model.ColumnCount - 1;
                double top = drawnPose.CrossCenter - totalH * 0.5;
                double nameX = lastCol
                    ? drawnPose.Main - LabelGap - hName.Width
                    : drawnPose.Main + drawnPose.Thickness + LabelGap;
                var hNameAt = new Point((float)nameX, (float)top);
                _particleKeepOut.Add(new Rect(hNameAt.X, hNameAt.Y, hName.Width, hName.Height).Inflate((float)ParticleTextMargin));

                Point hValAt = default;
                if (hVal is not null)
                {
                    double valX = lastCol ? drawnPose.Main - LabelGap - hVal.Width : nameX;
                    hValAt = new Point((float)valX, (float)(top + hName.Height));
                    _particleKeepOut.Add(new Rect(hValAt.X, hValAt.Y, hVal.Width, hVal.Height).Inflate((float)ParticleTextMargin));
                }
                _preparedLabels.Add(new PreparedLabel(n, hName, hNameAt, hVal, hValAt));
            }
        }
    }

    private void DrawPreparedNodeLabels(DrawingContext dc, in PaintState state, SankeyFlowTrace? trace, double dim)
    {
        var tokens = state.Tokens;
        for (int i = 0; i < _preparedLabels.Count; i++)
        {
            var entry = _preparedLabels[i];
            int n = entry.NodeIndex;
            bool dimmed = trace is not null && n < trace.NodeFlow.Length && trace.NodeFlow[n] <= 0.0;
            double alpha = dimmed ? 1.0 - (1.0 - DimmedOpacity) * dim : 1.0;
            entry.Name.PaintDirect(dc, entry.NameAt, new Paint(Oklch.WithAlpha(tokens.Foreground, alpha)));
            if (entry.Value is not null)
            {
                entry.Value.PaintDirect(dc, entry.ValueAt, new Paint(Oklch.WithAlpha(tokens.TextSecondary, alpha)));
            }
        }
    }

    private void DrawParticles(DrawingContext dc, in PaintState state)
    {
        var tokens = state.Tokens;
        int linkCount = Math.Min(state.Model.Links.Count, state.LinkItems.Count);
        float radius = (float)state.ParticleRadius;
        var trace = state.HasTracedTarget ? state.ActiveTrace : null;
        int emitted = 0;

        for (int i = 0; i < linkCount; i++)
        {
            var item = state.LinkItems[i];
            if (item.Particles <= 0 || item.Drawn.Thick <= 0.01)
            {
                continue;
            }

            double spread = item.Drawn.Thick * 0.8;
            Color baseColor = ResolveNodeColor(tokens, item.SourceColumn, item.SourceExplicitColor);
            int count = item.Particles;

            if (trace is not null)
            {
                double flow = i < trace.LinkFlow.Length ? trace.LinkFlow[i] : 0.0;
                if (flow <= 0.0)
                {
                    continue;
                }
                double fraction = Math.Min(1.0, flow / Math.Max(1e-9, state.Model.Links[i].Value));
                spread *= fraction;
                baseColor = tokens.Accent;
                count = Math.Max(1, (int)Math.Ceiling(count * fraction));
            }

            Color c0 = Oklch.WithAlpha(baseColor, s_particleAlpha[0]);
            Color c1 = Oklch.WithAlpha(baseColor, s_particleAlpha[1]);
            Color c2 = Oklch.WithAlpha(baseColor, s_particleAlpha[2]);
            if (emitted + count > _particleScratch.Length)
            {
                Array.Resize(ref _particleScratch, Math.Max(emitted + count, _particleScratch.Length * 2));
            }
            for (int k = 0; k < count; k++)
            {
                SampleParticle(item.Drawn, item.Seed, item.Speed, k, state.ParticleClock, spread, out double main, out double cross, out int level);
                var at = At(state.Upright, main, cross);
                if (!IsKeptOut(_particleKeepOut, at) && !IsKeptOut(_headerKeepOut, at))
                {
                    _particleScratch[emitted++] = new CircleInstance(at, radius, level == 0 ? c0 : level == 1 ? c1 : c2);
                }
            }
        }

        if (emitted > 0)
        {
            dc.FillCircles(_particleScratch.AsSpan(0, emitted));
        }
    }

    private void DrawTooltip(DrawingContext dc, TextEngine textEngine, in PaintState state)
    {
        double presence = Math.Clamp(state.TooltipPresence, 0.0, 1.0);
        var rect = new Rect(state.TooltipOrigin.X, state.TooltipOrigin.Y, state.TooltipSize.Width, state.TooltipSize.Height);
        if (rect.Width <= 2f || rect.Height <= 2f)
        {
            return;
        }

        var tokens = state.Tokens;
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

        dc.FillRoundRect(rr, new Paint(tokens.SurfaceRaised));
        dc.StrokeRoundRect(new RoundRect(rect.Inflate(-0.5f), (float)TooltipRadius), new Paint(tokens.Border), s_tooltipBorderStroke);

        double y = rect.Top + TooltipPadY;
        double rightEdge = rect.Right - TooltipPadX;
        double innerMax = Math.Max(16.0, rect.Width - TooltipPadX * 2.0);

        for (int i = 0; i < state.TooltipRows.Count; i++)
        {
            var row = state.TooltipRows[i];
            y += (i > 0 ? TooltipRowGap : 0.0) + row.MarginTop;

            TextLayout? rightLayout = !string.IsNullOrEmpty(row.RightText)
                ? GetLayout(textEngine, row.RightText, row.RightSize, row.RightWeight, row.RightTabular, float.PositiveInfinity)
                : null;

            double leftAvail = Math.Max(16.0, innerMax - (rightLayout is not null ? rightLayout.Width + TooltipColumnGap : 0.0));
            TextLayout? leftLayout = !string.IsNullOrEmpty(row.LeftText)
                ? GetLayout(textEngine, row.LeftText, row.LeftSize, row.LeftWeight, tabular: false, (float)leftAvail)
                : null;

            double rowH = Math.Max(row.MinHeight, Math.Max(leftLayout?.Height ?? 0.0, rightLayout?.Height ?? 0.0));

            if (leftLayout is not null)
            {
                leftLayout.Paint(
                    dc,
                    new Point((float)(rect.Left + TooltipPadX), (float)(y + (rowH - leftLayout.Height) * 0.5)),
                    new Paint(row.LeftColor));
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

    private TextLayout GetLayout(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        bool tabular,
        float maxWidth)
    {
        float quantizedW = float.IsInfinity(maxWidth) ? float.PositiveInfinity : MathF.Round(maxWidth * 2f) * 0.5f;
        var key = (text, fontSize, weight, tabular, quantizedW);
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
}
