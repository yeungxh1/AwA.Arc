using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.EclipseToggle;

/// <summary>
/// The GPU allocates and uploads a rectangular coverage mask per filled path.
/// A single colour of vortex trails can cover opposite corners of a large
/// stage with almost nothing in between. Keep nearby streaks in one fill,
/// without splitting contours that can contribute to the same pixel.
/// </summary>
internal sealed class EclipseParticlePaths
{
    // Bound pairwise overlap checks on dense bursts. Small masks already
    // cost less to upload in one piece than to record as separate paths.
    private const int MaxContours = 512;
    private const int MinArea = 6000;

    private struct Contour
    {
        public float Left, Top, Right, Bottom;
        public int Start, End, Group;
        public PathBuilder? Builder;
    }

    private Contour[] _contours = [];
    private readonly List<PathBuilder> _pool = [];
    private int _used;

    // A display list borrows each builder's path until the next frame.
    public void BeginFrame() => _used = 0;

    public void Fill(DrawingContext dc, VectorPath path, Color color, int circles = 0)
    {
        var bounds = path.Bounds;
        var transform = dc.CurrentTransform;
        // A polygon has one point per verb except Close. AddCircle uses
        // four cubic segments instead, so the starfield supplies its count.
        int count = circles > 0 ? circles : path.Verbs.Length - path.Points.Length;
        if (count < 2 || count > MaxContours || bounds.Width * bounds.Height < MinArea ||
            transform.M12 != 0 || transform.M21 != 0 ||
            MathF.Abs(transform.M11) < 0.75f || MathF.Abs(transform.M22) < 0.75f)
        {
            // The starfield reuses its input buffers in a second pass.
            if (circles > 0) path = Rent().AddPath(path).ToPathShared();
            dc.FillPath(path, color);
            return;
        }

        float gap = circles > 0 ? 24 : 6;

        if (_contours.Length < count) _contours = new Contour[Math.Max(32, count * 2)];
        var points = path.Points;
        var verbs = path.Verbs;
        int point = 0, verb = 0, groups = count;
        for (int i = 0; i < count; i++)
        {
            // Each stroke is a closed polygon. Dust dots use cubic arcs.
            ref var part = ref _contours[i];
            part.Start = point;
            part.Group = i;
            part.Builder = null;
            var first = points[point++];
            part.Left = part.Right = first.X;
            part.Top = part.Bottom = first.Y;
            verb++;
            while (verbs[verb] != PathVerb.Close)
                point += verbs[verb++] == PathVerb.Cubic ? 3 : 1;
            verb++;
            for (int j = part.Start + 1; j < point; j++)
            {
                var p = points[j];
                part.Left = MathF.Min(part.Left, p.X);
                part.Top = MathF.Min(part.Top, p.Y);
                part.Right = MathF.Max(part.Right, p.X);
                part.Bottom = MathF.Max(part.Bottom, p.Y);
            }
            part.End = point;

            // Union transitive overlaps, including a margin for subpixel AA.
            // Also group neighbouring streaks to limit the draw command count.
            for (int j = 0; j < i; j++)
            {
                ref var other = ref _contours[j];
                if (part.Left > other.Right + gap || other.Left > part.Right + gap ||
                    part.Top > other.Bottom + gap || other.Top > part.Bottom + gap)
                    continue;
                int root = Root(j);
                if (root != i)
                {
                    _contours[root].Group = i;
                    groups--;
                }
            }
        }

        if (groups == 1 && circles == 0)
        {
            dc.FillPath(path, color);
            return;
        }

        int start = _used;
        for (int i = 0; i < count; i++)
        {
            int root = Root(i);
            ref var part = ref _contours[i];
            var builder = _contours[root].Builder ??= Rent();
            builder.MoveTo(points[part.Start]);
            if (circles > 0)
            {
                for (int j = part.Start + 1; j < part.End; j += 3)
                    builder.CubicTo(points[j], points[j + 1], points[j + 2]);
            }
            else
            {
                for (int j = part.Start + 1; j < part.End; j++) builder.LineTo(points[j]);
            }
            builder.Close();
        }
        for (int i = start; i < _used; i++) dc.FillPath(_pool[i].ToPathShared(), color);
    }

    private int Root(int i)
    {
        while (_contours[i].Group != i)
        {
            int parent = _contours[i].Group;
            _contours[i].Group = _contours[parent].Group;
            i = _contours[i].Group;
        }
        return i;
    }

    private PathBuilder Rent()
    {
        if (_used == _pool.Count) _pool.Add(new PathBuilder());
        return _pool[_used++].Clear();
    }
}
