using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// The pre-baked mip/blur chain an <see cref="ImageReveal"/> draws its soft preview and travelling band from, built once
/// per image and canvas shape: the source <see cref="Bitmap"/> cover-cropped to the canvas, area-averaged down to 48, 24,
/// 12 and 6 pixels wide (each from the one before, so every copy is a true average of the image's own colors), pre-baked
/// into smooth blurred stage buffers (eliminating per-frame Gaussian blur filters completely!), and a near-sharp copy at
/// a third of the canvas's device width for the band.
/// </summary>
internal sealed class ImageRevealChain : IDisposable
{
    /// <summary>The soft copies' widths, softest first (the spec's 6 to 48px chain).</summary>
    public static readonly int[] SoftWidths = [6, 12, 24, 48];

    /// <summary>Official soft blur radii in px at a 480px reference canvas width, softest first.</summary>
    public static readonly double[] SoftBlurAt480 = [10.0, 8.0, 5.0, 3.0];

    /// <summary>Width of pre-baked smooth stage buffers so upscaling has zero blocky/diamond bilinear artifacts.</summary>
    private const int PrebakedStageWidth = 96;

    private ImageRevealChain(Bitmap[] soft, Bitmap[] softBlurred, Bitmap near, Bitmap source, Rect crop, double aspect, int nearWidth)
    {
        Soft = soft;
        SoftBlurred = softBlurred;
        Near = near;
        Source = source;
        Crop = crop;
        Aspect = aspect;
        NearWidth = nearWidth;
    }

    /// <summary>The raw box-averaged soft copies (6, 12, 24, 48px wide), softest first.</summary>
    public Bitmap[] Soft { get; }

    /// <summary>Pre-baked smoothly blurred stage buffers corresponding 1:1 to <see cref="Soft"/> (zero per-frame blur cost).</summary>
    public Bitmap[] SoftBlurred { get; }

    /// <summary>The near-sharp copy the band blends in.</summary>
    public Bitmap Near { get; }

    // Build only for failed jobs. The full-color prediction remains intact for Retry.
    private Bitmap? _errorPreview;
    public Bitmap ErrorPreview => _errorPreview ??= CreateErrorPreview();

    private Bitmap CreateErrorPreview()
    {
        var preview = new Bitmap(new PixelSize(Near.Width, Near.Height), PixelFormat.Rgba8888);
        for (int y = 0; y < Near.Height; y++)
        {
            var src = Near.GetRow(y);
            var dst = preview.GetRow(y);
            for (int i = 0; i < Near.Width * 4; i += 4)
            {
                int luma = (54 * src[i] + 183 * src[i + 1] + 19 * src[i + 2] + 128) >> 8;
                for (int c = 0; c < 3; c++) dst[i + c] = (byte)((9 * luma + src[i + c]) / 10);
                dst[i + 3] = src[i + 3];
            }
        }
        preview.Invalidate();
        return preview;
    }

    /// <summary>The original full-resolution bitmap (not owned by this chain).</summary>
    public Bitmap Source { get; }

    /// <summary>The cover-crop of <see cref="Source"/> in source pixel coordinates.</summary>
    public Rect Crop { get; }

    /// <summary>The canvas's width over height the copies were made for.</summary>
    public double Aspect { get; }

    /// <summary>The near copy's width in pixels.</summary>
    public int NearWidth { get; }

    /// <summary>The centered part of an image of <paramref name="size"/> that covers a canvas of <paramref name="aspect"/> (CSS object-fit: cover).</summary>
    public static Rect CoverCrop(Size size, double aspect)
    {
        if (size.Width <= 0 || size.Height <= 0 || !(aspect > 0) || !double.IsFinite(aspect))
        {
            return new Rect(0f, 0f, MathF.Max(0f, size.Width), MathF.Max(0f, size.Height));
        }
        double ratio = size.Width / (double)size.Height;
        if (ratio > aspect)
        {
            float width = (float)(size.Height * aspect);
            return new Rect((size.Width - width) * 0.5f, 0f, width, size.Height);
        }
        float height = (float)(size.Width / aspect);
        return new Rect(0f, (size.Height - height) * 0.5f, size.Width, height);
    }

    /// <summary>The near copy's width for a canvas <paramref name="deviceWidth"/> device pixels wide.</summary>
    public static int NearWidthFor(double deviceWidth) =>
        (int)Math.Clamp(Math.Round(deviceWidth / 3.0 / 16.0) * 16.0, 64.0, 704.0);

    /// <summary>Builds the pre-baked blur/mip chain once per image and aspect ratio.</summary>
    public static ImageRevealChain? Build(Bitmap source, double aspect, int nearWidth)
    {
        if (source is null || source.IsDisposed || source.Width <= 0 || source.Height <= 0 || !(aspect > 0) || !double.IsFinite(aspect))
        {
            return null;
        }

        Rect crop = CoverCrop(new Size(source.Width, source.Height), aspect);
        if (crop.Width <= 0f || crop.Height <= 0f)
        {
            return null;
        }

        var soft = new Bitmap[SoftWidths.Length];
        var softBlurred = new Bitmap[SoftWidths.Length];
        Bitmap? near = null;
        try
        {
            near = ResampleArea(source, crop, Math.Max(1, nearWidth), Math.Max(1, (int)Math.Round(nearWidth / aspect)));

            // Cascade: each soft copy is box-averaged from the next larger one so every stage is a true color average.
            Bitmap from = source;
            Rect fromRect = crop;
            for (int i = SoftWidths.Length - 1; i >= 0; i--)
            {
                int w = Math.Max(1, SoftWidths[i]);
                int h = Math.Max(1, (int)Math.Round(w / aspect));
                Bitmap copy = ResampleArea(from, fromRect, w, h);
                soft[i] = copy;
                from = copy;
                fromRect = new Rect(0f, 0f, copy.Width, copy.Height);
            }

            // Pre-bake smooth blurred stage textures at 96px wide using proportional official blur radii [10, 8, 5, 3] @ 480px.
            int bakedW = PrebakedStageWidth;
            int bakedH = Math.Clamp((int)Math.Round(bakedW / aspect), 16, 192);
            double blurScale = bakedW / 480.0;
            for (int i = 0; i < SoftWidths.Length; i++)
            {
                Bitmap upscaled = UpscaleBilinear(soft[i], bakedW, bakedH);
                int radius = Math.Max(1, (int)Math.Round(SoftBlurAt480[i] * blurScale));
                ApplyFastBoxBlur(upscaled, radius, passes: 3);
                softBlurred[i] = upscaled;
            }

            return new ImageRevealChain(soft, softBlurred, near, source, crop, aspect, nearWidth);
        }
        catch (Exception)
        {
            near?.Dispose();
            for (int i = 0; i < soft.Length; i++)
            {
                soft[i]?.Dispose();
            }
            for (int i = 0; i < softBlurred.Length; i++)
            {
                softBlurred[i]?.Dispose();
            }
            return null;
        }
    }

    /// <summary>High-quality area/box average downsampler operating directly on premultiplied <see cref="Bitmap"/> rows.</summary>
    internal static Bitmap ResampleArea(Bitmap source, Rect srcRect, int dstW, int dstH)
    {
        var dst = new Bitmap(new PixelSize(dstW, dstH), PixelFormat.Rgba8888);
        bool srcBgra = source.Format == PixelFormat.Bgra8888;
        int srcW = source.Width;
        int srcH = source.Height;

        float rx0 = Math.Clamp(srcRect.X, 0f, srcW);
        float ry0 = Math.Clamp(srcRect.Y, 0f, srcH);
        float rw = Math.Clamp(srcRect.Width, 1f, srcW - rx0);
        float rh = Math.Clamp(srcRect.Height, 1f, srcH - ry0);

        float scaleX = rw / dstW;
        float scaleY = rh / dstH;

        for (int dy = 0; dy < dstH; dy++)
        {
            float sy0 = ry0 + dy * scaleY;
            float sy1 = sy0 + scaleY;
            int iy0 = Math.Clamp((int)MathF.Floor(sy0), 0, srcH - 1);
            int iy1 = Math.Clamp((int)MathF.Ceiling(sy1) - 1, iy0, srcH - 1);

            Span<byte> dstRow = dst.GetRow(dy);
            for (int dx = 0; dx < dstW; dx++)
            {
                float sx0 = rx0 + dx * scaleX;
                float sx1 = sx0 + scaleX;
                int ix0 = Math.Clamp((int)MathF.Floor(sx0), 0, srcW - 1);
                int ix1 = Math.Clamp((int)MathF.Ceiling(sx1) - 1, ix0, srcW - 1);

                float sumR = 0f, sumG = 0f, sumB = 0f, sumA = 0f, sumW = 0f;
                for (int sy = iy0; sy <= iy1; sy++)
                {
                    float wy = MathF.Min(sy + 1f, sy1) - MathF.Max(sy, sy0);
                    if (wy <= 0f) wy = 1f;
                    ReadOnlySpan<byte> srcRow = source.GetRow(sy);
                    for (int sx = ix0; sx <= ix1; sx++)
                    {
                        float wx = MathF.Min(sx + 1f, sx1) - MathF.Max(sx, sx0);
                        if (wx <= 0f) wx = 1f;
                        float w = wx * wy;
                        int idx = sx * 4;
                        byte r = srcBgra ? srcRow[idx + 2] : srcRow[idx];
                        byte g = srcRow[idx + 1];
                        byte b = srcBgra ? srcRow[idx] : srcRow[idx + 2];
                        byte a = srcRow[idx + 3];
                        sumR += r * w;
                        sumG += g * w;
                        sumB += b * w;
                        sumA += a * w;
                        sumW += w;
                    }
                }

                float inv = sumW > 0f ? 1f / sumW : 0f;
                int o = dx * 4;
                dstRow[o] = (byte)Math.Clamp((int)(sumR * inv + 0.5f), 0, 255);
                dstRow[o + 1] = (byte)Math.Clamp((int)(sumG * inv + 0.5f), 0, 255);
                dstRow[o + 2] = (byte)Math.Clamp((int)(sumB * inv + 0.5f), 0, 255);
                dstRow[o + 3] = (byte)Math.Clamp((int)(sumA * inv + 0.5f), 0, 255);
            }
        }

        dst.Invalidate();
        return dst;
    }

    /// <summary>Smooth bilinear upscaler (clamp-to-edge) used once at chain-build time.</summary>
    internal static Bitmap UpscaleBilinear(Bitmap source, int dstW, int dstH)
    {
        var dst = new Bitmap(new PixelSize(dstW, dstH), PixelFormat.Rgba8888);
        int srcW = source.Width;
        int srcH = source.Height;

        for (int dy = 0; dy < dstH; dy++)
        {
            float fy = ((dy + 0.5f) * srcH / dstH) - 0.5f;
            int y0 = Math.Clamp((int)MathF.Floor(fy), 0, srcH - 1);
            int y1 = Math.Clamp(y0 + 1, 0, srcH - 1);
            float ty = Math.Clamp(fy - y0, 0f, 1f);
            float ity = 1f - ty;

            ReadOnlySpan<byte> row0 = source.GetRow(y0);
            ReadOnlySpan<byte> row1 = source.GetRow(y1);
            Span<byte> dstRow = dst.GetRow(dy);

            for (int dx = 0; dx < dstW; dx++)
            {
                float fx = ((dx + 0.5f) * srcW / dstW) - 0.5f;
                int x0 = Math.Clamp((int)MathF.Floor(fx), 0, srcW - 1);
                int x1 = Math.Clamp(x0 + 1, 0, srcW - 1);
                float tx = Math.Clamp(fx - x0, 0f, 1f);
                float itx = 1f - tx;

                int i00 = x0 * 4;
                int i10 = x1 * 4;
                float w00 = itx * ity;
                float w10 = tx * ity;
                float w01 = itx * ty;
                float w11 = tx * ty;

                int o = dx * 4;
                for (int c = 0; c < 4; c++)
                {
                    float v = row0[i00 + c] * w00 + row0[i10 + c] * w10 + row1[i00 + c] * w01 + row1[i10 + c] * w11;
                    dstRow[o + c] = (byte)Math.Clamp((int)(v + 0.5f), 0, 255);
                }
            }
        }

        dst.Invalidate();
        return dst;
    }

    /// <summary>Fast O(N) separable sliding-window 3-pass box blur (Gaussian approximation) run once at chain-build time.</summary>
    internal static void ApplyFastBoxBlur(Bitmap bmp, int radius, int passes)
    {
        if (radius <= 0) return;
        int w = bmp.Width;
        int h = bmp.Height;
        int len = w * h * 4;
        var bufA = new byte[len];
        var bufB = new byte[len];

        for (int y = 0; y < h; y++)
        {
            bmp.GetRow(y).CopyTo(bufA.AsSpan(y * w * 4, w * 4));
        }

        int diam = radius * 2 + 1;
        for (int pass = 0; pass < passes; pass++)
        {
            // Horizontal pass: bufA -> bufB
            for (int y = 0; y < h; y++)
            {
                int rowOff = y * w * 4;
                int rSum = 0, gSum = 0, bSum = 0, aSum = 0;
                for (int k = -radius; k <= radius; k++)
                {
                    int sx = Math.Clamp(k, 0, w - 1);
                    int idx = rowOff + sx * 4;
                    rSum += bufA[idx];
                    gSum += bufA[idx + 1];
                    bSum += bufA[idx + 2];
                    aSum += bufA[idx + 3];
                }
                for (int x = 0; x < w; x++)
                {
                    int dstIdx = rowOff + x * 4;
                    bufB[dstIdx] = (byte)((rSum + radius) / diam);
                    bufB[dstIdx + 1] = (byte)((gSum + radius) / diam);
                    bufB[dstIdx + 2] = (byte)((bSum + radius) / diam);
                    bufB[dstIdx + 3] = (byte)((aSum + radius) / diam);

                    int outX = Math.Clamp(x - radius, 0, w - 1);
                    int inX = Math.Clamp(x + radius + 1, 0, w - 1);
                    int outIdx = rowOff + outX * 4;
                    int inIdx = rowOff + inX * 4;
                    rSum += bufA[inIdx] - bufA[outIdx];
                    gSum += bufA[inIdx + 1] - bufA[outIdx + 1];
                    bSum += bufA[inIdx + 2] - bufA[outIdx + 2];
                    aSum += bufA[inIdx + 3] - bufA[outIdx + 3];
                }
            }

            // Vertical pass: bufB -> bufA
            int stride = w * 4;
            for (int x = 0; x < w; x++)
            {
                int colOff = x * 4;
                int rSum = 0, gSum = 0, bSum = 0, aSum = 0;
                for (int k = -radius; k <= radius; k++)
                {
                    int sy = Math.Clamp(k, 0, h - 1);
                    int idx = sy * stride + colOff;
                    rSum += bufB[idx];
                    gSum += bufB[idx + 1];
                    bSum += bufB[idx + 2];
                    aSum += bufB[idx + 3];
                }
                for (int y = 0; y < h; y++)
                {
                    int dstIdx = y * stride + colOff;
                    bufA[dstIdx] = (byte)((rSum + radius) / diam);
                    bufA[dstIdx + 1] = (byte)((gSum + radius) / diam);
                    bufA[dstIdx + 2] = (byte)((bSum + radius) / diam);
                    bufA[dstIdx + 3] = (byte)((aSum + radius) / diam);

                    int outY = Math.Clamp(y - radius, 0, h - 1);
                    int inY = Math.Clamp(y + radius + 1, 0, h - 1);
                    int outIdx = outY * stride + colOff;
                    int inIdx = inY * stride + colOff;
                    rSum += bufB[inIdx] - bufB[outIdx];
                    gSum += bufB[inIdx + 1] - bufB[outIdx + 1];
                    bSum += bufB[inIdx + 2] - bufB[outIdx + 2];
                    aSum += bufB[inIdx + 3] - bufB[outIdx + 3];
                }
            }
        }

        for (int y = 0; y < h; y++)
        {
            bufA.AsSpan(y * w * 4, w * 4).CopyTo(bmp.GetRow(y));
        }
        bmp.Invalidate();
    }

    public void Dispose()
    {
        _errorPreview?.Dispose();
        Near.Dispose();
        for (int i = 0; i < Soft.Length; i++)
        {
            Soft[i].Dispose();
        }
        for (int i = 0; i < SoftBlurred.Length; i++)
        {
            SoftBlurred[i].Dispose();
        }
    }
}

/// <summary>
/// The film grain: one 256 × 256 tile of fine monochrome noise (each pixel a little lighter or darker, premultiplied),
/// made once for the whole app. The canvas draws it one tile pixel per device pixel at a frame-dependent offset, which
/// refreshes the grain 24 times a second without new textures.
/// </summary>
internal static class ImageRevealGrain
{
    /// <summary>The tile's side in pixels.</summary>
    public const int Side = 256;

    /// <summary>The strongest grain alpha (of 255).</summary>
    public const int MaxAlpha = 30;

    private static readonly Lazy<Bitmap> s_tile = new(CreateTile);

    /// <summary>The shared 256 × 256 monochrome premultiplied grain tile.</summary>
    public static Bitmap Tile => s_tile.Value;

    private static Bitmap CreateTile()
    {
        var bitmap = new Bitmap(new PixelSize(Side, Side), PixelFormat.Rgba8888);
        uint state = 0x9E3779B9u;
        for (int y = 0; y < Side; y++)
        {
            Span<byte> row = bitmap.GetRow(y);
            for (int x = 0; x < Side; x++)
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                byte alpha = (byte)(state % (MaxAlpha + 1));
                bool light = (state & 0x100u) != 0;
                byte value = light ? alpha : (byte)0;
                int o = x * 4;
                row[o] = value;
                row[o + 1] = value;
                row[o + 2] = value;
                row[o + 3] = alpha;
            }
        }
        bitmap.Invalidate();
        return bitmap;
    }
}
