using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Arc-length parameterized polyline path ported 1:1 from <c>TKCode.Arc</c>'s <c>ExplainerPath</c>.
/// Flattens lines and cubic Béziers once per layout change so packets move at constant arc-length speed
/// and two-part trails slice exact sub-paths with zero dash-offset distortion.
/// </summary>
internal sealed class MixtureOfExpertsPath
{
    private readonly List<Point> _points = new(48);
    private readonly List<double> _lengths = new(48);
    private VectorPath? _vectorPath;

    public double Length => _lengths.Count == 0 ? 0.0 : _lengths[^1];
    public Point Start => _points.Count == 0 ? default : _points[0];
    public Point End => _points.Count == 0 ? default : _points[^1];

    public MixtureOfExpertsPath Clear()
    {
        _points.Clear();
        _lengths.Clear();
        _vectorPath = null;
        return this;
    }

    public MixtureOfExpertsPath MoveTo(Point point)
    {
        Add(point);
        return this;
    }

    public MixtureOfExpertsPath LineTo(Point point)
    {
        Add(point);
        return this;
    }

    public MixtureOfExpertsPath CubicTo(Point c1, Point c2, Point end, int samples = 40)
    {
        Point start = End;
        for (int i = 1; i <= samples; i++)
        {
            double t = i / (double)samples;
            double u = 1.0 - t;
            float x = (float)(u * u * u * start.X + 3.0 * u * u * t * c1.X + 3.0 * u * t * t * c2.X + t * t * t * end.X);
            float y = (float)(u * u * u * start.Y + 3.0 * u * u * t * c1.Y + 3.0 * u * t * t * c2.Y + t * t * t * end.Y);
            Add(new Point(x, y));
        }
        return this;
    }

    public Point PointAt(double distance)
    {
        if (_points.Count == 0) return default;
        if (_points.Count == 1 || distance <= 0.0) return _points[0];
        if (distance >= Length) return _points[^1];
        int i = Segment(distance);
        double from = _lengths[i];
        double span = _lengths[i + 1] - from;
        float t = span <= 0.0 ? 0f : (float)((distance - from) / span);
        Point a = _points[i];
        Point b = _points[i + 1];
        return new Point(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
    }

    public VectorPath VectorPath
    {
        get
        {
            if (_vectorPath is { } cached)
            {
                return cached;
            }
            var pb = new PathBuilder();
            if (_points.Count > 0)
            {
                pb.MoveTo(_points[0]);
                for (int i = 1; i < _points.Count; i++)
                {
                    pb.LineTo(_points[i]);
                }
            }
            _vectorPath = pb.ToPath();
            return _vectorPath;
        }
    }

    /// <summary>Draws the exact sub-path between <paramref name="from"/> and <paramref name="to"/> pixels along this path with zero heap allocations.</summary>
    public void DrawSubPath(DrawingContext dc, double from, double to, Color color, Stroke stroke)
    {
        if (_points.Count < 2) return;
        double len = Length;
        from = Math.Clamp(from, 0.0, len);
        to = Math.Clamp(to, 0.0, len);
        if (to - from <= 0.05) return;

        int startSeg = Segment(from);
        int endSeg = Segment(to);
        int maxPts = Math.Max(2, endSeg - startSeg + 2);
        if (maxPts <= 96)
        {
            Span<Point> pts = stackalloc Point[maxPts];
            int count = 0;
            pts[count++] = PointAt(from);
            for (int i = startSeg + 1; i <= endSeg; i++)
            {
                if (_lengths[i] > from + 0.01 && _lengths[i] < to - 0.01)
                {
                    pts[count++] = _points[i];
                }
            }
            pts[count++] = PointAt(to);
            dc.DrawPolyline(pts[..count], new Paint(color), stroke);
            return;
        }

        if (BuildSubPath(from, to) is { } path)
        {
            dc.StrokePath(path, color, stroke);
        }
    }

    /// <summary>Builds the exact sub-path between <paramref name="from"/> and <paramref name="to"/> pixels along this path.</summary>
    public VectorPath? BuildSubPath(double from, double to)
    {
        if (_points.Count < 2) return null;
        double len = Length;
        from = Math.Clamp(from, 0.0, len);
        to = Math.Clamp(to, 0.0, len);
        if (to - from <= 0.05) return null;

        var pb = new PathBuilder();
        pb.MoveTo(PointAt(from));
        int startSeg = Segment(from);
        int endSeg = Segment(to);
        for (int i = startSeg + 1; i <= endSeg; i++)
        {
            if (_lengths[i] > from + 0.01 && _lengths[i] < to - 0.01)
            {
                pb.LineTo(_points[i]);
            }
        }
        pb.LineTo(PointAt(to));
        return pb.ToPath();
    }

    private void Add(Point point)
    {
        if (_points.Count == 0)
        {
            _points.Add(point);
            _lengths.Add(0.0);
        }
        else
        {
            Point last = _points[^1];
            double dx = point.X - last.X;
            double dy = point.Y - last.Y;
            _points.Add(point);
            _lengths.Add(_lengths[^1] + Math.Sqrt(dx * dx + dy * dy));
        }
        _vectorPath = null;
    }

    private int Segment(double distance)
    {
        int lo = 0;
        int hi = _lengths.Count - 2;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) / 2;
            if (_lengths[mid] <= distance)
            {
                lo = mid;
            }
            else
            {
                hi = mid - 1;
            }
        }
        return lo;
    }
}

/// <summary>
/// Stage geometry ported 1:1 from <c>TKCode.Arc</c>'s <c>MixtureOfExpertsLayout</c>:
/// wide (&gt;= 518 px stage / 568 px card) runs left-to-right; narrow (&lt; 518 px stage) runs top-to-bottom.
/// </summary>
internal sealed class MixtureOfExpertsLayout
{
    public const float WideMinWidth = 518f;
    public const float RowPitch = 32f;
    public const float WideTileHeight = 28f;
    public const float ChipHeight = 28f;
    public const float NarrowHeight = 286f;
    public const float NarrowTileTop = 164f;
    public const float NarrowTileHeight = 52f;
    public const float NarrowBandTop = 50f;
    public const float NarrowBandHeight = 92f;

    private MixtureOfExpertsLayout(bool wide, float width, int experts)
    {
        IsWide = wide;
        Width = width;
        Experts = experts;
        Tiles = new Rect[experts];
        Tracks = new Rect[experts];
        ScoreTexts = new Rect[experts];
        Gates = new MixtureOfExpertsPath[experts];
        Curves = new MixtureOfExpertsPath[experts];
        for (int i = 0; i < experts; i++)
        {
            Gates[i] = new MixtureOfExpertsPath();
            Curves[i] = new MixtureOfExpertsPath();
        }
    }

    public bool IsWide { get; }
    public float Width { get; }
    public float Height { get; private set; }
    public int Experts { get; }

    public Rect InputSlot { get; private set; }
    public Rect OutputSlot { get; private set; }
    public Rect Router { get; private set; }
    public float RouterRadius => 14f;
    public Rect[] Tiles { get; }
    public float TileRadius => IsWide ? 10f : 9f;
    public Rect[] Tracks { get; }
    public Rect[] ScoreTexts { get; }
    public Point Joint { get; private set; }
    public MixtureOfExpertsPath FlowIn { get; } = new();
    public MixtureOfExpertsPath FlowOut { get; } = new();
    public MixtureOfExpertsPath[] Gates { get; }
    public MixtureOfExpertsPath[] Curves { get; }

    public (Point At, int Align) InputLabel { get; private set; }
    public (Point At, int Align) RouterLabel { get; private set; }
    public (Point At, int Align) ExpertsLabel { get; private set; }
    public (Point At, int Align) OutputLabel { get; private set; }
    public bool HasColumnLabels => IsWide;

    public static float HeightFor(bool wide, int experts)
        => wide ? 22f + RowPitch * Math.Max(1, experts) + 16f : NarrowHeight;

    public static MixtureOfExpertsLayout Build(float width, int experts)
    {
        width = MathF.Max(0f, float.IsFinite(width) ? width : 0f);
        experts = Math.Max(1, experts);
        var layout = new MixtureOfExpertsLayout(width >= WideMinWidth, width, experts);
        if (layout.IsWide)
        {
            layout.BuildWide();
        }
        else
        {
            layout.BuildNarrow();
        }
        return layout;
    }

    private void BuildWide()
    {
        float w = Width;
        int e = Experts;
        float slot = 0.12f * w;
        float routerWidth = MathF.Max(124f, 0.22f * w);
        float tileWidth = MathF.Max(148f, 0.26f * w);
        float rest = MathF.Max(0f, w - 2f * slot - routerWidth - tileWidth);
        float flowIn = 0.27f * rest;
        float gate = 0.33f * rest;
        float curve = 0.245f * rest;
        float routerX = slot + flowIn;
        float routerRight = routerX + routerWidth;
        float tileX = routerRight + gate;
        float tileRight = tileX + tileWidth;
        float jointX = tileRight + curve;
        float outX = w - slot;
        const float top = 22f;
        float tilesTop = top + 10f;
        float mid = tilesTop + (RowPitch * e - 4f) / 2f;

        Height = HeightFor(true, e);
        Router = new Rect(routerX, top, routerWidth, RowPitch * e + 16f);
        InputSlot = new Rect(0f, mid - ChipHeight / 2f, slot, ChipHeight);
        OutputSlot = new Rect(outX, mid - ChipHeight / 2f, MathF.Max(0f, w - outX), ChipHeight);
        Joint = new Point(jointX, mid);
        FlowIn.Clear().MoveTo(new Point(slot, mid)).LineTo(new Point(routerX, mid));
        FlowOut.Clear().MoveTo(Joint).LineTo(new Point(outX, mid));

        float trackWidth = MathF.Max(8f, routerWidth - 60f);
        for (int i = 0; i < e; i++)
        {
            float cy = tilesTop + RowPitch * i + WideTileHeight / 2f;
            Tiles[i] = new Rect(tileX, cy - WideTileHeight / 2f, tileWidth, WideTileHeight);
            Tracks[i] = new Rect(routerX + 12f, cy - 2f, trackWidth, 4f);
            ScoreTexts[i] = new Rect(routerRight - 42f, cy - 8f, 30f, 16f);
            Gates[i].Clear().MoveTo(new Point(routerRight, cy)).LineTo(new Point(tileX, cy));
            float dx = jointX - tileRight;
            Curves[i].Clear()
                .MoveTo(new Point(tileRight, cy))
                .CubicTo(
                    new Point(tileRight + 0.6f * dx, cy),
                    new Point(tileRight + (2f / 3f) * dx, mid),
                    Joint,
                    40);
        }

        InputLabel = (new Point(slot, 11f), 1);
        RouterLabel = (new Point(routerX + routerWidth / 2f, 11f), 0);
        ExpertsLabel = (new Point(tileX + tileWidth / 2f, 11f), 0);
        OutputLabel = (new Point(outX, 11f), -1);
    }

    private void BuildNarrow()
    {
        float w = Width;
        int e = Experts;
        float cx = w / 2f;
        float slotWidth = MathF.Min(180f, w / 2f);
        Height = NarrowHeight;
        InputSlot = new Rect(cx - slotWidth / 2f, 0f, slotWidth, ChipHeight);
        OutputSlot = new Rect(cx - slotWidth / 2f, 258f, slotWidth, ChipHeight);
        Router = new Rect(0f, NarrowBandTop, w, NarrowBandHeight);
        Joint = new Point(cx, 242f);
        FlowIn.Clear().MoveTo(new Point(cx, ChipHeight)).LineTo(new Point(cx, NarrowBandTop));
        FlowOut.Clear().MoveTo(Joint).LineTo(new Point(cx, 258f));

        float column = MathF.Max(1f, (w - 4f * (e - 1)) / e);
        float bandBottom = NarrowBandTop + NarrowBandHeight;
        float tileBottom = NarrowTileTop + NarrowTileHeight;
        const float drop = 26f;

        for (int i = 0; i < e; i++)
        {
            float x = i * (column + 4f);
            float c = x + column / 2f;
            Tiles[i] = new Rect(x, NarrowTileTop, column, NarrowTileHeight);
            Tracks[i] = new Rect(c - 2f, 80f, 4f, 50f);
            ScoreTexts[i] = new Rect(x, 58f, column, 16f);
            Gates[i].Clear().MoveTo(new Point(c, bandBottom)).LineTo(new Point(c, NarrowTileTop));
            Curves[i].Clear()
                .MoveTo(new Point(c, tileBottom))
                .CubicTo(
                    new Point(c, tileBottom + 0.7f * drop),
                    new Point(cx, tileBottom + 0.65f * drop),
                    Joint,
                    40);
        }

        InputLabel = (new Point(0f, 14f), -1);
        OutputLabel = (new Point(0f, 272f), -1);
        RouterLabel = (default, 0);
        ExpertsLabel = (default, 0);
    }
}

/// <summary>
/// OKLab-derived palette matching <c>TKCode.Arc</c>'s <c>MixtureOfExpertsPalette</c> mix ratios 1:1.
/// </summary>
internal sealed class MixtureOfExpertsPalette
{
    public Color Foreground { get; private set; }
    public Color TextSecondary { get; private set; }
    public Color TextMuted { get; private set; }
    public Color Border { get; private set; }
    public Color BorderStrong { get; private set; }
    public Color Surface { get; private set; }
    public Color SurfaceMuted { get; private set; }
    public Color Warning { get; private set; }
    public Color Success { get; private set; }
    public Color FocusRing { get; private set; }

    public Color[] Rank { get; } = new Color[2];
    public Color[] TileFill { get; } = new Color[2];
    public Color[] TileBorder { get; } = new Color[2];
    public Color[] RankLine { get; } = new Color[2];
    public Color[] TokenTint { get; } = new Color[2];
    public Color[] TokenTintBorder { get; } = new Color[2];

    public Color WarningBorder { get; private set; }
    public Color WarningLine { get; private set; }
    public Color CurrentRing { get; private set; }
    public Color RouterLiveBorder { get; private set; }
    public Color Track { get; private set; }
    public Color FillIdle { get; private set; }
    public Color FillLive { get; private set; }
    public Color TextIdle { get; private set; }
    public Color FlowActive { get; private set; }
    public Color CapacityIdle { get; private set; }
    public Color CapacityFull { get; private set; }
    public Color LoadTrack { get; private set; }
    public Color LoadSegment { get; private set; }

    private ArcDesignTokens? _lastTokens;
    private Color? _lastFirst;
    private Color? _lastSecond;

    public void Sync(ArcDesignTokens tokens, Color? firstChoice, Color? secondChoice)
    {
        if (ReferenceEquals(_lastTokens, tokens) && _lastFirst == firstChoice && _lastSecond == secondChoice)
        {
            return;
        }
        _lastTokens = tokens;
        _lastFirst = firstChoice;
        _lastSecond = secondChoice;

        Foreground = tokens.Foreground;
        TextSecondary = tokens.TextSecondary;
        TextMuted = tokens.TextMuted;
        Border = tokens.Border;
        BorderStrong = tokens.BorderStrong;
        Surface = tokens.Surface;
        SurfaceMuted = tokens.SurfaceMuted;
        Warning = tokens.Warning;
        Success = tokens.Success;
        FocusRing = tokens.FocusRing;

        Rank[0] = firstChoice ?? tokens.Series1;
        Rank[1] = secondChoice ?? tokens.Series2;
        for (int r = 0; r < 2; r++)
        {
            TileFill[r] = Oklch.MixOklab(Surface, Rank[r], 0.09);
            TileBorder[r] = Oklch.MixOklab(Border, Rank[r], 0.55);
            RankLine[r] = Oklch.WithAlpha(Rank[r], 0.70);
            TokenTint[r] = Oklch.MixOklab(Surface, Rank[r], 0.12);
            TokenTintBorder[r] = Oklch.WithAlpha(Rank[r], 0.55);
        }

        WarningBorder = Oklch.MixOklab(Border, Warning, 0.55);
        WarningLine = Oklch.WithAlpha(Warning, 0.70);
        CurrentRing = Oklch.MixOklab(BorderStrong, Foreground, 0.40);
        RouterLiveBorder = Oklch.MixOklab(Border, BorderStrong, 0.60);
        Track = Oklch.WithAlpha(Foreground, 0.07);
        FillIdle = Oklch.WithAlpha(TextMuted, 0.30);
        FillLive = Oklch.WithAlpha(TextMuted, 0.55);
        TextIdle = Oklch.WithAlpha(TextMuted, 0.60);
        FlowActive = Oklch.MixOklab(BorderStrong, TextMuted, 0.50);
        CapacityIdle = Oklch.WithAlpha(TextMuted, 0.28);
        CapacityFull = Oklch.WithAlpha(TextSecondary, 0.55);
        LoadTrack = Oklch.WithAlpha(Foreground, 0.06);
        LoadSegment = Oklch.WithAlpha(TextMuted, 0.45);
    }

    public static (float From, float To) FadeOpacity(Color from, Color to, double mix)
    {
        if (from == to || mix >= 1.0)
        {
            return (0f, to.A > 0f ? 1f : 0f);
        }
        bool opaque = from.A >= 0.999f && to.A >= 0.999f;
        float fa = from.A > 0f ? (opaque ? 1f : (float)(1.0 - mix)) : 0f;
        float ta = to.A > 0f ? (float)Math.Max(0.0, mix) : 0f;
        return (fa, ta);
    }
}
