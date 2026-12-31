using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>One picture of an <see cref="ImageRevealSimulation"/>: the image a simulated run reveals and its name.</summary>
public sealed class ImageRevealSimulationPicture
{
    /// <summary>The image the run reveals (any <see cref="Bitmap"/>; it is cover-cropped to the canvas). Without one the run keeps the calm queued look.</summary>
    public Bitmap? Image { get; set; }

    /// <summary>The image's name once it is done (the canvas's accessible name); "Generated image" when null.</summary>
    public string? AltText { get; set; }
}

/// <summary>
/// A simulated image job for an <see cref="ImageReveal"/> that has no <see cref="ImageReveal.Status"/>,
/// <see cref="ImageReveal.Generator"/> or <see cref="ImageReveal.Source"/>, for demos and prototypes. Each run waits in the
/// queue for <see cref="ImageReveal.QueueDuration"/> (plus <see cref="ImageReveal.StartDelay"/>), generates over
/// <see cref="ImageReveal.Duration"/> and reveals one of <see cref="Pictures"/>; with <see cref="ImageReveal.IsLooping"/> it
/// holds for <see cref="ImageReveal.HoldDuration"/>, blurs back out and runs again with the next picture. The first run
/// shows the picture <see cref="ImageReveal.Seed"/> picks (seed 1 the first, seed 2 the second, wrapping), so tiles in a
/// grid differ. Announcements say "simulated". Nothing is generated or downloaded. Create one per control: it keeps its
/// place in the pictures.
/// </summary>
public sealed class ImageRevealSimulation
{
    private IReadOnlyList<ImageRevealSimulationPicture> _pictures = [];
    private bool _started;

    /// <summary>Time within the run reserved for decoding after all steps have finished.</summary>
    public TimeSpan DecodingDuration { get; set; }

    /// <summary>The pictures the runs reveal, in turn.</summary>
    public IReadOnlyList<ImageRevealSimulationPicture> Pictures
    {
        get => _pictures;
        set
        {
            _pictures = value ?? [];
            Index = 0;
            _started = false;
        }
    }

    /// <summary>The index in <see cref="Pictures"/> of the picture the current run reveals.</summary>
    public int Index { get; private set; }

    /// <summary>The picture the current run reveals, or null without pictures.</summary>
    public ImageRevealSimulationPicture? Current => _pictures.Count > 0 ? _pictures[Wrap(Index)] : null;

    /// <summary>Creates a fresh simulation preloaded with four rich procedural painterly scenes (bitmaps are shared &amp; cached).</summary>
    public static ImageRevealSimulation CreateDefault() => new()
    {
        Pictures = ImageRevealArtwork.DefaultPictures,
    };

    /// <summary>Picks the first run's picture from <paramref name="seed"/> without starting a run (a control that waits for <see cref="ImageReveal.Restart"/>).</summary>
    internal void Prepare(int seed)
    {
        Index = Wrap(seed - 1);
        _started = false;
    }

    /// <summary>A run starts: the first one shows the picture <paramref name="seed"/> picks, each later one the next.</summary>
    internal void MoveNext(int seed)
    {
        Index = _started ? Wrap(Index + 1) : Wrap(seed - 1);
        _started = true;
    }

    private int Wrap(int index)
    {
        int count = _pictures.Count;
        return count == 0 ? 0 : ((index % count) + count) % count;
    }
}

/// <summary>
/// Process-cached procedural painterly <see cref="Bitmap"/> scenes for <see cref="ImageReveal"/> demos and simulations:
/// Alpine Lake at Golden Hour, Desert Dunes at Dusk, Coastal Lighthouse at Dawn, and Emerald Aurora over Pine Fjord.
/// Each 480×384 scene is synthesized once lazily with atmospheric gradients, celestial halos, layered silhouettes, and
/// water/sand highlights so the 6px→48px→Near→Sharp diffusion reveal displays vivid color harmony.
/// </summary>
public static class ImageRevealArtwork
{
    private const int Width = 480;
    private const int Height = 384;

    private static readonly Lazy<Bitmap> s_alpine = new(RenderAlpineLake);
    private static readonly Lazy<Bitmap> s_dunes = new(RenderDesertDunes);
    private static readonly Lazy<Bitmap> s_lighthouse = new(RenderCoastalLighthouse);
    private static readonly Lazy<Bitmap> s_aurora = new(RenderAuroraFjord);

    public static Bitmap AlpineLake => s_alpine.Value;
    public static Bitmap DesertDunes => s_dunes.Value;
    public static Bitmap CoastalLighthouse => s_lighthouse.Value;
    public static Bitmap AuroraFjord => s_aurora.Value;

    public static IReadOnlyList<ImageRevealSimulationPicture> DefaultPictures =>
    [
        new ImageRevealSimulationPicture { Image = AlpineLake, AltText = "A calm alpine lake at golden hour" },
        new ImageRevealSimulationPicture { Image = DesertDunes, AltText = "Desert dunes under a rising moon at dusk" },
        new ImageRevealSimulationPicture { Image = CoastalLighthouse, AltText = "A lighthouse on sea cliffs at dawn" },
        new ImageRevealSimulationPicture { Image = AuroraFjord, AltText = "Emerald aurora over a pine fjord" },
    ];

    private static Bitmap RenderAlpineLake()
    {
        var bmp = new Bitmap(new PixelSize(Width, Height), PixelFormat.Rgba8888);
        for (int y = 0; y < Height; y++)
        {
            float v = y / (float)(Height - 1);
            Span<byte> row = bmp.GetRow(y);
            for (int x = 0; x < Width; x++)
            {
                float u = x / (float)(Width - 1);
                // Twilight golden-hour sky
                float r, g, b;
                if (v < 0.62f)
                {
                    float sv = v / 0.62f;
                    r = Lerp(0.15f, 0.98f, MathF.Pow(sv, 0.85f));
                    g = Lerp(0.18f, 0.60f, MathF.Pow(sv, 1.15f));
                    b = Lerp(0.38f, 0.36f, MathF.Pow(sv, 0.7f));
                }
                else
                {
                    // Calm lake reflection
                    float lv = (v - 0.62f) / 0.38f;
                    float ripple = MathF.Sin(v * 140f + MathF.Sin(u * 22f) * 2.5f) * 0.025f;
                    r = Lerp(0.86f, 0.14f, MathF.Pow(lv, 0.75f)) + ripple;
                    g = Lerp(0.52f, 0.18f, MathF.Pow(lv, 0.85f)) + ripple * 0.7f;
                    b = Lerp(0.42f, 0.30f, MathF.Pow(lv, 0.7f));
                }

                // Glowing sun near horizon right-center
                float dx = (u - 0.66f) * (Width / (float)Height);
                float dy = v - 0.44f;
                float dist = MathF.Sqrt(dx * dx + dy * dy);
                float sunHalo = MathF.Exp(-dist * 4.8f);
                float sunCore = MathF.Exp(-dist * 18f);
                r += sunHalo * 0.48f + sunCore * 0.55f;
                g += sunHalo * 0.32f + sunCore * 0.52f;
                b += sunHalo * 0.12f + sunCore * 0.35f;

                // Reflected golden sun shimmer column on water
                if (v >= 0.62f)
                {
                    float colDx = MathF.Abs(u - 0.66f);
                    float spread = 0.025f + (v - 0.62f) * 0.18f;
                    float wave = 0.55f + 0.45f * MathF.Sin(v * 210f + MathF.Sin(u * 40f));
                    float shimmer = MathF.Exp(-(colDx * colDx) / (2f * spread * spread)) * wave * (1f - (v - 0.62f) * 1.4f);
                    if (shimmer > 0f)
                    {
                        r += shimmer * 0.58f;
                        g += shimmer * 0.38f;
                        b += shimmer * 0.14f;
                    }
                }

                // Distant alpine peaks
                float farPeak = 0.48f - 0.14f * MathF.Sin(u * 4.4f + 0.5f) - 0.055f * MathF.Sin(u * 11.3f);
                float midPeak = 0.56f - 0.10f * MathF.Cos(u * 3.8f - 0.8f) - 0.04f * MathF.Sin(u * 15.0f + 1.2f);
                float nearBank = 0.64f - 0.05f * MathF.Sin(u * 2.9f + 2.1f);

                if (v < 0.62f)
                {
                    if (v > farPeak)
                    {
                        float mist = Math.Clamp((v - farPeak) / 0.15f, 0f, 1f);
                        r = Lerp(0.32f, 0.44f, mist);
                        g = Lerp(0.24f, 0.30f, mist);
                        b = Lerp(0.46f, 0.48f, mist);
                    }
                    if (v > midPeak)
                    {
                        float rim = MathF.Exp(-(v - midPeak) * 55f) * 0.25f;
                        r = 0.18f + rim;
                        g = 0.15f + rim * 0.6f;
                        b = 0.29f + rim * 0.2f;
                    }
                }
                if (v > nearBank && v < 0.66f && (u < 0.34f || u > 0.84f))
                {
                    r = 0.09f; g = 0.10f; b = 0.16f;
                }

                WritePixel(row, x, r, g, b);
            }
        }
        bmp.Invalidate();
        return bmp;
    }

    private static Bitmap RenderDesertDunes()
    {
        var bmp = new Bitmap(new PixelSize(Width, Height), PixelFormat.Rgba8888);
        for (int y = 0; y < Height; y++)
        {
            float v = y / (float)(Height - 1);
            Span<byte> row = bmp.GetRow(y);
            for (int x = 0; x < Width; x++)
            {
                float u = x / (float)(Width - 1);
                // Deep cobalt-to-rose twilight sky
                float r = Lerp(0.09f, 0.52f, MathF.Pow(v, 0.9f));
                float g = Lerp(0.13f, 0.31f, MathF.Pow(v, 1.1f));
                float b = Lerp(0.32f, 0.46f, MathF.Pow(v, 0.65f));

                // Rising pale moon with atmospheric halo
                float dx = (u - 0.72f) * (Width / (float)Height);
                float dy = v - 0.26f;
                float dist = MathF.Sqrt(dx * dx + dy * dy);
                float halo = MathF.Exp(-dist * 5.2f) * 0.35f;
                float disc = SmoothStep(0.088f, 0.076f, dist);
                r += halo * 0.85f + disc * 0.78f;
                g += halo * 0.80f + disc * 0.76f;
                b += halo * 0.95f + disc * 0.68f;

                // Subtle stars in upper sky
                if (v < 0.42f)
                {
                    uint h = Hash2((uint)(x / 2), (uint)(y / 2));
                    if ((h & 0x3FFu) == 0)
                    {
                        float star = (1f - v / 0.42f) * 0.75f;
                        r += star; g += star; b += star;
                    }
                }

                // Sweeping sculpted dunes
                float dune1 = 0.50f + 0.07f * MathF.Sin(u * 4.2f + 0.6f) + 0.025f * MathF.Cos(u * 8.5f);
                float dune2 = 0.64f + 0.085f * MathF.Sin(u * 3.3f + 2.4f);
                float dune3 = 0.78f + 0.065f * MathF.Sin(u * 4.9f - 0.4f);

                if (v > dune1)
                {
                    float slope = MathF.Cos(u * 4.2f + 0.6f);
                    float lit = Math.Clamp(0.55f + slope * 0.35f, 0.15f, 1f);
                    r = 0.68f * lit + 0.14f;
                    g = 0.36f * lit + 0.09f;
                    b = 0.28f * lit + 0.12f;
                }
                if (v > dune2)
                {
                    float crest = 0.64f + 0.085f * MathF.Sin(u * 3.3f + 2.4f);
                    float slope = MathF.Cos(u * 3.3f + 2.4f);
                    bool sunlit = slope > -0.15f;
                    float depth = Math.Clamp((v - crest) / 0.22f, 0f, 1f);
                    if (sunlit)
                    {
                        r = Lerp(0.88f, 0.58f, depth);
                        g = Lerp(0.50f, 0.27f, depth);
                        b = Lerp(0.32f, 0.20f, depth);
                    }
                    else
                    {
                        r = Lerp(0.34f, 0.20f, depth);
                        g = Lerp(0.18f, 0.12f, depth);
                        b = Lerp(0.24f, 0.19f, depth);
                    }
                }
                if (v > dune3)
                {
                    float depth = Math.Clamp((v - dune3) / 0.20f, 0f, 1f);
                    r = Lerp(0.52f, 0.18f, depth);
                    g = Lerp(0.25f, 0.10f, depth);
                    b = Lerp(0.22f, 0.15f, depth);
                }

                WritePixel(row, x, r, g, b);
            }
        }
        bmp.Invalidate();
        return bmp;
    }

    private static Bitmap RenderCoastalLighthouse()
    {
        var bmp = new Bitmap(new PixelSize(Width, Height), PixelFormat.Rgba8888);
        for (int y = 0; y < Height; y++)
        {
            float v = y / (float)(Height - 1);
            Span<byte> row = bmp.GetRow(y);
            for (int x = 0; x < Width; x++)
            {
                float u = x / (float)(Width - 1);
                float r, g, b;
                if (v < 0.58f)
                {
                    // Rose-gold dawn sky with soft cloud bands
                    float sv = v / 0.58f;
                    float cloud = MathF.Sin(u * 9f + MathF.Sin(v * 14f) * 1.4f) * 0.045f * (1f - sv);
                    r = Lerp(0.24f, 0.96f, MathF.Pow(sv, 0.8f)) + cloud;
                    g = Lerp(0.32f, 0.68f, MathF.Pow(sv, 1.05f)) + cloud * 0.6f;
                    b = Lerp(0.52f, 0.58f, MathF.Pow(sv, 0.7f));
                }
                else
                {
                    // Deep teal ocean swells
                    float ov = (v - 0.58f) / 0.42f;
                    float swell = MathF.Sin(v * 70f + MathF.Sin(u * 14f) * 2f) * 0.04f;
                    r = Lerp(0.24f, 0.07f, ov) + swell * 0.4f;
                    g = Lerp(0.42f, 0.22f, ov) + swell * 0.8f;
                    b = Lerp(0.50f, 0.34f, ov) + swell;
                }

                // Lighthouse volumetric beam from (0.31, 0.27) sweeping right
                float bx = u - 0.31f;
                float by = v - 0.27f;
                if (bx > 0f)
                {
                    float beamAngle = MathF.Atan2(by, bx);
                    float cone = MathF.Exp(-MathF.Pow((beamAngle - 0.04f) * 6.5f, 2f)) * MathF.Exp(-bx * 1.9f);
                    r += cone * 0.55f;
                    g += cone * 0.46f;
                    b += cone * 0.20f;
                }

                // Dramatic basalt headland cliff on the left
                float cliffTop = 0.50f + 0.24f * SmoothStep(0.34f, 0.56f, u) - 0.025f * MathF.Sin(u * 26f);
                if (u < 0.58f && v > cliffTop)
                {
                    float shade = 0.7f + 0.3f * MathF.Sin(u * 45f + v * 20f);
                    r = 0.13f * shade;
                    g = 0.15f * shade;
                    b = 0.20f * shade;
                }

                // Lighthouse tower at u ≈ 0.31, v ∈ [0.27, 0.52]
                if (v >= 0.24f && v <= 0.52f)
                {
                    float halfW = Lerp(0.018f, 0.032f, (v - 0.24f) / 0.28f);
                    if (MathF.Abs(u - 0.31f) <= halfW)
                    {
                        if (v < 0.29f)
                        {
                            // Warm glowing lantern room
                            r = 1.0f; g = 0.90f; b = 0.56f;
                        }
                        else
                        {
                            bool stripe = ((int)((v - 0.29f) * 18f) % 2) == 1;
                            float cyl = 1f - MathF.Pow((u - 0.31f) / halfW, 2f) * 0.28f;
                            r = (stripe ? 0.82f : 0.94f) * cyl;
                            g = (stripe ? 0.22f : 0.92f) * cyl;
                            b = (stripe ? 0.20f : 0.90f) * cyl;
                        }
                    }
                }

                WritePixel(row, x, r, g, b);
            }
        }
        bmp.Invalidate();
        return bmp;
    }

    private static Bitmap RenderAuroraFjord()
    {
        var bmp = new Bitmap(new PixelSize(Width, Height), PixelFormat.Rgba8888);
        for (int y = 0; y < Height; y++)
        {
            float v = y / (float)(Height - 1);
            Span<byte> row = bmp.GetRow(y);
            for (int x = 0; x < Width; x++)
            {
                float u = x / (float)(Width - 1);
                // Arctic night sky
                float r = Lerp(0.04f, 0.08f, v);
                float g = Lerp(0.07f, 0.16f, v);
                float b = Lerp(0.16f, 0.28f, v);

                // Shimmering emerald & cyan aurora curtains
                float sampleV = v < 0.64f ? v : 0.64f - (v - 0.64f) * 1.15f;
                float wave1 = 0.28f + 0.09f * MathF.Sin(u * 5.2f + 0.4f) + 0.04f * MathF.Cos(u * 11f);
                float wave2 = 0.38f + 0.07f * MathF.Sin(u * 4.1f + 2.2f);
                float ray = 0.65f + 0.35f * MathF.Sin(u * 54f + MathF.Sin(u * 13f) * 3f);
                float ribbon1 = MathF.Exp(-MathF.Pow((sampleV - wave1) * 9.5f, 2f)) * ray;
                float ribbon2 = MathF.Exp(-MathF.Pow((sampleV - wave2) * 11.0f, 2f)) * (1.1f - ray * 0.4f);
                float mult = v < 0.64f ? 1f : 0.55f;

                r += (ribbon1 * 0.10f + ribbon2 * 0.22f) * mult;
                g += (ribbon1 * 0.85f + ribbon2 * 0.52f) * mult;
                b += (ribbon1 * 0.56f + ribbon2 * 0.82f) * mult;

                // Fjord mountains framing both sides
                float leftWall = 0.42f + 0.38f * SmoothStep(0.06f, 0.48f, u) - 0.03f * MathF.Sin(u * 30f);
                float rightWall = 0.46f + 0.36f * SmoothStep(0.94f, 0.52f, u) - 0.025f * MathF.Cos(u * 28f);
                float wall = MathF.Min(leftWall, rightWall);
                if (v < 0.64f && v > wall)
                {
                    r = 0.04f; g = 0.07f; b = 0.11f;
                }
                else if (v >= 0.64f)
                {
                    float waterRipple = MathF.Sin(v * 130f + MathF.Sin(u * 18f) * 2f) * 0.018f;
                    g += waterRipple;
                    b += waterRipple;
                }

                WritePixel(row, x, r, g, b);
            }
        }
        bmp.Invalidate();
        return bmp;
    }

    private static void WritePixel(Span<byte> row, int x, float r, float g, float b)
    {
        int o = x * 4;
        row[o] = (byte)(Math.Clamp(r, 0f, 1f) * 255f + 0.5f);
        row[o + 1] = (byte)(Math.Clamp(g, 0f, 1f) * 255f + 0.5f);
        row[o + 2] = (byte)(Math.Clamp(b, 0f, 1f) * 255f + 0.5f);
        row[o + 3] = 255;
    }

    private static float Lerp(float a, float b, float t) => a + (b - a) * t;

    private static float SmoothStep(float e0, float e1, float x)
    {
        float t = Math.Clamp((x - e0) / (e1 - e0), 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    private static uint Hash2(uint x, uint y)
    {
        uint h = x * 0x9E3779B1u ^ y * 0x85EBCA77u;
        h ^= h >> 15;
        h *= 0x2C1B3C6Du;
        h ^= h >> 12;
        return h;
    }
}
