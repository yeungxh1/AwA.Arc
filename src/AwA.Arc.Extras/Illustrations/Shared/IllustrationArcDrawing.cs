using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Built-in crisp vector brand marks rendered natively via <see cref="DrawingContext"/>
/// without external assets (100% NativeAOT &amp; NetWasm safe).
/// </summary>
public enum IllustrationBrandMark
{
    None,
    AppWindow,
    Supabase,
    Stripe,
    Warehouse,
    Dashboard,
    Slack,
    Mastercard,
    Bank,
    Store,
    NfcTap,
    Cloudflare,
    GitHub,
    Notion,
    Linear,
    Database,
    Webhook,
    Server,
}

/// <summary>
/// Arc-length parameterized cubic Bézier lookup table for constant-velocity motion and exact
/// partial path trails along smooth curves.
/// </summary>
internal sealed class CubicCurveLut
{
    private const int Samples = 64;
    private readonly Point[] _pts = new Point[Samples + 1];
    private readonly float[] _cum = new float[Samples + 1];

    public Point Start => _pts[0];
    public Point End => _pts[Samples];
    public float TotalLength => _cum[Samples];

    public CubicCurveLut(Point p0, Point p1, Point p2, Point p3)
    {
        float len = 0f;
        _pts[0] = p0;
        _cum[0] = 0f;
        for (int i = 1; i <= Samples; i++)
        {
            float t = i / (float)Samples;
            float u = 1f - t;
            float b0 = u * u * u;
            float b1 = 3f * u * u * t;
            float b2 = 3f * u * t * t;
            float b3 = t * t * t;
            var pt = new Point(
                b0 * p0.X + b1 * p1.X + b2 * p2.X + b3 * p3.X,
                b0 * p0.Y + b1 * p1.Y + b2 * p2.Y + b3 * p3.Y);
            float dx = pt.X - _pts[i - 1].X;
            float dy = pt.Y - _pts[i - 1].Y;
            len += MathF.Sqrt(dx * dx + dy * dy);
            _pts[i] = pt;
            _cum[i] = len;
        }
    }

    public Point SampleByFraction(float fraction)
    {
        float f = Math.Clamp(fraction, 0f, 1f);
        float target = f * _cum[Samples];
        int lo = 0;
        int hi = Samples;
        while (lo + 1 < hi)
        {
            int mid = (lo + hi) >> 1;
            if (_cum[mid] < target) lo = mid;
            else hi = mid;
        }
        float seg = _cum[hi] - _cum[lo];
        float local = seg > 1e-4f ? (target - _cum[lo]) / seg : 0f;
        return new Point(
            _pts[lo].X + (_pts[hi].X - _pts[lo].X) * local,
            _pts[lo].Y + (_pts[hi].Y - _pts[lo].Y) * local);
    }

    public VectorPath BuildFullPath()
    {
        var pb = new PathBuilder();
        pb.MoveTo(_pts[0]);
        for (int i = 1; i <= Samples; i++)
        {
            pb.LineTo(_pts[i]);
        }
        return pb.ToPath();
    }

    public void DrawSubTrail(DrawingContext dc, float startFrac, float endFrac, Color color, float thickness)
    {
        float a = Math.Clamp(startFrac, 0f, 1f);
        float b = Math.Clamp(endFrac, 0f, 1f);
        if (b - a <= 0.002f || color.A == 0) return;

        const int steps = 14;
        Span<Point> pts = stackalloc Point[steps + 1];
        pts[0] = SampleByFraction(a);
        for (int i = 1; i <= steps; i++)
        {
            float f = a + (b - a) * (i / (float)steps);
            pts[i] = SampleByFraction(f);
        }
        dc.DrawPolyline(pts, new Paint(color), IllustrationArcDrawing.GetRoundStroke(thickness));
    }
}

/// <summary>
/// Shared official Arc visual drawing primitives for 2D cards, 2.5D isometric stages,
/// brand icons, status pills, hover detail tags, and interactive scrubber bars.
/// </summary>
internal static class IllustrationArcDrawing
{
    private static readonly Stroke s_plain1 = new(1f);
    private static readonly Stroke s_plain1_1 = new(1.1f);
    private static readonly Stroke s_plain1_2 = new(1.2f);
    private static readonly Stroke s_plain1_25 = new(1.25f);
    private static readonly Stroke s_plain1_3 = new(1.3f);
    private static readonly Stroke s_plain1_4 = new(1.4f);
    private static readonly Stroke s_plain1_5 = new(1.5f);
    private static readonly Stroke s_plain1_6 = new(1.6f);
    private static readonly Stroke s_plain1_65 = new(1.65f);
    private static readonly Stroke s_plain1_7 = new(1.7f);
    private static readonly Stroke s_plain1_8 = new(1.8f);
    private static readonly Stroke s_plain2 = new(2f);
    private static readonly Stroke s_plain2_2 = new(2.2f);

    private static readonly Stroke s_round1 = new(1f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_round1_05 = new(1.05f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_round1_1 = new(1.1f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_round1_15 = new(1.15f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_round1_2 = new(1.2f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_round1_25 = new(1.25f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_round1_3 = new(1.3f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_round1_35 = new(1.35f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_round1_4 = new(1.4f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_round1_5 = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_round1_6 = new(1.6f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_round1_65 = new(1.65f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_round1_7 = new(1.7f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_round1_75 = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_round1_8 = new(1.8f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_round1_85 = new(1.85f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_round2 = new(2f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_round2_5 = new(2.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_round2_6 = new(2.6f, StrokeCap.Round, StrokeJoin.Round);

    private static readonly Stroke s_roundCap1_6 = new(1.6f, StrokeCap.Round);
    private static readonly VectorPath s_playTriangle = BuildPlayTriangle();

    private readonly record struct EllipseKey(int CxBits, int CyBits, int RxBits, int RyBits);
    private readonly record struct DashPatternKey(int DashBits, int GapBits);
    private readonly record struct DashedStrokeKey(int WidthBits, int DashBits, int GapBits);
    private readonly record struct SlabKey(int TxBits, int TyBits, int RxBits, int RyBits, int BxBits, int ByBits, int LxBits, int LyBits, int ThickBits);
    private readonly record struct BrandPathKey(IllustrationBrandMark Mark, int SizeBits);

    private static readonly object s_cacheLock = new();
    private static readonly Dictionary<int, Stroke> s_plainStrokeCache = new();
    private static readonly Dictionary<int, Stroke> s_roundStrokeCache = new();
    private static readonly Dictionary<DashPatternKey, float[]> s_dashPatternCache = new();
    private static readonly Dictionary<DashedStrokeKey, Stroke> s_dashedStrokeCache = new();
    private static readonly Dictionary<EllipseKey, VectorPath> s_ellipseCache = new();
    private static readonly Dictionary<SlabKey, (VectorPath Left, VectorPath Right, VectorPath Top)> s_slabCache = new();
    private static readonly Dictionary<BrandPathKey, (VectorPath P1, VectorPath? P2, Stroke? Stroke)> s_brandPathCache = new();

    private static VectorPath BuildPlayTriangle()
    {
        var tri = new PathBuilder();
        tri.MoveTo(new Point(-3.2f, -5.2f));
        tri.LineTo(new Point(5.4f, 0f));
        tri.LineTo(new Point(-3.2f, 5.2f));
        tri.Close();
        return tri.ToPath();
    }

    public static Stroke GetPlainStroke(float width)
    {
        if (width == 1f) return s_plain1;
        if (width == 1.1f) return s_plain1_1;
        if (width == 1.2f) return s_plain1_2;
        if (width == 1.25f) return s_plain1_25;
        if (width == 1.3f) return s_plain1_3;
        if (width == 1.4f) return s_plain1_4;
        if (width == 1.5f) return s_plain1_5;
        if (width == 1.6f) return s_plain1_6;
        if (width == 1.65f) return s_plain1_65;
        if (width == 1.7f) return s_plain1_7;
        if (width == 1.8f) return s_plain1_8;
        if (width == 2f) return s_plain2;
        if (width == 2.2f) return s_plain2_2;

        int bits = BitConverter.SingleToInt32Bits(width);
        lock (s_cacheLock)
        {
            if (s_plainStrokeCache.TryGetValue(bits, out var s)) return s;
            if (s_plainStrokeCache.Count > 64) s_plainStrokeCache.Clear();
            s = new Stroke(width);
            s_plainStrokeCache[bits] = s;
            return s;
        }
    }

    public static Stroke GetRoundStroke(float width)
    {
        if (width == 1f) return s_round1;
        if (width == 1.05f) return s_round1_05;
        if (width == 1.1f) return s_round1_1;
        if (width == 1.15f) return s_round1_15;
        if (width == 1.2f) return s_round1_2;
        if (width == 1.25f) return s_round1_25;
        if (width == 1.3f) return s_round1_3;
        if (width == 1.35f) return s_round1_35;
        if (width == 1.4f) return s_round1_4;
        if (width == 1.5f) return s_round1_5;
        if (width == 1.6f) return s_round1_6;
        if (width == 1.65f) return s_round1_65;
        if (width == 1.7f) return s_round1_7;
        if (width == 1.75f) return s_round1_75;
        if (width == 1.8f) return s_round1_8;
        if (width == 1.85f) return s_round1_85;
        if (width == 2f) return s_round2;
        if (width == 2.5f) return s_round2_5;
        if (width == 2.6f) return s_round2_6;

        int bits = BitConverter.SingleToInt32Bits(width);
        lock (s_cacheLock)
        {
            if (s_roundStrokeCache.TryGetValue(bits, out var s)) return s;
            if (s_roundStrokeCache.Count > 64) s_roundStrokeCache.Clear();
            s = new Stroke(width, StrokeCap.Round, StrokeJoin.Round);
            s_roundStrokeCache[bits] = s;
            return s;
        }
    }

    public static Stroke GetDashedRoundStroke(float width, float dashLen, float gapLen, float phaseOffset = 0f)
    {
        int wBits = BitConverter.SingleToInt32Bits(width);
        int dBits = BitConverter.SingleToInt32Bits(dashLen);
        int gBits = BitConverter.SingleToInt32Bits(gapLen);

        if (phaseOffset == 0f)
        {
            var skey = new DashedStrokeKey(wBits, dBits, gBits);
            lock (s_cacheLock)
            {
                if (s_dashedStrokeCache.TryGetValue(skey, out var cached)) return cached;
                if (s_dashedStrokeCache.Count > 64) s_dashedStrokeCache.Clear();
                var pat = GetDashPatternLocked(dBits, gBits, dashLen, gapLen);
                cached = new Stroke(width, StrokeCap.Round, StrokeJoin.Round, 4f, pat, 0f);
                s_dashedStrokeCache[skey] = cached;
                return cached;
            }
        }

        float[] pattern;
        lock (s_cacheLock)
        {
            pattern = GetDashPatternLocked(dBits, gBits, dashLen, gapLen);
        }
        return new Stroke(width, StrokeCap.Round, StrokeJoin.Round, 4f, pattern, phaseOffset);
    }

    private static float[] GetDashPatternLocked(int dBits, int gBits, float dashLen, float gapLen)
    {
        var pkey = new DashPatternKey(dBits, gBits);
        if (s_dashPatternCache.TryGetValue(pkey, out var pat)) return pat;
        if (s_dashPatternCache.Count > 64) s_dashPatternCache.Clear();
        pat = [dashLen, gapLen];
        s_dashPatternCache[pkey] = pat;
        return pat;
    }

    private static VectorPath GetEllipsePath(Point center, float rx, float ry)
    {
        var key = new EllipseKey(
            BitConverter.SingleToInt32Bits(center.X),
            BitConverter.SingleToInt32Bits(center.Y),
            BitConverter.SingleToInt32Bits(rx),
            BitConverter.SingleToInt32Bits(ry));
        lock (s_cacheLock)
        {
            if (s_ellipseCache.TryGetValue(key, out var cached)) return cached;
            if (s_ellipseCache.Count > 128) s_ellipseCache.Clear();

            const int segs = 56;
            var pb = new PathBuilder();
            for (int i = 0; i <= segs; i++)
            {
                float a = (i / (float)segs) * MathF.Tau;
                var pt = new Point(center.X + MathF.Cos(a) * rx, center.Y + MathF.Sin(a) * ry);
                if (i == 0) pb.MoveTo(pt);
                else pb.LineTo(pt);
            }
            pb.Close();
            cached = pb.ToPath();
            s_ellipseCache[key] = cached;
            return cached;
        }
    }

    private static (VectorPath Left, VectorPath Right, VectorPath Top) GetSlabPaths(
        Point top, Point right, Point bottom, Point left, float thickness)
    {
        var key = new SlabKey(
            BitConverter.SingleToInt32Bits(top.X),
            BitConverter.SingleToInt32Bits(top.Y),
            BitConverter.SingleToInt32Bits(right.X),
            BitConverter.SingleToInt32Bits(right.Y),
            BitConverter.SingleToInt32Bits(bottom.X),
            BitConverter.SingleToInt32Bits(bottom.Y),
            BitConverter.SingleToInt32Bits(left.X),
            BitConverter.SingleToInt32Bits(left.Y),
            BitConverter.SingleToInt32Bits(thickness));

        lock (s_cacheLock)
        {
            if (s_slabCache.TryGetValue(key, out var cached)) return cached;
            if (s_slabCache.Count > 64) s_slabCache.Clear();

            Point rBot = new(right.X, right.Y + thickness);
            Point bBot = new(bottom.X, bottom.Y + thickness);
            Point lBot = new(left.X, left.Y + thickness);

            var leftFace = new PathBuilder();
            leftFace.MoveTo(left);
            leftFace.LineTo(bottom);
            leftFace.LineTo(bBot);
            leftFace.LineTo(lBot);
            leftFace.Close();

            var rightFace = new PathBuilder();
            rightFace.MoveTo(bottom);
            rightFace.LineTo(right);
            rightFace.LineTo(rBot);
            rightFace.LineTo(bBot);
            rightFace.Close();

            var topFace = new PathBuilder();
            topFace.MoveTo(top);
            topFace.LineTo(right);
            topFace.LineTo(bottom);
            topFace.LineTo(left);
            topFace.Close();

            cached = (leftFace.ToPath(), rightFace.ToPath(), topFace.ToPath());
            s_slabCache[key] = cached;
            return cached;
        }
    }

    private static (VectorPath P1, VectorPath? P2, Stroke? Stroke) GetBrandPaths(IllustrationBrandMark mark, float s)
    {
        var key = new BrandPathKey(mark, BitConverter.SingleToInt32Bits(s));
        lock (s_cacheLock)
        {
            if (s_brandPathCache.TryGetValue(key, out var cached)) return cached;
            if (s_brandPathCache.Count > 64) s_brandPathCache.Clear();

            switch (mark)
            {
                case IllustrationBrandMark.Supabase:
                {
                    var p1 = new PathBuilder();
                    p1.MoveTo(new Point(s * 0.04f, -s * 0.44f));
                    p1.LineTo(new Point(-s * 0.36f, s * 0.06f));
                    p1.LineTo(new Point(s * 0.04f, s * 0.06f));
                    p1.Close();

                    var p2 = new PathBuilder();
                    p2.MoveTo(new Point(-s * 0.04f, s * 0.44f));
                    p2.LineTo(new Point(s * 0.36f, -s * 0.06f));
                    p2.LineTo(new Point(-s * 0.04f, -s * 0.06f));
                    p2.Close();

                    cached = (p1.ToPath(), p2.ToPath(), null);
                    break;
                }
                case IllustrationBrandMark.Stripe:
                {
                    var pb = new PathBuilder();
                    pb.MoveTo(new Point(s * 0.28f, -s * 0.25f));
                    pb.CubicTo(
                        new Point(s * 0.16f, -s * 0.37f),
                        new Point(-s * 0.26f, -s * 0.38f),
                        new Point(-s * 0.26f, -s * 0.14f));
                    pb.CubicTo(
                        new Point(-s * 0.26f, s * 0.06f),
                        new Point(s * 0.24f, -s * 0.02f),
                        new Point(s * 0.24f, s * 0.17f));
                    pb.CubicTo(
                        new Point(s * 0.24f, s * 0.37f),
                        new Point(-s * 0.16f, s * 0.38f),
                        new Point(-s * 0.29f, s * 0.25f));
                    cached = (pb.ToPath(), null, new Stroke(s * 0.21f, StrokeCap.Round, StrokeJoin.Round));
                    break;
                }
                case IllustrationBrandMark.GitHub:
                {
                    float r = s * 0.44f;
                    var ears = new PathBuilder();
                    ears.MoveTo(new Point(-r * 0.34f, -r * 0.22f));
                    ears.LineTo(new Point(-r * 0.38f, -r * 0.52f));
                    ears.LineTo(new Point(-r * 0.12f, -r * 0.36f));
                    ears.Close();
                    ears.MoveTo(new Point(r * 0.34f, -r * 0.22f));
                    ears.LineTo(new Point(r * 0.38f, -r * 0.52f));
                    ears.LineTo(new Point(r * 0.12f, -r * 0.36f));
                    ears.Close();
                    cached = (ears.ToPath(), null, null);
                    break;
                }
                case IllustrationBrandMark.Notion:
                {
                    var n = new PathBuilder();
                    n.MoveTo(new Point(-s * 0.17f, s * 0.19f));
                    n.LineTo(new Point(-s * 0.17f, -s * 0.19f));
                    n.LineTo(new Point(s * 0.17f, s * 0.19f));
                    n.LineTo(new Point(s * 0.17f, -s * 0.19f));
                    cached = (n.ToPath(), null, s_round1_6);
                    break;
                }
                default: // Linear
                {
                    var cut = new PathBuilder();
                    cut.MoveTo(new Point(-s * 0.32f, s * 0.05f));
                    cut.LineTo(new Point(-s * 0.05f, s * 0.32f));
                    cached = (cut.ToPath(), null, s_roundCap1_6);
                    break;
                }
            }

            s_brandPathCache[key] = cached;
            return cached;
        }
    }
    public static float Hypot(float dx, float dy) => MathF.Sqrt(dx * dx + dy * dy);

    public static void StrokeCircle(this DrawingContext dc, Point center, float radius, Color color, Stroke stroke)
    {
        if (radius <= 0f || color.A == 0) return;
        var rect = new Rect(center.X - radius, center.Y - radius, radius * 2f, radius * 2f);
        dc.StrokeRoundRect(new RoundRect(rect, radius), color, stroke);
    }

    public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

    public static double Clamp01(double v) => v < 0.0 ? 0.0 : v > 1.0 ? 1.0 : v;

    public static float Lerp(float a, float b, float t) => a + (b - a) * t;

    public static double Lerp(double a, double b, double t) => a + (b - a) * t;

    public static float EaseOutCubic(float t)
    {
        float u = 1f - Clamp01(t);
        return 1f - u * u * u;
    }

    public static float EaseInOutCubic(float t)
    {
        float x = Clamp01(t);
        return x < 0.5f ? 4f * x * x * x : 1f - MathF.Pow(-2f * x + 2f, 3f) * 0.5f;
    }

    public static float EaseInOutQuad(float t)
    {
        float x = Clamp01(t);
        return x < 0.5f ? 2f * x * x : 1f - MathF.Pow(-2f * x + 2f, 2f) * 0.5f;
    }

    /// <summary>Critically damped spring integration step (smooth rate/hover easing).</summary>
    public static void StepCriticallyDampedSpring(ref double value, ref double velocity, double target, double omega, double dt)
    {
        double f = 1.0 + 2.0 * dt * omega;
        double oo = omega * omega;
        double hoo = dt * oo;
        double hhoo = dt * hoo;
        double detInv = 1.0 / (f + hhoo);
        double detX = f * value + dt * velocity + hhoo * target;
        double detV = velocity + hoo * (target - value);
        value = detX * detInv;
        velocity = detV * detInv;
    }

    public static Color BlendColor(Color a, Color b, float t)
    {
        float k = Clamp01(t);
        return new Color(
            a.R + (b.R - a.R) * k,
            a.G + (b.G - a.G) * k,
            a.B + (b.B - a.B) * k,
            a.A + (b.A - a.A) * k);
    }

    public static Color ScaleAlpha(Color c, float alpha)
        => new(c.R, c.G, c.B, c.A * Clamp01(alpha));

    /// <summary>Draws a crisp vector brand mark or Lucide icon centered inside <paramref name="box"/>.</summary>
    public static void DrawBrandMark(
        DrawingContext dc,
        IllustrationRendererPalette pal,
        IllustrationBrandMark mark,
        Rect box,
        Color fallbackInk,
        float opacity = 1f)
    {
        if (opacity <= 0.01f || mark == IllustrationBrandMark.None) return;

        float cx = box.Center.X;
        float cy = box.Center.Y;
        float s = MathF.Min(box.Width, box.Height);

        switch (mark)
        {
            case IllustrationBrandMark.AppWindow:
                pal.DrawIconColor(dc, IllustrationGlyphs.AppWindow, box, ScaleAlpha(fallbackInk, opacity));
                return;

            case IllustrationBrandMark.Warehouse:
                pal.DrawIconColor(dc, IllustrationGlyphs.Warehouse, box, ScaleAlpha(fallbackInk, opacity));
                return;

            case IllustrationBrandMark.Dashboard:
                pal.DrawIconColor(dc, IllustrationGlyphs.LayoutDashboard, box, ScaleAlpha(fallbackInk, opacity));
                return;

            case IllustrationBrandMark.Bank:
                pal.DrawIconColor(dc, IllustrationGlyphs.Landmark, box, ScaleAlpha(fallbackInk, opacity));
                return;

            case IllustrationBrandMark.Store:
                pal.DrawIconColor(dc, IllustrationGlyphs.Store, box, ScaleAlpha(fallbackInk, opacity));
                return;

            case IllustrationBrandMark.NfcTap:
                pal.DrawIconColor(dc, IllustrationGlyphs.NfcTap, box, ScaleAlpha(fallbackInk, opacity));
                return;

            case IllustrationBrandMark.Database:
                pal.DrawIconColor(dc, IllustrationGlyphs.Database, box, ScaleAlpha(fallbackInk, opacity));
                return;

            case IllustrationBrandMark.Webhook:
                pal.DrawIconColor(dc, IllustrationGlyphs.Webhook, box, ScaleAlpha(fallbackInk, opacity));
                return;

            case IllustrationBrandMark.Server:
                pal.DrawIconColor(dc, ArcIcons.Server, box, ScaleAlpha(fallbackInk, opacity));
                return;

            case IllustrationBrandMark.Supabase:
            {
                // Official Supabase green dual-tone lightning bolt
                Color top = ScaleAlpha(Color.FromRgb(62, 207, 142), opacity);
                Color bot = ScaleAlpha(Color.FromRgb(36, 180, 126), opacity);
                var (p1, p2, _) = GetBrandPaths(IllustrationBrandMark.Supabase, s);
                dc.Save();
                dc.Translate(cx, cy);
                dc.FillPath(p1, top);
                dc.FillPath(p2!, bot);
                dc.Restore();
                return;
            }

            case IllustrationBrandMark.Stripe:
            {
                // Clean bold Stripe "S" glyph in indigo (#635BFF)
                Color indigo = ScaleAlpha(Color.FromRgb(99, 91, 255), opacity);
                var (path, _, stroke) = GetBrandPaths(IllustrationBrandMark.Stripe, s);
                dc.Save();
                dc.Translate(cx, cy);
                dc.StrokePath(path, indigo, stroke!);
                dc.Restore();
                return;
            }

            case IllustrationBrandMark.Slack:
            {
                // 4-color Slack petals (#36C5F0, #2EB67D, #ECB22E, #E01E5A)
                float u = s * 0.15f;
                float r = u * 0.9f;
                Color blue = ScaleAlpha(Color.FromRgb(54, 197, 240), opacity);
                Color green = ScaleAlpha(Color.FromRgb(46, 182, 125), opacity);
                Color yellow = ScaleAlpha(Color.FromRgb(236, 178, 46), opacity);
                Color red = ScaleAlpha(Color.FromRgb(224, 30, 90), opacity);

                // Top-left blue bar + dot
                dc.FillRoundRect(new RoundRect(new Rect(cx - u * 2.4f, cy - u * 1.15f, u * 1.9f, u * 0.85f), r), blue);
                dc.FillCircle(new Point(cx - u * 0.95f, cy - u * 1.95f), u * 0.45f, blue);
                // Top-right green bar + dot
                dc.FillRoundRect(new RoundRect(new Rect(cx + u * 0.3f, cy - u * 2.4f, u * 0.85f, u * 1.9f), r), green);
                dc.FillCircle(new Point(cx + u * 1.95f, cy - u * 0.95f), u * 0.45f, green);
                // Bottom-right yellow bar + dot
                dc.FillRoundRect(new RoundRect(new Rect(cx + u * 0.5f, cy + u * 0.3f, u * 1.9f, u * 0.85f), r), yellow);
                dc.FillCircle(new Point(cx + u * 0.95f, cy + u * 1.95f), u * 0.45f, yellow);
                // Bottom-left red bar + dot
                dc.FillRoundRect(new RoundRect(new Rect(cx - u * 1.15f, cy + u * 0.5f, u * 0.85f, u * 1.9f), r), red);
                dc.FillCircle(new Point(cx - u * 1.95f, cy + u * 0.95f), u * 0.45f, red);
                return;
            }

            case IllustrationBrandMark.Mastercard:
            {
                float r = s * 0.31f;
                float dx = r * 0.62f;
                Color red = ScaleAlpha(Color.FromRgb(235, 0, 27), opacity);
                Color amber = ScaleAlpha(Color.FromRgb(247, 158, 27), opacity);
                Color orange = ScaleAlpha(Color.FromRgb(255, 95, 0), opacity);
                dc.FillCircle(new Point(cx - dx, cy), r, red);
                dc.FillCircle(new Point(cx + dx, cy), r, amber);
                // Overlap lens tint
                dc.FillRoundRect(new RoundRect(new Rect(cx - r * 0.36f, cy - r * 0.72f, r * 0.72f, r * 1.44f), r * 0.36f), orange);
                return;
            }

            case IllustrationBrandMark.Cloudflare:
            {
                // Orange cloud icon for global load balancer
                Color orange = ScaleAlpha(Color.FromRgb(243, 128, 32), opacity);
                Color lightOrange = ScaleAlpha(Color.FromRgb(250, 173, 63), opacity);
                dc.FillRoundRect(new RoundRect(new Rect(cx - s * 0.44f, cy - s * 0.02f, s * 0.72f, s * 0.28f), s * 0.14f), orange);
                dc.FillCircle(new Point(cx - s * 0.14f, cy - s * 0.04f), s * 0.22f, orange);
                dc.FillCircle(new Point(cx + s * 0.12f, cy + s * 0.02f), s * 0.17f, orange);
                dc.FillRoundRect(new RoundRect(new Rect(cx + s * 0.14f, cy + s * 0.04f, s * 0.32f, s * 0.20f), s * 0.10f), lightOrange);
                return;
            }

            case IllustrationBrandMark.GitHub:
            {
                Color ink = ScaleAlpha(fallbackInk, opacity);
                float r = s * 0.44f;
                dc.FillCircle(new Point(cx, cy), r, ink);
                // Simple crisp cat silhouette cutout in surface color
                Color hole = pal.ColorOf(IllustrationInk.Surface);
                dc.FillCircle(new Point(cx, cy - r * 0.06f), r * 0.42f, hole);
                dc.FillRoundRect(new RoundRect(new Rect(cx - r * 0.24f, cy + r * 0.22f, r * 0.48f, r * 0.72f), r * 0.2f), hole);
                // Ears
                var (ears, _, _) = GetBrandPaths(IllustrationBrandMark.GitHub, s);
                dc.Save();
                dc.Translate(cx, cy);
                dc.FillPath(ears, hole);
                dc.Restore();
                return;
            }

            case IllustrationBrandMark.Notion:
            {
                Color ink = ScaleAlpha(fallbackInk, opacity);
                var rr = new RoundRect(new Rect(cx - s * 0.38f, cy - s * 0.38f, s * 0.76f, s * 0.76f), s * 0.16f);
                dc.StrokeRoundRect(rr, ink, s_plain1_4);
                var (nPath, _, stroke) = GetBrandPaths(IllustrationBrandMark.Notion, s);
                dc.Save();
                dc.Translate(cx, cy);
                dc.StrokePath(nPath, ink, stroke!);
                dc.Restore();
                return;
            }

            case IllustrationBrandMark.Linear:
            {
                Color purple = ScaleAlpha(Color.FromRgb(94, 106, 210), opacity);
                dc.FillCircle(new Point(cx, cy), s * 0.42f, purple);
                var (cutPath, _, stroke) = GetBrandPaths(IllustrationBrandMark.Linear, s);
                dc.Save();
                dc.Translate(cx, cy);
                dc.StrokePath(cutPath, pal.ColorOf(IllustrationInk.Surface), stroke!);
                dc.Restore();
                return;
            }
        }
    }

    /// <summary>Draws an isometric extruded diamond slab (used in MultiRegionFailover and VectorSearch).</summary>
    public static void DrawIsoSlab(
        DrawingContext dc,
        Point top,
        Point right,
        Point bottom,
        Point left,
        float thickness,
        Color topFill,
        Color leftFill,
        Color rightFill,
        Color edgeStroke,
        float strokeWidth = 1f)
    {
        var (lfPath, rfPath, tfPath) = GetSlabPaths(top, right, bottom, left, thickness);

        var st = GetRoundStroke(strokeWidth);
        dc.FillPath(lfPath, leftFill);
        dc.FillPath(rfPath, rightFill);
        dc.FillPath(tfPath, topFill);
        dc.StrokePath(lfPath, edgeStroke, st);
        dc.StrokePath(rfPath, edgeStroke, st);
        dc.StrokePath(tfPath, edgeStroke, st);
    }

    /// <summary>Draws an isometric 3D server cube centered at top-center <paramref name="topCenter"/>.</summary>
    public static void DrawIsoCube(
        DrawingContext dc,
        Point topCenter,
        float halfW,
        float halfH,
        float height,
        Color topFill,
        Color leftFill,
        Color rightFill,
        Color stroke,
        float strokeWidth = 1f)
    {
        Point top = new(topCenter.X, topCenter.Y - halfH);
        Point right = new(topCenter.X + halfW, topCenter.Y);
        Point bottom = new(topCenter.X, topCenter.Y + halfH);
        Point left = new(topCenter.X - halfW, topCenter.Y);
        DrawIsoSlab(dc, top, right, bottom, left, height, topFill, leftFill, rightFill, stroke, strokeWidth);
    }

    /// <summary>Draws a crisp dashed or solid ellipse using polyline segments (works at any rotation/tilt).</summary>
    public static void DrawEllipseOutline(
        DrawingContext dc,
        Point center,
        float rx,
        float ry,
        Color strokeColor,
        float strokeWidth,
        bool dashed = false,
        float dashLen = 4f,
        float gapLen = 4f,
        float phaseOffset = 0f,
        Color? fillColor = null)
    {
        var path = GetEllipsePath(center, rx, ry);

        if (fillColor is { A: > 0 } fc)
        {
            dc.FillPath(path, fc);
        }

        if (strokeColor.A > 0)
        {
            var st = dashed
                ? GetDashedRoundStroke(strokeWidth, dashLen, gapLen, phaseOffset)
                : GetRoundStroke(strokeWidth);
            dc.StrokePath(path, strokeColor, st);
        }
    }

    /// <summary>Draws an elliptical arc from <paramref name="startRad"/> spanning <paramref name="sweepRad"/>.</summary>
    public static void DrawEllipticalArc(
        DrawingContext dc,
        Point center,
        float rx,
        float ry,
        float startRad,
        float sweepRad,
        Color color,
        float thickness)
    {
        if (MathF.Abs(sweepRad) < 0.01f || color.A == 0) return;
        int steps = Math.Max(8, (int)MathF.Ceiling(MathF.Abs(sweepRad) * 14f));
        var st = GetRoundStroke(thickness);
        if (steps <= 96)
        {
            Span<Point> pts = stackalloc Point[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float a = startRad + sweepRad * (i / (float)steps);
                pts[i] = new Point(center.X + MathF.Cos(a) * rx, center.Y + MathF.Sin(a) * ry);
            }
            dc.DrawPolyline(pts, new Paint(color), st);
            return;
        }
        var pb = new PathBuilder();
        for (int i = 0; i <= steps; i++)
        {
            float a = startRad + sweepRad * (i / (float)steps);
            var pt = new Point(center.X + MathF.Cos(a) * rx, center.Y + MathF.Sin(a) * ry);
            if (i == 0) pb.MoveTo(pt);
            else pb.LineTo(pt);
        }
        dc.StrokePath(pb.ToPath(), color, st);
    }

    /// <summary>Draws an official Arc status pill chip with optional filled/hollow indicator dot.</summary>
    public static Rect DrawStatusPill(
        DrawingContext dc,
        IllustrationRendererPalette pal,
        TextEngine? textEngine,
        Point center,
        string text,
        Color dotColor,
        bool hollowDot,
        Color fillColor,
        Color borderColor,
        Color textColor,
        float fontSize = 11.5f,
        bool mono = false,
        bool showDot = true,
        float opacity = 1f)
    {
        if (opacity <= 0.01f) return default;
        var layout = pal.GetTextSized(textEngine, text, fontSize, FontWeight.Medium, mono: mono, tabular: true);
        float tw = layout?.Width ?? (text.Length * fontSize * 0.56f);
        float th = layout?.Height ?? (fontSize * 1.25f);
        float dotGap = showDot ? 13f : 0f;
        float w = tw + dotGap + 20f;
        float h = MathF.Max(24f, th + 9f);
        var rect = new Rect(center.X - w * 0.5f, center.Y - h * 0.5f, w, h);
        var rr = new RoundRect(rect, h * 0.5f);

        dc.FillRoundRect(rr, ScaleAlpha(fillColor, opacity));
        if (borderColor.A > 0)
        {
            dc.StrokeRoundRect(rr, ScaleAlpha(borderColor, opacity), s_plain1);
        }

        float contentX = rect.X + 10f;
        if (showDot)
        {
            var dotCenter = new Point(contentX + 3.5f, rect.Center.Y);
            if (hollowDot)
            {
                dc.StrokeCircle(dotCenter, 3f, ScaleAlpha(dotColor, opacity), s_plain1_4);
            }
            else
            {
                dc.FillCircle(dotCenter, 3f, ScaleAlpha(dotColor, opacity));
            }
            contentX += dotGap;
        }

        if (layout is not null)
        {
            IllustrationRendererPalette.DrawTextColor(
                dc,
                layout,
                new Point(contentX, rect.Center.Y - layout.Height * 0.5f),
                ScaleAlpha(textColor, opacity));
        }

        return rect;
    }

    /// <summary>Draws a floating crisp hover detail tag centered horizontally at <paramref name="anchor"/>.</summary>
    public static void DrawHoverTag(
        DrawingContext dc,
        IllustrationRendererPalette pal,
        TextEngine? textEngine,
        Point anchor,
        string text,
        float stageWidth,
        bool above = true,
        float opacity = 1f)
    {
        if (string.IsNullOrEmpty(text) || opacity <= 0.02f) return;

        var layout = pal.GetTextSized(textEngine, text, 11.5f, FontWeight.Medium, maxWidth: 320.0);
        float tw = layout?.Width ?? (text.Length * 6.5f);
        float th = layout?.Height ?? 14f;
        float w = tw + 20f;
        float h = th + 10f;
        float x = Math.Clamp(anchor.X - w * 0.5f, 8f, MathF.Max(8f, stageWidth - w - 8f));
        float y = above ? anchor.Y - h - 8f : anchor.Y + 8f;
        if (y < 4f) y = anchor.Y + 8f;

        var rect = new Rect(x, y, w, h);
        var rr = new RoundRect(rect, 8f);
        dc.DrawBoxShadow(rr, pal.RestingShadow);
        dc.FillRoundRect(rr, ScaleAlpha(pal.ColorOf(IllustrationInk.Raised), opacity));
        dc.StrokeRoundRect(rr, ScaleAlpha(pal.ColorOf(IllustrationInk.StrongLine), opacity), s_plain1);
        if (layout is not null)
        {
            IllustrationRendererPalette.DrawTextColor(
                dc,
                layout,
                new Point(rect.X + 10f, rect.Center.Y - layout.Height * 0.5f),
                ScaleAlpha(pal.ColorOf(IllustrationInk.Foreground), opacity));
        }
    }

    /// <summary>Draws the official Arc circular Play/Pause button (34px diameter).</summary>
    public static void DrawPlayPauseButton(
        DrawingContext dc,
        IllustrationRendererPalette pal,
        Rect bounds,
        bool isPlaying,
        bool isHovered)
    {
        var center = bounds.Center;
        float r = MathF.Min(bounds.Width, bounds.Height) * 0.5f;
        Color fill = isHovered ? pal.ColorOf(IllustrationInk.SurfaceMuted) : pal.ColorOf(IllustrationInk.Surface);
        Color stroke = isHovered ? pal.ColorOf(IllustrationInk.StrongLine) : pal.ColorOf(IllustrationInk.Line);
        Color glyph = pal.ColorOf(IllustrationInk.Secondary);

        dc.FillCircle(center, r, fill);
        dc.StrokeCircle(center, r, stroke, s_plain1);

        if (isPlaying)
        {
            // Two crisp pause bars
            float bw = 2.4f;
            float bh = 10.5f;
            dc.FillRoundRect(new RoundRect(new Rect(center.X - 4.2f, center.Y - bh * 0.5f, bw, bh), 1f), glyph);
            dc.FillRoundRect(new RoundRect(new Rect(center.X + 1.8f, center.Y - bh * 0.5f, bw, bh), 1f), glyph);
        }
        else
        {
            // Crisp play triangle
            dc.Save();
            dc.Translate(center.X, center.Y);
            dc.FillPath(s_playTriangle, glyph);
            dc.Restore();
        }
    }

    /// <summary>
    /// Draws an official Arc horizontal step scrubber bar (Play/Pause button + N clickable progress tracks)
    /// and populates hit rectangles into <paramref name="playBtnOut"/> and <paramref name="stepRectsOut"/>.
    /// </summary>
    public static void DrawStepScrubber(
        DrawingContext dc,
        IllustrationRendererPalette pal,
        TextEngine? textEngine,
        Rect barRect,
        ReadOnlySpan<string> labels,
        int activeStep,
        float activeStepProgress,
        bool isPlaying,
        Color accentColor,
        bool labelAboveBar,
        bool hidePlayButton,
        int hoveredIndex,
        bool playBtnHovered,
        out Rect playBtnOut,
        Rect[] stepRectsOut)
    {
        float btnSize = 34f;
        float gap = 14f;
        float tracksStartX = barRect.X;
        if (!hidePlayButton)
        {
            playBtnOut = new Rect(barRect.X, barRect.Center.Y - btnSize * 0.5f, btnSize, btnSize);
            DrawPlayPauseButton(dc, pal, playBtnOut, isPlaying, playBtnHovered);
            tracksStartX = playBtnOut.Right + gap;
        }
        else
        {
            playBtnOut = default;
        }

        int n = labels.Length;
        if (n <= 0) return;

        float segGap = 10f;
        float availW = MathF.Max(60f, barRect.Right - tracksStartX);
        float segW = (availW - segGap * (n - 1)) / n;
        Color trackBg = pal.ColorOf(IllustrationInk.Line);
        Color activeInk = pal.ColorOf(IllustrationInk.Foreground);
        Color mutedInk = pal.ColorOf(IllustrationInk.Muted);

        for (int i = 0; i < n; i++)
        {
            float sx = tracksStartX + i * (segW + segGap);
            var hitRect = new Rect(sx, barRect.Y, segW, barRect.Height);
            if (i < stepRectsOut.Length) stepRectsOut[i] = hitRect;

            float lineY = labelAboveBar ? barRect.Bottom - 6f : barRect.Y + 8f;
            float labelY = labelAboveBar ? barRect.Y + 4f : barRect.Y + 18f;

            // Background track
            dc.FillRoundRect(new RoundRect(new Rect(sx, lineY, segW, 2.5f), 1.25f), trackBg);

            // Progress fill
            float fillFrac = i < activeStep ? 1f : i == activeStep ? Clamp01(activeStepProgress) : 0f;
            if (fillFrac > 0.005f)
            {
                dc.FillRoundRect(new RoundRect(new Rect(sx, lineY, segW * fillFrac, 2.5f), 1.25f), accentColor);
            }

            bool isActive = i == activeStep;
            bool isHov = i == hoveredIndex;
            var lbl = pal.GetTextSized(
                textEngine,
                labels[i],
                12f,
                isActive ? FontWeight.SemiBold : FontWeight.Normal,
                maxWidth: segW);
            if (lbl is not null)
            {
                Color ink = isActive || isHov ? activeInk : mutedInk;
                IllustrationRendererPalette.DrawTextColor(dc, lbl, new Point(sx, labelY), ink);
            }
        }
    }
}
