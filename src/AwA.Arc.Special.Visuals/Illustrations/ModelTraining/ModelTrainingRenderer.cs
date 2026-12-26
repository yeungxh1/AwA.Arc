using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Allocation-light text layout cache for <see cref="ModelTraining"/> surfaces.
/// Resets cleanly if the active <see cref="TextEngine"/> instance changes.
/// </summary>
internal sealed class ModelTrainingTextCache
{
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    private readonly Dictionary<CacheKey, TextLayout> _cache = new(192);
    private TextEngine? _engine;
    private int _misses;

    public int Misses => _misses;

    private readonly record struct CacheKey(
        string Text,
        int SizeDeci,
        bool Medium,
        bool Tabular,
        int TrackingMilli,
        int LineHeightDeci,
        int MaxWidthPx,
        TextAlign Align,
        bool Wrap);

    public TextLayout Get(
        TextEngine engine,
        string text,
        float size = 12f,
        bool medium = false,
        bool tabular = false,
        float letterSpacing = 0f,
        float lineHeight = 0f,
        float maxWidth = float.PositiveInfinity,
        TextAlign align = TextAlign.Start,
        bool wrap = false)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _cache.Clear();
            _engine = engine;
        }
        if (_cache.Count > 512)
        {
            _cache.Clear();
        }
        int widthKey = float.IsFinite(maxWidth) ? Math.Max(1, (int)MathF.Round(maxWidth)) : -1;
        var key = new CacheKey(
            text,
            (int)MathF.Round(size * 10f),
            medium,
            tabular,
            (int)MathF.Round(letterSpacing * 1000f),
            (int)MathF.Round(lineHeight * 10f),
            widthKey,
            align,
            wrap);
        if (_cache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        _misses++;
        var lh = lineHeight > 0f ? LineHeight.Pixels(lineHeight) : LineHeight.Normal;
        var style = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = size,
            FontWeight = medium ? FontWeight.Medium : FontWeight.Normal,
            Color = Color.Black,
            LetterSpacing = letterSpacing,
            LineHeight = lh,
            Features = tabular ? s_tabular : null,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = align,
            LineHeight = lh,
            MaxLines = wrap ? 0 : 1,
            Ellipsis = !wrap && widthKey > 0 ? ParagraphStyle.HorizontalEllipsis : null,
            WhiteSpace = wrap ? WhiteSpace.Normal : WhiteSpace.NoWrap,
        };
        var layout = engine.CreateLayout(text, para, widthKey > 0 ? widthKey : float.PositiveInfinity);
        _cache[key] = layout;
        return layout;
    }

    public TextLayout BuildCompactCaption(
        TextEngine engine,
        string prefix,
        string body,
        float size,
        float lineHeight,
        float letterSpacing,
        Color prefixColor,
        Color bodyColor,
        float maxWidth)
    {
        var lh = LineHeight.Pixels(lineHeight);
        var bodyStyle = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = size,
            FontWeight = FontWeight.Normal,
            Color = bodyColor,
            LetterSpacing = letterSpacing,
            LineHeight = lh,
        };
        var prefixStyle = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = size,
            FontWeight = FontWeight.Medium,
            Color = prefixColor,
            LetterSpacing = letterSpacing,
            LineHeight = lh,
        };
        var para = new ParagraphStyle
        {
            TextStyle = bodyStyle,
            TextAlign = TextAlign.Center,
            LineHeight = lh,
            WhiteSpace = WhiteSpace.Normal,
        };
        var pb = new ParagraphBuilder(para, engine);
        pb.PushStyle(prefixStyle);
        pb.AddText(prefix);
        pb.Pop();
        pb.AddText(body);
        var layout = pb.Build();
        layout.Layout(MathF.Max(40f, maxWidth));
        return layout;
    }

    public static void Paint(DrawingContext dc, TextLayout layout, float x, float y, Color color, float opacity = 1f)
    {
        if (opacity <= 0.001f || color.A <= 0f)
        {
            return;
        }
        Color effective = opacity >= 0.999f ? color : ArcSpecialParts.WithAlpha(color, color.A * opacity);
        layout.Paint(dc, new Point(x, y), new Paint(effective));
    }

    public void Clear() => _cache.Clear();
}

/// <summary>
/// Full 1:1 visual engine for <see cref="ModelTraining"/>: renders the 2.5D network &amp; data stack stage,
/// the readout panel (Loss/Epoch stats, 72-sample Loss chart with validation point, and Evaluation row with
/// animated EvalMark + spring-scaled status pill), the 5-step progress bar, and the centered wrapped caption.
/// All animations run inside <see cref="DrawingSurface"/> paint callbacks with zero per-frame DOM rebuilds.
/// </summary>
internal sealed class ModelTrainingRenderer
{
    private static readonly double[] s_barShares = [0.78, 0.92, 0.56, 0.84, 0.66];
    private static readonly float[] s_heldOutDash = [3f, 3f];
    private static readonly float[] s_chartGridDash = [2f, 3f];
    private static readonly string[] s_probabilities = BuildProbabilities();

    // Pre-allocated strokes (zero per-frame Stroke allocations)
    private static readonly Stroke s_stroke1 = new(1f);
    private static readonly Stroke s_stroke1_25 = new(1.25f);
    private static readonly Stroke s_stroke1_5 = new(1.5f);
    private static readonly Stroke s_stroke2 = new(2f);
    private static readonly Stroke s_stroke1Round = new(1f, StrokeCap.Round);
    private static readonly Stroke s_stroke1_25Round = new(1.25f, StrokeCap.Round);
    private static readonly Stroke s_stroke1_75Round = new(1.75f, StrokeCap.Round);
    private static readonly Stroke s_stroke1_75RoundJoin = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_stroke2RoundJoin = new(2f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_stroke2_25RoundJoin = new(2.25f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_sheetHeldOutStroke = new(1f, StrokeCap.Butt, StrokeJoin.Miter, 4f, s_heldOutDash);
    private static readonly Stroke s_chartGridStroke = new(1f, StrokeCap.Butt, StrokeJoin.Miter, 4f, s_chartGridDash);
    private static readonly Stroke[] s_edgeStrokes = BuildEdgeStrokes();

    private static Stroke[] BuildEdgeStrokes()
    {
        // Quantized in 1/20 px increments from 0.00 to 4.00 px (81 entries)
        var arr = new Stroke[81];
        for (int i = 0; i < arr.Length; i++)
        {
            arr[i] = new Stroke(i / 20f, StrokeCap.Round);
        }
        return arr;
    }

    private static Stroke GetEdgeStroke(double width)
    {
        int idx = Math.Clamp((int)Math.Round(width * 20.0), 0, s_edgeStrokes.Length - 1);
        return s_edgeStrokes[idx];
    }

    // Cached formatted strings so steady frames allocate zero strings
    private int _cachedTrainSamples = -1;
    private ModelTrainingLabels? _cachedTrainLabels;
    private string _cachedTrainMeta = "";
    private int _cachedHeldSamples = -1;
    private ModelTrainingLabels? _cachedHeldLabels;
    private string _cachedHeldMeta = "";
    private double _cachedTargetVal = double.NaN;
    private ModelTrainingLabels? _cachedTargetLabels;
    private string _cachedTargetStr = "";
    private double _cachedStartedAtVal = double.NaN;
    private ModelTrainingLabels? _cachedStartedAtLabels;
    private string _cachedStartedAtStr = "";
    private int _cachedEpochOfVal = -1;
    private ModelTrainingLabels? _cachedEpochOfLabels;
    private string _cachedEpochOfStr = "";
    private double _cachedValLoss = double.NaN;
    private ModelTrainingLabels? _cachedValLabels;
    private string _cachedValStr = "";
    private int _cachedLossHundredths = int.MinValue;
    private string _cachedLossStr = "";
    private int _cachedScoreTenths = int.MinValue;
    private string _cachedScoreStr = "";

    private const int ChartSamples = 72;
    private const float ChartLeft = 2f;
    private const float ChartTop = 10f;
    private const float ChartAxis = 92f;
    private const float ChartHeight = 112f;

    private readonly ModelTrainingTextCache _text = new();
    private readonly ModelTrainingLayout _layout = new();
    private readonly ModelTrainingPath _curve = new();
    private readonly double[] _curveLengths = new double[ChartSamples + 1];
    private readonly ModelTrainingPath _evalSpin = new();
    private readonly ModelTrainingPath _evalCheck = new();

    private float _builtChartWidth;
    private int _builtChartVersion = -1;

    // Smooth panel transitions (matching official ModelTrainingTheme.axaml 0.36s stat fade & 0.2s/0.44s tag spring)
    private bool _measuredInit;
    private bool _lastMeasured;
    private double _measuredFrom = 1.0;
    private double _measuredStart = -10.0;

    private int _lastEvalState = -1;
    private int _prevEvalState = -1;
    private double _evalChangeWall = -10.0;

    // Cached compact rich caption
    private TextLayout? _compactCaptionLayout;
    private string _compactCaptionKey = "";
    private float _compactCaptionWidth;
    private Color _compactCaptionPrefixColor;
    private Color _compactCaptionBodyColor;
    private TextEngine? _compactCaptionEngine;

    public ModelTrainingRenderer()
    {
        var center = new Point(12f, 12f);
        _evalSpin.MoveTo(ModelTrainingPath.OnCircle(center, 10.5, 0)).ArcTo(center, 10.5, 0, 359.9, 4);
        _evalCheck.MoveTo(new Point(7.5f, 12.4f)).LineTo(new Point(10.6f, 15.4f)).LineTo(new Point(16.5f, 9f));
    }

    public ModelTrainingLayout Layout => _layout;
    public int TextMisses => _text.Misses;
    public float PanelMeasuredHeight { get; private set; } = 248f;
    public float CaptionMeasuredHeight { get; private set; } = 38f;

    public void SetNetwork(int[] sizes, int seed)
    {
        _layout.SetNetwork(sizes, seed);
    }

    public void InvalidateCurve()
    {
        _builtChartVersion = -1;
    }

    public bool HasActivePanelTransitions(double wallTime, bool fullMotion)
    {
        if (!fullMotion) return false;
        if (wallTime - _measuredStart < 0.38) return true;
        if (wallTime - _evalChangeWall < 0.46) return true;
        return false;
    }

    public void SnapTransitions(ModelTraining owner, double wallTime)
    {
        double t = owner.RenderTime;
        var timeline = owner.Timeline;
        bool measured = timeline.IsMeasured(t);
        _measuredInit = true;
        _lastMeasured = measured;
        _measuredFrom = measured ? 1.0 : 0.0;
        _measuredStart = wallTime - 10.0;

        int evalState = timeline.EvalStateAt(t);
        _lastEvalState = evalState;
        _prevEvalState = evalState;
        _evalChangeWall = wallTime - 10.0;
    }

    public void SyncTransitions(ModelTraining owner, double wallTime, bool fullMotion)
    {
        double t = owner.RenderTime;
        var timeline = owner.Timeline;
        bool measured = timeline.IsMeasured(t);
        if (!_measuredInit)
        {
            _measuredInit = true;
            _lastMeasured = measured;
            _measuredFrom = measured ? 1.0 : 0.0;
            _measuredStart = wallTime - 10.0;
        }
        else if (measured != _lastMeasured)
        {
            _measuredFrom = CurrentMeasuredBlend(wallTime, fullMotion);
            _lastMeasured = measured;
            _measuredStart = fullMotion ? wallTime : wallTime - 10.0;
        }

        int evalState = timeline.EvalStateAt(t);
        if (_lastEvalState < 0)
        {
            _lastEvalState = evalState;
            _prevEvalState = evalState;
            _evalChangeWall = wallTime - 10.0;
        }
        else if (evalState != _lastEvalState)
        {
            _prevEvalState = _lastEvalState;
            _lastEvalState = evalState;
            _evalChangeWall = fullMotion ? wallTime : wallTime - 10.0;
        }
    }

    private double CurrentMeasuredBlend(double wallTime, bool fullMotion)
    {
        double target = _lastMeasured ? 1.0 : 0.0;
        if (!fullMotion) return target;
        double dt = wallTime - _measuredStart;
        if (dt <= 0) return _measuredFrom;
        if (dt >= 0.36) return target;
        double e = ModelTrainingEase.OutCubic(dt / 0.36);
        return _measuredFrom + (target - _measuredFrom) * e;
    }

    // =========================================================================
    // 1. STAGE SURFACE (Data Stacks + 2.5D Network + Signals + Outputs + Tag)
    // =========================================================================

    public void PaintStage(DrawingContext dc, Rect bounds, TextEngine engine, ArcDesignTokens tokens, ModelTraining owner)
    {
        if (bounds.Width <= 10f) return;
        _layout.Solve(bounds.Width);

        double t = owner.RenderTime;
        var timeline = owner.Timeline;
        var ink = new StageInks(tokens, owner.Accent);

        DrawStack(dc, engine, ink, timeline, owner, t, heldOut: false);
        DrawStack(dc, engine, ink, timeline, owner, t, heldOut: true);
        DrawPlates(dc, ink, owner.HoveredRegion);
        DrawEdges(dc, ink, timeline, t);
        DrawBackward(dc, ink, timeline, t);
        DrawForward(dc, ink, timeline, t);
        DrawNodes(dc, ink, timeline, t);
        DrawLayerLabels(dc, engine, ink, owner);
        DrawOutputs(dc, engine, ink, timeline, owner, t);
        DrawFlight(dc, ink, timeline, t);
        DrawHoverTag(dc, engine, ink, owner);
    }

    private void DrawStack(DrawingContext dc, TextEngine engine, in StageInks ink, ModelTrainingTimeline timeline, ModelTraining owner, double t, bool heldOut)
    {
        int count = heldOut ? _layout.HeldOutSheets : _layout.TrainingSheets;
        double f = FlightOf(timeline, t, heldOut, out _);
        bool hovered = owner.HoveredRegion == (heldOut ? ModelTrainingRegion.HeldOutSet : ModelTrainingRegion.TrainingSet);

        if (f > 0)
        {
            DrawSheet(dc, ink, _layout.Sheet(heldOut, count - f), 1.0, f, heldOut, hovered);
        }
        for (int i = count - 1; i >= 1; i--)
        {
            DrawSheet(dc, ink, _layout.Sheet(heldOut, i - f), 1.0, 1.0, heldOut, hovered);
        }
        if (f <= 0)
        {
            DrawSheet(dc, ink, _layout.Sheet(heldOut, 0), 1.0, 1.0, heldOut, hovered);
        }

        Point origin = heldOut ? _layout.HeldOutText : _layout.TrainingText;
        var labels = owner.EffectiveLabels;
        string name = heldOut ? labels.HeldOutSet : labels.TrainingSet;
        string meta;
        if (heldOut)
        {
            int n = owner.HeldOutSamples;
            if (n != _cachedHeldSamples || !ReferenceEquals(labels, _cachedHeldLabels))
            {
                _cachedHeldSamples = n;
                _cachedHeldLabels = labels;
                _cachedHeldMeta = labels.SampleCount(n, labels.Unit);
            }
            meta = _cachedHeldMeta;
        }
        else
        {
            int n = owner.Samples;
            if (n != _cachedTrainSamples || !ReferenceEquals(labels, _cachedTrainLabels))
            {
                _cachedTrainSamples = n;
                _cachedTrainLabels = labels;
                _cachedTrainMeta = labels.SampleCount(n, labels.Unit);
            }
            meta = _cachedTrainMeta;
        }
        DrawTextAtBaseline(dc, engine, name, ink.Text, origin.X, origin.Y, medium: true);
        DrawTextAtBaseline(dc, engine, meta, ink.Muted, origin.X, origin.Y + 15f, medium: false);
    }

    private static double FlightOf(ModelTrainingTimeline timeline, double t, bool heldOut, out double linear)
    {
        var kind = heldOut ? ModelTrainingPassKind.HeldOutFlight : ModelTrainingPassKind.TrainingFlight;
        var passes = timeline.Passes;
        for (int i = 0; i < passes.Count; i++)
        {
            var pass = passes[i];
            if (pass.Kind == kind && t >= pass.Start && t < pass.End)
            {
                linear = pass.Progress(t);
                return ModelTrainingEase.InOutSine(linear);
            }
        }
        linear = 0;
        return 0;
    }

    private void DrawSheet(DrawingContext dc, in StageInks ink, Point center, double scale, double alpha, bool heldOut, bool hovered)
    {
        if (alpha <= 0.01) return;
        float a = (float)Math.Clamp(alpha, 0, 1);
        float w = (float)(_layout.SheetWidth * scale);
        float h = (float)(_layout.SheetHeight * scale);
        var rect = new Rect(center.X - w * 0.5f, center.Y - h * 0.5f, w, h);
        float radius = (float)(_layout.SheetRadius * scale);
        Color strokeColor = hovered
            ? ArcColor.Lerp(ink.Border, ink.Accent, 0.6)
            : heldOut ? ink.StrongBorder : ink.Border;

        var rr = new RoundRect(rect, radius);
        dc.FillRoundRect(rr, ArcColor.WithOpacity(ink.Sheet, a));
        var stroke = heldOut ? s_sheetHeldOutStroke : s_stroke1Round;
        dc.StrokeRoundRect(rr, ArcColor.WithOpacity(strokeColor, a), stroke);

        int bars = Math.Clamp(_layout.Sizes[0], 1, 5);
        float inner = w - (float)(22.0 * scale);
        float span = bars > 1 ? (float)(0.5 * h / (bars - 1)) : 0f;
        float barHeight = (float)(3.5 * scale);
        for (int b = 0; b < bars; b++)
        {
            float bw = MathF.Max(1f, inner * (float)s_barShares[b]);
            var bar = new Rect(rect.X + (float)(11.0 * scale), center.Y - 0.277f * h + b * span, bw, barHeight);
            double barAlpha = (b == 0 ? 0.75 : 0.45) * a;
            dc.FillRoundRect(new RoundRect(bar, barHeight * 0.5f), ArcColor.WithOpacity(ink.Muted, barAlpha));
        }
    }

    private void DrawFlight(DrawingContext dc, in StageInks ink, ModelTrainingTimeline timeline, double t)
    {
        for (int s = 0; s < 2; s++)
        {
            bool heldOut = s == 1;
            double f = FlightOf(timeline, t, heldOut, out double linear);
            if (f <= 0) continue;

            Point start = _layout.Sheet(heldOut, 0);
            Point target = _layout.Node(0, (_layout.Sizes[0] - 1) / 2);
            float dx = target.X - start.X;
            float dy = target.Y - start.Y;
            // An arc that lifts a little first, then drops into the input layer.
            var c1 = new Point(start.X + dx * 0.35f, start.Y - MathF.Max(14f, MathF.Abs(dy) * 0.2f));
            var c2 = new Point(target.X - dx * 0.2f, target.Y - dy * 0.45f);
            Point p = Cubic(start, c1, c2, target, f);
            double scale = 1.0 - 0.66 * f;
            double alpha = linear < 0.55 ? 1.0 : Math.Clamp(1.0 - (linear - 0.55) / 0.33, 0, 1);
            DrawSheet(dc, ink, p, scale, alpha, heldOut, hovered: false);
        }
    }

    private static Point Cubic(Point a, Point b, Point c, Point d, double u)
    {
        double v = 1.0 - u;
        double w0 = v * v * v;
        double w1 = 3.0 * v * v * u;
        double w2 = 3.0 * v * u * u;
        double w3 = u * u * u;
        return new Point(
            (float)(a.X * w0 + b.X * w1 + c.X * w2 + d.X * w3),
            (float)(a.Y * w0 + b.Y * w1 + c.Y * w2 + d.Y * w3));
    }

    private void DrawPlates(DrawingContext dc, in StageInks ink, ModelTrainingRegion hover)
    {
        float radius = (float)(_layout.PlateWidth * 0.5);
        Point depth = _layout.PlateDepth;

        for (int l = 0; l < _layout.LayerCount; l++)
        {
            Rect face = _layout.Plate(l);
            var back = new Rect(face.X + depth.X, face.Y + depth.Y, face.Width, face.Height);
            var backRR = new RoundRect(back, radius);
            dc.FillRoundRect(backRR, ink.PlateBack);
            dc.StrokeRoundRect(backRR, ink.Border, s_stroke1Round);

            bool hovered = hover == ModelTrainingRegion.Layer0 + l;
            Color faceBorder = hovered ? ArcColor.Lerp(ink.Border, ink.Accent, 0.6) : ink.Border;
            var faceRR = new RoundRect(face, radius);
            dc.FillRoundRect(faceRR, ink.PlateFace);
            dc.StrokeRoundRect(faceRR, faceBorder, s_stroke1Round);
        }
    }

    private void DrawEdges(DrawingContext dc, in StageInks ink, ModelTrainingTimeline timeline, double t)
    {
        Span<double> share = stackalloc double[8];
        int gapCount = Math.Min(8, _layout.LayerCount - 1);
        for (int g = 0; g < gapCount; g++)
        {
            share[g] = timeline.LearnedShare(timeline.UpdatesAt(g, t));
        }
        var edges = _layout.Edges;
        for (int i = 0; i < edges.Count; i++)
        {
            var edge = edges[i];
            double s = share[Math.Min(edge.Gap, 7)];
            double k = edge.Learned * s;
            double width = edge.Learned > 0
                ? edge.StartWidth + (edge.LearnedWidth - edge.StartWidth) * k
                : edge.StartWidth * (1.0 - 0.18 * s);
            double alpha = Math.Clamp(0.053 + 0.413 * width, 0, 1);
            Color color = ArcColor.Lerp(ink.Muted, ink.Accent, Quantize(0.8 * k, 20));
            dc.StrokePath(edge.Path.VectorPath, ArcColor.WithOpacity(color, alpha), GetEdgeStroke(width));
        }
    }

    private void DrawBackward(DrawingContext dc, in StageInks ink, ModelTrainingTimeline timeline, double t)
    {
        var dashStroke = _layout.IsNarrow ? s_stroke2RoundJoin : s_stroke2_25RoundJoin;
        var passes = timeline.Passes;
        var edges = _layout.Edges;

        for (int p = 0; p < passes.Count; p++)
        {
            var pass = passes[p];
            if (pass.Kind != ModelTrainingPassKind.Backward || !pass.IsActive(t))
            {
                continue;
            }
            double q = pass.Progress(t);
            double e = ModelTrainingEase.InOutSine(q);
            double alpha = 0.62 * Fade(q, 0.1, 0.12);
            if (alpha <= 0.01) continue;
            double head = 1.0 - 1.2 * e;
            Color dashColor = ArcColor.WithOpacity(ink.Accent, alpha);

            for (int i = 0; i < edges.Count; i++)
            {
                var edge = edges[i];
                if (edge.Gap != pass.Gap) continue;
                double length = edge.Path.Length;
                edge.Path.DrawSubPath(dc, Math.Max(0, head) * length, Math.Min(1, head + 0.2) * length, dashColor, dashStroke);
            }
        }
    }

    private void DrawForward(DrawingContext dc, in StageInks ink, ModelTrainingTimeline timeline, double t)
    {
        float radius = _layout.IsNarrow ? 2.5f : 3f;
        var passes = timeline.Passes;
        var edges = _layout.Edges;

        for (int p = 0; p < passes.Count; p++)
        {
            var pass = passes[p];
            if (pass.Kind != ModelTrainingPassKind.Forward || !pass.IsActive(t))
            {
                continue;
            }
            double q = pass.Progress(t);
            double e = ModelTrainingEase.InOutSine(q);
            double fade = Fade(q, 0.12, 0.16);
            if (fade <= 0.01) continue;
            double share = timeline.LearnedShare(timeline.UpdatesAt(pass.Gap, t));

            for (int i = 0; i < edges.Count; i++)
            {
                var edge = edges[i];
                if (edge.Gap != pass.Gap) continue;
                double width = edge.Learned > 0
                    ? edge.StartWidth + (edge.LearnedWidth - edge.StartWidth) * edge.Learned * share
                    : edge.StartWidth;
                double alpha = Math.Clamp(0.15 + 0.413 * width, 0, 1) * fade;
                Point pt = edge.Path.PointAtFraction(e);
                ArcSpecialParts.DrawCircle(dc, pt.X, pt.Y, radius, ArcColor.WithOpacity(ink.Accent, alpha));
            }
        }
    }

    private void DrawNodes(DrawingContext dc, in StageInks ink, ModelTrainingTimeline timeline, double t)
    {
        float r = (float)_layout.NodeRadius;
        double winnerFloor = t >= timeline.FirstMeasure || t < ModelTrainingTimeline.ResetLength
            ? 0.85 * timeline.LearnedShare(timeline.UpdatesAt(_layout.LayerCount - 2, t))
            : 0;

        for (int l = 0; l < _layout.LayerCount; l++)
        {
            double act = ActOf(timeline, l, t);
            var (ringRadius, ringAlpha) = RingOf(timeline, l, t);
            int n = _layout.Sizes[l];
            for (int u = 0; u < n; u++)
            {
                Point c = _layout.Node(l, u);
                if (ringAlpha > 0.01)
                {
                    ArcSpecialParts.StrokeCircle(dc, c.X, c.Y, (float)ringRadius, ArcColor.WithOpacity(ink.Accent, ringAlpha), s_stroke1_25Round);
                }
                ArcSpecialParts.DrawCircle(dc, c.X, c.Y, r, ink.Sheet);
                ArcSpecialParts.StrokeCircle(dc, c.X, c.Y, r, ink.NodeStroke, s_stroke1_25Round);

                double a = act;
                if (l == _layout.LayerCount - 1 && u == 0)
                {
                    a = Math.Max(a, winnerFloor);
                }
                if (a > 0.01)
                {
                    float inner = r - 2f;
                    ArcSpecialParts.DrawCircle(dc, c.X, c.Y, inner, ArcColor.WithOpacity(ink.Accent, a));
                }
            }
        }
    }

    private static double ActOf(ModelTrainingTimeline timeline, int layer, double t)
    {
        double act = 0;
        var passes = timeline.Passes;
        for (int i = 0; i < passes.Count; i++)
        {
            var pass = passes[i];
            double land;
            if (pass.Kind is ModelTrainingPassKind.TrainingFlight or ModelTrainingPassKind.HeldOutFlight)
            {
                if (layer != 0) continue;
                land = pass.End;
            }
            else if (pass.Kind == ModelTrainingPassKind.Forward && pass.Gap + 1 == layer)
            {
                land = pass.End;
            }
            else
            {
                continue;
            }
            double d = t - land;
            if (d < 0 || d > 0.7) continue;
            double a = d < 0.1 ? 0.7 * d / 0.1 : 0.7 * (1.0 - (d - 0.1) / 0.55);
            act = Math.Max(act, a);
        }
        return Math.Max(0, act);
    }

    private (double Radius, double Alpha) RingOf(ModelTrainingTimeline timeline, int layer, double t)
    {
        double best = 2.0;
        var passes = timeline.Passes;
        for (int i = 0; i < passes.Count; i++)
        {
            var pass = passes[i];
            if (pass.Kind != ModelTrainingPassKind.Backward) continue;
            if (pass.Gap + 1 == layer)
            {
                best = Math.Min(best, Ring(t - pass.Start));
            }
            if (pass.Gap == 0 && layer == 0)
            {
                best = Math.Min(best, Ring(t - pass.End));
            }
        }
        if (best >= 1.0)
        {
            return (0, 0);
        }
        double r = _layout.NodeRadius;
        return (r + 7.0 * ModelTrainingEase.OutCubic(best), 0.57 * (1.0 - best));

        static double Ring(double d) => d < 0 || d > 0.55 ? 2.0 : d / 0.55;
    }

    private void DrawLayerLabels(DrawingContext dc, TextEngine engine, in StageInks ink, ModelTraining owner)
    {
        var labels = owner.EffectiveLabels;
        for (int l = 0; l < _layout.LayerCount; l++)
        {
            string name = l == 0 ? labels.Input : l == _layout.LayerCount - 1 ? labels.Output : labels.Hidden;
            var layout = _text.Get(engine, name, size: 12f, medium: false);
            float x = (float)_layout.LayerX(l) - layout.Width * 0.5f;
            float y = (float)_layout.LabelBaseline - layout.FirstBaseline;
            ModelTrainingTextCache.Paint(dc, layout, x, y, ink.Secondary);
        }
    }

    private void DrawOutputs(DrawingContext dc, TextEngine engine, in StageInks ink, ModelTrainingTimeline timeline, ModelTraining owner, double t)
    {
        double p = timeline.WinnerProbability(t);
        int last = _layout.LayerCount - 1;
        float x = (float)_layout.OutputTextX;
        float right = (float)_layout.Width - 4f;
        int outputs = Math.Min(2, _layout.Sizes[last]);

        for (int c = 0; c < outputs; c++)
        {
            double probability = c == 0 ? p : 1.0 - p;
            double lead = c == 0 ? Math.Clamp((p - 0.6) / 0.25, 0, 1) : 0;
            Point node = _layout.Node(last, c);
            Color nameColor = ArcColor.Lerp(ink.Secondary, ink.Text, lead);
            Color valueColor = ArcColor.Lerp(ink.Muted, ink.Text, lead);
            string name = owner.ClassAt(c);
            string value = FormatProbability(probability);

            if (_layout.IsNarrow)
            {
                DrawTextAtBaseline(dc, engine, name, nameColor, x, node.Y - 4f, medium: false);
                DrawTextAtBaseline(dc, engine, value, valueColor, x, node.Y + 11f, medium: false, tabular: true);
                continue;
            }

            DrawTextAtBaseline(dc, engine, name, nameColor, x, node.Y - 5f, medium: false);
            var valueLayout = _text.Get(engine, value, size: 12f, medium: false, tabular: true);
            ModelTrainingTextCache.Paint(dc, valueLayout, right - valueLayout.Width, node.Y - 5f - valueLayout.FirstBaseline, valueColor);

            float trackW = MathF.Max(0f, right - x);
            var track = new Rect(x, node.Y + 3f, trackW, 3f);
            var trackRR = new RoundRect(track, 1.5f);
            dc.FillRoundRect(trackRR, ink.SurfaceMuted);
            dc.StrokeRoundRect(trackRR, ink.SubtleBorder, s_stroke1);

            float fillW = trackW * (float)probability;
            if (fillW > 0.2f)
            {
                var fill = new Rect(x, node.Y + 3f, fillW, 3f);
                dc.FillRoundRect(new RoundRect(fill, 1.5f), ArcColor.Lerp(ink.Muted, ink.Accent, lead));
            }
        }
    }

    private void DrawHoverTag(DrawingContext dc, TextEngine engine, in StageInks ink, ModelTraining owner)
    {
        var hover = owner.HoveredRegion;
        if (hover == ModelTrainingRegion.None) return;
        string? text = owner.DetailOf(hover);
        if (string.IsNullOrEmpty(text)) return;

        var layout = _text.Get(engine, text, size: 12f, medium: true);
        float width = layout.Width + 16f;
        const float height = 21.6f;
        float x;
        float y;
        switch (hover)
        {
            case ModelTrainingRegion.TrainingSet:
                x = _layout.TrainingText.X;
                y = _layout.IsNarrow ? _layout.TrainingText.Y + 20f : _layout.TrainingText.Y + 18f;
                break;
            case ModelTrainingRegion.HeldOutSet:
                x = _layout.HeldOutText.X;
                y = _layout.IsNarrow ? _layout.HeldOutText.Y + 20f : _layout.HeldOutHit.Y - 8f - height;
                break;
            default:
                int l = hover - ModelTrainingRegion.Layer0;
                Rect plate = _layout.Plate(Math.Clamp(l, 0, _layout.LayerCount - 1));
                var back = new Rect(plate.X + _layout.PlateDepth.X, plate.Y + _layout.PlateDepth.Y, plate.Width, plate.Height);
                y = back.Y - 8f - height;
                x = l == _layout.LayerCount - 1 ? back.Right - width : (float)_layout.LayerX(l) - width * 0.5f;
                break;
        }
        x = Math.Clamp(x, 0f, MathF.Max(0f, (float)_layout.Width - width));
        y = MathF.Max(0f, y);
        var pill = new Rect(x, y, width, height);
        dc.FillRoundRect(new RoundRect(pill, height * 0.5f), ink.Text);
        ModelTrainingTextCache.Paint(dc, layout, x + 8f, y + (height - layout.Height) * 0.5f, ink.Background);
    }

    // =========================================================================
    // 2. READOUT PANEL SURFACE (Loss/Epoch Stats + Loss Chart + Evaluation Row)
    // =========================================================================

    public void PaintPanel(DrawingContext dc, Rect bounds, TextEngine engine, ArcDesignTokens tokens, ModelTraining owner)
    {
        float width = bounds.Width;
        if (width <= 24f) return;

        double t = owner.RenderTime;
        double wall = owner.WallTime;
        bool fullMotion = owner.IsFullMotion;
        var timeline = owner.Timeline;
        var labels = owner.EffectiveLabels;
        bool compact = owner.IsCompact;
        Color accent = owner.Accent ?? tokens.Accent;

        SyncTransitions(owner, wall, fullMotion);

        // --- A. Stats Row (Loss | Epoch, 2 equal columns, 16px gap) ---
        double measuredBlend = CurrentMeasuredBlend(wall, fullMotion);
        float valueAlpha = (float)(0.4 + 0.6 * measuredBlend);
        float metaAlpha = (float)(0.72 + 0.28 * measuredBlend);

        bool measured = timeline.IsMeasured(t);
        double lossVal = measured ? timeline.LossAt(timeline.HeadAt(t)) : timeline.LossFrom;
        int lossH = (int)Math.Round(lossVal * 100.0);
        if (lossH != _cachedLossHundredths)
        {
            _cachedLossHundredths = lossH;
            _cachedLossStr = (lossH / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
        }
        string lossText = _cachedLossStr;
        string lossMeta;
        if (measured)
        {
            if (_cachedStartedAtVal != timeline.LossFrom || !ReferenceEquals(labels, _cachedStartedAtLabels))
            {
                _cachedStartedAtVal = timeline.LossFrom;
                _cachedStartedAtLabels = labels;
                _cachedStartedAtStr = labels.StartedAt(timeline.LossFrom);
            }
            lossMeta = _cachedStartedAtStr;
        }
        else
        {
            lossMeta = labels.NoBatch;
        }

        int epochVal = timeline.EpochAt(t);
        string epochText = owner.EpochText(epochVal);
        if (_cachedEpochOfVal != timeline.Epochs || !ReferenceEquals(labels, _cachedEpochOfLabels))
        {
            _cachedEpochOfVal = timeline.Epochs;
            _cachedEpochOfLabels = labels;
            _cachedEpochOfStr = labels.EpochOf(timeline.Epochs);
        }
        string epochMeta = _cachedEpochOfStr;

        float colGap = 16f;
        float colW = MathF.Max(40f, (width - colGap) * 0.5f);
        float statValSize = compact ? 20f : 22f;

        float hLeft = DrawStatColumn(dc, engine, tokens, 0f, 0f, colW, labels.LossCurve, lossText, lossMeta, statValSize, valueAlpha, metaAlpha);
        float hRight = DrawStatColumn(dc, engine, tokens, colW + colGap, 0f, colW, labels.Epoch, epochText, epochMeta, statValSize, valueAlpha, metaAlpha);
        float y = MathF.Max(hLeft, hRight) + 16f;

        // --- B. Loss Chart (112px tall) ---
        DrawChart(dc, engine, tokens, owner, timeline, accent, 0f, y, width, t);
        y += ChartHeight + 16f;

        // --- C. Evaluation Row (1px top rule + 16px padding-top) ---
        dc.DrawLine(new Point(0f, y + 0.5f), new Point(width, y + 0.5f), tokens.BorderSubtle, s_stroke1);
        y += 16f;

        float evalRowH = DrawEvaluationRow(dc, engine, tokens, owner, timeline, labels, accent, 0f, y, width, t, wall, fullMotion);
        PanelMeasuredHeight = y + evalRowH;
    }

    private float DrawStatColumn(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        float x,
        float y,
        float maxWidth,
        string label,
        string value,
        string meta,
        float valueSize,
        float valueAlpha,
        float metaAlpha)
    {
        var lLabel = _text.Get(engine, label, size: 12f, medium: false, letterSpacing: -0.12f, lineHeight: 16.8f, maxWidth: maxWidth);
        var lVal = _text.Get(engine, value, size: valueSize, medium: true, tabular: true, letterSpacing: -0.22f, maxWidth: maxWidth);
        var lMeta = _text.Get(engine, meta, size: 12f, medium: false, tabular: true, letterSpacing: -0.12f, lineHeight: 16.8f, maxWidth: maxWidth);

        float cy = y;
        ModelTrainingTextCache.Paint(dc, lLabel, x, cy, tokens.TextSecondary);
        cy += lLabel.Height + 2f;
        ModelTrainingTextCache.Paint(dc, lVal, x, cy, tokens.Foreground, valueAlpha);
        cy += lVal.Height + 2f;
        ModelTrainingTextCache.Paint(dc, lMeta, x, cy, tokens.TextMuted, metaAlpha);
        return (cy + lMeta.Height) - y;
    }

    private void DrawChart(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        ModelTraining owner,
        ModelTrainingTimeline timeline,
        Color accent,
        float x0,
        float y0,
        float width,
        double t)
    {
        float left = x0 + ChartLeft;
        float right = x0 + width - 10f;
        if (right <= left + 8f) return;

        dc.DrawLine(new Point(left, y0 + ChartTop + 0.5f), new Point(right, y0 + ChartTop + 0.5f), tokens.BorderSubtle, s_chartGridStroke);
        dc.DrawLine(new Point(left, y0 + 51.5f), new Point(right, y0 + 51.5f), tokens.BorderSubtle, s_chartGridStroke);
        dc.DrawLine(new Point(left, y0 + ChartAxis + 0.5f), new Point(right, y0 + ChartAxis + 0.5f), tokens.Border, s_stroke1);

        var first = _text.Get(engine, "1", size: 12f, medium: false, tabular: true);
        ModelTrainingTextCache.Paint(dc, first, left, y0 + 108f - first.FirstBaseline, tokens.TextMuted);
        var last = _text.Get(engine, owner.EpochText(timeline.Epochs), size: 12f, medium: false, tabular: true);
        ModelTrainingTextCache.Paint(dc, last, right - last.Width, y0 + 108f - last.FirstBaseline, tokens.TextMuted);

        EnsureChartCurve(width, timeline, owner.TimelineVersion);
        if (!timeline.IsMeasured(t)) return;

        double head = timeline.HeadAt(t);
        double reveal = ChartLengthAt(head);
        dc.Save();
        dc.Translate(x0, y0);
        _curve.DrawSubPath(dc, 0.0, Math.Max(0.02, reveal), accent, s_stroke1_75RoundJoin);
        dc.Restore();

        double validation = timeline.ValidationAlpha(t);
        Point headLocal = ChartPointAt(head, width - 10f, timeline);
        var headPt = new Point(x0 + headLocal.X, y0 + headLocal.Y);
        if (validation < 1.0)
        {
            float headOpacity = (float)(1.0 - validation);
            ArcSpecialParts.DrawCircle(dc, headPt.X, headPt.Y, 3.5f, ArcColor.WithOpacity(accent, headOpacity));
            ArcSpecialParts.StrokeCircle(dc, headPt.X, headPt.Y, 3.5f, ArcColor.WithOpacity(tokens.Background, headOpacity), s_stroke2);
        }

        if (validation > 0.0)
        {
            float valY = y0 + ChartY(timeline.ValidationLoss, timeline);
            float valAlpha = (float)validation;
            ArcSpecialParts.DrawCircle(dc, right, valY, 3.5f, ArcColor.WithOpacity(tokens.Background, valAlpha));
            ArcSpecialParts.StrokeCircle(dc, right, valY, 3.5f, ArcColor.WithOpacity(tokens.TextSecondary, valAlpha), s_stroke1_5);

            var labels = owner.EffectiveLabels;
            if (_cachedValLoss != timeline.ValidationLoss || !ReferenceEquals(labels, _cachedValLabels))
            {
                _cachedValLoss = timeline.ValidationLoss;
                _cachedValLabels = labels;
                _cachedValStr = labels.Validation(timeline.ValidationLoss);
            }
            var valLabel = _text.Get(engine, _cachedValStr, size: 12f, medium: false, tabular: true);
            ModelTrainingTextCache.Paint(dc, valLabel, right - 8f - valLabel.Width, valY - 7f - valLabel.FirstBaseline, tokens.TextMuted, valAlpha);
        }
    }

    private void EnsureChartCurve(float width, ModelTrainingTimeline timeline, int version)
    {
        if (MathF.Abs(width - _builtChartWidth) < 0.1f && _builtChartVersion == version)
        {
            return;
        }
        _builtChartWidth = width;
        _builtChartVersion = version;
        float right = width - 10f;
        _curve.Clear();
        Point prev = default;
        double total = 0;
        for (int i = 0; i <= ChartSamples; i++)
        {
            Point p = ChartPointAt(i / (double)ChartSamples, right, timeline);
            if (i == 0)
            {
                _curve.MoveTo(p);
            }
            else
            {
                _curve.LineTo(p);
                double dx = p.X - prev.X;
                double dy = p.Y - prev.Y;
                total += Math.Sqrt(dx * dx + dy * dy);
            }
            _curveLengths[i] = total;
            prev = p;
        }
    }

    private double ChartLengthAt(double x)
    {
        double f = Math.Clamp(x, 0, 1) * ChartSamples;
        int i = Math.Min((int)f, ChartSamples - 1);
        return _curveLengths[i] + (_curveLengths[i + 1] - _curveLengths[i]) * (f - i);
    }

    private static Point ChartPointAt(double x, float right, ModelTrainingTimeline timeline)
        => new(ChartLeft + (right - ChartLeft) * (float)Math.Clamp(x, 0, 1), ChartY(timeline.LossAt(x), timeline));

    private static float ChartY(double loss, ModelTrainingTimeline timeline)
        => ChartAxis - (ChartAxis - ChartTop) * (float)Math.Clamp(loss / Math.Max(1e-6, timeline.ChartMax), 0, 1.05);

    private float DrawEvaluationRow(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        ModelTraining owner,
        ModelTrainingTimeline timeline,
        ModelTrainingLabels labels,
        Color accent,
        float x0,
        float y0,
        float width,
        double t,
        double wall,
        bool fullMotion)
    {
        float typeSm = (float)tokens.TypeSM;
        int evalState = timeline.EvalStateAt(t);
        bool passed = timeline.PassesTarget;

        if (_cachedTargetVal != timeline.Target || !ReferenceEquals(labels, _cachedTargetLabels))
        {
            _cachedTargetVal = timeline.Target;
            _cachedTargetLabels = labels;
            _cachedTargetStr = labels.TargetReadout(timeline.Target);
        }

        var evalNameLayout = _text.Get(engine, labels.Evaluation, size: typeSm, medium: true, letterSpacing: -0.13f, lineHeight: 18.2f);
        var evalTargetLayout = _text.Get(engine, _cachedTargetStr, size: 12f, medium: false, tabular: true, letterSpacing: -0.12f, lineHeight: 16.8f);
        float rowHeight = MathF.Max(24f, evalNameLayout.Height + evalTargetLayout.Height);
        float centerY = y0 + rowHeight * 0.5f;

        // 1. Left: 24x24 EvalMark
        DrawEvalMark(dc, tokens, timeline, accent, x0, centerY - 12f, t);

        // 2. Right: Tag pill(s) + Score (measure first so left title truncates cleanly on narrow panels)
        string currentTagText = TagTextFor(evalState, passed, labels);
        var currentTagLayout = _text.Get(engine, currentTagText, size: 12f, medium: true, lineHeight: 16.2f);
        float tagPillW = currentTagLayout.Width + 14f;
        float tagPillH = currentTagLayout.Height + 2f;

        string scoreText;
        if (evalState == 0)
        {
            scoreText = "";
        }
        else
        {
            int scoreTenths = (int)Math.Round(timeline.ScoreAt(t) * 10.0);
            if (scoreTenths != _cachedScoreTenths)
            {
                _cachedScoreTenths = scoreTenths;
                _cachedScoreStr = (scoreTenths / 10.0).ToString("0.0", CultureInfo.InvariantCulture) + "%";
            }
            scoreText = _cachedScoreStr;
        }
        float scoreWidth = 0f;
        TextLayout? scoreLayout = null;
        if (scoreText.Length > 0)
        {
            scoreLayout = _text.Get(engine, scoreText, size: typeSm, medium: true, tabular: true);
            scoreWidth = MathF.Max(41f, scoreLayout.Width);
        }

        float rightClusterW = tagPillW + (scoreLayout is not null ? scoreWidth + 8f : 0f);
        float rightEdge = x0 + width;

        // Draw EvalTag with smooth crossfade + scale 0.92 -> 1.0 transition
        double dt = wall - _evalChangeWall;
        if (fullMotion && _prevEvalState >= 0 && _prevEvalState != evalState && dt >= 0 && dt < 0.22)
        {
            float outOpacity = (float)(1.0 - ModelTrainingEase.OutCubic(dt / 0.2));
            float outScale = (float)(1.0 - 0.08 * ModelTrainingEase.OutCubic(dt / 0.2));
            DrawEvalTagPill(dc, engine, tokens, _prevEvalState, passed, labels, rightEdge, centerY, outOpacity, outScale);
        }
        float inOpacity = !fullMotion || dt >= 0.2 ? 1f : (float)ModelTrainingEase.OutCubic(Math.Clamp(dt / 0.2, 0, 1));
        float inScale = !fullMotion || dt >= 0.44 ? 1f : (float)(0.92 + 0.08 * ModelTrainingEase.OutCubic(Math.Clamp(dt / 0.44, 0, 1)));
        DrawEvalTagPill(dc, engine, tokens, evalState, passed, labels, rightEdge, centerY, inOpacity, inScale);

        if (scoreLayout is not null)
        {
            float scoreRight = rightEdge - tagPillW - 8f;
            ModelTrainingTextCache.Paint(dc, scoreLayout, scoreRight - scoreLayout.Width, centerY - scoreLayout.Height * 0.5f, tokens.Foreground);
        }

        // 3. Middle: Evaluation + Target
        float midX = x0 + 24f + 12f;
        float midMaxW = MathF.Max(20f, width - 36f - rightClusterW - 8f);
        var clippedName = evalNameLayout.Width > midMaxW
            ? _text.Get(engine, labels.Evaluation, size: typeSm, medium: true, letterSpacing: -0.13f, lineHeight: 18.2f, maxWidth: midMaxW)
            : evalNameLayout;
        var clippedTarget = evalTargetLayout.Width > midMaxW
            ? _text.Get(engine, _cachedTargetStr, size: 12f, medium: false, tabular: true, letterSpacing: -0.12f, lineHeight: 16.8f, maxWidth: midMaxW)
            : evalTargetLayout;

        float textTop = centerY - (clippedName.Height + clippedTarget.Height) * 0.5f;
        ModelTrainingTextCache.Paint(dc, clippedName, midX, textTop, tokens.Foreground);
        ModelTrainingTextCache.Paint(dc, clippedTarget, midX, textTop + clippedName.Height, tokens.TextMuted);

        return MathF.Max(rowHeight, tagPillH);
    }

    private void DrawEvalMark(DrawingContext dc, ArcDesignTokens tokens, ModelTrainingTimeline timeline, Color accent, float x0, float y0, double t)
    {
        int state = timeline.EvalStateAt(t);
        var center = new Point(x0 + 12f, y0 + 12f);

        if (state == 2)
        {
            bool passed = timeline.PassesTarget;
            Color tone = passed ? tokens.Success : tokens.Danger;
            Color ring = ArcColor.Lerp(tone, tokens.Border, 0.5);
            ArcSpecialParts.DrawCircle(dc, center.X, center.Y, 10.5f, ArcColor.WithOpacity(tone, 0.12));
            ArcSpecialParts.StrokeCircle(dc, center.X, center.Y, 10.5f, ring, s_stroke1_25);

            double drawn = Math.Max(0.05, timeline.CheckAt(t));
            if (passed)
            {
                dc.Save();
                dc.Translate(x0, y0);
                _evalCheck.DrawSubPath(dc, 0.0, drawn * _evalCheck.Length, tone, s_stroke1_75RoundJoin);
                dc.Restore();
                return;
            }
            // Below target: two-stroke cross drawn sequentially
            float first = (float)Math.Clamp(drawn * 2.0, 0, 1);
            dc.DrawLine(new Point(x0 + 8.5f, y0 + 8.5f), new Point(x0 + 8.5f + 7f * first, y0 + 8.5f + 7f * first), tone, s_stroke1_75RoundJoin);
            float second = (float)Math.Clamp(drawn * 2.0 - 1.0, 0, 1);
            if (second > 0f)
            {
                dc.DrawLine(new Point(x0 + 15.5f, y0 + 8.5f), new Point(x0 + 15.5f - 7f * second, y0 + 8.5f + 7f * second), tone, s_stroke1_75RoundJoin);
            }
            return;
        }

        ArcSpecialParts.StrokeCircle(dc, center.X, center.Y, 10.5f, tokens.BorderStrong, s_stroke1_25);
        if (state == 1)
        {
            double turn = (t * 1.1) % 1.0;
            double start = turn * _evalSpin.Length;
            double arc = 0.26 * _evalSpin.Length;
            dc.Save();
            dc.Translate(x0, y0);
            _evalSpin.DrawSubPath(dc, start, Math.Min(_evalSpin.Length, start + arc), accent, s_stroke1_75Round);
            if (start + arc > _evalSpin.Length)
            {
                _evalSpin.DrawSubPath(dc, 0.0, (start + arc) - _evalSpin.Length, accent, s_stroke1_75Round);
            }
            dc.Restore();
        }
    }

    private void DrawEvalTagPill(
        DrawingContext dc,
        TextEngine engine,
        ArcDesignTokens tokens,
        int evalState,
        bool passed,
        ModelTrainingLabels labels,
        float rightEdge,
        float centerY,
        float opacity,
        float scale)
    {
        if (opacity <= 0.01f) return;

        string text = TagTextFor(evalState, passed, labels);
        Color bg;
        Color border;
        Color fg;
        if (evalState == 0)
        {
            bg = tokens.SurfaceMuted;
            border = tokens.Border;
            fg = tokens.TextSecondary;
        }
        else if (evalState == 1)
        {
            bg = tokens.AccentSubtle;
            border = tokens.BorderStrong;
            fg = tokens.Accent;
        }
        else if (passed)
        {
            bg = tokens.SuccessSubtle;
            border = tokens.Success;
            fg = tokens.Success;
        }
        else
        {
            bg = tokens.DangerSubtle;
            border = tokens.Danger;
            fg = tokens.Danger;
        }

        var layout = _text.Get(engine, text, size: 12f, medium: true, lineHeight: 16.2f);
        float pillW = layout.Width + 14f;
        float pillH = layout.Height + 2f;
        float cx = rightEdge - pillW * 0.5f;
        float cy = centerY;

        bool scaled = MathF.Abs(scale - 1f) > 0.002f;
        if (scaled)
        {
            dc.Save();
            var m = Matrix3x2.CreateTranslation(-cx, -cy)
                * Matrix3x2.CreateScale(scale, scale)
                * Matrix3x2.CreateTranslation(cx, cy);
            dc.Transform(in m);
        }

        var pill = new Rect(rightEdge - pillW, centerY - pillH * 0.5f, pillW, pillH);
        var rr = new RoundRect(pill, pillH * 0.5f);
        dc.FillRoundRect(rr, ArcColor.WithOpacity(bg, opacity));
        dc.StrokeRoundRect(rr, ArcColor.WithOpacity(border, opacity), s_stroke1);
        ModelTrainingTextCache.Paint(dc, layout, pill.X + 7f, pill.Y + (pillH - layout.Height) * 0.5f, fg, opacity);

        if (scaled)
        {
            dc.Restore();
        }
    }

    private static string TagTextFor(int evalState, bool passed, ModelTrainingLabels labels) => evalState switch
    {
        0 => labels.Pending,
        1 => labels.Scoring,
        _ => passed ? labels.Passed : labels.BelowTarget,
    };

    // =========================================================================
    // 3. STEP BAR SURFACE (5 equal columns, number + name, 2px animated tracks)
    // =========================================================================

    public void PaintSteps(DrawingContext dc, Rect bounds, TextEngine engine, ArcDesignTokens tokens, ModelTraining owner)
    {
        float width = bounds.Width;
        float height = bounds.Height;
        if (width <= 20f || height <= 8f) return;

        var timeline = owner.Timeline;
        var labels = owner.EffectiveLabels;
        double t = owner.RenderTime;
        int currentStep = timeline.StageAt(t);
        bool still = owner.IsStillFrame;
        bool compact = owner.IsCompact;
        Color accent = owner.Accent ?? tokens.Accent;

        const int count = ModelTraining.StepTotal;
        const float gap = 8f;
        float colW = MathF.Max(12f, (width - gap * (count - 1)) / count);
        const float trackH = 2f;
        const float labelGap = 7f;
        const float numGap = 6f;

        for (int i = 0; i < count; i++)
        {
            float colX = i * (colW + gap);
            double progress;
            int state;
            if (i < currentStep)
            {
                state = 2;
                progress = 1;
            }
            else if (i == currentStep)
            {
                state = 1;
                progress = still ? 1 : timeline.StageProgress(i, t);
            }
            else
            {
                state = 0;
                progress = 0;
            }

            // Relax at the start of a run empties the previous run's bars.
            if (!still && t < 0.7)
            {
                double previous = 1.0 - ModelTrainingEase.InOutCubic(t / 0.7);
                progress = Math.Max(progress, previous);
                if (i > 0)
                {
                    state = previous > 0.01 ? 2 : 0;
                }
            }

            bool isCurrent = state == 1;
            bool isHovered = owner.HoveredStep == i;
            Color numberColor = isCurrent ? accent : isHovered ? tokens.Foreground : tokens.TextMuted;
            Color nameColor = isCurrent || isHovered ? tokens.Foreground : tokens.TextMuted;
            Color fillColor = isCurrent ? accent : tokens.TextMuted;

            string numStr = owner.EpochText(i + 1);
            var numLayout = _text.Get(engine, numStr, size: 12f, medium: true, tabular: true, lineHeight: 15.6f);
            float labelH = numLayout.Height;
            float blockH = labelH + labelGap + trackH;
            float topY = (height - blockH) * 0.5f;

            ModelTrainingTextCache.Paint(dc, numLayout, colX, topY, numberColor);

            if (!compact)
            {
                float nameX = colX + numLayout.Width + numGap;
                float nameMaxW = MathF.Max(8f, colW - numLayout.Width - numGap);
                var nameLayout = _text.Get(engine, labels.StepAt(i), size: 12f, medium: true, letterSpacing: -0.12f, lineHeight: 15.6f, maxWidth: nameMaxW);
                ModelTrainingTextCache.Paint(dc, nameLayout, nameX, topY, nameColor);
            }

            float trackY = topY + labelH + labelGap;
            var trackRect = new Rect(colX, trackY, colW, trackH);
            dc.FillRoundRect(new RoundRect(trackRect, 1f), tokens.Border);

            float fillW = colW * (float)Math.Clamp(progress, 0, 1);
            if (fillW > 0.25f)
            {
                var fillRect = new Rect(colX, trackY, fillW, trackH);
                dc.FillRoundRect(new RoundRect(fillRect, 1f), fillColor);
            }
        }
    }

    // =========================================================================
    // 4. CAPTION SURFACE (Centered wrapped text; bold step prefix on compact)
    // =========================================================================

    public void PaintCaption(DrawingContext dc, Rect bounds, TextEngine engine, ArcDesignTokens tokens, ModelTraining owner)
    {
        float width = bounds.Width;
        if (width <= 20f) return;

        bool compact = owner.IsCompact;
        int step = owner.CurrentStep;
        string body = owner.CaptionFor(step);
        float fontSize = compact ? 12f : (float)tokens.TypeSM;
        float lineHeight = compact ? 16.8f : 18.2f;
        float minH = compact ? 33.6f : 36.4f;

        if (compact)
        {
            string prefix = owner.EffectiveLabels.StepAt(step) + ". ";
            string key = prefix + "|" + body;
            if (_compactCaptionLayout is null
                || !ReferenceEquals(_compactCaptionEngine, engine)
                || _compactCaptionKey != key
                || MathF.Abs(_compactCaptionWidth - width) > 0.5f
                || _compactCaptionPrefixColor != tokens.Foreground
                || _compactCaptionBodyColor != tokens.TextSecondary)
            {
                _compactCaptionEngine = engine;
                _compactCaptionKey = key;
                _compactCaptionWidth = width;
                _compactCaptionPrefixColor = tokens.Foreground;
                _compactCaptionBodyColor = tokens.TextSecondary;
                _compactCaptionLayout = _text.BuildCompactCaption(
                    engine, prefix, body, fontSize, lineHeight, -0.13f, tokens.Foreground, tokens.TextSecondary, width);
            }
            CaptionMeasuredHeight = MathF.Max(minH, _compactCaptionLayout.Height);
            _compactCaptionLayout.Paint(dc, new Point(0f, 0f));
            return;
        }

        var layout = _text.Get(
            engine,
            body,
            size: fontSize,
            medium: false,
            letterSpacing: -0.13f,
            lineHeight: lineHeight,
            maxWidth: width,
            align: TextAlign.Center,
            wrap: true);
        CaptionMeasuredHeight = MathF.Max(minH, layout.Height);
        ModelTrainingTextCache.Paint(dc, layout, 0f, 0f, tokens.TextSecondary);
    }

    // =========================================================================
    // Helpers & Stage Inks
    // =========================================================================

    private void DrawTextAtBaseline(
        DrawingContext dc,
        TextEngine engine,
        string text,
        Color color,
        float x,
        float baseline,
        bool medium,
        bool tabular = false)
    {
        if (string.IsNullOrEmpty(text)) return;
        var layout = _text.Get(engine, text, size: 12f, medium: medium, tabular: tabular);
        ModelTrainingTextCache.Paint(dc, layout, x, baseline - layout.FirstBaseline, color);
    }

    private static double Fade(double q, double fadeIn, double fadeOut)
        => Math.Clamp(Math.Min(q / fadeIn, (1.0 - q) / fadeOut), 0, 1);

    private static double Quantize(double value, int steps) => Math.Round(value * steps) / steps;

    private static string FormatProbability(double p)
    {
        int i = Math.Clamp((int)Math.Round(p * 100.0), 0, 100);
        return s_probabilities[i];
    }

    private static string[] BuildProbabilities()
    {
        var values = new string[101];
        for (int i = 0; i <= 100; i++)
        {
            values[i] = (i / 100.0).ToString("0.00", CultureInfo.InvariantCulture);
        }
        return values;
    }

    private readonly struct StageInks
    {
        public StageInks(ArcDesignTokens tokens, Color? accentOverride)
        {
            Sheet = tokens.SurfaceRaised;
            PlateBack = tokens.SurfaceMuted;
            PlateFace = tokens.Surface;
            Border = tokens.Border;
            StrongBorder = tokens.BorderStrong;
            SubtleBorder = tokens.BorderSubtle;
            Text = tokens.Foreground;
            Secondary = tokens.TextSecondary;
            Muted = tokens.TextMuted;
            Accent = accentOverride ?? tokens.Accent;
            Background = tokens.Background;
            SurfaceMuted = tokens.SurfaceMuted;
            // Unit outline sits between BorderStrong and TextMuted on dark backgrounds (Arc: L .53)
            NodeStroke = tokens.IsDark ? ArcColor.Lerp(StrongBorder, Muted, 0.55) : StrongBorder;
        }

        public Color Sheet { get; }
        public Color PlateBack { get; }
        public Color PlateFace { get; }
        public Color Border { get; }
        public Color StrongBorder { get; }
        public Color SubtleBorder { get; }
        public Color Text { get; }
        public Color Secondary { get; }
        public Color Muted { get; }
        public Color Accent { get; }
        public Color Background { get; }
        public Color SurfaceMuted { get; }
        public Color NodeStroke { get; }
    }
}
