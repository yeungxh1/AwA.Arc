using System;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// The zero-allocation self-drawn canvas renderer of an <see cref="ImageReveal"/>: calm surface tone and off-canvas
/// diagonal queued shimmer, pre-baked soft preview chain (6→48px crossfaded by progress with slow drift), fine 24fps
/// monochrome film grain below the band, sharp image above the band and feathered opacity-masked band (<see cref="BlendMode.DstIn"/>
/// over cached unit gradients), swap crossfade snapshot, and completion sheen.
/// </summary>
internal sealed class ImageRevealCanvas
{
    private static readonly Paint s_nearMaskPaint = new(
        new LinearGradientBrush(
            new Point(0f, 0f),
            new Point(0f, 1f),
            [
                new GradientStop(0f, Color.Black),
                new GradientStop(1f, Color.Transparent),
            ]),
        BlendMode.DstIn);

    private static readonly Paint s_sharpMaskPaint = new(
        new LinearGradientBrush(
            new Point(0f, 0f),
            new Point(0f, 1f),
            [
                new GradientStop(0f, Color.Black),
                new GradientStop(0.6f, Color.Transparent),
                new GradientStop(1f, Color.Transparent),
            ]),
        BlendMode.DstIn);

    private static readonly Paint s_sheenPaint = new(
        new LinearGradientBrush(
            new Point(0f, 0.42f),
            new Point(1f, 0.58f),
            [
                new GradientStop(0f, new Color(1f, 1f, 1f, 0f)),
                new GradientStop(0.5f, new Color(1f, 1f, 1f, 84f / 255f)),
                new GradientStop(1f, new Color(1f, 1f, 1f, 0f)),
            ]));

    private Color _cachedShimmerColor;
    private bool _hasShimmerPaint;
    private Paint _shimmerPaint;

    /// <summary>Total frames painted (exposed for fidelity &amp; performance tests).</summary>
    public int Frames { get; private set; }

    /// <summary>The band's height as a share of the canvas's height (0.24 default).</summary>
    public float BandRatio { get; set; } = ImageRevealToken.DefaultBandRatio;

    /// <summary>The grain's strength multiplier (1.0 default).</summary>
    public float GrainOpacity { get; set; } = ImageRevealToken.DefaultGrainOpacity;

    /// <summary>Seeds the film grain's 24fps offsets and the soft preview's slow breathing drift.</summary>
    public int Seed { get; set; } = 1;

    /// <summary>Paints all canvas layers into <paramref name="bounds"/> with zero per-frame bitmap or brush allocations.</summary>
    public void Paint(
        DrawingContext dc,
        Rect bounds,
        float scale,
        in ImageRevealToken tok,
        ImageRevealEngine pose,
        ImageRevealChain? chain,
        Bitmap? previousImage,
        Rect previousCrop,
        double snapshotOpacity,
        ArcMotionLevel level,
        int steps = 30)
    {
        if (bounds.Width <= 0f || bounds.Height <= 0f)
        {
            return;
        }

        Frames++;
        bool full = level == ArcMotionLevel.Full;
        float clampedScale = Math.Clamp(scale > 0f && float.IsFinite(scale) ? scale : 1f, 1f, 2f);

        dc.Save();
        var clipRR = new RoundRect(bounds, tok.CornerRadius);
        dc.ClipRoundRect(in clipRR);

        // 1. Calm surface tone
        dc.FillRect(bounds, tok.SurfaceTone);

        if (pose.Status == ImageRevealStatus.Error && chain is not null)
        {
            var preview = chain.ErrorPreview;
            dc.DrawImage(preview, new Rect(0f, 0f, preview.Width, preview.Height), bounds, ImageSampling.Linear, 0.25f);
            dc.Restore();
            return;
        }

        if (pose.Sampling && chain is not null)
        {
            ImageRevealSampler.Draw(dc, bounds, chain, pose, Seed, steps, full);
        }
        else
        {
            // 2. Queued shimmer (Full motion only, fades out as preview rises)
            DrawShimmer(dc, bounds, tok.ShimmerLight, pose, full);

            float bandHeight = MathF.Max(1f, BandRatio * bounds.Height);
            float bandTop = MathF.Round((float)(pose.Reveal * (bounds.Height + bandHeight) - bandHeight) * clampedScale) / clampedScale;
            bool resolved = pose.Reveal >= 1.0 && pose.Focus >= 1.0;

            // 3 & 4. Soft pre-baked blur chain + 24fps monochrome film grain below the band
            if (chain is not null && !resolved)
            {
                DrawSoft(dc, bounds, pose, chain, full);
                DrawGrain(dc, bounds, pose, full ? MathF.Max(0f, bandTop + bandHeight * 0.5f) : 0f, full, clampedScale);
            }

            // 5. Sharp layers & feathered travelling band (or smooth crossfade under Reduced/Off)
            if (chain is not null && pose.Reveal > 0.0 && pose.Focus > 0.001)
            {
                DrawSharp(dc, bounds, pose, chain, full, bandTop, bandHeight);
            }
        }

        // 6. Photo swap crossfade snapshot
        if (previousImage is not null && !previousImage.IsDisposed && snapshotOpacity > 0.001)
        {
            dc.DrawImage(previousImage, previousCrop, bounds, ImageSampling.Linear, (float)Math.Clamp(snapshotOpacity, 0.0, 1.0));
        }

        // 7. Completion sheen sweep (Full motion only)
        if (pose.Sheen >= 0.0 && full)
        {
            float sheenW = bounds.Width * 0.55f;
            double t = pose.Sheen;
            double eased = t < 0.5 ? 2.0 * t * t : 1.0 - Math.Pow(-2.0 * t + 2.0, 2.0) / 2.0;
            float x = bounds.X - sheenW + (float)((bounds.Width + sheenW) * eased);
            float alpha = (float)Math.Sin(Math.PI * t);
            if (alpha > 0.002f)
            {
                var sheenBounds = new Rect(x, bounds.Y, sheenW, bounds.Height);
                dc.PushLayer(new LayerOptions(alpha, BlendMode.SrcOver, sheenBounds));
                dc.Save();
                dc.Translate(x, bounds.Y);
                dc.Transform(Matrix3x2.CreateScale(sheenW, bounds.Height));
                dc.FillRect(new Rect(0f, 0f, 1f, 1f), s_sheenPaint);
                dc.Restore();
                dc.PopLayer();
            }
        }

        dc.Restore();
    }

    private void DrawShimmer(DrawingContext dc, Rect bounds, Color shimmerLight, ImageRevealEngine pose, bool full)
    {
        double visible = 1.0 - pose.Preview * pose.Dim;
        if (!full || visible <= 0.001 || pose.Status is ImageRevealStatus.Error or ImageRevealStatus.Idle || pose.IsBlank)
        {
            return;
        }

        EnsureShimmerPaint(shimmerLight);
        float width = bounds.Width * 1.1f;
        float x = bounds.X - width + (float)((bounds.Width + width) * pose.ShimmerPhase);

        var rect = new Rect(x, bounds.Y, width, bounds.Height);
        bool pushAlpha = visible < 0.998;
        if (pushAlpha)
        {
            dc.PushLayer(new LayerOptions((float)visible, BlendMode.SrcOver, rect.Intersect(bounds)));
        }
        dc.Save();
        dc.Translate(x, bounds.Y);
        dc.Transform(Matrix3x2.CreateScale(width, bounds.Height));
        dc.FillRect(new Rect(0f, 0f, 1f, 1f), _shimmerPaint);
        dc.Restore();
        if (pushAlpha)
        {
            dc.PopLayer();
        }
    }

    private void EnsureShimmerPaint(Color c)
    {
        if (_hasShimmerPaint && _cachedShimmerColor.Equals(c))
        {
            return;
        }
        _hasShimmerPaint = true;
        _cachedShimmerColor = c;
        _shimmerPaint = new Paint(new LinearGradientBrush(
            new Point(0f, 0.35f),
            new Point(1f, 0.65f),
            [
                new GradientStop(0f, new Color(c.R, c.G, c.B, 0f)),
                new GradientStop(0.5f, c),
                new GradientStop(1f, new Color(c.R, c.G, c.B, 0f)),
            ]));
    }

    private void DrawSoft(DrawingContext dc, Rect bounds, ImageRevealEngine pose, ImageRevealChain chain, bool full)
    {
        float opacity = (float)(pose.Preview * pose.Dim);
        if (opacity <= 0.001f)
        {
            return;
        }

        double unresolved = full ? 1.0 - pose.Reveal : 0.0;
        double t = pose.Time;
        double phase = Seed * 1.618;
        double scale = 1.08 + 0.02 * unresolved * Math.Sin(t * 0.11 + phase);
        double dx = Math.Sin(t * 0.21 + phase) * 0.014 * bounds.Width * unresolved;
        double dy = Math.Cos(t * 0.17 + phase * 1.3) * 0.014 * bounds.Height * unresolved;
        float width = (float)(bounds.Width * scale);
        float height = (float)(bounds.Height * scale);
        var dest = new Rect(
            bounds.X + (bounds.Width - width) * 0.5f + (float)dx,
            bounds.Y + (bounds.Height - height) * 0.5f + (float)dy,
            width,
            height);

        Bitmap[] stages = chain.SoftBlurred;
        int count = stages.Length;
        double point = pose.Reveal * (count - 1);
        int index = Math.Clamp((int)Math.Floor(point), 0, count - 1);
        float rest = (float)(point - index);

        Bitmap baseStage = stages[index];
        dc.DrawImage(baseStage, new Rect(0f, 0f, baseStage.Width, baseStage.Height), dest, ImageSampling.Linear, opacity);

        if (rest > 0.01f && index + 1 < count)
        {
            Bitmap nextStage = stages[index + 1];
            dc.DrawImage(nextStage, new Rect(0f, 0f, nextStage.Width, nextStage.Height), dest, ImageSampling.Linear, opacity * rest);
        }
    }

    private void DrawGrain(DrawingContext dc, Rect bounds, ImageRevealEngine pose, float top, bool full, float scale)
    {
        float opacity = (float)(pose.Preview * pose.Dim * Math.Sqrt(Math.Max(0.0, 1.0 - pose.Reveal)) * GrainOpacity);
        if (opacity <= 0.01f || top >= bounds.Height)
        {
            return;
        }

        Bitmap tile = ImageRevealGrain.Tile;
        int frame = full ? (int)(pose.Time * 24.0) : 0;
        uint hash = unchecked((uint)(frame * 0x9E3779B1) ^ (uint)(Seed * 0x85EBCA77));
        hash ^= hash >> 15;
        hash = unchecked(hash * 0x2C1B3C6Du);
        hash ^= hash >> 12;

        int side = ImageRevealGrain.Side;
        int ox = (int)(hash % (uint)side);
        int oy = (int)((hash >> 8) % (uint)side);

        float deviceWidth = bounds.Width * scale;
        float deviceHeight = bounds.Height * scale;
        float deviceTop = MathF.Floor(top * scale);
        var src = new Rect(0f, 0f, side, side);

        dc.Save();
        dc.ClipRect(new Rect(bounds.X, bounds.Y + top, bounds.Width, bounds.Height - top));
        dc.Translate(bounds.X, bounds.Y);
        dc.Transform(Matrix3x2.CreateScale(1f / scale, 1f / scale));

        float startY = deviceTop - ((deviceTop + oy) % side);
        for (float y = startY; y < deviceHeight; y += side)
        {
            for (float x = -ox; x < deviceWidth; x += side)
            {
                dc.DrawImage(tile, src, new Rect(x, y, side, side), ImageSampling.Nearest, opacity);
            }
        }

        dc.Restore();
    }

    private static void DrawSharp(
        DrawingContext dc,
        Rect bounds,
        ImageRevealEngine pose,
        ImageRevealChain chain,
        bool full,
        float bandTop,
        float bandHeight)
    {
        Bitmap near = chain.Near;
        var nearSrc = new Rect(0f, 0f, near.Width, near.Height);
        float focus = (float)Math.Clamp(pose.Focus, 0.0, 1.0);

        if (!full)
        {
            double r = pose.Reveal;
            float nearAlpha = (float)SmoothStep(0.0, 0.6, r) * focus;
            if (nearAlpha > 0.002f)
            {
                dc.DrawImage(near, nearSrc, bounds, ImageSampling.Linear, nearAlpha);
            }
            float sharpAlpha = (float)SmoothStep(0.35, 1.0, r) * focus;
            if (sharpAlpha > 0.002f)
            {
                dc.DrawImage(chain.Source, chain.Crop, bounds, ImageSampling.Linear, sharpAlpha);
            }
            return;
        }

        // Above the band: crisp full-res image (or softly blending through Near while blurring out as Focus falls)
        if (bandTop > 0f)
        {
            float clipH = MathF.Min(bandTop, bounds.Height);
            dc.Save();
            dc.ClipRect(new Rect(bounds.X, bounds.Y, bounds.Width, clipH));
            if (focus < 0.995f)
            {
                // Smooth visual blur-out: crossfade from Source toward Near + Soft beneath with zero per-frame Gaussian blur!
                dc.DrawImage(near, nearSrc, bounds, ImageSampling.Linear, focus);
                dc.DrawImage(chain.Source, chain.Crop, bounds, ImageSampling.Linear, focus * focus);
            }
            else
            {
                dc.DrawImage(chain.Source, chain.Crop, bounds, ImageSampling.Linear, 1f);
            }
            dc.Restore();
        }

        // Feathered band: Near (100% -> 0% over full bandHeight) + Sharp (100% -> 0% over top 60% of bandHeight)
        var band = new Rect(bounds.X, bounds.Y + bandTop, bounds.Width, bandHeight);
        Rect visible = band.Intersect(bounds);
        if (visible.Width <= 0f || visible.Height <= 0f)
        {
            return;
        }

        dc.Save();
        dc.ClipRect(visible);

        // Near masked strip
        dc.PushLayer(new LayerOptions(focus, BlendMode.SrcOver, visible));
        dc.DrawImage(near, nearSrc, bounds, ImageSampling.Linear, 1f);
        FillVerticalMask(dc, band, s_nearMaskPaint);
        dc.PopLayer();

        // Sharp masked strip
        float sharpBandFocus = focus < 0.995f ? focus * focus : 1f;
        dc.PushLayer(new LayerOptions(sharpBandFocus, BlendMode.SrcOver, visible));
        dc.DrawImage(chain.Source, chain.Crop, bounds, ImageSampling.Linear, 1f);
        FillVerticalMask(dc, band, s_sharpMaskPaint);
        dc.PopLayer();

        dc.Restore();
    }

    private static void FillVerticalMask(DrawingContext dc, Rect band, Paint unitMaskPaint)
    {
        dc.Save();
        dc.Translate(band.X, band.Y);
        dc.Transform(Matrix3x2.CreateScale(band.Width, band.Height));
        dc.FillRect(new Rect(0f, 0f, 1f, 1f), unitMaskPaint);
        dc.Restore();
    }

    private static double SmoothStep(double from, double to, double value)
    {
        double t = Math.Clamp((value - from) / (to - from), 0.0, 1.0);
        return t * t * (3.0 - 2.0 * t);
    }
}
