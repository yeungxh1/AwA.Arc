using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// A picture displayed along an <see cref="ImageTrail"/>. May supply a <see cref="Bitmap"/>,
/// an official built-in editorial landscape <see cref="SceneIndex"/>, a custom <see cref="Painter"/>,
/// or none of the above to render as a muted theme placeholder while loading.
/// </summary>
public sealed record ImageTrailPicture
{
    /// <summary>Optional bitmap drawn via <see cref="DrawingContext.DrawImage(Bitmap, Rect, ImageSampling, float)"/>.</summary>
    public Bitmap? Image { get; init; }

    /// <summary>Optional built-in editorial landscape scene index (0..11) from official ArcGallery.</summary>
    public int? SceneIndex { get; init; }

    /// <summary>Optional custom vector/pixel painter invoked inside the clipped rounded frame.</summary>
    public Action<DrawingContext, Rect>? Painter { get; init; }

    /// <summary>
    /// Natural width/height aspect ratio (default 4:3, matching <c>TKCode.Arc.ImageTrailLayer</c>).
    /// When <see cref="Image"/> is provided, its pixel aspect ratio takes precedence.
    /// </summary>
    public float AspectRatio { get; init; } = 4f / 3f;

    /// <summary>Optional descriptive alt text.</summary>
    public string? Alt { get; init; }

    /// <summary>Effective width/height ratio used to fit the longer side to <see cref="ImageTrail.ImageSize"/>.</summary>
    public float EffectiveAspectRatio
    {
        get
        {
            if (Image is { IsDisposed: false, Width: > 0, Height: > 0 } bmp)
            {
                return bmp.Width / (float)bmp.Height;
            }
            return float.IsFinite(AspectRatio) && AspectRatio > 0.05f ? AspectRatio : 4f / 3f;
        }
    }

    /// <summary>Creates a trail picture backed by a <see cref="Bitmap"/>.</summary>
    public static ImageTrailPicture FromBitmap(Bitmap bitmap, string? alt = null)
    {
        ArgumentNullException.ThrowIfNull(bitmap);
        float aspect = bitmap.Width > 0 && bitmap.Height > 0 ? bitmap.Width / (float)bitmap.Height : 4f / 3f;
        return new ImageTrailPicture { Image = bitmap, AspectRatio = aspect, Alt = alt };
    }

    /// <summary>Creates a trail picture rendered from one of the twelve official ArcGallery landscape scenes.</summary>
    public static ImageTrailPicture FromScene(int sceneIndex, float aspectRatio = 4f / 3f, string? alt = null)
        => new() { SceneIndex = sceneIndex, AspectRatio = aspectRatio, Alt = alt };

    /// <summary>Creates a trail picture rendered by a custom <see cref="DrawingContext"/> delegate.</summary>
    public static ImageTrailPicture FromPainter(Action<DrawingContext, Rect> painter, float aspectRatio = 4f / 3f, string? alt = null)
    {
        ArgumentNullException.ThrowIfNull(painter);
        return new ImageTrailPicture { Painter = painter, AspectRatio = aspectRatio, Alt = alt };
    }

    /// <summary>Creates a loading placeholder picture that renders only the muted surface frame.</summary>
    public static ImageTrailPicture Placeholder(float aspectRatio = 4f / 3f, string? alt = null)
        => new() { AspectRatio = aspectRatio, Alt = alt };
}

/// <summary>
/// Editorial landscape artwork for <see cref="ImageTrail"/>, ported 1:1 from official ArcGallery
/// <c>Demos/Cursor/ImageTrail/ImageTrailDemoData.cs</c> (twelve invented times of day and seasons:
/// vertical sky gradient, drifting sun or moon, two layered sinusoidal mountain ridges, and pine
/// silhouettes on alternating scenes). Rendered natively as crisp vector geometry at any DPI.
/// </summary>
public static class ImageTrailArt
{
    private readonly record struct LandscapePalette(
        string Name,
        Color SkyTop,
        Color SkyBottom,
        Color FarHills,
        Color NearHills,
        Color Sun);

    // Exact twelve palettes from official ArcGallery ImageTrailDemoData.Palettes:
    // Sky top, sky bottom, far hills, near hills, sun.
    private static readonly LandscapePalette[] s_palettes =
    [
        new("Warm dawn",       Rgb(0xF6, 0xC2, 0x8B), Rgb(0xFB, 0xE7, 0xC6), Rgb(0xC9, 0x8A, 0x6B), Rgb(0x7A, 0x4E, 0x45), Rgb(0xFF, 0xF3, 0xD6)),
        new("Clear valley",    Rgb(0x9C, 0xC9, 0xE8), Rgb(0xE4, 0xF1, 0xF7), Rgb(0x7F, 0xA8, 0x8C), Rgb(0x3F, 0x6B, 0x55), Rgb(0xFF, 0xFF, 0xFF)),
        new("Twilight ridge",  Rgb(0x2B, 0x3A, 0x67), Rgb(0x7E, 0x6B, 0x9A), Rgb(0x4A, 0x4E, 0x7A), Rgb(0x23, 0x26, 0x4A), Rgb(0xF4, 0xE3, 0xB5)),
        new("Apricot dusk",    Rgb(0xF2, 0xA0, 0x7B), Rgb(0xF7, 0xD4, 0xB4), Rgb(0xB8, 0x6B, 0x5E), Rgb(0x5E, 0x3A, 0x3E), Rgb(0xFF, 0xE7, 0xC2)),
        new("Morning mist",    Rgb(0xBF, 0xE3, 0xD6), Rgb(0xF2, 0xF7, 0xEF), Rgb(0x8C, 0xBF, 0x9F), Rgb(0x4C, 0x80, 0x64), Rgb(0xFF, 0xFB, 0xEA)),
        new("Deep harbour",    Rgb(0x1D, 0x2B, 0x3A), Rgb(0x3E, 0x5C, 0x76), Rgb(0x2A, 0x44, 0x58), Rgb(0x15, 0x22, 0x30), Rgb(0xE8, 0xEE, 0xF5)),
        new("Rose horizon",    Rgb(0xE8, 0xB4, 0xC8), Rgb(0xF7, 0xE3, 0xEA), Rgb(0xB5, 0x87, 0x9E), Rgb(0x6E, 0x4A, 0x63), Rgb(0xFF, 0xF0, 0xF5)),
        new("Winter pale",     Rgb(0xA7, 0xC4, 0xE5), Rgb(0xEE, 0xF3, 0xF9), Rgb(0xC8, 0xD6, 0xE5), Rgb(0x8F, 0xA5, 0xBD), Rgb(0xFF, 0xFF, 0xFF)),
        new("Harvest gold",    Rgb(0xF5, 0xD0, 0x6F), Rgb(0xFB, 0xEF, 0xC4), Rgb(0xC9, 0xA2, 0x4E), Rgb(0x7D, 0x62, 0x30), Rgb(0xFF, 0xFB, 0xE6)),
        new("Fjord green",     Rgb(0x6F, 0xA8, 0xA0), Rgb(0xD5, 0xEC, 0xE6), Rgb(0x4F, 0x84, 0x78), Rgb(0x2C, 0x51, 0x49), Rgb(0xF7, 0xFF, 0xF9)),
        new("Autumn ochre",    Rgb(0xD9, 0x8E, 0x5F), Rgb(0xF3, 0xCB, 0xA5), Rgb(0x9E, 0x5C, 0x3E), Rgb(0x4E, 0x2E, 0x22), Rgb(0xFF, 0xE1, 0xBF)),
        new("Indigo cloud",    Rgb(0x8E, 0x9B, 0xC7), Rgb(0xDC, 0xE1, 0xF2), Rgb(0x6A, 0x75, 0x9E), Rgb(0x3B, 0x42, 0x66), Rgb(0xFD, 0xF8, 0xE8)),
    ];

    // Normalized [0..1] x [0..1] ridge profiles cached once per scene so runtime painting allocates minimally.
    private static readonly float[][] s_farHillY = BuildNormalizedRidges(level: 0.58, swing: 0.12, seedOffset: 0);
    private static readonly float[][] s_nearHillY = BuildNormalizedRidges(level: 0.74, swing: 0.08, seedOffset: 5);

    private readonly record struct LandscapeCacheKey(int Index, int XBits, int YBits, int WidthBits, int HeightBits);
    private static readonly ConcurrentDictionary<LandscapeCacheKey, DisplayList> s_landscapeCache = new();

    private static IReadOnlyList<ImageTrailPicture>? s_photos;
    private static IReadOnlyList<ImageTrailPicture>? s_squares;

    /// <summary>Twelve 4:3 landscapes matching official ArcGallery <c>ImageTrailDemoData.Photos</c>.</summary>
    public static IReadOnlyList<ImageTrailPicture> DefaultPhotos =>
        s_photos ??= BuildPhotos();

    /// <summary>Eight 1:1 square landscapes matching official ArcGallery <c>ImageTrailDemoData.Squares</c>.</summary>
    public static IReadOnlyList<ImageTrailPicture> DefaultSquares =>
        s_squares ??= BuildSquares();

    private static IReadOnlyList<ImageTrailPicture> BuildPhotos()
    {
        var items = new ImageTrailPicture[s_palettes.Length];
        for (int i = 0; i < s_palettes.Length; i++)
        {
            items[i] = ImageTrailPicture.FromScene(i, aspectRatio: 4f / 3f, alt: s_palettes[i].Name);
        }
        return items;
    }

    private static IReadOnlyList<ImageTrailPicture> BuildSquares()
    {
        var items = new ImageTrailPicture[8];
        for (int i = 0; i < items.Length; i++)
        {
            int scene = (i * 3) % s_palettes.Length;
            items[i] = ImageTrailPicture.FromScene(scene, aspectRatio: 1f, alt: s_palettes[scene].Name);
        }
        return items;
    }

    /// <summary>
    /// Paints one <see cref="ImageTrailPicture"/> inside <paramref name="box"/>.
    /// Caller is expected to have already clipped to the rounded frame and filled the placeholder.
    /// </summary>
    internal static void PaintPicture(DrawingContext dc, Rect box, ImageTrailPicture picture)
    {
        if (picture.Image is { IsDisposed: false, Width: > 0, Height: > 0 } bmp)
        {
            dc.DrawImage(bmp, box, ImageSampling.Linear, 1f);
            return;
        }
        if (picture.Painter is { } painter)
        {
            painter(dc, box);
            return;
        }
        if (picture.SceneIndex is { } scene)
        {
            PaintLandscape(dc, box, scene);
        }
    }

    /// <summary>
    /// Paints one of the twelve official ArcGallery landscape scenes directly into <paramref name="box"/>.
    /// </summary>
    public static void PaintLandscape(DrawingContext dc, Rect box, int sceneIndex)
    {
        float x0 = box.Left;
        float y0 = box.Top;
        float w = box.Width;
        float h = box.Height;
        if (w <= 0.5f || h <= 0.5f)
        {
            return;
        }

        int idx = ((sceneIndex % s_palettes.Length) + s_palettes.Length) % s_palettes.Length;
        var key = new LandscapeCacheKey(
            idx,
            BitConverter.SingleToInt32Bits(x0),
            BitConverter.SingleToInt32Bits(y0),
            BitConverter.SingleToInt32Bits(w),
            BitConverter.SingleToInt32Bits(h));
        if (!s_landscapeCache.TryGetValue(key, out var cached))
        {
            if (s_landscapeCache.Count >= 64)
            {
                s_landscapeCache.Clear();
            }
            using var recorder = new DrawingContext(1024);
            RecordLandscape(recorder, idx, box);
            cached = recorder.Finish();
            s_landscapeCache[key] = cached;
        }

        dc.DrawDisplayList(cached);
    }

    private static void RecordLandscape(DrawingContext dc, int idx, Rect box)
    {
        var p = s_palettes[idx];
        float x0 = box.Left;
        float y0 = box.Top;
        float w = box.Width;
        float h = box.Height;

        // 1. Vertical sky gradient (0 -> 0.75 stop, holding SkyBottom to 1.0, exact match to ImageTrailDemoData)
        var sky = new LinearGradientBrush(
            new Point(x0 + w * 0.5f, y0),
            new Point(x0 + w * 0.5f, y0 + h),
            [
                new GradientStop(0f, p.SkyTop),
                new GradientStop(0.75f, p.SkyBottom),
                new GradientStop(1f, p.SkyBottom),
            ]);
        dc.FillRect(box, (Paint)sky);

        // 2. Sun or moon at exact ImageTrailDemoData coordinates: w * (0.2 + 0.6 * (index * 37 % 11) / 10.0), h * 0.3
        float sunX = x0 + w * (float)(0.2 + 0.6 * ((idx * 37) % 11) / 10.0);
        float sunY = y0 + h * 0.3f;
        float sunR = w * 0.08f;
        dc.FillCircle(new Point(sunX, sunY), sunR, ArcSpecialParts.WithAlpha(p.Sun, 0.9f));

        // 3. Far hills (level 0.58, swing 0.12, seed = idx)
        dc.FillPath(BuildHillPath(x0, y0, w, h, s_farHillY[idx]), p.FarHills);

        // 4. Near hills (level 0.74, swing 0.08, seed = idx + 5)
        dc.FillPath(BuildHillPath(x0, y0, w, h, s_nearHillY[idx]), p.NearHills);

        // 5. Four pine silhouettes along the near ridge on every even-indexed scene
        if ((idx & 1) == 0)
        {
            float baseY = y0 + h * 0.76f;
            float halfBase = w * 0.03f;
            float crownH = h * 0.16f;
            var pb = new PathBuilder();
            for (int t = 0; t < 4; t++)
            {
                float tx = x0 + w * (0.15f + 0.2f * t + 0.04f * (idx % 3));
                pb.MoveTo(tx - halfBase, baseY);
                pb.LineTo(tx, baseY - crownH);
                pb.LineTo(tx + halfBase, baseY);
                pb.Close();
            }
            dc.FillPath(pb.ToPath(), p.NearHills);
        }
    }

    /// <summary>
    /// Backwards-compatible painter for legacy <see cref="ImageTrailCard"/> gradient artwork records.
    /// </summary>
    internal static void PaintLegacyCard(DrawingContext dc, Rect box, ImageTrailCard card)
    {
        var grad = new LinearGradientBrush(
            new Point(box.Left, box.Top),
            new Point(box.Right, box.Bottom),
            [
                new GradientStop(0f, card.StartColor),
                new GradientStop(1f, card.EndColor),
            ]);
        dc.FillRect(box, (Paint)grad);

        float cx = box.Left + box.Width * 0.5f;
        float cy = box.Top + box.Height * 0.5f;
        float half = MathF.Min(box.Width, box.Height) * 0.5f;
        ArcSpecialParts.StrokeCircle(
            dc,
            cx,
            cy,
            half * 0.48f,
            Color.FromRgba(255, 255, 255, 110),
            new Stroke(1.6f));
        ArcSpecialParts.DrawCircle(
            dc,
            cx + half * 0.25f,
            cy - half * 0.22f,
            half * 0.16f,
            Color.FromRgba(255, 255, 255, 140));
    }

    private static VectorPath BuildHillPath(float x0, float y0, float w, float h, float[] normY)
    {
        int steps = normY.Length - 1;
        var pb = new PathBuilder();
        pb.MoveTo(x0, y0 + h);
        for (int s = 0; s <= steps; s++)
        {
            float px = x0 + w * (s / (float)steps);
            float py = y0 + h * normY[s];
            pb.LineTo(px, py);
        }
        pb.LineTo(x0 + w, y0 + h);
        pb.Close();
        return pb.ToPath();
    }

    private static float[][] BuildNormalizedRidges(double level, double swing, int seedOffset)
    {
        const int steps = 24;
        var result = new float[s_palettes.Length][];
        for (int i = 0; i < s_palettes.Length; i++)
        {
            int seed = i + seedOffset;
            var ys = new float[steps + 1];
            for (int s = 0; s <= steps; s++)
            {
                ys[s] = (float)(level - swing * (0.6 * Math.Sin(s * 0.45 + seed) + 0.4 * Math.Sin(s * 1.1 + seed * 2)));
            }
            result[i] = ys;
        }
        return result;
    }

    private static Color Rgb(byte r, byte g, byte b) => Color.FromRgba(r, g, b, 255);
}
