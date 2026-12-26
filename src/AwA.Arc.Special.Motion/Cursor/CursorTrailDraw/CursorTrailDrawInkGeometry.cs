using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>Double-precision 2D point in board units (1000 units wide) for exact geometry &amp; shape recognition.</summary>
internal readonly record struct BoardPoint(double X, double Y)
{
    public static BoardPoint From(Point p) => new(p.X, p.Y);
    public Point ToPoint() => new((float)X, (float)Y);
    public static BoardPoint operator +(BoardPoint a, BoardVector v) => new(a.X + v.X, a.Y + v.Y);
    public static BoardPoint operator -(BoardPoint a, BoardVector v) => new(a.X - v.X, a.Y - v.Y);
    public static BoardVector operator -(BoardPoint a, BoardPoint b) => new(a.X - b.X, a.Y - b.Y);
}

/// <summary>Double-precision 2D vector in board units.</summary>
internal readonly record struct BoardVector(double X, double Y)
{
    public static BoardVector operator +(BoardVector a, BoardVector b) => new(a.X + b.X, a.Y + b.Y);
    public static BoardVector operator *(BoardVector v, double s) => new(v.X * s, v.Y * s);
    public static BoardVector operator /(BoardVector v, double s) => new(v.X / s, v.Y / s);
}

/// <summary>
/// Variable-width ink for <see cref="CursorTrailDraw"/> (1:1 port of <c>TKCode.Arc.CursorTrailDrawInkGeometry</c>):
/// the outline polygon of a stroke through centerline points with a width per point, a short linear taper at the start,
/// an optional taper at the end, round caps and round sweeps at sharp turns, filled as one closed figure.
/// Also builds clean shapes' centerlines and resamples polylines and widths.
/// </summary>
internal static class CursorTrailDrawInkGeometry
{
    /// <summary>Where the start taper begins, as a share of the full width.</summary>
    public const double StartTaperFloor = 0.35;

    /// <summary>Where the end taper ends, as a share of the full width.</summary>
    public const double EndTaperFloor = 0.45;

    private const int CapSteps = 10;
    private const int TurnSteps = 10;

    [ThreadStatic] private static List<BoardPoint>? t_left;
    [ThreadStatic] private static List<BoardPoint>? t_right;

    /// <summary>
    /// Builds the outline polygon of a variable-width stroke into <paramref name="outline"/> (cleared first).
    /// </summary>
    public static void Build(
        IReadOnlyList<BoardPoint> points,
        IReadOnlyList<double> widths,
        int count,
        double startTaper,
        double endTaper,
        List<BoardPoint> outline)
    {
        outline.Clear();
        if (count <= 0)
        {
            return;
        }
        double total = count > 1 ? TotalLength(points, count) : 0.0;
        if (count == 1 || total < 0.01)
        {
            AddDot(points[0], Math.Max(0.2, widths[0] * 0.5 * 0.5), outline);
            return;
        }

        var left = t_left ??= new List<BoardPoint>(512);
        var right = t_right ??= new List<BoardPoint>(512);
        left.Clear();
        right.Clear();

        double along = 0.0;
        BoardVector previousDirection = Direction(points[0], points[1]);
        for (int i = 0; i < count; i++)
        {
            if (i > 0)
            {
                along += Distance(points[i - 1], points[i]);
            }
            BoardVector into = i == 0 ? Direction(points[0], points[1]) : Direction(points[i - 1], points[i]);
            BoardVector outOf = i == count - 1 ? into : Direction(points[i], points[i + 1]);
            if (into == default)
            {
                into = previousDirection;
            }
            if (outOf == default)
            {
                outOf = into;
            }

            double factor = 1.0;
            if (startTaper > 0.0)
            {
                factor = Math.Min(factor, StartTaperFloor + (1.0 - StartTaperFloor) * Math.Min(1.0, along / startTaper));
            }
            if (endTaper > 0.0)
            {
                factor = Math.Min(factor, EndTaperFloor + (1.0 - EndTaperFloor) * Math.Min(1.0, (total - along) / endTaper));
            }

            double radius = Math.Max(0.05, widths[i] * 0.5 * factor);
            BoardPoint p = points[i];
            if (i > 0 && i < count - 1 && Dot(into, outOf) < -0.1)
            {
                // Sharp turn: sweep round the point on both sides so the ink does not pinch or fold.
                double startAngle = Math.Atan2(into.Y, into.X);
                double endAngle = Math.Atan2(outOf.Y, outOf.X);
                double sweep = NormalizeAngle(endAngle - startAngle);
                for (int k = 0; k <= TurnSteps; k++)
                {
                    double a = startAngle + sweep * k / TurnSteps;
                    var n = new BoardVector(-Math.Sin(a), Math.Cos(a));
                    left.Add(p + n * radius);
                    right.Add(p - n * radius);
                }
            }
            else
            {
                BoardVector tangent = Normalize(into + outOf);
                if (tangent == default)
                {
                    tangent = outOf;
                }
                var normal = new BoardVector(-tangent.Y, tangent.X);
                left.Add(p + normal * radius);
                right.Add(p - normal * radius);
            }
            previousDirection = outOf;
        }

        outline.AddRange(left);
        // End cap: half a circle from the left edge round the tip to the right edge.
        AddCap(points[count - 1], left[^1], Direction(points[count - 2], points[count - 1]), outline);
        for (int i = right.Count - 1; i >= 0; i--)
        {
            outline.Add(right[i]);
        }
        AddCap(points[0], right[0], Direction(points[1], points[0]), outline);
    }

    /// <summary>Fills a closed polygon outline into a <see cref="VectorPath"/> (null when fewer than 3 points).</summary>
    public static VectorPath? ToPath(List<BoardPoint> outline, PathBuilder? builder = null)
    {
        if (outline.Count < 3)
        {
            return null;
        }
        var pb = builder is not null ? builder.Clear() : new PathBuilder();
        pb.FillRule = FillRule.NonZero;
        pb.MoveTo((float)outline[0].X, (float)outline[0].Y);
        for (int i = 1; i < outline.Count; i++)
        {
            pb.LineTo((float)outline[i].X, (float)outline[i].Y);
        }
        pb.Close();
        return pb.ToPath();
    }

    /// <summary>Builds a stroked centerline (lines, polygons, ovals) as a <see cref="VectorPath"/>.</summary>
    public static VectorPath CenterlinePath(IReadOnlyList<BoardPoint> points, bool closed)
    {
        var pb = new PathBuilder();
        if (points.Count > 0)
        {
            pb.MoveTo((float)points[0].X, (float)points[0].Y);
            for (int i = 1; i < points.Count; i++)
            {
                pb.LineTo((float)points[i].X, (float)points[i].Y);
            }
            if (closed)
            {
                pb.Close();
            }
        }
        return pb.ToPath();
    }

    public static double TotalLength(IReadOnlyList<BoardPoint> points, int count)
    {
        double length = 0.0;
        for (int i = 1; i < count; i++)
        {
            length += Distance(points[i - 1], points[i]);
        }
        return length;
    }

    /// <summary>Resamples a polyline to <paramref name="n"/> points evenly spaced along its length.</summary>
    public static BoardPoint[] Resample(IReadOnlyList<BoardPoint> points, int n)
    {
        var result = new BoardPoint[n];
        if (points.Count == 0)
        {
            return result;
        }
        double total = TotalLength(points, points.Count);
        if (points.Count == 1 || total <= 0.0)
        {
            Array.Fill(result, points[0]);
            return result;
        }
        double step = total / (n - 1);
        int segment = 1;
        double walked = 0.0;
        result[0] = points[0];
        for (int k = 1; k < n - 1; k++)
        {
            double target = step * k;
            while (segment < points.Count - 1 && walked + Distance(points[segment - 1], points[segment]) < target)
            {
                walked += Distance(points[segment - 1], points[segment]);
                segment++;
            }
            BoardPoint a = points[segment - 1];
            BoardPoint b = points[segment];
            double length = Distance(a, b);
            double t = length <= 0.0 ? 0.0 : Math.Clamp((target - walked) / length, 0.0, 1.0);
            result[k] = new BoardPoint(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
        }
        result[n - 1] = points[^1];
        return result;
    }

    /// <summary>Resamples a polyline's widths the same way as <see cref="Resample"/> resamples its points.</summary>
    public static double[] ResampleWidths(IReadOnlyList<BoardPoint> points, IReadOnlyList<double> widths, int n)
    {
        var result = new double[n];
        if (points.Count == 0)
        {
            return result;
        }
        double total = TotalLength(points, points.Count);
        if (points.Count == 1 || total <= 0.0)
        {
            Array.Fill(result, widths[0]);
            return result;
        }
        double step = total / (n - 1);
        int segment = 1;
        double walked = 0.0;
        result[0] = widths[0];
        for (int k = 1; k < n - 1; k++)
        {
            double target = step * k;
            while (segment < points.Count - 1 && walked + Distance(points[segment - 1], points[segment]) < target)
            {
                walked += Distance(points[segment - 1], points[segment]);
                segment++;
            }
            double length = Distance(points[segment - 1], points[segment]);
            double t = length <= 0.0 ? 0.0 : Math.Clamp((target - walked) / length, 0.0, 1.0);
            result[k] = widths[segment - 1] + (widths[segment] - widths[segment - 1]) * t;
        }
        result[n - 1] = widths[^1];
        return result;
    }

    private static void AddCap(BoardPoint center, BoardPoint from, BoardVector away, List<BoardPoint> outline)
    {
        double radius = Distance(center, from);
        double begin = Math.Atan2(from.Y - center.Y, from.X - center.X);
        double mid = begin + Math.PI / 2.0;
        int sign = Dot(new BoardVector(Math.Cos(mid), Math.Sin(mid)), away) >= 0.0 ? 1 : -1;
        for (int k = 1; k < CapSteps; k++)
        {
            double a = begin + sign * Math.PI * k / CapSteps;
            outline.Add(new BoardPoint(center.X + Math.Cos(a) * radius, center.Y + Math.Sin(a) * radius));
        }
    }

    private static void AddDot(BoardPoint center, double radius, List<BoardPoint> outline)
    {
        for (int k = 0; k < 16; k++)
        {
            double a = k / 16.0 * Math.PI * 2.0;
            outline.Add(new BoardPoint(center.X + Math.Cos(a) * radius, center.Y + Math.Sin(a) * radius));
        }
    }

    private static double NormalizeAngle(double angle)
    {
        while (angle > Math.PI)
        {
            angle -= Math.PI * 2.0;
        }
        while (angle < -Math.PI)
        {
            angle += Math.PI * 2.0;
        }
        return angle;
    }

    public static double Distance(BoardPoint a, BoardPoint b)
    {
        double dx = a.X - b.X;
        double dy = a.Y - b.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private static BoardVector Direction(BoardPoint from, BoardPoint to) => Normalize(to - from);

    private static BoardVector Normalize(BoardVector v)
    {
        double length = Math.Sqrt(v.X * v.X + v.Y * v.Y);
        return length < 1e-9 ? default : v / length;
    }

    private static double Dot(BoardVector a, BoardVector b) => a.X * b.X + a.Y * b.Y;
}
