using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>Stepwise noise removal and tile decode for simulations with a decoding interval.</summary>
internal static class ImageRevealSampler
{
    // Every noise frame is a seeded window onto one immutable texture, shared by the entire batch.
    private const int Side = 256;
    private static readonly Lazy<Bitmap> s_noise = new(CreateNoise);

    private static Bitmap CreateNoise()
    {
        var bitmap = new Bitmap(new PixelSize(Side, Side), PixelFormat.Rgba8888);
        var random = new Random(1741);
        for (int y = 0; y < Side; y++)
        {
            var row = bitmap.GetRow(y);
            for (int x = 0; x < Side; x++)
            {
                for (int channel = 0; channel < 3; channel++)
                {
                    // Sum of four independent uniforms approximates a bell-shaped color distribution.
                    int value = random.Next(96) + random.Next(96) + random.Next(96) + random.Next(96) - 62;
                    row[4 * x + channel] = (byte)Math.Clamp(value, 0, 255);
                }
                row[4 * x + 3] = 255;
            }
        }
        bitmap.Invalidate();
        return bitmap;
    }

    private static Rect NoiseWindow(int seed, int step, Rect bounds)
    {
        int w = Math.Clamp((int)MathF.Round(bounds.Width / 6f), 8, Side / 2);
        int h = Math.Clamp((int)MathF.Round(bounds.Height / 6f), 8, Side / 2);
        uint offset = unchecked((uint)seed * 0x85ebca77u + (uint)step * 0x9e3779b9u);
        return new Rect((offset & 65535) % (Side - w), (offset >> 16) % (Side - h), w, h);
    }

    public static void Draw(DrawingContext dc, Rect bounds, ImageRevealChain chain, ImageRevealEngine pose,
        int seed, int steps, bool full)
    {
        int total = steps > 0 ? steps : 30;
        int step = pose.StepOf(total);
        float progress = (float)step / total;
        float opacity = (float)Math.Min(1, pose.SamplingTime / 0.12);
        var levels = chain.SoftBlurred;
        float level = progress * levels.Length;
        int index = (int)level;
        Bitmap prediction = index == levels.Length ? chain.Near : levels[index];
        dc.DrawImage(prediction, new Rect(0, 0, prediction.Width, prediction.Height), bounds, ImageSampling.Linear, opacity);
        if (level > index)
        {
            var next = index + 1 == levels.Length ? chain.Near : levels[index + 1];
            dc.DrawImage(next, new Rect(0, 0, next.Width, next.Height), bounds, ImageSampling.Linear, opacity * (level - index));
        }

        if (pose.Decoding)
        {
            DrawDecode(dc, bounds, chain, (float)pose.DecodeProgress, full);
            return;
        }

        float noise = opacity * MathF.Pow(1f - progress, 1.65f);
        if (noise <= 0.001f) return;
        int frame = full ? step : 0;
        float mix = frame == 0 ? 1f : (float)Math.Clamp((pose.SamplingTime - (step - 0.5) * pose.SampleSeconds / total) / 0.035, 0, 1);
        float alpha = noise * mix;
        if (mix < 1)
        {
            // Account for source-over so the prediction stays at the same opacity between steps.
            float previous = (noise - alpha) / (1f - alpha);
            dc.DrawImage(s_noise.Value, NoiseWindow(seed, frame - 1, bounds), bounds, ImageSampling.Nearest, previous);
        }
        dc.DrawImage(s_noise.Value, NoiseWindow(seed, frame, bounds), bounds, ImageSampling.Nearest, alpha);
    }

    private static void DrawDecode(DrawingContext dc, Rect bounds, ImageRevealChain chain, float progress, bool full)
    {
        if (!full)
        {
            dc.DrawImage(chain.Source, chain.Crop, bounds, ImageSampling.Linear, progress);
            return;
        }

        int columns = Math.Clamp((int)MathF.Ceiling(bounds.Width / 80f), 2, 8);
        int rows = Math.Clamp((int)MathF.Ceiling(bounds.Height / 80f), 2, 8);
        int count = columns * rows;
        float cursor = progress * (count + 2);
        for (int i = 0; i < count && i < cursor; i++)
        {
            int x = i % columns, y = i / columns;
            float alpha = MathF.Min(1f, (cursor - i) / 3f);
            dc.DrawImage(chain.Source, Tile(chain.Crop, x, y, columns, rows), Tile(bounds, x, y, columns, rows), ImageSampling.Linear, alpha);
        }
    }

    private static Rect Tile(Rect rect, int x, int y, int columns, int rows)
    {
        float w = rect.Width / columns, h = rect.Height / rows;
        return new Rect(rect.X + x * w, rect.Y + y * h, w, h);
    }
}
