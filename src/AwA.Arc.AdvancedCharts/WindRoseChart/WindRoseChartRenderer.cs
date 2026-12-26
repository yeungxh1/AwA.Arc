using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.AdvancedCharts;

/// <summary>One row of the directional breakdown floating tooltip matching TKCode.Arc's <c>ChartsBTipRow</c>.</summary>
internal sealed class WindRoseTooltipRow
{
    public string? LeftText { get; init; }
    public float LeftSize { get; init; }
    public FontWeight LeftWeight { get; init; } = FontWeight.Normal;
    public Color LeftColor { get; init; }
    public string? RightText { get; init; }
    public float RightSize { get; init; }
    public FontWeight RightWeight { get; init; } = FontWeight.Normal;
    public Color RightColor { get; init; }
    public bool RightTabular { get; init; } = true;
    public Color? Swatch { get; init; }
    public double MarginTop { get; init; }
    public double MinHeight { get; init; }
}

/// <summary>
/// Zero-allocation per-frame vector &amp; typography renderer for <see cref="WindRoseChart"/> on AwAUI's
/// <see cref="DrawingSurface"/>, porting TKCode.Arc's <c>WindRoseChart.Drawing.cs</c>, <c>ChartGeometry.Sector</c>,
/// and <c>ChartsBTooltip.cs</c> 1:1.
/// </summary>
internal sealed class WindRoseChartRenderer
{
    public const double CompactWidth = 360.0;
    public const double MinRadius = 36.0;
    public const double Inset = 4.0;
    public const double RampPivot = 0.6;

    public const double TooltipPadX = 12.0;
    public const double TooltipPadY = 10.0;
    public const double TooltipMinWidth = 170.0;
    public const double TooltipMaxWidth = 260.0;
    public const double TooltipRadius = 14.0;
    public const double TooltipRowGap = 2.0;
    public const double TooltipColumnGap = 12.0;
    public const double TooltipSwatchSize = 10.0;
    public const double TooltipSwatchLead = 18.0;

    private const double Tau = Math.PI * 2.0;
    private static readonly CultureInfo s_enUs = global::AwA.Arc.ArcCulture.Get("en-US");
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private static readonly Stroke s_gridStroke = new(1.0f);
    private static readonly Stroke s_selectionStroke = new(2.0f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_activeBinStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_focusRingStroke = new(2.0f);
    private static readonly Stroke s_tooltipBorderStroke = new(1.0f);

    // ShadowFloating tokens matching ArcDesignTokens (light 2-layer / dark 1-layer)
    private static readonly BoxShadow s_floatingShadowLight1 = new(0f, 16f, 36f, 0f, Color.FromRgba(0, 0, 0, 26));
    private static readonly BoxShadow s_floatingShadowLight2 = new(0f, 3f, 10f, 0f, Color.FromRgba(0, 0, 0, 12));
    private static readonly BoxShadow s_floatingShadowDark = new(0f, 18f, 42f, 0f, Color.FromRgba(0, 0, 0, 87));

    private readonly record struct SegmentKey(float Cx, float Cy, double Inner, double Outer, double T0, double T1, double Corner);

    private SegmentKey[] _segmentKeys = [];
    private VectorPath?[] _segments = [];
    private bool _segmentsAreShared;
    private SegmentKey _envelopeKey;
    private VectorPath? _envelope;
    private bool _envelopeIsShared;
    private List<PathBuilder>? _framePaths;
    private int _framePathCursor;

    private (float Cx, float Cy, double Radius, double Hole, double Maximum, double Step) _gridKey;
    private readonly List<VectorPath> _innerRingPaths = new();
    private VectorPath? _outerRingPath;
    private VectorPath? _holeRingPath;

    private PathBuilder RentFramePath()
    {
        var paths = _framePaths ??= new List<PathBuilder>();
        if (_framePathCursor < paths.Count)
        {
            var pb = paths[_framePathCursor++];
            pb.Clear();
            return pb;
        }
        var created = new PathBuilder();
        paths.Add(created);
        _framePathCursor++;
        return created;
    }

    private TextEngine? _lastTextEngine;
    private readonly Dictionary<(string Text, float FontSize, FontWeight Weight, bool Tabular, float MaxWidth), TextLayout> _textCache = new();

    public readonly struct RoseLayout
    {
        public required Point Center { get; init; }
        public required double Radius { get; init; }
        public required double HoleRadius { get; init; }
        public required double RoseHeight { get; init; }
        public required bool IsCompact { get; init; }
        public required double Gap { get; init; }
        public required double LabelWidth { get; init; }
        public required double LabelHeight { get; init; }
        public required int LabelStep { get; init; }
        public required Point[] LabelOrigins { get; init; }
        public required Rect[] LabelBoxes { get; init; }
    }

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required WindRoseModel Model { get; init; }
        public required bool IsEmpty { get; init; }
        public required string EmptyLabel { get; init; }
        public required RoseLayout Layout { get; init; }
        public required string[] Labels { get; init; }
        public required Color[] BinColors { get; init; }
        public required double[] RingValues { get; init; }
        public required string[] RingTexts { get; init; }
        public required string CalmValueText { get; init; }
        public required double StartAngle { get; init; }
        public required int Direction { get; init; }
        public required double SectorFill { get; init; }
        public required double SegmentGap { get; init; }
        public required double SegmentCorner { get; init; }
        public required ReadOnlyMemory<double> SpringValues { get; init; }
        public required double AnimatedMaximum { get; init; }
        public bool IsMorphing { get; init; }
        public required double RevealFade { get; init; }
        public required double Dim { get; init; }
        public required double BinDim { get; init; }
        public required int ActiveSector { get; init; }
        public required int ActiveBin { get; init; }
        public required int SelectedSector { get; init; }
        public required int HighlightedBin { get; init; }
        public required bool ShowFocusRing { get; init; }
        public required IReadOnlyList<WindRoseTooltipRow> TooltipRows { get; init; }
        public required Point TooltipOrigin { get; init; }
        public required Size TooltipSize { get; init; }
        public required double TooltipPresence { get; init; }
    }

    /// <summary>
    /// Official TKCode.Arc sequential OKLab speed ramp: one hue (<see cref="ArcDesignTokens.Series1"/>)
    /// ordered by perceptual lightness from a surface-mixed tint through the hue at <see cref="RampPivot"/> (0.6)
    /// to a foreground-mixed deep shade on light surfaces (or bright shade on dark surfaces).
    /// </summary>
    public static Color RampColor(ArcDesignTokens tokens, int bin, int count)
    {
        Color hue = tokens.Series1;
        double t = count <= 1 ? RampPivot : (double)bin / (count - 1);
        Color low = Oklch.MixOklab(tokens.Surface, hue, 0.38);
        Color high = Oklch.MixOklab(tokens.Foreground, hue, 0.55);
        return t <= RampPivot
            ? Oklch.MixOklab(low, hue, t / RampPivot)
            : Oklch.MixOklab(hue, high, (t - RampPivot) / (1.0 - RampPivot));
    }

    /// <summary>Builds the bin color array (explicit bin color if set, else OKLab sequential ramp).</summary>
    public static Color[] BuildBinColors(ArcDesignTokens tokens, IReadOnlyList<WindRoseBin> bins)
    {
        var colors = new Color[bins.Count];
        for (int k = 0; k < bins.Count; k++)
        {
            colors[k] = bins[k].Color ?? RampColor(tokens, k, bins.Count);
        }
        return colors;
    }

    /// <summary>
    /// Smallest divisor step between drawn labels that prevents neighbour collisions.
    /// When sector count is a multiple of 4, divides <c>count / 4</c> so N/E/S/W always stay visible.
    /// </summary>
    public static int LabelStepFor(int count, double ringRadius, double labelWidth)
    {
        if (count <= 0) return 1;
        double pitch = Tau * Math.Max(1.0, ringRadius) / count;
        int limit = count % 4 == 0 ? count / 4 : count;
        for (int step = 1; step <= limit; step++)
        {
            if (limit % step == 0 && pitch * step >= labelWidth)
            {
                return step;
            }
        }
        return limit;
    }

    /// <summary>Where a sector is centred, in turns clockwise from 12 o'clock.</summary>
    public static double CenterTurn(int sector, int sectorCount, double startAngle, int direction)
        => startAngle / 360.0 + direction * (double)sector / Math.Max(1, sectorCount);

    /// <summary>Unit vector from center through the middle of a sector in screen coordinates.</summary>
    public static (double X, double Y) Ray(int sector, int sectorCount, double startAngle, int direction)
    {
        double angle = CenterTurn(sector, sectorCount, startAngle, direction) * Tau - Math.PI * 0.5;
        return (Math.Cos(angle), Math.Sin(angle));
    }

    /// <summary>Radial distance from center for a displayed value on an axis whose outer ring is <paramref name="maximum"/>.</summary>
    public static double RadiusOf(double value, double maximum, double holeRadius, double outerRadius)
    {
        double ratio = maximum > 0.0 ? Math.Clamp(value / maximum, 0.0, 1.0) : 0.0;
        return holeRadius + (outerRadius - holeRadius) * ratio;
    }

    /// <summary>Computes preferred rose height for a given width and diameter.</summary>
    public double ComputePreferredHeight(
        TextEngine? textEngine,
        ArcDesignTokens tokens,
        string[] labels,
        double width,
        double maxDiameter,
        double labelGap,
        double compactLabelGap)
    {
        SyncTextEngine(textEngine);
        bool compact = width < CompactWidth;
        double gap = compact ? compactLabelGap : labelGap;
        var (labelW, labelH) = MeasureLabelEnvelope(textEngine, tokens, labels);
        double radius = Math.Max(MinRadius, maxDiameter * 0.5);
        if (double.IsFinite(width) && width > 1.0)
        {
            radius = Math.Min(radius, width * 0.5 - Inset - gap - labelW);
        }
        radius = Math.Max(MinRadius, radius);
        return 2.0 * (radius + gap + labelH + Inset);
    }

    /// <summary>
    /// Computes the largest rose (up to <paramref name="maxDiameter"/>) whose exterior direction labels
    /// fit cleanly inside <paramref name="width"/> × <paramref name="height"/> with equal radial clearance,
    /// matching TKCode.Arc's <c>Fit</c> + <c>PlaceLabels</c> 1:1.
    /// </summary>
    public RoseLayout ComputeLayout(
        TextEngine? textEngine,
        ArcDesignTokens tokens,
        string[] labels,
        double width,
        double height,
        double maxDiameter,
        double holeRatio,
        double labelGap,
        double compactLabelGap,
        double startAngle,
        int direction)
    {
        SyncTextEngine(textEngine);
        bool compact = width < CompactWidth;
        double gap = compact ? compactLabelGap : labelGap;
        float xs = EffectiveTypeXS(tokens);

        var widths = new double[labels.Length];
        var heights = new double[labels.Length];
        double maxLabelW = 0.0;
        double maxLabelH = 0.0;
        for (int i = 0; i < labels.Length; i++)
        {
            var (w, h) = MeasureText(textEngine, labels[i], xs, FontWeight.Normal, tabular: false, float.PositiveInfinity);
            widths[i] = w;
            heights[i] = h;
            if (w > maxLabelW) maxLabelW = w;
            if (h > maxLabelH) maxLabelH = h;
        }

        double radius = Math.Max(MinRadius, maxDiameter * 0.5);
        radius = Math.Min(radius, width * 0.5 - Inset - gap - maxLabelW);
        if (double.IsFinite(height) && height > 1.0)
        {
            radius = Math.Min(radius, (height - 2.0 * Inset) * 0.5 - gap - maxLabelH);
        }
        radius = Math.Max(MinRadius, radius);
        double holeRadius = radius * Math.Clamp(holeRatio, 0.0, 0.6);
        double roseHeight = 2.0 * (radius + gap + maxLabelH + Inset);
        double spare = double.IsFinite(height) ? Math.Max(0.0, height - roseHeight) * 0.5 : 0.0;
        var center = new Point((float)(width * 0.5), (float)(Inset + maxLabelH + gap + radius + spare));
        int labelStep = LabelStepFor(labels.Length, radius + gap + maxLabelH * 0.5, maxLabelW + 6.0);

        var origins = new Point[labels.Length];
        var boxes = new Rect[labels.Length];
        for (int i = 0; i < labels.Length; i++)
        {
            var (ux, uy) = Ray(i, labels.Length, startAngle, direction);
            double w = widths[i];
            double h = heights[i];
            double reach = Math.Min(
                Math.Abs(ux) > 1e-6 ? w * 0.5 / Math.Abs(ux) : double.PositiveInfinity,
                Math.Abs(uy) > 1e-6 ? h * 0.5 / Math.Abs(uy) : double.PositiveInfinity);
            double dist = radius + gap + reach;
            double cx = center.X + ux * dist;
            double cy = center.Y + uy * dist;
            origins[i] = new Point((float)(cx - w * 0.5), (float)(cy - h * 0.5));
            boxes[i] = new Rect((float)(cx - w * 0.5), (float)(cy - h * 0.5), (float)w, (float)h);
        }

        return new RoseLayout
        {
            Center = center,
            Radius = radius,
            HoleRadius = holeRadius,
            RoseHeight = roseHeight,
            IsCompact = compact,
            Gap = gap,
            LabelWidth = maxLabelW,
            LabelHeight = maxLabelH,
            LabelStep = labelStep,
            LabelOrigins = origins,
            LabelBoxes = boxes,
        };
    }

    public Size MeasureTooltip(TextEngine? textEngine, IReadOnlyList<WindRoseTooltipRow> rows, double containerWidth)
    {
        if (rows.Count == 0) return default;
        SyncTextEngine(textEngine);
        double maxW = Math.Max(140.0, Math.Min(TooltipMaxWidth, containerWidth > 1.0 ? containerWidth : TooltipMaxWidth));
        double minW = Math.Min(TooltipMinWidth, maxW);
        double innerMax = Math.Max(40.0, maxW - TooltipPadX * 2.0);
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
                (rightW, rightH) = MeasureText(textEngine, row.RightText, row.RightSize, row.RightWeight, row.RightTabular, float.PositiveInfinity);
            }
            double leftAvail = Math.Max(16.0, innerMax - lead - (rightW > 0.0 ? rightW + TooltipColumnGap : 0.0));
            double leftW = 0.0;
            double leftH = 0.0;
            if (!string.IsNullOrEmpty(row.LeftText))
            {
                (leftW, leftH) = MeasureText(textEngine, row.LeftText, row.LeftSize, row.LeftWeight, tabular: false, (float)leftAvail);
                leftW = Math.Min(leftW, leftAvail);
            }
            double rowW = lead + leftW + (rightW > 0.0 ? TooltipColumnGap + rightW : 0.0);
            if (rowW > maxRowW) maxRowW = rowW;
            double rowH = Math.Max(row.MinHeight, Math.Max(leftH, rightH));
            totalH += (i > 0 ? TooltipRowGap : 0.0) + row.MarginTop + rowH;
        }

        double width = Math.Clamp(maxRowW + TooltipPadX * 2.0, minW, maxW);
        double height = totalH + TooltipPadY * 2.0;
        return new Size((float)width, (float)height);
    }

    public void EnsureSegmentCapacity(int count)
    {
        if (_segmentKeys.Length != count)
        {
            _segmentKeys = new SegmentKey[count];
            _segments = new VectorPath?[count];
        }
    }

    public void Paint(DrawingSurfacePaintContext ctx, in PaintState state)
    {
        var dc = ctx.DrawingContext;
        var textEngine = ctx.TextEngine;
        var box = ctx.ContentBox;
        SyncTextEngine(textEngine);

        if (box.Width <= 1f || box.Height <= 1f) return;

        var tokens = state.Tokens;
        if (state.IsEmpty)
        {
            PaintEmpty(dc, textEngine, tokens, box, state.EmptyLabel);
            return;
        }

        double revealFade = Math.Clamp(state.RevealFade, 0.0, 1.0);
        if (revealFade <= 0.005 || state.Layout.Radius <= 1.0)
        {
            return;
        }

        bool useRevealLayer = revealFade < 0.995;
        if (useRevealLayer)
        {
            dc.PushLayer(new LayerOptions((float)revealFade));
        }

        double maximum = Math.Max(1e-9, state.AnimatedMaximum);
        _framePathCursor = 0;
        PaintGrid(dc, in state, maximum);
        PaintPetals(dc, in state, maximum);
        PaintCenter(dc, textEngine, in state);
        PaintRingLabels(dc, textEngine, in state, maximum);
        PaintDirectionLabels(dc, textEngine, in state);

        if (useRevealLayer)
        {
            dc.PopLayer();
        }

        if (state.ShowFocusRing)
        {
            var focusPath = new PathBuilder();
            focusPath.AddCircle(state.Layout.Center, (float)(state.Layout.Radius + 4.0));
            dc.StrokePath(focusPath.ToPath(), tokens.FocusRing, s_focusRingStroke);
        }

        if (textEngine is not null && state.TooltipPresence > 0.001 && state.TooltipRows.Count > 0)
        {
            PaintTooltip(dc, textEngine, in state);
        }
    }

    private void PaintEmpty(DrawingContext dc, TextEngine? textEngine, ArcDesignTokens tokens, Rect box, string emptyLabel)
    {
        if (textEngine is null || string.IsNullOrEmpty(emptyLabel)) return;
        float sm = EffectiveTypeSM(tokens);
        var layout = GetLayout(textEngine, emptyLabel, sm, FontWeight.Normal, tabular: false, float.PositiveInfinity);
        layout.Paint(
            dc,
            new Point(box.Left + (box.Width - layout.Width) * 0.5f, box.Top + (box.Height - layout.Height) * 0.5f),
            new Paint(tokens.TextMuted));
    }

    private void PaintGrid(DrawingContext dc, in PaintState state, double maximum)
    {
        var tokens = state.Tokens;
        var layout = state.Layout;
        var center = layout.Center;
        double radius = layout.Radius;
        double hole = layout.HoleRadius;
        double step = state.Model.Step;

        Color ringColor = Oklch.WithAlpha(tokens.BorderStrong, 0.5);
        Color outerColor = tokens.BorderStrong;

        var gridKey = (center.X, center.Y, radius, hole, maximum, step);
        if (_gridKey != gridKey || _outerRingPath is null)
        {
            _gridKey = gridKey;
            _innerRingPaths.Clear();
            var pb = new PathBuilder();
            if (step > 0.0)
            {
                for (int k = 1; k <= 50; k++)
                {
                    double val = k * step;
                    double r = RadiusOf(val, maximum, hole, radius);
                    if (val >= maximum - step * 1e-6 || r > radius - 0.5)
                    {
                        break;
                    }
                    pb.Clear();
                    pb.AddCircle(center, (float)r);
                    _innerRingPaths.Add(pb.ToPath());
                }
            }
            pb.Clear();
            pb.AddCircle(center, (float)radius);
            _outerRingPath = pb.ToPath();
            if (hole > 1.0)
            {
                pb.Clear();
                pb.AddCircle(center, (float)hole);
                _holeRingPath = pb.ToPath();
            }
            else
            {
                _holeRingPath = null;
            }
        }

        // Concentric inner frequency rings
        for (int i = 0; i < _innerRingPaths.Count; i++)
        {
            dc.StrokePath(_innerRingPaths[i], ringColor, s_gridStroke);
        }

        // Radial spokes aligned with shown direction labels
        int labelStep = Math.Max(1, layout.LabelStep);
        int sectorCount = state.Labels.Length;
        for (int i = 0; i < sectorCount; i++)
        {
            if (i % labelStep != 0) continue;
            var (ux, uy) = Ray(i, sectorCount, state.StartAngle, state.Direction);
            var p0 = new Point((float)(center.X + ux * hole), (float)(center.Y + uy * hole));
            var p1 = new Point((float)(center.X + ux * radius), (float)(center.Y + uy * radius));
            dc.DrawLine(p0, p1, ringColor, s_gridStroke);
        }

        // Outer ring
        dc.StrokePath(_outerRingPath, outerColor, s_gridStroke);

        // Inner calm ring
        if (hole > 1.0 && _holeRingPath is not null)
        {
            dc.FillCircle(center, (float)hole, tokens.Surface);
            dc.StrokePath(_holeRingPath, outerColor, s_gridStroke);
        }
    }

    private void PaintPetals(DrawingContext dc, in PaintState state, double maximum)
    {
        var model = state.Model;
        int count = model.SectorCount;
        int bins = model.BinCount;
        var values = state.SpringValues.Span;
        if (values.Length != count * bins || bins == 0) return;

        EnsureSegmentCapacity(count * bins);

        var tokens = state.Tokens;
        var layout = state.Layout;
        var center = layout.Center;
        double hole = layout.HoleRadius;
        double radius = layout.Radius;
        double half = Math.Clamp(state.SectorFill, 0.05, 1.0) / (2.0 * count);
        double gap = Math.Max(0.0, state.SegmentGap);
        double corner = Math.Max(0.0, state.SegmentCorner);
        int active = state.ActiveSector;
        int selection = state.SelectedSector;
        int highlight = state.HighlightedBin;
        double dim = Math.Clamp(state.Dim, 0.0, 1.0);
        double binDim = Math.Clamp(state.BinDim, 0.0, 1.0);

        bool morphing = state.IsMorphing;
        if (!morphing && _segmentsAreShared)
        {
            Array.Clear(_segments);
            _segmentsAreShared = false;
        }
        else if (morphing)
        {
            _segmentsAreShared = true;
        }

        for (int s = 0; s < count; s++)
        {
            double cTurn = CenterTurn(s, count, state.StartAngle, state.Direction);
            double t0 = cTurn - half;
            double t1 = cTurn + half;
            // Selected petal stays at full strength while reading another sector so the choice stays clear.
            double sectorAlpha = active < 0 || s == active || s == selection ? 1.0 : 1.0 - 0.55 * dim;
            double below = 0.0;

            for (int k = 0; k < bins; k++)
            {
                int at = s * bins + k;
                double top = Math.Max(below, values[at]);
                double inner = RadiusOf(below, maximum, hole, radius) + gap * 0.5;
                double outer = RadiusOf(top, maximum, hole, radius) - gap * 0.5;
                below = top;
                if (outer - inner < 0.6)
                {
                    _segments[at] = null;
                    continue;
                }

                var path = EnsureSegmentPath(at, center, inner, outer, t0, t1, corner, morphing);
                if (path is null) continue;

                double alpha = sectorAlpha * (highlight < 0 || highlight == k ? 1.0 : 1.0 - 0.65 * binDim);
                Color baseColor = k < state.BinColors.Length ? state.BinColors[k] : tokens.TextMuted;
                Color fill = alpha < 0.999 ? Oklch.WithAlpha(baseColor, baseColor.A * alpha) : baseColor;
                dc.FillPath(path, fill);
            }
        }

        // Selected petal 2px Foreground outline envelope
        if (selection >= 0 && selection < count)
        {
            double top = Math.Max(0.0, values[selection * bins + bins - 1]);
            double cTurn = CenterTurn(selection, count, state.StartAngle, state.Direction);
            double outer = Math.Max(hole + 1.0, RadiusOf(top, maximum, hole, radius));
            var key = new SegmentKey(center.X, center.Y, hole, outer, cTurn - half, cTurn + half, corner);
            if (_envelope is null || _envelopeKey != key || (_envelopeIsShared && !morphing))
            {
                _envelopeKey = key;
                _envelopeIsShared = morphing;
                if (morphing)
                {
                    var pb = RentFramePath();
                    _envelope = BuildSectorPathInto(pb, center, key.Outer, Math.Max(0.5, key.Inner), key.T0, key.T1, 0.0, corner, shared: true);
                }
                else
                {
                    _envelope = BuildSectorPath(center, key.Outer, Math.Max(0.5, key.Inner), key.T0, key.T1, 0.0, corner);
                }
            }
            if (_envelope is not null)
            {
                dc.StrokePath(_envelope, tokens.Foreground, s_selectionStroke);
            }
        }

        // Active speed-bin 1.5px Foreground outline
        if (active >= 0 && active < count && state.ActiveBin is int bin and >= 0 && bin < bins)
        {
            int idx = active * bins + bin;
            if (idx < _segments.Length && _segments[idx] is { } lit)
            {
                dc.StrokePath(lit, tokens.Foreground, s_activeBinStroke);
            }
        }
    }

    private VectorPath? EnsureSegmentPath(int at, Point center, double inner, double outer, double t0, double t1, double corner, bool morphing)
    {
        if (morphing)
        {
            var pb = RentFramePath();
            var path = BuildSectorPathInto(pb, center, outer, Math.Max(0.5, inner), t0, t1, 0.0, corner, shared: true);
            _segments[at] = path;
            return path;
        }
        var key = new SegmentKey(center.X, center.Y, inner, outer, t0, t1, corner);
        if (_segmentKeys[at] != key || _segments[at] is null)
        {
            _segmentKeys[at] = key;
            _segments[at] = BuildSectorPath(center, outer, Math.Max(0.5, inner), t0, t1, 0.0, corner);
        }
        return _segments[at];
    }

    private void PaintCenter(DrawingContext dc, TextEngine? textEngine, in PaintState state)
    {
        if (textEngine is null) return;
        var layout = state.Layout;
        double room = layout.HoleRadius * 2.0 - 6.0;
        if (room <= 4.0) return;

        var tokens = state.Tokens;
        float xs = EffectiveTypeXS(tokens);
        float sm = EffectiveTypeSM(tokens);

        var calmLabel = GetLayout(textEngine, "Calm", xs, FontWeight.Normal, tabular: false, float.PositiveInfinity);
        var calmValue = GetLayout(textEngine, state.CalmValueText, sm, FontWeight.Medium, tabular: true, float.PositiveInfinity);
        if (room < calmValue.Width) return;

        bool showLabel = room >= calmLabel.Width && layout.HoleRadius * 2.0 - 4.0 >= calmLabel.Height + calmValue.Height;
        double totalH = showLabel ? calmLabel.Height + calmValue.Height : calmValue.Height;
        double top = layout.Center.Y - totalH * 0.5;

        if (showLabel)
        {
            calmLabel.PaintDirect(dc, new Point((float)(layout.Center.X - calmLabel.Width * 0.5), (float)top), new Paint(tokens.TextSecondary));
            top += calmLabel.Height;
        }
        calmValue.PaintDirect(dc, new Point((float)(layout.Center.X - calmValue.Width * 0.5), (float)top), new Paint(tokens.Foreground));
    }

    private void PaintRingLabels(DrawingContext dc, TextEngine? textEngine, in PaintState state, double maximum)
    {
        if (textEngine is null || state.RingValues.Length == 0 || state.RingTexts.Length != state.RingValues.Length)
        {
            return;
        }
        var tokens = state.Tokens;
        var layout = state.Layout;
        float xs = EffectiveTypeXS(tokens);
        int count = Math.Max(1, state.Model.SectorCount);

        // Place along the angular gap between sector 0 (N) and sector 1
        double angle = (CenterTurn(0, count, state.StartAngle, state.Direction) + state.Direction * 0.5 / count) * Tau - Math.PI * 0.5;
        double ux = Math.Cos(angle);
        double uy = Math.Sin(angle);

        var firstLayout = GetLayout(textEngine, state.RingTexts[0], xs, FontWeight.Normal, tabular: true, float.PositiveInfinity);
        double spacing = (layout.Radius - layout.HoleRadius) / Math.Max(1, state.RingValues.Length);
        int every = spacing < firstLayout.Height + 2.0 ? 2 : 1;
        Color pillFill = Oklch.WithAlpha(tokens.Surface, 0.85);
        var textPaint = new Paint(tokens.TextMuted);

        // Thinned from the outer ring inward so the maximum ring always reads.
        for (int i = state.RingValues.Length - 1; i >= 0; i--)
        {
            if ((state.RingValues.Length - 1 - i) % every != 0) continue;
            double value = state.RingValues[i];
            if (value > maximum * 1.0001) continue;

            var run = GetLayout(textEngine, state.RingTexts[i], xs, FontWeight.Normal, tabular: true, float.PositiveInfinity);
            double r = RadiusOf(value, maximum, layout.HoleRadius, layout.Radius);
            double cx = layout.Center.X + ux * r;
            double cy = layout.Center.Y + uy * r;
            var box = new Rect((float)(cx - run.Width * 0.5 - 3.0), (float)(cy - run.Height * 0.5), run.Width + 6f, run.Height);
            dc.FillRoundRect(new RoundRect(box, box.Height * 0.5f), pillFill);
            run.PaintDirect(dc, new Point((float)(cx - run.Width * 0.5), (float)(cy - run.Height * 0.5)), textPaint);
        }
    }

    private void PaintDirectionLabels(DrawingContext dc, TextEngine? textEngine, in PaintState state)
    {
        if (textEngine is null) return;
        var tokens = state.Tokens;
        var layout = state.Layout;
        float xs = EffectiveTypeXS(tokens);
        int step = Math.Max(1, layout.LabelStep);
        int active = state.ActiveSector;

        var activePaint = new Paint(tokens.Foreground);
        var restPaint = new Paint(tokens.TextSecondary);

        for (int i = 0; i < state.Labels.Length && i < layout.LabelOrigins.Length; i++)
        {
            if (i % step != 0 && i != active) continue;
            var run = GetLayout(textEngine, state.Labels[i], xs, i == active ? FontWeight.Medium : FontWeight.Normal, tabular: false, float.PositiveInfinity);
            run.PaintDirect(dc, layout.LabelOrigins[i], i == active ? activePaint : restPaint);
        }
    }

    private void PaintTooltip(DrawingContext dc, TextEngine textEngine, in PaintState state)
    {
        double presence = Math.Clamp(state.TooltipPresence, 0.0, 1.0);
        var rect = new Rect(state.TooltipOrigin.X, state.TooltipOrigin.Y, state.TooltipSize.Width, state.TooltipSize.Height);
        if (rect.Width <= 2f || rect.Height <= 2f) return;

        var tokens = state.Tokens;
        var rr = new RoundRect(rect, (float)TooltipRadius);
        float scale = (float)(0.96 + 0.04 * presence);
        var center = rect.Center;

        bool useLayer = presence < 0.995;
        if (useLayer) dc.PushLayer(new LayerOptions((float)presence));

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

        for (int i = 0; i < state.TooltipRows.Count; i++)
        {
            var row = state.TooltipRows[i];
            y += (i > 0 ? TooltipRowGap : 0.0) + row.MarginTop;

            TextLayout? rightLayout = !string.IsNullOrEmpty(row.RightText)
                ? GetLayout(textEngine, row.RightText, row.RightSize, row.RightWeight, row.RightTabular, float.PositiveInfinity)
                : null;

            double lead = row.Swatch.HasValue ? TooltipSwatchLead : 0.0;
            double leftAvail = Math.Max(16.0, innerMax - lead - (rightLayout is not null ? rightLayout.Width + TooltipColumnGap : 0.0));
            TextLayout? leftLayout = !string.IsNullOrEmpty(row.LeftText)
                ? GetLayout(textEngine, row.LeftText, row.LeftSize, row.LeftWeight, tabular: false, (float)leftAvail)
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

        if (useScale) dc.Restore();
        if (useLayer) dc.PopLayer();
    }

    /// <summary>
    /// Exact port of TKCode.Arc's <c>ChartGeometry.Sector</c> to AwAUI's <see cref="PathBuilder"/>:
    /// an annular sector between turns <paramref name="t0"/> and <paramref name="t1"/> clockwise from 12 o'clock
    /// with true rounded fillets at both outer and inner corners.
    /// </summary>
    public static VectorPath? BuildSectorPath(
        Point c,
        double outer,
        double inner,
        double t0,
        double t1,
        double gap,
        double corner)
        => BuildSectorPathInto(new PathBuilder(), c, outer, inner, t0, t1, gap, corner, shared: false);

    private static VectorPath? BuildSectorPathInto(
        PathBuilder pb,
        Point c,
        double outer,
        double inner,
        double t0,
        double t1,
        double gap,
        double corner,
        bool shared)
    {
        double turns = t1 - t0;
        if (turns <= 1e-6 || outer <= 0.5 || outer <= inner + 0.1)
        {
            return null;
        }

        Point At(double radius, double angle)
            => new((float)(c.X + radius * Math.Cos(angle)), (float)(c.Y + radius * Math.Sin(angle)));

        if (turns >= 1.0 - 1e-6)
        {
            pb.AddCircle(c, (float)outer);
            if (inner > 0.5)
            {
                pb.MoveTo(At(inner, -Math.PI * 0.5));
                pb.AddArc(c, (float)inner, (float)inner, (float)(-Math.PI * 0.5), (float)(-Math.PI), connect: true);
                pb.AddArc(c, (float)inner, (float)inner, (float)(Math.PI * 0.5), (float)(-Math.PI), connect: true);
                pb.Close();
            }
            return shared ? pb.ToPathShared() : pb.ToPath();
        }

        double p = Math.Min(gap * 0.5, (1.0 - turns) * Tau * outer * 0.5);
        double a0 = t0 * Tau - Math.PI * 0.5;
        double a1 = t1 * Tau - Math.PI * 0.5;
        double half = (a1 - a0) * 0.5;
        double s = Math.Sin(Math.Min(half, Math.PI * 0.5));
        if (s * outer <= p + 1e-6)
        {
            return null;
        }

        Point Side(double t, double angle, int sign)
            => new(
                (float)(c.X + t * Math.Cos(angle) - sign * p * Math.Sin(angle)),
                (float)(c.Y + t * Math.Sin(angle) + sign * p * Math.Cos(angle)));

        double band = (outer - inner) * 0.5;
        double ro = Math.Max(0.0, Math.Min(Math.Min(corner, band),
            s >= 0.9999 ? double.PositiveInfinity : (s * outer - p) / (1.0 + s)));
        double dO = Math.Asin(Math.Clamp((p + ro) / (outer - ro), -1.0, 1.0));
        double tO = Math.Sqrt(Math.Max(0.0, (outer - ro) * (outer - ro) - (p + ro) * (p + ro)));

        pb.MoveTo(Side(tO, a0, 1));
        if (ro > 0.01)
        {
            var cStart = At(outer - ro, a0 + dO);
            AddFilletArc(pb, cStart, ro, Side(tO, a0, 1), At(outer, a0 + dO), clockwise: true);
        }

        double oArcStart = a0 + dO;
        double oArcSweep = Math.Max(0.0, (a1 - dO) - oArcStart);
        if (oArcSweep > 1e-6)
        {
            pb.AddArc(c, (float)outer, (float)outer, (float)oArcStart, (float)oArcSweep, connect: true);
        }
        else
        {
            pb.LineTo(At(outer, a1 - dO));
        }

        if (ro > 0.01)
        {
            var cEnd = At(outer - ro, a1 - dO);
            AddFilletArc(pb, cEnd, ro, At(outer, a1 - dO), Side(tO, a1, -1), clockwise: true);
        }

        if (inner > 0.5 && (s * inner > p + 1e-6 || s >= 0.9999))
        {
            double ri = Math.Max(0.0, Math.Min(Math.Min(corner, band),
                s >= 0.9999 ? double.PositiveInfinity : (s * inner - p) / (1.0 - s)));
            double dI = Math.Asin(Math.Clamp((p + ri) / (inner + ri), -1.0, 1.0));
            double tI = Math.Sqrt(Math.Max(0.0, (inner + ri) * (inner + ri) - (p + ri) * (p + ri)));

            pb.LineTo(Side(tI, a1, -1));
            if (ri > 0.01)
            {
                var cEndI = At(inner + ri, a1 - dI);
                AddFilletArc(pb, cEndI, ri, Side(tI, a1, -1), At(inner, a1 - dI), clockwise: true);
            }

            double iArcStart = a1 - dI;
            double iArcSweep = Math.Max(0.0, iArcStart - (a0 + dI));
            if (iArcSweep > 1e-6)
            {
                pb.AddArc(c, (float)inner, (float)inner, (float)iArcStart, (float)(-iArcSweep), connect: true);
            }
            else
            {
                pb.LineTo(At(inner, a0 + dI));
            }

            if (ri > 0.01)
            {
                var cStartI = At(inner + ri, a0 + dI);
                AddFilletArc(pb, cStartI, ri, At(inner, a0 + dI), Side(tI, a0, 1), clockwise: true);
            }
        }
        else
        {
            pb.LineTo(At(p / Math.Max(s, 1e-6), (a0 + a1) * 0.5));
        }

        pb.Close();
        return shared ? pb.ToPathShared() : pb.ToPath();
    }

    private static void AddFilletArc(PathBuilder pb, Point filletCenter, double radius, Point from, Point to, bool clockwise)
    {
        double aStart = Math.Atan2(from.Y - filletCenter.Y, from.X - filletCenter.X);
        double aEnd = Math.Atan2(to.Y - filletCenter.Y, to.X - filletCenter.X);
        double sweep = aEnd - aStart;
        if (clockwise)
        {
            while (sweep < 0.0) sweep += Tau;
            while (sweep >= Tau) sweep -= Tau;
        }
        else
        {
            while (sweep > 0.0) sweep -= Tau;
            while (sweep <= -Tau) sweep += Tau;
        }

        if (Math.Abs(sweep) > 1e-5 && Math.Abs(sweep) < Math.PI + 0.2)
        {
            pb.AddArc(filletCenter, (float)radius, (float)radius, (float)aStart, (float)sweep, connect: true);
        }
        else
        {
            pb.LineTo(to);
        }
    }

    public static string Grouped(double value) => value.ToString("#,0.#", s_enUs);

    public static string Percent(double fraction, int maxDigits = 1)
        => (fraction * 100.0).ToString(maxDigits > 0 ? "#,0." + new string('#', maxDigits) : "#,0", s_enUs) + "%";

    public static float EffectiveTypeXS(ArcDesignTokens tokens) => (float)(tokens.TypeXS > 0.0 ? tokens.TypeXS : 12.0);
    public static float EffectiveTypeSM(ArcDesignTokens tokens) => (float)(tokens.TypeSM > 0.0 ? tokens.TypeSM : 13.0);

    private void SyncTextEngine(TextEngine? engine)
    {
        if (!ReferenceEquals(_lastTextEngine, engine))
        {
            _lastTextEngine = engine;
            _textCache.Clear();
        }
    }

    private (double MaxW, double MaxH) MeasureLabelEnvelope(TextEngine? engine, ArcDesignTokens tokens, string[] labels)
    {
        float xs = EffectiveTypeXS(tokens);
        double maxW = 0.0;
        double maxH = 0.0;
        for (int i = 0; i < labels.Length; i++)
        {
            var (w, h) = MeasureText(engine, labels[i], xs, FontWeight.Normal, tabular: false, float.PositiveInfinity);
            if (w > maxW) maxW = w;
            if (h > maxH) maxH = h;
        }
        return (maxW, maxH);
    }

    private (double Width, double Height) MeasureText(
        TextEngine? engine,
        string text,
        float fontSize,
        FontWeight weight,
        bool tabular,
        float maxWidth)
    {
        if (string.IsNullOrEmpty(text))
        {
            return (0.0, fontSize * 1.3);
        }
        if (engine is not null)
        {
            var layout = GetLayout(engine, text, fontSize, weight, tabular, maxWidth);
            return (layout.Width, layout.Height);
        }
        return (Math.Min(text.Length * fontSize * 0.56, maxWidth), fontSize * 1.3);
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
