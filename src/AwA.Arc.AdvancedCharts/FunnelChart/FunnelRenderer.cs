using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// A rolling numeric text slot matching official <c>TKCode.Arc</c> <c>FunnelRollText</c>:
/// retains the previous string so when the value changes, the old string rolls out and the new string rolls in
/// along the direction of change without allocating text layouts per frame.
/// </summary>
internal struct FunnelRollSlot
{
    public string OldText;
    public string CurrentText;
    public double Value;
    public double Direction;
    public bool HasRoll;

    public bool Set(string text, double value, bool roll)
    {
        if (string.Equals(CurrentText, text, StringComparison.Ordinal))
        {
            Value = value;
            return false;
        }
        Direction = value >= Value ? 1.0 : -1.0;
        if (roll && !string.IsNullOrEmpty(CurrentText))
        {
            OldText = CurrentText;
            HasRoll = true;
        }
        else
        {
            OldText = string.Empty;
            HasRoll = false;
        }
        CurrentText = text;
        Value = value;
        return true;
    }

    public void ClearRoll()
    {
        OldText = string.Empty;
        HasRoll = false;
    }
}

/// <summary>One row of the floating funnel tooltip matching official <c>TKCode.Arc</c> <c>ChartsBTipRow</c>.</summary>
internal readonly record struct FunnelTooltipRow(
    string LeftText,
    string? RightText,
    float LeftSize,
    float RightSize,
    FontWeight LeftWeight,
    FontWeight RightWeight,
    Color LeftColor,
    Color RightColor,
    bool RightTabular,
    Color? Swatch,
    double MarginTop,
    double MinHeight);

/// <summary>
/// Zero-allocation per-frame vector &amp; typography renderer for <see cref="FunnelChart"/> on AwAUI's
/// <see cref="DrawingSurface"/>, reproducing official <c>TKCode.Arc</c> <c>FunnelChart.Drawing.cs</c>
/// and <c>ChartsBTooltip.cs</c> 1:1.
/// </summary>
internal sealed class FunnelRenderer
{
    public const int SamplesPerColumn = 20;
    public const double Plateau = 0.18;
    public const double TextInset = 10.0;
    public const double TextTop = 8.0;
    public const double VerticalEdge = 16.0;
    public const double BottomRoom = 16.0;
    public const double LeaveDistance = 14.0;
    public const double FillStrength = 0.30;
    public const double ColorSteps = 24.0;

    public const float TypeXS = 12f;
    public const float TypeSM = 14f;
    public const float TypeBase = 16f;
    public const double LineXS = 18.0;   // Math.Ceiling(12 * 1.5)
    public const double LineBase = 24.0; // Math.Ceiling(16 * 1.5)
    public const double HeaderHeight = TextTop + LineXS * 4.0 + 2.0 + LineBase; // 106.0

    public const double TooltipPadX = 12.0;
    public const double TooltipPadY = 10.0;
    public const double TooltipMinWidth = 180.0;
    public const double TooltipMaxWidth = 240.0;
    public const double TooltipRadius = 14.0;
    public const double TooltipRowGap = 2.0;
    public const double TooltipColumnGap = 12.0;
    public const double TooltipSwatchSize = 10.0;
    public const double TooltipSwatchLead = 18.0;

    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly Stroke s_separatorStroke = new(1.0f);
    private static readonly Stroke s_bandStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_seamStroke = new(1.0f, StrokeCap.Butt, StrokeJoin.Round);
    private static readonly Stroke s_tooltipBorderStroke = new(1.0f);
    private static readonly Stroke s_focusRingStroke = new(2.0f);

    private static readonly BoxShadow s_floatingShadowLight1 = new(0f, 16f, 36f, 0f, Color.FromRgba(0, 0, 0, 26));
    private static readonly BoxShadow s_floatingShadowLight2 = new(0f, 3f, 10f, 0f, Color.FromRgba(0, 0, 0, 12));
    private static readonly BoxShadow s_floatingShadowDark = new(0f, 18f, 42f, 0f, Color.FromRgba(0, 0, 0, 96));

    // Reusable scratch buffers for zero-allocation path construction & band caching (lazily allocated on first paint)
    private Point[] _upperPts = [];
    private Point[] _lowerPts = [];
    private PathBuilder? _fillPb;
    private PathBuilder? _upperPb;
    private PathBuilder? _lowerPb;
    private CircleInstance[] _dotInstances = [];

    private struct CachedBandLayer
    {
        public VectorPath? FillPath;
        public VectorPath? UpperPath;
        public VectorPath? LowerPath;
    }

    private CachedBandLayer[] _cachedBands = [];
    private double[] _cachedBandValues = [];
    private int _cachedBandStageCount = -1;
    private int _cachedBandLayerCount = -1;
    private float _cachedBandWidth = -1f;
    private float _cachedBandHeight = -1f;
    private bool _cachedBandVertical;
    private double _cachedBandThickness = -1;
    private double _cachedBandExtent = -1;
    private double _cachedBandCenter = -1;

    // Cached text layouts keyed without color so opacity/theme switches never re-shape glyphs unnecessarily
    private TextEngine? _lastTextEngine;
    private readonly Dictionary<(string Text, float Size, FontWeight Weight, bool Tabular, float MaxWidth, int MaxLines), TextLayout> _textCache = new();

    public readonly struct LayoutMetrics
    {
        public required float Width { get; init; }
        public required float Height { get; init; }
        public required bool IsVertical { get; init; }
        public required double Thickness { get; init; }
        public required double ColumnExtent { get; init; }
        public required double BandCenter { get; init; }

        public Rect ColumnRect(double at) => IsVertical
            ? new Rect(0f, (float)(at * ColumnExtent), Width, (float)ColumnExtent)
            : new Rect((float)(at * ColumnExtent), 0f, (float)ColumnExtent, Height);

        public Point Map(double along, double across) => IsVertical
            ? new Point((float)(BandCenter + across * Thickness), (float)(along * ColumnExtent))
            : new Point((float)(along * ColumnExtent), (float)(BandCenter + across * Thickness));

        public double LabelWidth => IsVertical
            ? Math.Max(40.0, Width - (VerticalEdge * 2.0 + Thickness) - TextInset)
            : Math.Max(20.0, ColumnExtent - TextInset * 2.0);
    }

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required FunnelModel Model { get; init; }
        public required LayoutMetrics Metrics { get; init; }
        public required ReadOnlyMemory<double> BandValues { get; init; }
        public required bool IsRevealed { get; init; }
        public required double RevealFade { get; init; }
        public required bool IsEmptyView { get; init; }
        public required string EmptyLabel { get; init; }
        public required double HighlightAt { get; init; }
        public required double HighlightOpacity { get; init; }
        public required float HighlightRadius { get; init; }
        public required double RollProgress { get; init; }
        public required FunnelRollSlot[] Counts { get; init; }
        public required FunnelRollSlot[] Rates { get; init; }
        public required FunnelRollSlot[] Drops { get; init; }
        public required bool DrawFlow { get; init; }
        public required FunnelFlowSim FlowSim { get; init; }
        public required float DotRadius { get; init; }
        public required bool ShowFocusRing { get; init; }
        public required IReadOnlyList<FunnelTooltipRow> TooltipRows { get; init; }
        public required Point TooltipOrigin { get; init; }
        public required Size TooltipSize { get; init; }
        public required double TooltipPresence { get; init; }
    }

    public static LayoutMetrics ComputeMetrics(
        float width,
        int stageCount,
        FunnelOrientation orientation,
        float bandHeight,
        float verticalRowHeight,
        float headerGap)
    {
        float w = MathF.Max(120f, width);
        bool vertical = orientation switch
        {
            FunnelOrientation.Vertical => true,
            FunnelOrientation.Horizontal => false,
            _ => w < FunnelChart.VerticalBelowWidth,
        };
        double thickness = vertical
            ? FunnelFormatting.Clamp(w * 0.42, 96.0, 240.0)
            : Math.Max(1.0, bandHeight);
        int count = Math.Max(1, stageCount);
        double extent = vertical ? Math.Max(48.0, verticalRowHeight) : w / (double)count;
        double center = vertical
            ? VerticalEdge + thickness * 0.5
            : HeaderHeight + headerGap + thickness * 0.5;
        float height = vertical
            ? (float)Math.Max(160.0, stageCount * Math.Max(48.0, verticalRowHeight))
            : (float)(HeaderHeight + headerGap + thickness + BottomRoom);

        return new LayoutMetrics
        {
            Width = w,
            Height = height,
            IsVertical = vertical,
            Thickness = thickness,
            ColumnExtent = extent,
            BandCenter = center,
        };
    }

    public static Color SeriesColor(ArcDesignTokens tokens, int index) => ((((index % 4) + 4) % 4)) switch
    {
        0 => tokens.Series1,
        1 => tokens.Series2,
        2 => tokens.Series3,
        _ => tokens.Series4,
    };

    public static Color LayerColor(ArcDesignTokens tokens, FunnelModel model, int layer, double amount)
    {
        Color base0 = model.Segments.Count > 0 && model.Segments[0].Color is { } c0
            ? c0
            : SeriesColor(tokens, 0);
        Color target = layer >= 0 && layer < model.Segments.Count && model.Segments[layer].Color is { } ck
            ? ck
            : SeriesColor(tokens, layer % 4);
        return FunnelFormatting.Lerp(base0, target, amount);
    }

    /// <summary>Evaluates a layer's normalized edges along the band: flat on each stage's plateau, S-curve between them.</summary>
    public static void EvaluateEdges(ReadOnlySpan<double> band, int stageCount, int layer, double along, out double low, out double high)
    {
        if (stageCount <= 0 || band.Length == 0)
        {
            low = 0.0;
            high = 0.0;
            return;
        }
        double position = along - 0.5;
        int left = (int)Math.Floor(position);
        int clamped = Math.Clamp(left, 0, stageCount - 1);
        int a = FunnelModel.SpringIndex(layer, clamped, stageCount);
        if (left < 0 || left >= stageCount - 1)
        {
            low = band[a];
            high = band[a + 1];
            return;
        }
        int b = FunnelModel.SpringIndex(layer, left + 1, stageCount);
        double t = Math.Clamp((position - left - Plateau) / (1.0 - 2.0 * Plateau), 0.0, 1.0);
        double eased = t * t * (3.0 - 2.0 * t);
        low = band[a] + (band[b] - band[a]) * eased;
        high = band[a + 1] + (band[b + 1] - band[a + 1]) * eased;
    }

    public Size MeasureTooltip(TextEngine? textEngine, IReadOnlyList<FunnelTooltipRow> rows)
    {
        if (rows.Count == 0)
        {
            return default;
        }
        if (textEngine is not null && !ReferenceEquals(_lastTextEngine, textEngine))
        {
            _textCache.Clear();
            _lastTextEngine = textEngine;
        }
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
                if (textEngine is not null)
                {
                    var rl = GetLayout(textEngine, row.RightText, row.RightSize, row.RightWeight, row.RightTabular, float.PositiveInfinity, 1);
                    rightW = rl.Width;
                    rightH = rl.Height;
                }
                else
                {
                    rightW = row.RightText.Length * row.RightSize * 0.58;
                    rightH = row.RightSize * 1.4;
                }
            }

            double leftAvail = Math.Max(16.0, innerMax - lead - (string.IsNullOrEmpty(row.RightText) ? 0.0 : rightW + TooltipColumnGap));
            double leftW = 0.0;
            double leftH = 0.0;
            if (!string.IsNullOrEmpty(row.LeftText))
            {
                if (textEngine is not null)
                {
                    var ll = GetLayout(textEngine, row.LeftText, row.LeftSize, row.LeftWeight, tabular: false, (float)leftAvail, 1);
                    leftW = ll.Width;
                    leftH = ll.Height;
                }
                else
                {
                    leftW = Math.Min(leftAvail, row.LeftText.Length * row.LeftSize * 0.56);
                    leftH = row.LeftSize * 1.4;
                }
            }

            double rowW = lead + leftW + (string.IsNullOrEmpty(row.RightText) ? 0.0 : TooltipColumnGap + rightW);
            maxRowW = Math.Max(maxRowW, rowW);
            double rowH = Math.Max(row.MinHeight, Math.Max(leftH, rightH));
            totalH += (i > 0 ? TooltipRowGap : 0.0) + row.MarginTop + rowH;
        }

        double width = Math.Clamp(maxRowW + TooltipPadX * 2.0, TooltipMinWidth, TooltipMaxWidth);
        double height = totalH + TooltipPadY * 2.0;
        return new Size((float)Math.Ceiling(width), (float)Math.Ceiling(height));
    }

    public void Paint(DrawingContext dc, TextEngine? textEngine, in PaintState state)
    {
        var m = state.Metrics;
        if (m.Width <= 1f || m.Height <= 1f)
        {
            return;
        }
        if (textEngine is not null && !ReferenceEquals(_lastTextEngine, textEngine))
        {
            _textCache.Clear();
            _lastTextEngine = textEngine;
        }

        var tokens = state.Tokens;

        if (state.IsEmptyView)
        {
            if (textEngine is not null && !string.IsNullOrEmpty(state.EmptyLabel))
            {
                var emptyLayout = GetLayout(textEngine, state.EmptyLabel, TypeSM, FontWeight.Normal, tabular: false, float.PositiveInfinity, 1);
                float ex = (m.Width - emptyLayout.Width) * 0.5f;
                float ey = (m.Height - emptyLayout.Height) * 0.5f;
                emptyLayout.Paint(dc, new Point(ex, ey), new Paint(tokens.TextMuted));
            }
            return;
        }

        double revealFade = Math.Clamp(state.RevealFade, 0.0, 1.0);
        bool pushRevealLayer = revealFade < 0.995;
        if (pushRevealLayer)
        {
            dc.PushLayer(new LayerOptions((float)revealFade));
        }

        // 1. Gliding column highlight pill
        double highlightOpacity = Math.Clamp(state.HighlightOpacity, 0.0, 1.0);
        if (highlightOpacity > 0.002)
        {
            var colRect = m.ColumnRect(state.HighlightAt);
            var fill = FunnelFormatting.Alpha(tokens.Foreground, 0.06 * highlightOpacity);
            dc.FillRoundRect(new RoundRect(colRect, state.HighlightRadius), fill);
        }

        // 2. Stage column / row hairline separators
        DrawSeparators(dc, tokens, m, state.Model.StageCount);

        // 3. Smooth curved-trapezoid funnel bands
        DrawBands(dc, state);

        // 4. Streaming flow dots with real drop-off exit trajectories
        if (state.DrawFlow)
        {
            DrawDots(dc, state);
        }

        // 5. Stage headers + rolling tabular counts, retention %, and drop-off readouts
        if (textEngine is not null)
        {
            DrawText(dc, textEngine, state);
        }

        // 6. Keyboard focus-visible outline
        if (state.ShowFocusRing)
        {
            var focusRect = new Rect(0f, 0f, m.Width, m.Height).Inflate(1f);
            dc.StrokeRoundRect(new RoundRect(focusRect, state.HighlightRadius + 2f), tokens.FocusRing, s_focusRingStroke);
        }

        if (pushRevealLayer)
        {
            dc.PopLayer();
        }

        // 7. Floating breakdown tooltip (drawn on top with ShadowFloating)
        if (textEngine is not null && state.TooltipPresence > 0.001 && state.TooltipRows.Count > 0)
        {
            DrawTooltip(dc, textEngine, state);
        }
    }

    private static void DrawSeparators(DrawingContext dc, ArcDesignTokens tokens, in LayoutMetrics m, int stageCount)
    {
        var color = tokens.BorderSubtle;
        for (int i = 1; i < stageCount; i++)
        {
            float at = (float)(Math.Round(i * m.ColumnExtent) + 0.5);
            if (m.IsVertical)
            {
                dc.DrawLine(new Point(0f, at), new Point(m.Width, at), color, s_separatorStroke);
            }
            else
            {
                dc.DrawLine(new Point(at, 0f), new Point(at, m.Height - (float)(BottomRoom * 0.5)), color, s_separatorStroke);
            }
        }
    }

    private void DrawBands(DrawingContext dc, in PaintState state)
    {
        var model = state.Model;
        var band = state.BandValues.Span;
        if (!state.IsRevealed || model.StageCount == 0 || band.Length != model.SpringLength)
        {
            return;
        }

        var m = state.Metrics;
        var tokens = state.Tokens;
        int samples = model.StageCount * SamplesPerColumn + 1;
        if (_upperPts.Length < samples)
        {
            _upperPts = new Point[samples];
            _lowerPts = new Point[samples];
        }

        double splitAmount = band[^1];
        double amount = Math.Round(Math.Clamp(splitAmount, 0.0, 1.0) * ColorSteps) / ColorSteps;
        int layerCount = model.LayerCount;
        int lastLayer = layerCount - 1;

        bool geometryMatches = _cachedBands.Length == layerCount
            && _cachedBandValues.Length == band.Length
            && _cachedBandStageCount == model.StageCount
            && _cachedBandLayerCount == layerCount
            && _cachedBandWidth == m.Width
            && _cachedBandHeight == m.Height
            && _cachedBandVertical == m.IsVertical
            && _cachedBandThickness == m.Thickness
            && _cachedBandExtent == m.ColumnExtent
            && _cachedBandCenter == m.BandCenter;
        if (geometryMatches)
        {
            for (int i = 0; i < band.Length; i++)
            {
                if (_cachedBandValues[i] != band[i])
                {
                    geometryMatches = false;
                    break;
                }
            }
        }

        if (!geometryMatches)
        {
            if (_cachedBands.Length != layerCount)
            {
                _cachedBands = new CachedBandLayer[layerCount];
            }
            if (_cachedBandValues.Length != band.Length)
            {
                _cachedBandValues = new double[band.Length];
            }
            band.CopyTo(_cachedBandValues);
            _cachedBandStageCount = model.StageCount;
            _cachedBandLayerCount = layerCount;
            _cachedBandWidth = m.Width;
            _cachedBandHeight = m.Height;
            _cachedBandVertical = m.IsVertical;
            _cachedBandThickness = m.Thickness;
            _cachedBandExtent = m.ColumnExtent;
            _cachedBandCenter = m.BandCenter;

            for (int k = 0; k < layerCount; k++)
            {
                double widest = 0.0;
                for (int j = 0; j < samples; j++)
                {
                    double along = (double)j / SamplesPerColumn;
                    EvaluateEdges(band, model.StageCount, k, along, out double low, out double high);
                    widest = Math.Max(widest, high - low);
                    _upperPts[j] = m.Map(along, low);
                    _lowerPts[j] = m.Map(along, high);
                }

                if (widest * m.Thickness <= 0.2)
                {
                    _cachedBands[k] = default;
                    continue;
                }

                var fillPb = _fillPb ??= new PathBuilder();
                fillPb.Clear();
                fillPb.MoveTo(_upperPts[0]);
                for (int j = 1; j < samples; j++)
                {
                    fillPb.LineTo(_upperPts[j]);
                }
                for (int j = samples - 1; j >= 0; j--)
                {
                    fillPb.LineTo(_lowerPts[j]);
                }
                var fillPath = fillPb.Close().ToPath();

                var upperPb = _upperPb ??= new PathBuilder();
                upperPb.Clear();
                upperPb.MoveTo(_upperPts[0]);
                for (int j = 1; j < samples; j++)
                {
                    upperPb.LineTo(_upperPts[j]);
                }
                var upperPath = upperPb.ToPath();

                var lowerPb = _lowerPb ??= new PathBuilder();
                lowerPb.Clear();
                lowerPb.MoveTo(_lowerPts[0]);
                for (int j = 1; j < samples; j++)
                {
                    lowerPb.LineTo(_lowerPts[j]);
                }
                var lowerPath = lowerPb.ToPath();

                _cachedBands[k] = new CachedBandLayer
                {
                    FillPath = fillPath,
                    UpperPath = upperPath,
                    LowerPath = lowerPath,
                };
            }
        }

        bool totalMode = amount <= 0.001;
        for (int k = 0; k < layerCount; k++)
        {
            ref readonly var cached = ref _cachedBands[k];
            if (cached.FillPath is null)
            {
                continue;
            }

            Color stroke = LayerColor(tokens, model, k, amount);
            Color fill = FunnelFormatting.MixIn(stroke, FillStrength, tokens.Surface);
            // Inner edges start in the fill color, hiding seams between stacked layers in total view.
            Color inner = FunnelFormatting.Lerp(fill, stroke, amount);

            dc.FillPath(cached.FillPath, fill);
            dc.StrokePath(cached.UpperPath!, k == 0 ? stroke : inner, k == 0 || !totalMode ? s_bandStroke : s_seamStroke);
            dc.StrokePath(cached.LowerPath!, k == lastLayer ? stroke : inner, k == lastLayer || !totalMode ? s_bandStroke : s_seamStroke);
        }
    }

    private void DrawDots(DrawingContext dc, in PaintState state)
    {
        var model = state.Model;
        var band = state.BandValues.Span;
        if (model.StageCount == 0 || band.Length != model.SpringLength)
        {
            return;
        }

        var m = state.Metrics;
        var tokens = state.Tokens;
        double splitAmount = band[^1];
        double amount = Math.Round(Math.Clamp(splitAmount, 0.0, 1.0) * ColorSteps) / ColorSteps;
        bool isTotal = amount <= 0.0;
        double stages = model.StageCount;
        float radius = MathF.Max(1f, state.DotRadius);
        int lastLayer = model.LayerCount - 1;
        var dots = state.FlowSim.Dots;

        if (_dotInstances.Length < dots.Length)
        {
            _dotInstances = new CircleInstance[Math.Max(dots.Length, _dotInstances.Length * 2)];
        }

        int emitted = 0;
        for (int i = 0; i < dots.Length; i++)
        {
            ref readonly var dot = ref dots[i];
            if (!dot.IsAlive)
            {
                continue;
            }
            double along = Math.Min(dot.Along, stages);
            EvaluateEdges(band, model.StageCount, dot.Layer, along, out double low, out double high);
            double across = low + (high - low) * dot.Lane;
            double push = 0.0;

            // Fade in at mouth of band and out at its far end
            double opacity = Math.Min(1.0, Math.Min(along / 0.2, (stages - along) / 0.2));
            if (dot.Leaving >= 0.0)
            {
                double t = Math.Min(1.0, dot.Leaving / FunnelFlowSim.LeaveSeconds);
                int outward = dot.Lane < 0.5 ? -1 : 1;
                double edge = outward < 0 ? low : high;
                if (isTotal)
                {
                    EvaluateEdges(band, model.StageCount, outward < 0 ? 0 : lastLayer, along, out double outerLow, out double outerHigh);
                    edge = outward < 0 ? outerLow : outerHigh;
                }
                across += (edge - across) * Math.Min(1.0, t * 2.0);
                push = outward * LeaveDistance * t;
                opacity = Math.Min(opacity, 1.0 - t);
            }

            if (opacity <= 0.01)
            {
                continue;
            }

            var pt = m.Map(along, across);
            pt = m.IsVertical
                ? new Point(pt.X + (float)push, pt.Y)
                : new Point(pt.X, pt.Y + (float)push);

            Color dotColor = LayerColor(tokens, model, dot.Layer, amount);
            _dotInstances[emitted++] = new CircleInstance(pt, radius, FunnelFormatting.Alpha(dotColor, opacity));
        }

        if (emitted > 0)
        {
            dc.FillCircles(_dotInstances.AsSpan(0, emitted));
        }
    }

    private void DrawText(DrawingContext dc, TextEngine textEngine, in PaintState state)
    {
        var model = state.Model;
        var m = state.Metrics;
        var tokens = state.Tokens;
        double roll = state.RollProgress;
        double rollBy = TypeXS * 0.8;
        float labelMaxWidth = (float)m.LabelWidth;

        for (int i = 0; i < model.StageCount; i++)
        {
            var stage = model.Stages[i];
            string stageName = string.IsNullOrEmpty(stage.Label) ? stage.Key : stage.Label;
            var labelLayout = GetLayout(textEngine, stageName, TypeXS, FontWeight.Normal, tabular: false, labelMaxWidth, maxLines: 2);

            if (m.IsVertical)
            {
                double x = VerticalEdge * 2.0 + m.Thickness;
                double y = i * m.ColumnExtent + TextTop;
                labelLayout.PaintDirect(dc, new Point((float)x, (float)y), new Paint(tokens.TextSecondary));
                y += labelLayout.Height + 2.0;

                if (i < state.Counts.Length)
                {
                    DrawRollSlot(dc, textEngine, in state.Counts[i], x, y, TypeBase, FontWeight.Medium, tokens.Foreground, roll, rollBy);
                }
                y += LineBase;

                double rateWidth = 0.0;
                if (i < state.Rates.Length)
                {
                    rateWidth = DrawRollSlot(dc, textEngine, in state.Rates[i], x, y, TypeXS, FontWeight.Normal, tokens.TextSecondary, roll, rollBy);
                }
                if (i < state.Drops.Length && (!string.IsNullOrEmpty(state.Drops[i].CurrentText) || state.Drops[i].HasRoll))
                {
                    double dropOffset = Math.Max(TypeXS * 3.6, rateWidth + 8.0);
                    DrawRollSlot(dc, textEngine, in state.Drops[i], x + dropOffset, y, TypeXS, FontWeight.Normal, tokens.TextMuted, roll, rollBy);
                }
            }
            else
            {
                double colX = i * m.ColumnExtent;
                double x = colX + TextInset;
                dc.Save();
                dc.ClipRect(new Rect((float)colX, 0f, (float)m.ColumnExtent, (float)HeaderHeight));

                double y = TextTop;
                labelLayout.PaintDirect(dc, new Point((float)x, (float)y), new Paint(tokens.TextSecondary));
                y += LineXS * 2.0 + 2.0;

                if (i < state.Counts.Length)
                {
                    DrawRollSlot(dc, textEngine, in state.Counts[i], x, y, TypeBase, FontWeight.Medium, tokens.Foreground, roll, rollBy);
                }
                y += LineBase;

                if (i < state.Rates.Length)
                {
                    DrawRollSlot(dc, textEngine, in state.Rates[i], x, y, TypeXS, FontWeight.Normal, tokens.TextSecondary, roll, rollBy);
                }
                y += LineXS;

                if (i < state.Drops.Length && (!string.IsNullOrEmpty(state.Drops[i].CurrentText) || state.Drops[i].HasRoll))
                {
                    DrawRollSlot(dc, textEngine, in state.Drops[i], x, y, TypeXS, FontWeight.Normal, tokens.TextMuted, roll, rollBy);
                }

                dc.Restore();
            }
        }
    }

    private double DrawRollSlot(
        DrawingContext dc,
        TextEngine textEngine,
        in FunnelRollSlot slot,
        double x,
        double y,
        float fontSize,
        FontWeight weight,
        Color color,
        double progress,
        double distance)
    {
        if (string.IsNullOrEmpty(slot.CurrentText) && !slot.HasRoll)
        {
            return 0.0;
        }

        double t = Math.Clamp(progress, 0.0, 1.0);
        if (!slot.HasRoll || t >= 0.999)
        {
            if (string.IsNullOrEmpty(slot.CurrentText))
            {
                return 0.0;
            }
            var nowLayout = GetLayout(textEngine, slot.CurrentText, fontSize, weight, tabular: true, float.PositiveInfinity, 1);
            nowLayout.PaintDirect(dc, new Point((float)x, (float)y), new Paint(color));
            return nowLayout.Width;
        }

        if (!string.IsNullOrEmpty(slot.OldText) && (1.0 - t) > 0.01)
        {
            var oldLayout = GetLayout(textEngine, slot.OldText, fontSize, weight, tabular: true, float.PositiveInfinity, 1);
            double oldY = y - slot.Direction * distance * t;
            oldLayout.PaintDirect(dc, new Point((float)x, (float)oldY), new Paint(FunnelFormatting.Alpha(color, 1.0 - t)));
        }

        double width = 0.0;
        if (!string.IsNullOrEmpty(slot.CurrentText) && t > 0.01)
        {
            var nowLayout = GetLayout(textEngine, slot.CurrentText, fontSize, weight, tabular: true, float.PositiveInfinity, 1);
            double nowY = y + slot.Direction * distance * (1.0 - t);
            nowLayout.PaintDirect(dc, new Point((float)x, (float)nowY), new Paint(FunnelFormatting.Alpha(color, t)));
            width = nowLayout.Width;
        }
        return width;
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
                ? GetLayout(textEngine, row.RightText, row.RightSize, row.RightWeight, row.RightTabular, float.PositiveInfinity, 1)
                : null;

            double lead = row.Swatch.HasValue ? TooltipSwatchLead : 0.0;
            double leftAvail = Math.Max(16.0, innerMax - lead - (rightLayout is not null ? rightLayout.Width + TooltipColumnGap : 0.0));
            TextLayout? leftLayout = !string.IsNullOrEmpty(row.LeftText)
                ? GetLayout(textEngine, row.LeftText, row.LeftSize, row.LeftWeight, tabular: false, (float)leftAvail, 1)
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

    private TextLayout GetLayout(
        TextEngine engine,
        string text,
        float fontSize,
        FontWeight weight,
        bool tabular,
        float maxWidth,
        int maxLines)
    {
        float quantizedW = float.IsInfinity(maxWidth) ? float.PositiveInfinity : MathF.Round(maxWidth * 2f) * 0.5f;
        var key = (text, fontSize, weight, tabular, quantizedW, maxLines);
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
            MaxLines = maxLines,
            Ellipsis = float.IsInfinity(quantizedW) ? null : ParagraphStyle.HorizontalEllipsis,
        };
        var layout = engine.CreateLayout(text, para, quantizedW);
        _textCache[key] = layout;
        return layout;
    }
}
