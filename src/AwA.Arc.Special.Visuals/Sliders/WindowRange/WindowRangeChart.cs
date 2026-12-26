using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Series geometry for <see cref="WindowRange"/>: monotone-x cubic Hermite spline (Fritsch–Carlson)
/// through evenly spaced points plus the closed area polygon underneath.
/// Mirrors <c>TKCode.Arc.Special/Sliders/WindowRange/WindowRangeChart.cs</c> 1:1.
/// </summary>
public static class WindowRangeChart
{
    /// <summary>The largest value sits this share of the chart height below its top.</summary>
    public const double Headroom = 0.11;

    /// <summary>The value at the top of the chart for <paramref name="values"/> (axis starts at 0).</summary>
    public static double TopOf(ReadOnlySpan<double> values)
    {
        double max = 0.0;
        for (int i = 0; i < values.Length; i++)
        {
            double value = values[i];
            if (double.IsFinite(value) && value > max)
            {
                max = value;
            }
        }
        return max > 0.0 ? max / (1.0 - Headroom) : 1.0;
    }

    /// <summary>The vertical coordinate of <paramref name="value"/> in a chart from <paramref name="top"/> to <paramref name="bottom"/>.</summary>
    public static double YOf(double value, double scaleTop, double top, double bottom)
    {
        double denom = scaleTop > 0.0 && double.IsFinite(scaleTop) ? scaleTop : 1.0;
        double share = double.IsFinite(value) ? Math.Clamp(value / denom, 0.0, 1.0) : 0.0;
        return bottom - share * (bottom - top);
    }

    /// <summary>
    /// Builds the monotone-x cubic line and area paths for <paramref name="values"/> spread from
    /// <paramref name="left"/> to <paramref name="right"/>.
    /// </summary>
    internal static (VectorPath Line, VectorPath Area) BuildPaths(
        ReadOnlySpan<double> values,
        double scaleTop,
        double left,
        double right,
        double top,
        double bottom,
        PathBuilder? lineBuilder = null,
        PathBuilder? areaBuilder = null)
    {
        int n = values.Length;
        lineBuilder = lineBuilder is not null ? lineBuilder.Clear() : new PathBuilder();
        areaBuilder = areaBuilder is not null ? areaBuilder.Clear() : new PathBuilder();
        if (n == 0)
        {
            return (lineBuilder.ToPath(), areaBuilder.ToPath());
        }

        Span<double> ys = n <= 1024 ? stackalloc double[n] : new double[n];
        Span<double> tangents = n <= 1024 ? stackalloc double[n] : new double[n];
        for (int i = 0; i < n; i++)
        {
            ys[i] = YOf(values[i], scaleTop, top, bottom);
        }

        double h = n > 1 ? (right - left) / (n - 1) : 0.0;
        Tangents(ys, h, tangents);

        Trace(lineBuilder, ys, tangents, left, h, close: false, bottom);
        Trace(areaBuilder, ys, tangents, left, h, close: true, bottom);
        return (lineBuilder.ToPath(), areaBuilder.ToPath());
    }

    private static void Trace(
        PathBuilder pb,
        ReadOnlySpan<double> ys,
        ReadOnlySpan<double> tangents,
        double left,
        double h,
        bool close,
        double bottom)
    {
        int n = ys.Length;
        pb.MoveTo((float)left, (float)ys[0]);
        if (n == 1)
        {
            pb.LineTo((float)left, (float)ys[0]);
        }

        double d = h / 3.0;
        for (int i = 0; i < n - 1; i++)
        {
            double x0 = left + i * h;
            double x1 = x0 + h;
            pb.CubicTo(
                new Point((float)(x0 + d), (float)(ys[i] + d * tangents[i])),
                new Point((float)(x1 - d), (float)(ys[i + 1] - d * tangents[i + 1])),
                new Point((float)x1, (float)ys[i + 1]));
        }

        if (close)
        {
            pb.LineTo((float)(left + (n - 1) * h), (float)bottom);
            pb.LineTo((float)left, (float)bottom);
            pb.Close();
        }
    }

    /// <summary>Monotone tangents (Fritsch–Carlson) for evenly spaced points.</summary>
    public static void Tangents(ReadOnlySpan<double> ys, double h, Span<double> tangents)
    {
        int n = ys.Length;
        if (n < 2 || h <= 0.0)
        {
            tangents.Clear();
            return;
        }

        for (int i = 1; i < n - 1; i++)
        {
            double s0 = (ys[i] - ys[i - 1]) / h;
            double s1 = (ys[i + 1] - ys[i]) / h;
            double p = (s0 + s1) * 0.5;
            tangents[i] = (Math.Sign(s0) + Math.Sign(s1)) * Math.Min(Math.Min(Math.Abs(s0), Math.Abs(s1)), 0.5 * Math.Abs(p));
        }

        if (n == 2)
        {
            double s = (ys[1] - ys[0]) / h;
            tangents[0] = s;
            tangents[1] = s;
            return;
        }

        tangents[0] = (3.0 * (ys[1] - ys[0]) / h - tangents[1]) * 0.5;
        tangents[n - 1] = (3.0 * (ys[n - 1] - ys[n - 2]) / h - tangents[n - 2]) * 0.5;
    }

    /// <summary>
    /// Evaluates Arc's standard cubic-bezier easing <c>(0.22, 1, 0.36, 1)</c> used by the live pulse ring.
    /// </summary>
    public static double EaseStandard(double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        // Solve Bx(t) = x via Newton-Raphson with bisection fallback
        const double x1 = 0.22, y1 = 1.0, x2 = 0.36, y2 = 1.0;
        double t = x;
        double lo = 0.0, hi = 1.0;
        for (int i = 0; i < 8; i++)
        {
            double u = 1.0 - t;
            double bx = 3.0 * u * u * t * x1 + 3.0 * u * t * t * x2 + t * t * t;
            double err = bx - x;
            if (Math.Abs(err) < 1e-6) break;
            if (err < 0.0) lo = t;
            else hi = t;

            double dbx = 3.0 * u * u * x1 + 6.0 * u * t * (x2 - x1) + 3.0 * t * t * (1.0 - x2);
            if (Math.Abs(dbx) > 1e-6)
            {
                double next = t - err / dbx;
                t = next > lo && next < hi ? next : (lo + hi) * 0.5;
            }
            else
            {
                t = (lo + hi) * 0.5;
            }
        }

        double mt = 1.0 - t;
        return 3.0 * mt * mt * t * y1 + 3.0 * mt * t * t * y2 + t * t * t;
    }
}
