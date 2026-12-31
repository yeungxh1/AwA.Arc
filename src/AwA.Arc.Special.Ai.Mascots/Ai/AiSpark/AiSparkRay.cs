using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// One tapered ray of <see cref="AiSpark"/>, pointing up (<c>-Y</c>) from the origin: a rounded tip at <c>-length</c>,
/// convex quadratic sides that meet a round semicircular base of radius <c>halfWidth</c> centered at <c>-start</c>.
/// <para>
/// Reuses a single internal <see cref="PathBuilder"/> buffer and only rebuilds when any dimension moves by at least
/// <c>0.01</c> units, so resting rays allocate zero bytes and moving rays allocate zero arrays.
/// </para>
/// </summary>
public sealed class AiSparkRay
{
    private const float CircleKappa = 0.5522847498f;

    private readonly PathBuilder _builder = new() { FillRule = FillRule.EvenOdd };
    private double _start = double.NaN;
    private double _length = double.NaN;
    private double _halfWidth = double.NaN;
    private VectorPath? _sharedPath;
    private bool _dirty = true;

    /// <summary>Last applied base distance from origin.</summary>
    public double Start => double.IsNaN(_start) ? 0.0 : _start;

    /// <summary>Last applied tip distance from origin.</summary>
    public double Length => double.IsNaN(_length) ? 0.0 : _length;

    /// <summary>Last applied base radius / half-width.</summary>
    public double HalfWidth => double.IsNaN(_halfWidth) ? 0.0 : _halfWidth;

    /// <summary>
    /// Updates the ray dimensions. Changes smaller than <c>0.01</c> units are skipped so resting rays perform no work.
    /// Returns <see langword="true"/> if geometry was marked dirty.
    /// </summary>
    public bool Update(double start, double length, double halfWidth)
    {
        if (Math.Abs(start - _start) < 0.01 &&
            Math.Abs(length - _length) < 0.01 &&
            Math.Abs(halfWidth - _halfWidth) < 0.01)
        {
            return false;
        }
        _start = start;
        _length = Math.Max(length, start + halfWidth * 0.5);
        _halfWidth = halfWidth;
        _dirty = true;
        return true;
    }

    /// <summary>
    /// Returns the ray's <see cref="VectorPath"/> backed by this ray's reusable buffer for immediate display-list
    /// recording in <see cref="AiSparkMark.Paint"/>. Zero array allocations.
    /// </summary>
    public VectorPath GetPath()
    {
        if (!_dirty && _sharedPath is not null)
        {
            return _sharedPath;
        }
        RebuildBuffer();
        _sharedPath = _builder.ToPathShared();
        _dirty = false;
        return _sharedPath;
    }

    /// <summary>Returns an independent immutable copy of the current ray path suitable for retention across frames.</summary>
    public VectorPath BuildSnapshotPath()
    {
        if (_dirty || _sharedPath is null)
        {
            RebuildBuffer();
            _sharedPath = _builder.ToPathShared();
            _dirty = false;
        }
        return _builder.ToPath();
    }

    private void RebuildBuffer()
    {
        float start = double.IsNaN(_start) ? 0f : (float)_start;
        float length = double.IsNaN(_length) ? 0f : (float)_length;
        float hw = double.IsNaN(_halfWidth) ? 0f : (float)_halfWidth;

        _builder.Clear();
        _builder.FillRule = FillRule.EvenOdd;
        if (hw <= 0.0001f && length <= 0.0001f)
        {
            return;
        }

        float tip = MathF.Min(hw * 0.36f, 1.65f);
        float baseY = -start;
        float k = hw * CircleKappa;

        // Join a small rounded tip to a wide semicircular base with straight sides.
        _builder.MoveTo(-tip, -length + tip);
        _builder.CubicTo(new Point(-tip, -length - tip / 3), new Point(tip, -length - tip / 3),
            new Point(tip, -length + tip));
        _builder.LineTo(hw, baseY);
        _builder.CubicTo(
            new Point(hw, baseY + k),
            new Point(k, baseY + hw),
            new Point(0f, baseY + hw));
        _builder.CubicTo(
            new Point(-k, baseY + hw),
            new Point(-hw, baseY + k),
            new Point(-hw, baseY));
        _builder.LineTo(-tip, -length + tip);
        _builder.Close();
    }
}
