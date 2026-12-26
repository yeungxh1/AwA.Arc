using System;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Special;

/// <summary>
/// Pixel layout of an <see cref="ObservabilityTrace"/> stage for one width: header, waterfall rows, and the service map
/// (beside the waterfall from 640px, under it below). Edge curves are sampled once here into a small length table so
/// packets travel at an even pace and nothing is measured per frame.
/// </summary>
internal sealed class TraceLayout
{
    internal const float BreakpointWide = 640f;
    internal const float NodeRadius = 13f;
    internal const float IconSize = 15f;
    internal const float NodePitch = 58f;
    internal const int EdgeSegments = 24;

    public float Width;
    public float Height;
    public float Pad;
    public bool Narrow;
    public bool ShowMap;
    public bool MapBeside;
    public float HeaderBottom;
    public float AxisTop;
    public float RowsTop;
    public float RowH;
    public int RowCount;
    public float WfLeft;
    public float WfWidth;
    public float LabelColW;
    public float BarLeft;
    public float BarWidth;
    public Rect MapRect;
    public float CellW;
    public Point[] NodeCenters = [];
    public string[] NodeInitials = [];
    public Point[][] EdgeSamples = [];
    public float[][] EdgeLengths = [];
    public VectorPath?[] EdgePaths = [];

    public float RowsBottom => RowsTop + RowCount * RowH;

    public static TraceLayout Compute(ObservabilityTraceModel model, float width, bool hideMap)
    {
        var l = new TraceLayout
        {
            Width = width,
            Pad = width < 480f ? 14f : 20f,
            Narrow = width < BreakpointWide,
            RowCount = model.Rows.Count,
        };
        l.ShowMap = !hideMap && model.Services.Count > 0;
        l.MapBeside = l.ShowMap && !l.Narrow;
        l.HeaderBottom = 60f;
        l.AxisTop = l.HeaderBottom + 12f;
        l.RowsTop = l.AxisTop + 20f;
        l.RowH = l.Narrow ? 44f : 30f;

        float mapW = l.MapBeside ? Math.Clamp(width * 0.32f, 210f, 300f) : 0f;
        float gap = l.MapBeside ? 28f : 0f;
        l.WfLeft = l.Pad;
        l.WfWidth = MathF.Max(80f, width - l.Pad * 2f - mapW - gap);
        if (l.Narrow)
        {
            l.LabelColW = 0f;
            l.BarLeft = l.WfLeft;
            l.BarWidth = l.WfWidth;
        }
        else
        {
            l.LabelColW = MathF.Min(220f, l.WfWidth * 0.36f);
            l.BarLeft = l.WfLeft + l.LabelColW + 12f;
            l.BarWidth = MathF.Max(40f, l.WfWidth - l.LabelColW - 12f);
        }

        float bottom = l.RowsBottom;
        if (l.ShowMap)
        {
            float needH = model.MaxPerLayer * NodePitch;
            if (l.MapBeside)
            {
                float h = MathF.Max(l.RowsBottom - l.AxisTop, needH);
                l.MapRect = new Rect(width - l.Pad - mapW, l.AxisTop, mapW, h);
            }
            else
            {
                l.MapRect = new Rect(l.Pad, l.RowsBottom + 30f, width - l.Pad * 2f, needH);
            }
            bottom = MathF.Max(bottom, l.MapRect.Bottom);
            LayoutMap(l, model);
        }
        l.Height = MathF.Ceiling(bottom + 18f);
        return l;
    }

    private static void LayoutMap(TraceLayout l, ObservabilityTraceModel model)
    {
        Rect area = l.MapRect;
        int layers = Math.Max(1, model.LayerCount);
        l.CellW = area.Width / layers;
        var perLayer = new int[layers];
        for (int i = 0; i < model.Services.Count; i++) perLayer[Math.Min(layers - 1, model.Services[i].Layer)]++;

        l.NodeCenters = new Point[model.Services.Count];
        l.NodeInitials = new string[model.Services.Count];
        float midY = area.Y + area.Height * 0.5f - 7f;
        for (int i = 0; i < model.Services.Count; i++)
        {
            var s = model.Services[i];
            int layer = Math.Min(layers - 1, s.Layer);
            int m = perLayer[layer];
            float x = area.X + (layer + 0.5f) * l.CellW;
            float y = midY + (s.IndexInLayer - (m - 1) * 0.5f) * NodePitch;
            l.NodeCenters[i] = new Point(x, y);
            l.NodeInitials[i] = s.Label.Length > 0 ? s.Label.Substring(0, 1).ToUpperInvariant() : "?";
        }

        int edgeCount = model.Edges.Count;
        l.EdgeSamples = new Point[edgeCount][];
        l.EdgeLengths = new float[edgeCount][];
        l.EdgePaths = new VectorPath?[edgeCount];
        const float r = NodeRadius + 3f;
        for (int e = 0; e < edgeCount; e++)
        {
            Point a = l.NodeCenters[model.Edges[e].From];
            Point b = l.NodeCenters[model.Edges[e].To];
            Point p0, p1, p2, p3;
            float dx = b.X - a.X;
            if (MathF.Abs(dx) > r * 2f + 4f)
            {
                float sign = MathF.Sign(dx);
                p0 = new Point(a.X + sign * r, a.Y);
                p3 = new Point(b.X - sign * r, b.Y);
                float half = (p3.X - p0.X) * 0.5f;
                p1 = new Point(p0.X + half, p0.Y);
                p2 = new Point(p3.X - half, p3.Y);
            }
            else
            {
                // Same column: bow out to the right.
                p0 = new Point(a.X + r, a.Y);
                p3 = new Point(b.X + r, b.Y);
                float bow = MathF.Min(l.CellW * 0.45f, 28f);
                p1 = new Point(p0.X + bow, p0.Y);
                p2 = new Point(p3.X + bow, p3.Y);
            }

            var samples = new Point[EdgeSegments + 1];
            var lengths = new float[EdgeSegments + 1];
            for (int k = 0; k <= EdgeSegments; k++)
            {
                samples[k] = EvalCubic(p0, p1, p2, p3, k / (float)EdgeSegments);
                if (k > 0)
                {
                    float sx = samples[k].X - samples[k - 1].X;
                    float sy = samples[k].Y - samples[k - 1].Y;
                    lengths[k] = lengths[k - 1] + MathF.Sqrt(sx * sx + sy * sy);
                }
            }
            l.EdgeSamples[e] = samples;
            l.EdgeLengths[e] = lengths;
        }
    }

    /// <summary>The point at arc length fraction <paramref name="u"/> along edge <paramref name="e"/>, and the sample index before it.</summary>
    public Point PointAt(int e, float u, out int segment)
    {
        var samples = EdgeSamples[e];
        var lengths = EdgeLengths[e];
        float target = Math.Clamp(u, 0f, 1f) * lengths[^1];
        for (int k = 1; k < lengths.Length; k++)
        {
            if (lengths[k] >= target)
            {
                float segLen = lengths[k] - lengths[k - 1];
                float f = segLen > 0.0001f ? (target - lengths[k - 1]) / segLen : 0f;
                segment = k - 1;
                return new Point(
                    samples[k - 1].X + (samples[k].X - samples[k - 1].X) * f,
                    samples[k - 1].Y + (samples[k].Y - samples[k - 1].Y) * f);
            }
        }
        segment = samples.Length - 2;
        return samples[^1];
    }

    public VectorPath FullPath(int e)
    {
        if (EdgePaths[e] is { } cached) return cached;
        var pb = new PathBuilder();
        var samples = EdgeSamples[e];
        pb.MoveTo(samples[0]);
        for (int k = 1; k < samples.Length; k++) pb.LineTo(samples[k]);
        var path = pb.ToPath();
        EdgePaths[e] = path;
        return path;
    }

    public void DrawPartial(DrawingContext dc, int e, float u, Color color, Stroke stroke)
    {
        var samples = EdgeSamples[e];
        Point head = PointAt(e, u, out int segment);
        Span<Point> pts = stackalloc Point[EdgeSegments + 2];
        int count = 0;
        pts[count++] = samples[0];
        for (int k = 1; k <= segment; k++) pts[count++] = samples[k];
        pts[count++] = head;
        dc.DrawPolyline(pts[..count], new Paint(color), stroke);
    }

    public Rect RowRect(int i) => new(WfLeft - 6f, RowsTop + i * RowH, WfWidth + 12f, RowH);

    public Rect ServiceRect(int i)
    {
        Point c = NodeCenters[i];
        float w = MathF.Max(NodeRadius * 2f + 8f, CellW - 4f);
        return new Rect(c.X - w * 0.5f, c.Y - NodeRadius - 3f, w, NodeRadius * 2f + 22f);
    }

    public int HitRow(Point p, int count)
    {
        if (p.Y < RowsTop || p.Y >= RowsBottom || p.X < WfLeft - 6f || p.X > WfLeft + WfWidth + 6f) return -1;
        int i = (int)((p.Y - RowsTop) / RowH);
        return i >= 0 && i < count ? i : -1;
    }

    public int HitService(Point p)
    {
        if (!ShowMap) return -1;
        for (int i = 0; i < NodeCenters.Length; i++)
        {
            Rect r = ServiceRect(i);
            if (p.X >= r.X && p.X <= r.Right && p.Y >= r.Y && p.Y <= r.Bottom) return i;
        }
        return -1;
    }

    private static Point EvalCubic(Point p0, Point p1, Point p2, Point p3, float t)
    {
        float u = 1f - t;
        float a = u * u * u, b = 3f * u * u * t, c = 3f * u * t * t, d = t * t * t;
        return new Point(
            a * p0.X + b * p1.X + c * p2.X + d * p3.X,
            a * p0.Y + b * p1.Y + c * p2.Y + d * p3.Y);
    }
}

public sealed partial class ObservabilityTrace
{
    private static readonly string[] s_digits = ["0", "1", "2", "3", "4", "5", "6", "7", "8", "9"];
    private static readonly Stroke s_hairline = new(1f);
    private static readonly Stroke s_nodeBoldStroke = new(1.5f);
    private static readonly Stroke s_playheadStroke = new(1.25f, StrokeCap.Round);
    private static readonly Stroke s_edgeStroke1 = new(1f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_edgeStroke16 = new(1.6f, StrokeCap.Round, StrokeJoin.Round);

    private static Stroke GetEdgeStroke(float width)
    {
        if (width == 1f) return s_edgeStroke1;
        if (width == 1.6f) return s_edgeStroke16;
        return new Stroke(width, StrokeCap.Round, StrokeJoin.Round);
    }

    private TraceLayout? _layoutCache;
    private int _layoutModelVersion = -1;
    private bool _layoutHideMap;

    private TraceLayout GetLayout(float width)
    {
        var model = EnsureModel();
        width = MathF.Max(160f, MathF.Round(width));
        if (_layoutCache is { } cached
            && cached.Width == width
            && _layoutModelVersion == _modelVersion
            && _layoutHideMap == HideMap)
        {
            return cached;
        }
        _layoutModelVersion = _modelVersion;
        _layoutHideMap = HideMap;
        _layoutCache = TraceLayout.Compute(model, width, HideMap);
        return _layoutCache;
    }

    private Size MeasureStage(DrawingSurfaceMeasureContext ctx)
    {
        float w = float.IsFinite(ctx.AvailableWidth) && ctx.AvailableWidth > 0f
            ? ctx.AvailableWidth
            : (_layoutCache?.Width ?? 720f);
        var layout = GetLayout(w);
        return new Size(w, layout.Height);
    }

    // ------------------------------------------------------------------ Story timing helpers (pure functions of t)

    private static double Clamp01(double v) => v < 0.0 ? 0.0 : v > 1.0 ? 1.0 : v;

    private static double EaseOut(double x)
    {
        double u = 1.0 - Clamp01(x);
        return 1.0 - u * u * u;
    }

    private static double EaseIn(double x)
    {
        x = Clamp01(x);
        return x * x * x;
    }

    private static double EaseInOut(double x)
    {
        x = Clamp01(x);
        return x < 0.5 ? 4.0 * x * x * x : 1.0 - Math.Pow(-2.0 * x + 2.0, 3.0) / 2.0;
    }

    /// <summary>0 during the sweep, rising to 1 as the trace settles (slow span and failure revealed).</summary>
    private static double SettledAmount(double t) => Clamp01((t - ObservabilityTraceModel.SweepSec) / 0.45);

    /// <summary>Progress of the exit window (rows leaving, map going dark): 0..1.</summary>
    private static double ExitSeconds(double t) => Math.Max(0.0, t - ObservabilityTraceModel.SweepSec - ObservabilityTraceModel.HoldSec);

    private static double MapFade(double t) => Clamp01((ExitSeconds(t) - 0.2) / 0.9);

    private static double ServiceLitAmount(ObservabilityTraceModel.Service svc, double t)
        => double.IsFinite(svc.LitTime) ? Clamp01((t - svc.LitTime) / 0.3) * (1.0 - MapFade(t)) : 0.0;

    private static Color Fade(Color c, double alpha) => new(c.R, c.G, c.B, (float)(c.A * Clamp01(alpha)));

    private static Color Lerp(Color a, Color b, double t) => ArcSpecialParts.LerpColor(a, b, (float)Clamp01(t));

    // ------------------------------------------------------------------ Paint

    private void PaintStage(DrawingSurfacePaintContext ctx)
    {
        Rect box = ctx.ContentBox;
        if (box.Width <= 40f || box.Height <= 40f) return;
        var model = EnsureModel();
        var layout = GetLayout(box.Width);
        var dc = ctx.DrawingContext;
        var te = ctx.TextEngine;
        var tokens = ArcThemeManager.PeekTokens();
        var labels = EffectiveLabels;

        double t = PaintTime;
        double total = model.TotalMs;
        bool inSweep = t < ObservabilityTraceModel.SweepSec;
        double currentMs = inSweep ? ObservabilityTraceModel.Ease(t / ObservabilityTraceModel.SweepSec) * total : total;
        double settled = SettledAmount(t);
        double exitSec = ExitSeconds(t);

        var palette = new Palette(
            Accent ?? tokens.Accent,
            tokens.Danger,
            tokens.Foreground,
            tokens.TextSecondary,
            tokens.TextMuted,
            tokens.Border,
            tokens.BorderSubtle,
            tokens.BorderStrong,
            tokens.Surface,
            tokens.SurfaceMuted,
            tokens.Background);

        int hoverService = _hoveredService >= 0 && _hoveredService < model.Services.Count
            ? _hoveredService
            : (_hoveredRow >= 0 && _hoveredRow < model.Rows.Count ? model.Rows[_hoveredRow].Service : -1);

        dc.Save();
        dc.Translate(box.X, box.Y);

        PaintHeader(dc, te, model, layout, labels, in palette, t, inSweep, currentMs, exitSec);
        PaintAxis(dc, te, model, layout, in palette);

        // Playhead: runs at trace speed, eases only at both ends, fades once the trace completes.
        double playheadAlpha = inSweep ? 1.0 : Clamp01(1.0 - (t - ObservabilityTraceModel.SweepSec) / 0.3);
        if (playheadAlpha > 0.01 && layout.RowCount > 0)
        {
            float x = layout.BarLeft + layout.BarWidth * (float)(currentMs / total);
            dc.DrawLine(new Point(x, layout.AxisTop + 16f), new Point(x, layout.RowsBottom), Fade(palette.Accent, 0.85 * playheadAlpha), s_playheadStroke);
            dc.FillRoundRect(new RoundRect(new Rect(x - 3f, layout.AxisTop + 13f, 6f, 6f), 3f), Fade(palette.Accent, playheadAlpha));
        }

        for (int i = 0; i < model.Rows.Count; i++)
        {
            PaintRow(dc, te, model, layout, labels, in palette, i, t, inSweep, currentMs, settled, exitSec, hoverService);
        }

        if (layout.ShowMap)
        {
            PaintMap(dc, te, model, layout, in palette, t, inSweep, currentMs, settled, hoverService);
        }

        PaintHoverTag(dc, te, model, layout, labels, in palette);
        dc.Restore();
    }

    private readonly struct Palette(
        Color accent, Color danger, Color fg, Color secondary, Color muted,
        Color border, Color borderSubtle, Color borderStrong, Color surface, Color surfaceMuted, Color background)
    {
        public readonly Color Accent = accent;
        public readonly Color Danger = danger;
        public readonly Color Fg = fg;
        public readonly Color Secondary = secondary;
        public readonly Color Muted = muted;
        public readonly Color Border = border;
        public readonly Color BorderSubtle = borderSubtle;
        public readonly Color BorderStrong = borderStrong;
        public readonly Color Surface = surface;
        public readonly Color SurfaceMuted = surfaceMuted;
        public readonly Color Background = background;
    }

    private void PaintHeader(
        DrawingContext dc, TextEngine te, ObservabilityTraceModel model, TraceLayout layout, ObservabilityTraceLabels labels,
        in Palette p, double t, bool inSweep, double currentMs, double exitSec)
    {
        float pad = layout.Pad;
        float right = layout.Width - pad;
        var textCache = TextCache;

        // Live trace duration (counts up with the playhead), drawn from cached tabular digit layouts.
        double countAlpha = 1.0 - Clamp01((exitSec - 0.9) / 0.4);
        int value = (int)Math.Round(currentMs);
        var suffix = textCache.Get(te, " ms", 14f, medium: true);
        var digit0 = textCache.Get(te, s_digits[0], 14f, medium: true, tabular: true);
        int digits = 1;
        for (int v = value; v >= 10; v /= 10) digits++;
        float countW = digits * digit0.Width + suffix.Width;
        float countX = right - countW;
        Color countColor = inSweep ? p.Accent : p.Fg;
        float x = countX;
        int div = 1;
        for (int d = 1; d < digits; d++) div *= 10;
        for (int d = 0; d < digits; d++)
        {
            int digit = value / div % 10;
            div = Math.Max(1, div / 10);
            ServerRackTextCache.Paint(dc, textCache.Get(te, s_digits[digit], 14f, medium: true, tabular: true), x, 15f, countColor, (float)countAlpha);
            x += digit0.Width;
        }
        ServerRackTextCache.Paint(dc, suffix, x, 15f, countColor, (float)countAlpha);

        var title = textCache.Get(te, HeaderTitle(model), 14f, medium: true, maxWidth: MathF.Max(40f, countX - pad - 16f));
        ServerRackTextCache.Paint(dc, title, pad, 15f, p.Fg);

        var metaLayout = textCache.Get(te, model.MetaText, 12f, maxWidth: MathF.Max(40f, layout.Width - pad * 2f));
        ServerRackTextCache.Paint(dc, metaLayout, pad, 36f, p.Muted);

        dc.DrawLine(new Point(0f, layout.HeaderBottom), new Point(layout.Width, layout.HeaderBottom), p.BorderSubtle, s_hairline);
    }

    private void PaintAxis(DrawingContext dc, TextEngine te, ObservabilityTraceModel model, TraceLayout layout, in Palette p)
    {
        if (layout.RowCount == 0) return;
        var textCache = TextCache;
        for (int g = 0; g <= 4; g++)
        {
            float gx = layout.BarLeft + layout.BarWidth * (g / 4f);
            dc.DrawLine(new Point(gx, layout.AxisTop + 16f), new Point(gx, layout.RowsBottom), Fade(p.BorderSubtle, 0.7), s_hairline);
        }
        var zero = textCache.Get(te, "0 ms", 10.5f, tabular: true);
        var mid = textCache.Get(te, model.MidText, 10.5f, tabular: true);
        var end = textCache.Get(te, model.TotalText, 10.5f, tabular: true);
        float y = layout.AxisTop;
        ServerRackTextCache.Paint(dc, zero, layout.BarLeft, y, p.Muted);
        ServerRackTextCache.Paint(dc, mid, layout.BarLeft + layout.BarWidth * 0.5f - mid.Width * 0.5f, y, p.Muted);
        ServerRackTextCache.Paint(dc, end, layout.BarLeft + layout.BarWidth - end.Width, y, p.Muted);
    }

    private void PaintRow(
        DrawingContext dc, TextEngine te, ObservabilityTraceModel model, TraceLayout layout, ObservabilityTraceLabels labels,
        in Palette p, int i, double t, bool inSweep, double currentMs, double settled, double exitSec, int hoverService)
    {
        var textCache = TextCache;
        var row = model.Rows[i];
        int n = model.Rows.Count;

        // Rows slide in as their span starts and leave top to bottom once the settled trace has been shown.
        double enter = EaseOut((t - row.TStart) / 0.32);
        if (t < row.TStart) enter = 0.0;
        double stagger = Math.Min(0.09, (ObservabilityTraceModel.ExitSec - 0.5) / Math.Max(1, n - 1));
        double leave = EaseIn((exitSec - i * stagger) / 0.35);
        double alpha = enter * (1.0 - leave);
        if (alpha <= 0.005) return;
        float a = (float)alpha;
        float slide = (float)((1.0 - enter) * 8.0 - leave * 6.0);

        float rowTop = layout.RowsTop + i * layout.RowH + slide;
        bool hovered = i == _hoveredRow || (hoverService >= 0 && row.Service == hoverService);
        double slowAmt = row.IsSlow ? settled : 0.0;
        double failAmt = row.Failed ? settled : 0.0;
        var svc = model.Services[row.Service];

        // Row backdrop: hover, or the slow span highlighted once the trace completes.
        if (hovered)
        {
            dc.FillRoundRect(new RoundRect(new Rect(layout.WfLeft - 6f, rowTop + 1f, layout.WfWidth + 12f, layout.RowH - 2f), 6f), Fade(p.SurfaceMuted, 0.9 * alpha));
        }
        else if (slowAmt > 0.01)
        {
            dc.FillRoundRect(new RoundRect(new Rect(layout.WfLeft - 6f, rowTop + 1f, layout.WfWidth + 12f, layout.RowH - 2f), 6f), Fade(p.Accent, 0.08 * slowAmt * alpha));
        }

        float lineMid = layout.Narrow ? rowTop + 14f : rowTop + layout.RowH * 0.5f;
        float indentStep = layout.Narrow ? 10f : 12f;
        float maxIndent = layout.Narrow ? layout.WfWidth * 0.3f : layout.LabelColW * 0.4f;
        float indent = MathF.Min(row.Depth * indentStep, maxIndent);
        float dotX = layout.WfLeft + 4f + indent;

        // Tree guide from the parent's dot.
        if (row.Parent >= 0)
        {
            var parent = model.Rows[row.Parent];
            float pIndent = MathF.Min(parent.Depth * indentStep, maxIndent);
            float px = layout.WfLeft + 4f + pIndent;
            float pMid = layout.RowsTop + row.Parent * layout.RowH + (layout.Narrow ? 14f : layout.RowH * 0.5f) + 5f;
            if (px < dotX - 4f)
            {
                var guide = Fade(p.BorderStrong, 0.55 * alpha);
                dc.DrawLine(new Point(px, MathF.Min(pMid, lineMid)), new Point(px, lineMid), guide, s_hairline);
                dc.DrawLine(new Point(px, lineMid), new Point(dotX - 5f, lineMid), guide, s_hairline);
            }
        }

        bool running = inSweep && currentMs >= row.StartMs && currentMs < row.EndMs;
        Color baseDot = svc.Color ?? p.Muted;
        Color dot = running ? p.Accent : Lerp(Lerp(baseDot, p.Accent, slowAmt), p.Danger, failAmt);
        dc.FillCircle(new Point(dotX, lineMid), 3f, Fade(dot, alpha));

        // Duration / slow chip / error badge ("every span shows its duration").
        double endAlpha = t >= row.TEnd ? Clamp01((t - row.TEnd) / 0.25) : 0.0;
        if (!inSweep) endAlpha = 1.0;
        var durLayout = textCache.Get(te, row.DurationText, 11f, tabular: true);
        TextLayout? slowLayout = row.SlowChipText is { } chipText ? textCache.Get(te, chipText, 11f, medium: true, tabular: true) : null;
        TextLayout? badgeLayout = row.Failed ? textCache.Get(te, row.Badge ?? labels.Error, 10.5f, medium: true) : null;
        float chipW = slowLayout is null ? 0f : slowLayout.Width + 12f;
        float badgeW = badgeLayout is null ? 0f : badgeLayout.Width + 10f;
        float plainW = durLayout.Width + (badgeLayout is null ? 0f : 6f + badgeW);
        float trailW = MathF.Max(plainW, chipW);

        // Bar geometry: grows exactly with the playhead.
        double span = Math.Max(0.0, row.EndMs - row.StartMs);
        double shown = Math.Clamp(currentMs - row.StartMs, 0.0, span);
        float bx = layout.BarLeft + layout.BarWidth * (float)(row.StartMs / model.TotalMs);
        float fullW = MathF.Max(2f, layout.BarWidth * (float)(span / model.TotalMs));
        float bw = span <= 0.0 ? (currentMs >= row.StartMs ? fullW : 0f) : fullW * (float)(shown / span);
        float barH = layout.Narrow ? 8f : 12f;
        float barY = layout.Narrow ? rowTop + 27f : rowTop + (layout.RowH - barH) * 0.5f;

        if (layout.Narrow)
        {
            // Full-width track under the name line.
            dc.FillRoundRect(new RoundRect(new Rect(layout.BarLeft, barY, layout.BarWidth, barH), barH * 0.5f), Fade(p.SurfaceMuted, 0.8 * alpha));
        }

        if (bw > 0.5f)
        {
            double settle = t >= row.TEnd ? Clamp01((t - row.TEnd) / 0.4) : 0.0;
            if (!inSweep) settle = 1.0;
            Color neutral = Fade(p.Muted, hovered ? 0.62 : 0.45);
            Color bar = running ? p.Accent : Lerp(p.Accent, neutral, settle);
            bar = Lerp(bar, p.Accent, slowAmt);
            bar = Lerp(bar, p.Danger, failAmt);
            dc.FillRoundRect(new RoundRect(new Rect(bx, barY, MathF.Max(bw, 2f), barH), MathF.Min(3f, barH * 0.5f)), Fade(bar, alpha));
        }

        // Name + trailing duration placement.
        float nameX = dotX + 9f;
        float nameMax;
        float trailX;
        bool trailRightAligned;
        if (layout.Narrow)
        {
            trailX = layout.WfLeft + layout.WfWidth;
            trailRightAligned = true;
            nameMax = MathF.Max(30f, trailX - trailW - 10f - nameX);
        }
        else
        {
            nameMax = MathF.Max(30f, layout.WfLeft + layout.LabelColW - nameX - 4f);
            float barEnd = bx + fullW;
            float areaEnd = layout.BarLeft + layout.BarWidth;
            if (barEnd + 6f + trailW <= areaEnd)
            {
                trailX = barEnd + 6f;
                trailRightAligned = false;
            }
            else if (bx - 6f - trailW >= layout.BarLeft)
            {
                trailX = bx - 6f;
                trailRightAligned = true;
            }
            else
            {
                trailX = areaEnd;
                trailRightAligned = true;
            }
        }

        bool emphasize = hovered || slowAmt > 0.5;
        var nameLayout = textCache.Get(te, row.Span.Name, 12.5f, medium: emphasize, maxWidth: nameMax);
        ServerRackTextCache.Paint(dc, nameLayout, nameX, lineMid - nameLayout.Height * 0.5f, emphasize ? p.Fg : p.Secondary, a);

        if (endAlpha <= 0.005) return;
        float textMid = lineMid;

        // Plain duration (+ error badge), cross-fading into the slow chip for the slow span.
        double plainAlpha = endAlpha * (1.0 - slowAmt);
        if (plainAlpha > 0.005)
        {
            float x0 = trailRightAligned ? trailX - plainW : trailX;
            ServerRackTextCache.Paint(dc, durLayout, x0, textMid - durLayout.Height * 0.5f, p.Muted, (float)(plainAlpha * alpha));
            if (badgeLayout is not null && failAmt > 0.005)
            {
                float bxl = x0 + durLayout.Width + 6f;
                var rect = new Rect(bxl, textMid - 8f, badgeW, 16f);
                dc.FillRoundRect(new RoundRect(rect, 4f), Fade(p.Danger, 0.14 * failAmt * alpha));
                dc.StrokeRoundRect(new RoundRect(rect, 4f), Fade(p.Danger, 0.35 * failAmt * alpha), s_hairline);
                ServerRackTextCache.Paint(dc, badgeLayout, bxl + 5f, textMid - badgeLayout.Height * 0.5f, p.Danger, (float)(failAmt * alpha));
            }
        }
        if (slowLayout is not null && slowAmt > 0.005)
        {
            float x0 = trailRightAligned ? trailX - chipW : trailX;
            var rect = new Rect(x0, textMid - 9f, chipW, 18f);
            dc.FillRoundRect(new RoundRect(rect, 9f), Fade(p.Accent, 0.14 * slowAmt * alpha));
            ServerRackTextCache.Paint(dc, slowLayout, x0 + 6f, textMid - slowLayout.Height * 0.5f, p.Accent, (float)(slowAmt * alpha));
        }
    }

    private void PaintMap(
        DrawingContext dc, TextEngine te, ObservabilityTraceModel model, TraceLayout layout, in Palette p,
        double t, bool inSweep, double currentMs, double settled, int hoverService)
    {
        var textCache = TextCache;
        Rect area = layout.MapRect;
        double mapLit = 1.0 - MapFade(t);

        if (layout.MapBeside)
        {
            float dx = area.X - 14f;
            dc.DrawLine(new Point(dx, layout.HeaderBottom), new Point(dx, layout.Height), p.BorderSubtle, s_hairline);
        }
        else
        {
            float dy = area.Y - 16f;
            dc.DrawLine(new Point(0f, dy), new Point(layout.Width, dy), p.BorderSubtle, s_hairline);
        }

        // Edges: a packet draws the edge behind it; the edge then settles to a solid hairline.
        for (int e = 0; e < model.Edges.Count; e++)
        {
            var edge = model.Edges[e];
            double drawn = 0.0;
            double activity = 0.0;
            for (int k = 0; k < model.Packets.Count; k++)
            {
                var pk = model.Packets[k];
                if (pk.Edge != e) continue;
                double u = (t - pk.TStart) / ObservabilityTraceModel.PacketSec;
                if (u <= 0.0) continue;
                drawn = Math.Max(drawn, EaseInOut(u));
                activity = Math.Max(activity, u < 1.0 ? 1.0 : Clamp01(1.0 - (u - 1.0) * ObservabilityTraceModel.PacketSec / 0.5));
            }
            if (drawn <= 0.001 || mapLit <= 0.005) continue;

            double slowAmt = edge.OnSlowPath ? settled : 0.0;
            double errAmt = edge.HasError ? settled : 0.0;
            Color c = Lerp(Fade(p.BorderStrong, 0.9), p.Accent, Math.Max(activity, slowAmt));
            c = Lerp(c, p.Danger, errAmt * (1.0 - slowAmt));
            float width = 1f + 0.6f * (float)Math.Max(activity, slowAmt);
            var stroke = GetEdgeStroke(width);
            Color edgeCol = Fade(c, mapLit);
            if (drawn >= 0.999)
            {
                dc.StrokePath(layout.FullPath(e), edgeCol, stroke);
            }
            else
            {
                layout.DrawPartial(dc, e, (float)drawn, edgeCol, stroke);
            }
        }

        // Packets travel on the eased curve.
        for (int k = 0; k < model.Packets.Count; k++)
        {
            var pk = model.Packets[k];
            double u = (t - pk.TStart) / ObservabilityTraceModel.PacketSec;
            if (u <= 0.0 || u >= 1.0) continue;
            Point pos = layout.PointAt(pk.Edge, (float)EaseInOut(u), out _);
            double fadeIn = Clamp01(u / 0.12) * Clamp01((1.0 - u) / 0.12);
            dc.FillCircle(pos, 6.5f, Fade(p.Accent, 0.22 * fadeIn));
            dc.FillCircle(pos, 3f, Fade(p.Accent, fadeIn));
        }

        // Nodes.
        for (int i = 0; i < model.Services.Count; i++)
        {
            var svc = model.Services[i];
            Point c = layout.NodeCenters[i];
            double lit = ServiceLitAmount(svc, t);
            bool running = false;
            if (inSweep)
            {
                for (int r = 0; r < model.Rows.Count; r++)
                {
                    var row = model.Rows[r];
                    if (row.Service == i && currentMs >= row.StartMs && currentMs < row.EndMs)
                    {
                        running = true;
                        break;
                    }
                }
            }
            bool hovered = i == hoverService;
            double slowAmt = svc.OnSlowPath ? settled * mapLit : 0.0;
            double errAmt = svc.HasError ? settled * mapLit : 0.0;
            const float R = TraceLayout.NodeRadius;

            // Light-up pulse as the request arrives.
            if (double.IsFinite(svc.LitTime))
            {
                double pu = (t - svc.LitTime) / 0.6;
                if (pu > 0.0 && pu < 1.0)
                {
                    ArcSpecialParts.StrokeCircle(dc, c.X, c.Y, R + 2f + 9f * (float)EaseOut(pu), Fade(p.Accent, 0.45 * (1.0 - pu) * mapLit), s_hairline);
                }
            }
            if (hovered)
            {
                dc.FillCircle(c, R + 4f, Fade(p.Accent, 0.16));
            }

            Color ring = Lerp(Fade(p.Border, 0.7), p.BorderStrong, lit);
            if (running) ring = p.Accent;
            ring = Lerp(ring, p.Accent, Math.Max(slowAmt, hovered ? 1.0 : 0.0));
            ring = Lerp(ring, p.Danger, errAmt);
            Color fill = Lerp(p.Surface, Lerp(p.Surface, p.Accent, 0.12), running ? 1.0 : slowAmt);
            fill = Lerp(fill, Lerp(p.Surface, p.Danger, 0.1), errAmt);
            dc.FillCircle(c, R, fill);
            ArcSpecialParts.StrokeCircle(dc, c.X, c.Y, R, ring, running || slowAmt > 0.5 || errAmt > 0.5 || hovered ? s_nodeBoldStroke : s_hairline);

            double markAlpha = 0.45 + 0.55 * lit;
            Color markColor = svc.Color ?? Lerp(p.Muted, p.Fg, lit);
            switch (svc.IconKind)
            {
                case ObservabilityTraceIconKind.Vector when svc.Vector is { } doc:
                    float s = TraceLayout.IconSize;
                    doc.Draw(dc, new Rect(c.X - s * 0.5f, c.Y - s * 0.5f, s, s), new SvgRenderOptions
                    {
                        CurrentColor = markColor,
                        Opacity = (float)markAlpha,
                    });
                    break;
                case ObservabilityTraceIconKind.Initial:
                    string letter = layout.NodeInitials[i];
                    var letterLayout = textCache.Get(te, letter, 11.5f, medium: true);
                    ServerRackTextCache.Paint(dc, letterLayout, c.X - letterLayout.Width * 0.5f, c.Y - letterLayout.Height * 0.5f, markColor, (float)markAlpha);
                    break;
                default:
                    break; // Image / node marks are real elements placed over the stage.
            }

            // Failure dot on the service.
            if (errAmt > 0.005)
            {
                var dotC = new Point(c.X + R * 0.72f, c.Y - R * 0.72f);
                dc.FillCircle(dotC, 5f, Fade(p.Surface, errAmt));
                dc.FillCircle(dotC, 3.5f, Fade(p.Danger, errAmt));
            }

            var label = textCache.Get(te, svc.Label, 11f, medium: hovered || slowAmt > 0.5, maxWidth: MathF.Max(24f, layout.CellW - 6f));
            Color labelColor = Lerp(p.Muted, p.Secondary, lit);
            if (hovered || slowAmt > 0.5) labelColor = p.Fg;
            ServerRackTextCache.Paint(dc, label, c.X - label.Width * 0.5f, c.Y + R + 4f, labelColor);
        }
    }

    private void PaintHoverTag(DrawingContext dc, TextEngine te, ObservabilityTraceModel model, TraceLayout layout, ObservabilityTraceLabels labels, in Palette p)
    {
        string? text = null;
        float anchorX = 0f, anchorTop = 0f, anchorBottom = 0f;
        if (_hoveredRow >= 0 && _hoveredRow < model.Rows.Count)
        {
            var row = model.Rows[_hoveredRow];
            var svc = model.Services[row.Service];
            text = row.Failed
                ? string.Concat(svc.Label, " · ", row.DurationText, " · ", row.Badge)
                : string.Concat(svc.Label, " · ", row.DurationText);
            float bx = layout.BarLeft + layout.BarWidth * (float)(row.StartMs / model.TotalMs);
            float bw = layout.BarWidth * (float)((row.EndMs - row.StartMs) / model.TotalMs);
            anchorX = bx + bw * 0.5f;
            Rect r = layout.RowRect(_hoveredRow);
            anchorTop = r.Y;
            anchorBottom = r.Bottom;
        }
        else if (_hoveredService >= 0 && _hoveredService < model.Services.Count && layout.ShowMap)
        {
            var svc = model.Services[_hoveredService];
            text = !string.IsNullOrWhiteSpace(svc.Detail)
                ? svc.Detail
                : string.Concat(
                    svc.SpanCount.ToString(System.Globalization.CultureInfo.InvariantCulture), " ", labels.Spans, " · ",
                    ObservabilityTraceModel.FormatMs(svc.BusyMs));
            Point c = layout.NodeCenters[_hoveredService];
            anchorX = c.X;
            anchorTop = c.Y - TraceLayout.NodeRadius - 2f;
            anchorBottom = c.Y + TraceLayout.NodeRadius + 18f;
        }
        if (string.IsNullOrEmpty(text)) return;

        var tl = TextCache.Get(te, text, 11.5f, medium: true, maxWidth: MathF.Max(60f, layout.Width - 40f));
        float w = tl.Width + 16f;
        float h = 24f;
        float x = Math.Clamp(anchorX - w * 0.5f, 6f, MathF.Max(6f, layout.Width - w - 6f));
        float y = anchorTop - h - 4f;
        if (y < layout.HeaderBottom + 2f) y = anchorBottom + 4f;
        y = MathF.Min(y, layout.Height - h - 2f);
        dc.FillRoundRect(new RoundRect(new Rect(x, y, w, h), 6f), p.Fg);
        ServerRackTextCache.Paint(dc, tl, x + 8f, y + (h - tl.Height) * 0.5f, p.Background);
    }
}
