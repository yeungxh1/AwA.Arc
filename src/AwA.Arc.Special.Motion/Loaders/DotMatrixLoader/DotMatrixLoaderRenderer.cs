using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Pure <see cref="DrawingContext"/> vector renderer for <see cref="DotMatrixLoader"/> (ported 1:1 from
/// <c>TKCode.Arc.Special/Loaders/DotMatrixLoader/DotMatrixLoader.Render.cs</c>): scales the 70×70 reference
/// viewBox to the surface side length, applies the horizontal error shake offset, paints optional inactive track
/// dots, soft phosphor glow halos, and crisp LED dots with zero per-frame allocations.
/// </summary>
internal static class DotMatrixLoaderRenderer
{
    public static void Draw(
        DrawingContext dc,
        Rect bounds,
        DotMatrixLoaderEngine engine,
        Color inkColor,
        Color? inactiveColor,
        double minDotRadiusRatio,
        double pulseOpacity,
        DotMatrixDotShape dotShape)
    {
        if (bounds.Width <= 0f || bounds.Height <= 0f)
        {
            return;
        }

        float side = MathF.Min(bounds.Width, bounds.Height);
        if (side <= 0f)
        {
            return;
        }

        int n = engine.GridSize;
        double cellStep = engine.CellStep;
        double unit = side / DotMatrixPatterns.ViewBox;
        float shakePx = (float)(engine.ShakeOffset * unit);
        float originX = bounds.X + (bounds.Width - side) * 0.5f + shakePx;
        float originY = bounds.Y + (bounds.Height - side) * 0.5f;

        float cellStepPx = (float)(cellStep * unit);
        float baseTrackRadiusPx = (float)(cellStep * Math.Clamp(minDotRadiusRatio, 0.02, 0.45) * unit);
        float maxHaloRadiusPx = (float)(cellStep * 0.49 * unit);

        double clampedPulse = Math.Clamp(pulseOpacity, 0.0, 1.0);
        if (clampedPulse <= 0.002)
        {
            return;
        }

        ReadOnlySpan<double> radii = engine.Radii;
        ReadOnlySpan<double> opacities = engine.Opacities;
        ReadOnlySpan<double> glows = engine.Glows;
        ReadOnlySpan<double> resultMix = engine.ResultMix;

        bool hasInactive = inactiveColor.HasValue && baseTrackRadiusPx > 0.05f;
        Color inactiveBase = inactiveColor ?? default;
        bool staticTrackFull = hasInactive && !engine.HasAnyResultMix;

        if (dotShape == DotMatrixDotShape.Circle)
        {
            int maxCircles = n * n * (hasInactive ? 3 : 2);
            Span<CircleInstance> circles = maxCircles <= 256
                ? stackalloc CircleInstance[maxCircles]
                : new CircleInstance[maxCircles];
            int count = 0;

            for (int r = 0; r < n; r++)
            {
                float cy = originY + (r + 0.5f) * cellStepPx;
                int rowOffset = r * n;
                for (int c = 0; c < n; c++)
                {
                    int i = rowOffset + c;
                    float cx = originX + (c + 0.5f) * cellStepPx;

                    if (hasInactive)
                    {
                        double trackWeight = staticTrackFull ? 1.0 : 1.0 - Math.Clamp(resultMix[i], 0.0, 1.0);
                        if (trackWeight > 0.01)
                        {
                            Color trackCol = ArcColor.WithOpacity(inactiveBase, trackWeight * clampedPulse);
                            circles[count++] = new CircleInstance(new Point(cx, cy), baseTrackRadiusPx, trackCol);
                        }
                    }

                    double radiusUnits = radii[i];
                    double opacity = opacities[i];
                    if (radiusUnits <= 0.01 || opacity <= 0.002)
                    {
                        continue;
                    }

                    float radiusPx = (float)(radiusUnits * unit);
                    if (radiusPx <= 0.05f)
                    {
                        continue;
                    }

                    double glow = glows[i];
                    if (glow > 0.04)
                    {
                        double haloOpacity = glow * opacity * 0.16 * clampedPulse;
                        if (haloOpacity > 0.004)
                        {
                            float haloRadiusPx = MathF.Min(radiusPx * 1.48f, maxHaloRadiusPx);
                            Color haloCol = ArcColor.WithOpacity(inkColor, haloOpacity);
                            circles[count++] = new CircleInstance(new Point(cx, cy), haloRadiusPx, haloCol);
                        }
                    }

                    Color dotCol = ArcColor.WithOpacity(inkColor, opacity * clampedPulse);
                    circles[count++] = new CircleInstance(new Point(cx, cy), radiusPx, dotCol);
                }
            }

            if (count > 0)
            {
                dc.FillCircles(circles[..count]);
            }
            return;
        }

        for (int r = 0; r < n; r++)
        {
            float cy = originY + (r + 0.5f) * cellStepPx;
            int rowOffset = r * n;
            for (int c = 0; c < n; c++)
            {
                int i = rowOffset + c;
                float cx = originX + (c + 0.5f) * cellStepPx;

                if (hasInactive)
                {
                    double trackWeight = staticTrackFull ? 1.0 : 1.0 - Math.Clamp(resultMix[i], 0.0, 1.0);
                    if (trackWeight > 0.01)
                    {
                        Color trackCol = ArcColor.WithOpacity(inactiveBase, trackWeight * clampedPulse);
                        DrawDot(dc, cx, cy, baseTrackRadiusPx, trackCol, dotShape);
                    }
                }

                double radiusUnits = radii[i];
                double opacity = opacities[i];
                if (radiusUnits <= 0.01 || opacity <= 0.002)
                {
                    continue;
                }

                float radiusPx = (float)(radiusUnits * unit);
                if (radiusPx <= 0.05f)
                {
                    continue;
                }

                double glow = glows[i];
                if (glow > 0.04)
                {
                    double haloOpacity = glow * opacity * 0.16 * clampedPulse;
                    if (haloOpacity > 0.004)
                    {
                        float haloRadiusPx = MathF.Min(radiusPx * 1.48f, maxHaloRadiusPx);
                        Color haloCol = ArcColor.WithOpacity(inkColor, haloOpacity);
                        DrawDot(dc, cx, cy, haloRadiusPx, haloCol, dotShape);
                    }
                }

                Color dotCol = ArcColor.WithOpacity(inkColor, opacity * clampedPulse);
                DrawDot(dc, cx, cy, radiusPx, dotCol, dotShape);
            }
        }
    }

    private static void DrawDot(DrawingContext dc, float cx, float cy, float radius, Color color, DotMatrixDotShape shape)
    {
        switch (shape)
        {
            case DotMatrixDotShape.Square:
                dc.FillRect(new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f), color);
                break;
            case DotMatrixDotShape.RoundedSquare:
                dc.FillRoundRect(
                    new RoundRect(new Rect(cx - radius, cy - radius, radius * 2f, radius * 2f), radius * 0.45f),
                    color);
                break;
            default:
                dc.FillCircle(new Point(cx, cy), radius, color);
                break;
        }
    }
}
