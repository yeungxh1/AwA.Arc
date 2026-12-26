using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Procedural editorial landscape photography and sample collections for <see cref="PhotoGrid"/>,
/// ported 1:1 from official ArcGallery <c>PhotosDemoArt.PaintScene</c> and <c>PhotosDemoData</c>.
/// Paints directly as Retina-sharp vectors into any <see cref="DrawingContext"/>, and also supports
/// real <see cref="Bitmap"/> photographs with UniformToFill center-cropping.
/// </summary>
public static class PhotoGridArt
{
    private sealed record LandscapePalette(
        string Name,
        Color SkyTop,
        Color SkyBottom,
        Color Sun,
        Color Far,
        Color Mid,
        Color Near,
        Color Ground,
        bool Water = false,
        bool Stars = false,
        bool Trees = false,
        double SunHeight = 0.32);

    private static readonly LandscapePalette[] s_palettes =
    [
        new("Dawn ridge", C(0xF6, 0xC9, 0xA8), C(0xFC, 0xE8, 0xD2), C(0xFF, 0xF4, 0xE0), C(0xC9, 0x9A, 0x9E), C(0x8F, 0x6E, 0x86), C(0x4E, 0x45, 0x60), C(0x2F, 0x2B, 0x3D)),
        new("Harbour dusk", C(0x2E, 0x3E, 0x6E), C(0xF0, 0x9A, 0x6B), C(0xFF, 0xD7, 0xA3), C(0x5B, 0x5A, 0x86), C(0x3F, 0x44, 0x70), C(0x2A, 0x2F, 0x52), C(0x1E, 0x27, 0x46), Water: true, SunHeight: 0.52),
        new("Pine valley", C(0xBF, 0xE0, 0xE4), C(0xEE, 0xF6, 0xEC), C(0xFF, 0xFF, 0xFF), C(0x9C, 0xC3, 0xB6), C(0x5E, 0x94, 0x81), C(0x2F, 0x61, 0x52), C(0x1F, 0x42, 0x37), Trees: true),
        new("Dune noon", C(0x7D, 0xB8, 0xE8), C(0xD8, 0xEC, 0xF7), C(0xFF, 0xF8, 0xE1), C(0xE9, 0xC4, 0x8E), C(0xD9, 0xA0, 0x66), C(0xB9, 0x7A, 0x43), C(0x9A, 0x5F, 0x33), SunHeight: 0.18),
        new("Night pass", C(0x0C, 0x14, 0x30), C(0x26, 0x30, 0x5E), C(0xF3, 0xF0, 0xD8), C(0x2C, 0x3A, 0x6B), C(0x1F, 0x2A, 0x52), C(0x14, 0x1C, 0x3B), C(0x0B, 0x10, 0x28), Stars: true, SunHeight: 0.20),
        new("Meadow", C(0x9F, 0xD3, 0xF0), C(0xE6, 0xF4, 0xF9), C(0xFF, 0xFD, 0xF2), C(0xA9, 0xC9, 0x8E), C(0x7D, 0xB0, 0x6A), C(0x4F, 0x8F, 0x48), C(0x3C, 0x7A, 0x3A), Trees: true, SunHeight: 0.16),
        new("Snow peaks", C(0xB9, 0xCC, 0xE6), C(0xEE, 0xF3, 0xFA), C(0xFF, 0xFF, 0xFF), C(0xDC, 0xE5, 0xF0), C(0xAF, 0xC0, 0xD6), C(0x7D, 0x91, 0xAE), C(0xE9, 0xEE, 0xF5)),
        new("Still lake", C(0xF2, 0xB7, 0xA6), C(0xF9, 0xDC, 0xC4), C(0xFF, 0xF1, 0xDD), C(0xB9, 0x8C, 0x9A), C(0x7F, 0x6A, 0x86), C(0x4D, 0x4A, 0x6A), C(0x3A, 0x3B, 0x5C), Water: true, SunHeight: 0.46),
        new("Canyon", C(0xF4, 0xA2, 0x61), C(0xFB, 0xD9, 0xA0), C(0xFF, 0xF0, 0xC9), C(0xD9, 0x77, 0x4B), C(0xB4, 0x57, 0x3A), C(0x7F, 0x3B, 0x2C), C(0x5C, 0x2A, 0x22), SunHeight: 0.22),
        new("Aurora", C(0x06, 0x18, 0x2A), C(0x0F, 0x3C, 0x4C), C(0x9E, 0xF0, 0xC9), C(0x17, 0x3B, 0x4F), C(0x10, 0x29, 0x3A), C(0x0A, 0x1C, 0x29), C(0x07, 0x14, 0x20), Stars: true, SunHeight: 0.12),
        new("Lagoon", C(0x5E, 0xC6, 0xD9), C(0xC9, 0xF0, 0xEE), C(0xFF, 0xFB, 0xEA), C(0x7F, 0xCB, 0xB7), C(0x3F, 0xA6, 0x8F), C(0x1F, 0x7F, 0x6E), C(0x2A, 0xA3, 0xB5), Water: true, SunHeight: 0.14),
        new("Fog hills", C(0xC9, 0xCD, 0xD3), C(0xEC, 0xED, 0xEF), C(0xF7, 0xF7, 0xF5), C(0xB5, 0xB9, 0xC0), C(0x92, 0x98, 0xA3), C(0x6B, 0x72, 0x80), C(0x55, 0x5B, 0x66), SunHeight: 0.40),
    ];

    private static readonly string[] s_captions =
    [
        "First light on the ridge, from the hut at 2,100 m",
        "Boats coming home as the harbour lights come on",
        "Pine valley after the rain",
        "Wind lines on the dunes at noon",
        "Clear night over the pass",
        "Wildflowers along the old cart road",
        "Fresh snow on the three sisters",
        "The lake before the wind gets up",
        "Late sun in the red canyon",
        "Green lights over the fjord",
        "Shallow water at the lagoon",
        "Morning fog in the low hills",
    ];

    private static readonly (int Width, int Height)[] s_shapes =
    [
        (900, 600), (600, 800), (900, 600), (1000, 560), (700, 700), (900, 600),
        (600, 900), (900, 600), (800, 600), (1000, 500), (900, 675), (640, 800),
    ];

    private readonly record struct TextCacheKey(string Text, int MaxWidthDeci, int FontSizeDeci, FontWeight Weight, int MaxLines, uint ColorArgb);
    private readonly record struct SceneCacheKey(int Seed, bool HasAccent, uint AccentArgb, int XBits, int YBits, int WidthBits, int HeightBits);

    private static readonly ConditionalWeakTable<TextEngine, ConcurrentDictionary<TextCacheKey, TextLayout>> s_textCaches = new();
    private static readonly ConcurrentDictionary<SceneCacheKey, DisplayList> s_sceneCache = new();
    private static readonly Stroke s_pillStroke = new(1f);
    private static readonly Stroke s_closeXStroke = new(1.6f, StrokeCap.Round, StrokeJoin.Round);
    private static IReadOnlyList<PhotoGridPhoto>? s_gridPhotos;

    /// <summary>Number of official procedural landscape scenes (12).</summary>
    public static int SceneCount => s_palettes.Length;

    /// <summary>Name of landscape scene <paramref name="scene"/>.</summary>
    public static string SceneName(int scene) => s_palettes[Mod(scene, s_palettes.Length)].Name;

    /// <summary>Caption of landscape scene <paramref name="scene"/>.</summary>
    public static string SceneCaption(int scene) => s_captions[Mod(scene, s_captions.Length)];

    /// <summary>
    /// Creates one official ArcGallery grid photo: landscape <paramref name="index"/> paired with the
    /// official mixed aspect ratio sequence (<c>PhotosDemoData.GridPhoto</c>).
    /// </summary>
    public static PhotoGridPhoto GridPhoto(int index)
    {
        int scene = Mod(index, s_palettes.Length);
        var (w, h) = s_shapes[Mod(index * 5 + 3, s_shapes.Length)];
        return new PhotoGridPhoto
        {
            Id = string.Create(CultureInfo.InvariantCulture, $"photo-{index}"),
            Title = s_palettes[scene].Name,
            Description = s_captions[scene],
            AspectRatio = (double)w / h,
            SceneIndex = scene,
        };
    }

    /// <summary>The official eighteen mixed-aspect walking-trip photos (<c>PhotosDemoData.GridPhotos</c>).</summary>
    public static IReadOnlyList<PhotoGridPhoto> GridPhotos => s_gridPhotos ??= BuildGridPhotos(18);

    /// <summary>A fresh ten-photo observable album for the official Reflow demo (<c>PhotosDemoData.NewAlbum</c>).</summary>
    public static ObservableCollection<PhotoGridPhoto> NewAlbum()
    {
        var album = new ObservableCollection<PhotoGridPhoto>();
        for (int i = 0; i < 10; i++)
        {
            album.Add(GridPhoto(i));
        }
        return album;
    }

    private static IReadOnlyList<PhotoGridPhoto> BuildGridPhotos(int count)
    {
        var list = new PhotoGridPhoto[count];
        for (int i = 0; i < count; i++)
        {
            list[i] = GridPhoto(i);
        }
        return list;
    }

    /// <summary>
    /// Paints a photo's face into <paramref name="bounds"/>: uses <see cref="PhotoGridPhoto.Image"/>
    /// (with UniformToFill center-crop), or <see cref="PhotoGridPhoto.Painter"/>, or the procedural
    /// ArcGallery landscape artwork.
    /// </summary>
    internal static void PaintPhotoFace(
        DrawingContext dc,
        Rect bounds,
        PhotoGridPhoto photo,
        int fallbackIndex,
        float opacity = 1f,
        bool allowSceneCache = true)
    {
        if (bounds.Width <= 0.25f || bounds.Height <= 0.25f)
        {
            return;
        }

        if (photo.Image is { Width: > 0, Height: > 0 } bmp)
        {
            PaintBitmapUniformToFill(dc, bmp, bounds, opacity);
            return;
        }

        if (photo.Painter is { } painter)
        {
            painter(dc, bounds);
            return;
        }

        int scene = photo.SceneIndex ?? fallbackIndex;
        if (allowSceneCache)
        {
            PaintScene(dc, bounds, scene, photo.AccentColor);
        }
        else
        {
            RecordScene(dc, bounds, Mod(scene, s_palettes.Length), photo.AccentColor);
        }
    }

    /// <summary>
    /// Draws <paramref name="bitmap"/> cropped to fill <paramref name="dest"/> while preserving its
    /// aspect ratio (equivalent to Avalonia <c>Stretch.UniformToFill</c>).
    /// </summary>
    internal static void PaintBitmapUniformToFill(DrawingContext dc, Bitmap bitmap, Rect dest, float opacity = 1f)
    {
        float bw = bitmap.Width;
        float bh = bitmap.Height;
        if (bw <= 0f || bh <= 0f || dest.Width <= 0f || dest.Height <= 0f)
        {
            return;
        }

        float targetRatio = dest.Width / dest.Height;
        float srcRatio = bw / bh;
        Rect src;
        if (srcRatio > targetRatio)
        {
            float cropW = bh * targetRatio;
            src = new Rect((bw - cropW) * 0.5f, 0f, cropW, bh);
        }
        else
        {
            float cropH = bw / targetRatio;
            src = new Rect(0f, (bh - cropH) * 0.5f, bw, cropH);
        }

        dc.DrawImage(bitmap, src, dest, ImageSampling.Linear, opacity);
    }

    /// <summary>
    /// Exact 1:1 vector port of <c>PhotosDemoArt.PaintScene</c>: gradient sky, optional stars and
    /// aurora wave bands, glowing sun, three deterministic mountain ridges, optional water reflection
    /// with sun glint path, and optional pine silhouettes.
    /// </summary>
    public static void PaintScene(DrawingContext dc, Rect bounds, int scene, Color? accentTint = null)
    {
        float x0 = bounds.X;
        float y0 = bounds.Y;
        float w = bounds.Width;
        float h = bounds.Height;
        if (w <= 0.25f || h <= 0.25f) return;

        int seed = Mod(scene, s_palettes.Length);
        var key = new SceneCacheKey(
            seed,
            accentTint.HasValue,
            accentTint.HasValue ? PackColor(accentTint.Value) : 0u,
            BitConverter.SingleToInt32Bits(x0),
            BitConverter.SingleToInt32Bits(y0),
            BitConverter.SingleToInt32Bits(w),
            BitConverter.SingleToInt32Bits(h));

        if (!s_sceneCache.TryGetValue(key, out var cached))
        {
            if (s_sceneCache.Count >= 96)
            {
                s_sceneCache.Clear();
            }
            using var recorder = new DrawingContext(1024);
            RecordScene(recorder, bounds, seed, accentTint);
            cached = recorder.Finish();
            s_sceneCache[key] = cached;
        }

        dc.DrawDisplayList(cached);
    }

    private static void RecordScene(DrawingContext dc, Rect bounds, int seed, Color? accentTint)
    {
        var p = s_palettes[seed];
        float x0 = bounds.X;
        float y0 = bounds.Y;
        float w = bounds.Width;
        float h = bounds.Height;

        Color skyTop = accentTint.HasValue ? ArcSpecialParts.LerpColor(p.SkyTop, accentTint.Value, 0.22f) : p.SkyTop;
        Color skyBottom = p.SkyBottom;
        Color sun = p.Sun;
        Color far = accentTint.HasValue ? ArcSpecialParts.LerpColor(p.Far, accentTint.Value, 0.18f) : p.Far;
        Color mid = p.Mid;
        Color near = p.Near;
        Color ground = p.Ground;

        float horizon = h * 0.62f;

        // Sky gradient
        var skyBrush = new LinearGradientBrush(
            new Point(x0 + w * 0.5f, y0),
            new Point(x0 + w * 0.5f, y0 + horizon + 2f),
            [new GradientStop(0f, skyTop), new GradientStop(1f, skyBottom)]);
        dc.FillRect(new Rect(x0, y0, w, horizon + 2f), new Paint(skyBrush));

        // Deterministic starfield
        if (p.Stars)
        {
            Color starColor = ArcSpecialParts.WithAlpha(Color.White, 0.8f);
            for (int i = 0; i < 90; i++)
            {
                float r = (float)(0.6 + Noise(seed, i * 3) * 1.6);
                // Scale tiny star dots nicely with tile height so small thumbnails remain crisp
                float rScaled = MathF.Max(0.45f, r * Math.Clamp(h / 260f, 0.55f, 1.35f));
                float sx = x0 + (float)(Noise(seed, i) * w);
                float sy = y0 + (float)(Noise(seed, i + 500) * horizon * 0.8);
                dc.FillCircle(new Point(sx, sy), rScaled, starColor);
            }
        }

        // Translucent aurora bands
        if (string.Equals(p.Name, "Aurora", StringComparison.Ordinal))
        {
            for (int band = 0; band < 3; band++)
            {
                var pb = new PathBuilder();
                pb.MoveTo(x0, y0 + h * (0.22f + band * 0.06f));
                const int steps = 24;
                for (int s = 0; s <= steps; s++)
                {
                    float frac = (float)s / steps;
                    float px = x0 + frac * w;
                    float py = y0 + h * (0.18f + band * 0.07f) + MathF.Sin(frac * 7f + band) * h * 0.05f;
                    pb.LineTo(px, py);
                }
                pb.LineTo(x0 + w, y0 + h * (0.42f + band * 0.04f));
                pb.LineTo(x0, y0 + h * (0.42f + band * 0.04f));
                pb.Close();
                dc.FillPath(pb.ToPath(), ArcSpecialParts.WithAlpha(sun, 0.16f - band * 0.03f));
            }
        }

        // Sun glow halo + solid sun disc
        float sunRadius = MathF.Min(w, h) * 0.075f;
        var sunCenter = new Point(x0 + (float)(w * (0.28 + Noise(seed, 7) * 0.44)), y0 + (float)(h * p.SunHeight));
        dc.FillCircle(sunCenter, sunRadius * 1.9f, ArcSpecialParts.WithAlpha(sun, 0.28f));
        dc.FillCircle(sunCenter, sunRadius, sun);

        // Far and middle mountain ridges
        PaintRidge(dc, x0, y0, w, horizon, h * 0.26f, far, seed, layer: 0, peaks: 9);
        PaintRidge(dc, x0, y0, w, horizon + h * 0.04f, h * 0.20f, mid, seed, layer: 1, peaks: 7);

        if (p.Water)
        {
            Color waterBottom = new(ground.R * 0.5f, ground.G * 0.5f, ground.B * 0.5f, 1f);
            float waterTop = y0 + horizon + h * 0.06f;
            float waterH = MathF.Max(1f, y0 + h - waterTop);
            var waterBrush = new LinearGradientBrush(
                new Point(x0 + w * 0.5f, waterTop),
                new Point(x0 + w * 0.5f, waterTop + waterH),
                [new GradientStop(0f, ground), new GradientStop(1f, waterBottom)]);
            dc.FillRect(new Rect(x0, waterTop, w, waterH), new Paint(waterBrush));

            // Sun's shimmering reflection path on the water
            Color glint = ArcSpecialParts.WithAlpha(sun, 0.5f);
            float glintH = MathF.Max(1f, h * 0.008f);
            for (int i = 0; i < 9; i++)
            {
                float gy = y0 + horizon + h * (0.09f + i * 0.03f);
                float half = sunRadius * (0.9f - i * 0.07f);
                if (half > 0.5f)
                {
                    dc.FillRect(new Rect(sunCenter.X - half, gy, half * 2f, glintH), glint);
                }
            }

            PaintRidge(dc, x0, y0, w * 0.45f, horizon + h * 0.08f, h * 0.10f, near, seed, layer: 2, peaks: 4);
            return;
        }

        PaintRidge(dc, x0, y0, w, horizon + h * 0.12f, h * 0.16f, near, seed, layer: 2, peaks: 5);
        float groundTop = y0 + horizon + h * 0.24f;
        dc.FillRect(new Rect(x0, groundTop, w, MathF.Max(1f, y0 + h - groundTop)), ground);

        if (p.Trees)
        {
            for (int i = 0; i < 16; i++)
            {
                float tx = x0 + (float)(Noise(seed, i + 40) * w);
                float baseY = y0 + horizon + (float)(h * (0.20 + Noise(seed, i + 80) * 0.18));
                float tall = (float)(h * (0.08 + Noise(seed, i + 120) * 0.10));
                var pb = new PathBuilder();
                pb.MoveTo(tx, baseY - tall);
                pb.LineTo(tx + tall * 0.32f, baseY);
                pb.LineTo(tx - tall * 0.32f, baseY);
                pb.Close();
                dc.FillPath(pb.ToPath(), ground);
            }
        }
    }

    private static void PaintRidge(
        DrawingContext dc,
        float x0,
        float y0,
        float w,
        float baseY,
        float amplitude,
        Color color,
        int seed,
        int layer,
        int peaks)
    {
        var pb = new PathBuilder();
        pb.MoveTo(x0, y0 + baseY + amplitude);
        for (int i = 0; i <= peaks; i++)
        {
            float px = x0 + w * i / peaks;
            double n = Noise(seed * 7 + layer, i);
            float py = y0 + baseY - amplitude * (float)(0.25 + n * 0.75) * (i % 2 == 0 ? 1f : 0.55f);
            pb.LineTo(px, py);
        }
        pb.LineTo(x0 + w, y0 + baseY + amplitude * 3f);
        pb.LineTo(x0, y0 + baseY + amplitude * 3f);
        pb.Close();
        dc.FillPath(pb.ToPath(), color);
    }

    /// <summary>Paints a subtle gradient caption scrim and crisp text at the bottom of a hovered or selected tile.</summary>
    internal static void PaintCaptionOverlay(
        DrawingContext dc,
        Rect bounds,
        string? title,
        string? description,
        int index,
        int count,
        bool isSelected,
        float revealAlpha,
        TextEngine textEngine)
    {
        if (revealAlpha <= 0.01f || bounds.Width < 72f || bounds.Height < 56f)
        {
            return;
        }

        string primary = !string.IsNullOrWhiteSpace(title)
            ? title
            : !string.IsNullOrWhiteSpace(description)
                ? description
                : string.Create(CultureInfo.InvariantCulture, $"Photo {index + 1}");
        string? secondary = !string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(description)
            ? description
            : null;

        float padX = isSelected ? 14f : (bounds.Width < 110f ? 7f : 10f);
        float padBottom = isSelected ? 12f : 8f;
        bool showSecondary = secondary is not null && bounds.Width >= 120f && bounds.Height >= 86f;
        float scrimH = isSelected
            ? MathF.Min(bounds.Height * 0.44f, showSecondary ? 92f : 64f)
            : MathF.Min(bounds.Height * 0.52f, showSecondary ? 68f : 42f);
        float scrimTop = bounds.Bottom - scrimH;

        var scrimBrush = new LinearGradientBrush(
            new Point(bounds.X, scrimTop),
            new Point(bounds.X, bounds.Bottom),
            [
                new GradientStop(0f, new Color(0f, 0f, 0f, 0f)),
                new GradientStop(0.55f, new Color(0.04f, 0.05f, 0.08f, 0.44f * revealAlpha)),
                new GradientStop(1f, new Color(0.04f, 0.05f, 0.08f, (isSelected ? 0.78f : 0.68f) * revealAlpha)),
            ]);
        dc.FillRect(new Rect(bounds.X, scrimTop, bounds.Width, scrimH), new Paint(scrimBrush));

        float maxTextW = MathF.Max(24f, bounds.Width - padX * 2f - (isSelected ? 64f : 0f));
        float titleFont = isSelected ? 14f : 11.5f;
        float descFont = isSelected ? 12f : 10.5f;

        Color titleColor = new(1f, 1f, 1f, 0.96f * revealAlpha);
        Color descColor = new(0.92f, 0.94f, 0.98f, 0.82f * revealAlpha);

        var titleLayout = GetOrCreateTextLayout(textEngine, primary, maxTextW, titleFont, FontWeight.SemiBold, 1, titleColor);
        TextLayout? descLayout = showSecondary
            ? GetOrCreateTextLayout(textEngine, secondary!, maxTextW, descFont, FontWeight.Normal, 1, descColor)
            : null;

        float titleH = titleLayout.Height > 0f ? titleLayout.Height : titleFont * 1.25f;
        float descH = descLayout is not null ? (descLayout.Height > 0f ? descLayout.Height : descFont * 1.25f) : 0f;
        float gap = descLayout is not null ? 2f : 0f;
        float blockH = titleH + gap + descH;
        float textY = bounds.Bottom - padBottom - blockH;

        titleLayout.Paint(dc, new Point(bounds.X + padX, textY));
        descLayout?.Paint(dc, new Point(bounds.X + padX, textY + titleH + gap));

        // Selected hero tile: subtle index badge (bottom-right) and close pill (top-right)
        if (isSelected && bounds.Width >= 140f)
        {
            string badgeText = string.Create(CultureInfo.InvariantCulture, $"{index + 1} / {count}");
            var badgeLayout = GetOrCreateTextLayout(
                textEngine,
                badgeText,
                56f,
                11f,
                FontWeight.Medium,
                1,
                new Color(1f, 1f, 1f, 0.92f * revealAlpha));
            float bw = MathF.Max(34f, badgeLayout.Width + 14f);
            float bh = 22f;
            float bx = bounds.Right - padX - bw;
            float by = bounds.Bottom - padBottom - bh;
            var pill = new RoundRect(new Rect(bx, by, bw, bh), bh * 0.5f);
            dc.FillRoundRect(in pill, new Color(0.08f, 0.09f, 0.12f, 0.56f * revealAlpha));
            dc.StrokeRoundRect(in pill, new Color(1f, 1f, 1f, 0.22f * revealAlpha), s_pillStroke);
            float btx = bx + (bw - badgeLayout.Width) * 0.5f;
            float bty = by + (bh - (badgeLayout.Height > 0f ? badgeLayout.Height : 13f)) * 0.5f;
            badgeLayout.Paint(dc, new Point(btx, bty));

            // Top-right close button affordance (28x28 circular glass chip)
            const float closeSize = 28f;
            float cx = bounds.Right - 12f - closeSize;
            float cy = bounds.Y + 12f;
            var closeChip = new RoundRect(new Rect(cx, cy, closeSize, closeSize), closeSize * 0.5f);
            dc.FillRoundRect(in closeChip, new Color(0.08f, 0.09f, 0.12f, 0.56f * revealAlpha));
            dc.StrokeRoundRect(in closeChip, new Color(1f, 1f, 1f, 0.24f * revealAlpha), s_pillStroke);
            Color xColor = new(1f, 1f, 1f, 0.92f * revealAlpha);
            float midX = cx + closeSize * 0.5f;
            float midY = cy + closeSize * 0.5f;
            const float arm = 4.5f;
            dc.DrawLine(new Point(midX - arm, midY - arm), new Point(midX + arm, midY + arm), xColor, s_closeXStroke);
            dc.DrawLine(new Point(midX + arm, midY - arm), new Point(midX - arm, midY + arm), xColor, s_closeXStroke);
        }
    }

    private static TextLayout GetOrCreateTextLayout(
        TextEngine engine,
        string text,
        float maxWidth,
        float fontSize,
        FontWeight weight,
        int maxLines,
        Color color)
    {
        var cache = s_textCaches.GetOrCreateValue(engine);
        var key = new TextCacheKey(
            text,
            (int)MathF.Round(maxWidth * 10f),
            (int)MathF.Round(fontSize * 10f),
            weight,
            maxLines,
            PackColor(color));

        if (cache.TryGetValue(key, out var existing))
        {
            return existing;
        }

        if (cache.Count > 256)
        {
            cache.Clear();
        }

        var style = new ParagraphStyle
        {
            TextAlign = TextAlign.Left,
            MaxLines = maxLines,
            Ellipsis = "…",
            TextStyle = new TextStyle
            {
                FontSize = fontSize,
                FontWeight = weight,
                Color = color,
            },
        };

        var layout = engine.CreateLayout(text, style, maxWidth);
        cache[key] = layout;
        return layout;
    }

    private static double Noise(int seed, int i)
    {
        double x = Math.Sin(seed * 12.9898 + i * 78.233) * 43758.5453;
        return x - Math.Floor(x);
    }

    private static int Mod(int value, int modulus) => ((value % modulus) + modulus) % modulus;

    private static Color C(byte r, byte g, byte b) => new(r / 255f, g / 255f, b / 255f, 1f);

    private static uint PackColor(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (a << 24) | (r << 16) | (g << 8) | b;
    }
}
