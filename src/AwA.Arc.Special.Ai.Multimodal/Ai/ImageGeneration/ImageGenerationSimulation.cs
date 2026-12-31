using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Paints a picture for an <see cref="ImageGenerationSimulation"/>: <paramref name="width"/> × <paramref name="height"/>
/// opaque BGRA bytes, row by row (<c>width × height × 4</c>). The same prompt and seed always paint the same picture.
/// </summary>
public delegate byte[] ImageGenerationPainter(string prompt, uint seed, int width, int height);

/// <summary>
/// Built-in generator and upscaler played by <see cref="ImageGeneration"/> when no external
/// <see cref="ImageGeneration.Generator"/> is supplied. Mirrors official <c>TKCode.Arc.ImageGenerationSimulation</c> 1:1,
/// with deterministic <see cref="Seed"/>, <see cref="PaintSize"/>, <see cref="Curve"/>, <see cref="Hash"/>, and
/// pre-baked <see cref="Bitmap"/> + <see cref="ImageGenerationMosaic"/> registration.
/// </summary>
public sealed class ImageGenerationSimulation
{
    /// <summary>The long edge of a painted preview picture in pixels (upscale doubles it to 640).</summary>
    public const int SampleEdge = 320;

    /// <summary>Default prompt used when the card has no explicit <see cref="ImageGeneration.Prompt"/>.</summary>
    public const string DefaultPrompt = "A quiet mountain lake at golden hour, mist over the water, pines on the far shore, soft film grain";

    /// <summary>Default 3 built-in models with 16 px SVG marks.</summary>
    public static IReadOnlyList<ImageGenerationModel> DefaultModels { get; } =
    [
        new("flux-pro", "Flux 1.1 Pro", "Fast · Sharp") { Mark = ArcIcons.Sparkles },
        new("gpt-image", "GPT Image 1", "Photoreal") { Mark = ArcIcons.Palette },
        new("imagen-4", "Imagen 4", "Editorial") { Mark = ArcIcons.Zap },
    ];

    /// <summary>Default 3 starter prompt suggestions displayed in the empty grid.</summary>
    public static IReadOnlyList<string> DefaultSuggestions { get; } =
    [
        "A ceramic coffee cup on a sunlit windowsill, soft morning shadows",
        "A neon city street after rain at night, reflections on the asphalt",
        "A cosy pastel reading nook with an arched window and a plant",
    ];

    private readonly ConditionalWeakTable<ImageGenerationImage, SampleInfo> _samples = new();

    /// <summary>Creates a ready-to-use simulation preloaded with the default prompt, models, suggestions, and OKLCH painter.</summary>
    public static ImageGenerationSimulation CreateDefault() => new()
    {
        Prompt = DefaultPrompt,
        Models = DefaultModels,
        Suggestions = DefaultSuggestions,
        Painter = ImageGenerationArtwork.Paint,
    };

    /// <summary>The prompt the card starts with while its own <see cref="ImageGeneration.Prompt"/> is null.</summary>
    public string? Prompt { get; set; }

    /// <summary>The models on offer (the card's own <see cref="ImageGeneration.Models"/> take precedence).</summary>
    public IReadOnlyList<ImageGenerationModel>? Models { get; set; }

    /// <summary>The suggestions offered in the empty grid (the card's own <see cref="ImageGeneration.Suggestions"/> take precedence).</summary>
    public IReadOnlyList<string>? Suggestions { get; set; }

    /// <summary>Optional local stills for a photographic batch, one per variation. No network requests.</summary>
    public IReadOnlyList<ImageRevealSimulationPicture>? Pictures { get; set; }

    /// <summary>Zero-based tile to fail on the first attempt of each batch. Retries succeed.</summary>
    public int? FailIndex { get; set; }

    private ImageRevealSimulationPicture? Picture(ImageGenerationRequest request) =>
        Pictures is { Count: > 0 } pictures && request.Index >= 0 ? pictures[request.Index % pictures.Count] : null;

    private static (uint Seed, double Duration) PhotoTiming(ImageGenerationRequest request) =>
        ((uint)(426122 + (request.Batch * ImageGeneration.BatchSize + request.Index) * 7919), 4.7 + request.Index * .4);

    /// <summary>Paints the pictures; null produces images without a bitmap preview.</summary>
    public ImageGenerationPainter? Painter { get; set; }

    /// <summary>Generates one image asynchronously, reporting progress over 2.0–2.9 seconds.</summary>
    public async Task<ImageGenerationImage> Generate(ImageGenerationRequest request, ImageGenerationContext context)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(context);
        var token = context.CancellationToken;
        if (Picture(request) is { } photo)
        {
            var (photoSeed, seconds) = PhotoTiming(request);
            long began = Stopwatch.GetTimestamp();
            while (true)
            {
                token.ThrowIfCancellationRequested();
                double t = Stopwatch.GetElapsedTime(began).TotalSeconds / seconds;
                if (t >= 1) break;
                context.ReportProgress(Curve(t, photoSeed), photo.Image);
                await Task.Delay(40, token).ConfigureAwait(false);
            }
            context.ReportProgress(1, photo.Image);
            return CreateResultImage(request, photoSeed, photo.Image, null);
        }
        uint seed = Seed(request);
        string prompt = request.Prompt;
        ImageGenerationPainter? painter = Painter;
        var (aspectW, aspectH) = request.Aspect.ResolvePixelSize();
        var (width, height) = PaintSize(aspectW, aspectH, SampleEdge);

        Task<byte[]?> paint = Task.Run(() => painter?.Invoke(prompt, seed, width, height), token);
        double duration = DurationFor(seed);
        long start = Stopwatch.GetTimestamp();
        Bitmap? preview = null;
        context.ReportProgress(0.0);

        while (true)
        {
            await Task.Delay(40, token).ConfigureAwait(false);
            if (preview is null && paint.IsCompleted)
            {
                byte[]? first = await paint.ConfigureAwait(false);
                preview = first is not null ? CreateBitmap(first, width, height) : null;
            }
            double t = Stopwatch.GetElapsedTime(start).TotalSeconds / duration;
            if (t >= 1.0)
            {
                break;
            }
            context.ReportProgress(Curve(t, seed), preview);
        }

        if (preview is null)
        {
            byte[]? pixels = await paint.ConfigureAwait(false);
            preview = pixels is not null ? CreateBitmap(pixels, width, height) : null;
        }
        context.ReportProgress(1.0, preview);
        await Task.Delay(140, token).ConfigureAwait(false);

        return CreateResultImage(request, seed, preview, painter);
    }

    /// <summary>Upscales an image 2× asynchronously over ~1.9 seconds (re-painting at twice the detail when painted by this simulation).</summary>
    public async Task<ImageGenerationImage> Upscale(ImageGenerationImage image, ImageGenerationContext context)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(context);
        var token = context.CancellationToken;

        Task<byte[]?>? paint = null;
        int width = 0;
        int height = 0;
        if (_samples.TryGetValue(image, out SampleInfo? info) && image.Source is { IsDisposed: false } source)
        {
            (width, height) = PaintSize(source.Width, source.Height, SampleEdge * 2);
            paint = Task.Run(() => (byte[]?)info.Painter(info.Prompt, info.Seed, width, height), token);
        }

        const double duration = 1.9;
        long start = Stopwatch.GetTimestamp();
        context.ReportProgress(0.0);
        while (true)
        {
            await Task.Delay(40, token).ConfigureAwait(false);
            double t = Stopwatch.GetElapsedTime(start).TotalSeconds / duration;
            if (t >= 1.0)
            {
                break;
            }
            context.ReportProgress(UpscaleCurve(t));
        }

        Bitmap? upscaled = paint is null
            ? image.Source
            : (await paint.ConfigureAwait(false) is { } pixels ? CreateBitmap(pixels, width, height) : null) ?? image.Source;
        context.ReportProgress(1.0);

        return CreateUpscaledImage(image, upscaled, info);
    }

    /// <summary>Synchronous fast-path helper used by <see cref="ImageGeneration"/>'s deterministic <see cref="AwAUI.UI.UIClock"/> simulation.</summary>
    internal (uint Seed, double Duration, Bitmap? Preview) PrepareSimulatedTile(ImageGenerationRequest request)
    {
        if (Picture(request) is { } photo)
        {
            var (photoSeed, seconds) = PhotoTiming(request);
            return (photoSeed, seconds - ImageGenerationTileEngine.FinishBeatSeconds, photo.Image);
        }
        uint seed = Seed(request);
        double duration = DurationFor(seed);
        var (aspectW, aspectH) = request.Aspect.ResolvePixelSize();
        var (width, height) = PaintSize(aspectW, aspectH, SampleEdge);
        Bitmap? preview = null;
        if (Painter is { } painter)
        {
            byte[] pixels = painter(request.Prompt, seed, width, height);
            preview = CreateBitmap(pixels, width, height);
        }
        return (seed, duration, preview);
    }

    /// <summary>Builds the final <see cref="ImageGenerationImage"/> for a simulated tile and caches its upscale recipe.</summary>
    internal ImageGenerationImage CreateResultImage(
        ImageGenerationRequest request,
        uint seed,
        Bitmap? preview,
        ImageGenerationPainter? painter)
    {
        var (aspectW, aspectH) = request.Aspect.ResolvePixelSize();
        var image = new ImageGenerationImage(
            Id: "simulated-" + seed.ToString("x8"),
            Prompt: request.Prompt,
            ModelName: request.Model.Name,
            AspectLabel: request.Aspect.Label,
            Seed: (int)(seed & 0x7FFFFFFFu),
            IsUpscaled: false)
        {
            Source = preview,
            Description = Picture(request)?.AltText ?? request.Prompt,
            Duration = Picture(request) is not null ? TimeSpan.FromSeconds(PhotoTiming(request).Duration) : null,
            Width = aspectW,
            Height = aspectH,
        };
        if (painter is not null && Picture(request) is null)
        {
            _samples.AddOrUpdate(image, new SampleInfo(painter, request.Prompt, seed));
        }
        return image;
    }

    /// <summary>Synchronous fast-path helper used by <see cref="ImageGeneration"/>'s deterministic <see cref="AwAUI.UI.UIClock"/> upscale.</summary>
    internal ImageGenerationImage PaintUpscaledSync(ImageGenerationImage image)
    {
        Bitmap? upscaled = image.Source;
        if (_samples.TryGetValue(image, out SampleInfo? info) && image.Source is { IsDisposed: false } source)
        {
            var (width, height) = PaintSize(source.Width, source.Height, SampleEdge * 2);
            byte[] pixels = info.Painter(info.Prompt, info.Seed, width, height);
            upscaled = CreateBitmap(pixels, width, height) ?? image.Source;
        }
        return CreateUpscaledImage(image, upscaled, info);
    }

    private ImageGenerationImage CreateUpscaledImage(ImageGenerationImage image, Bitmap? upscaled, SampleInfo? info)
    {
        int w = image.Width > 0 ? image.Width * 2 : 2048;
        int h = image.Height > 0 ? image.Height * 2 : 2048;
        var result = image with
        {
            Id = image.Id + "-2x",
            IsUpscaled = true,
            Source = upscaled,
            Width = w,
            Height = h,
        };
        if (info is not null)
        {
            _samples.AddOrUpdate(result, info);
        }
        return result;
    }

    /// <summary>Duration in seconds for a simulated tile (2.0–2.9 s, deterministic per seed).</summary>
    public static double DurationFor(uint seed) => 2.0 + (seed % 900u) / 1000.0;

    /// <summary>Upscale progress curve over normalized time <paramref name="t"/> (0..1).</summary>
    public static double UpscaleCurve(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return 1.0 - Math.Pow(1.0 - t, 1.4);
    }

    /// <summary>Deterministic seed from prompt, model id, tile index, and optional variation reference.</summary>
    public static uint Seed(ImageGenerationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        unchecked
        {
            uint seed = Hash(request.Prompt) * 31u + Hash(request.Model.Id);
            seed = seed * 31u + (uint)request.Index * 2654435761u;
            if (request.VariationOf is { } source)
            {
                seed ^= Hash(source.Id) * 40503u + 1u;
            }
            return seed;
        }
    }

    /// <summary>Computes the paint dimensions for a shape so the long edge equals <paramref name="edge"/> pixels.</summary>
    public static (int Width, int Height) PaintSize(int width, int height, int edge)
    {
        width = Math.Max(1, width);
        height = Math.Max(1, height);
        edge = Math.Max(1, edge);
        return width >= height
            ? (edge, Math.Max(1, (int)Math.Round(edge * (double)height / width)))
            : (Math.Max(1, (int)Math.Round(edge * (double)width / height)), edge);
    }

    /// <summary>Progress over time: slow start, steady middle, and one realistic short hesitation.</summary>
    public static double Curve(double t, uint seed)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        double eased = t < 0.5 ? 2.0 * t * t : 1.0 - Math.Pow(-2.0 * t + 2.0, 2.0) / 2.0;
        double pause = 0.45 + (seed % 200u) / 1000.0;
        double hesitation = 0.04 * Math.Exp(-Math.Pow((t - pause) / 0.06, 2.0));
        return Math.Clamp(eased * 0.97 - hesitation, 0.0, 0.99);
    }

    /// <summary>Converts opaque BGRA bytes into an <see cref="AwAUI.Graphics.Bitmap"/> and registers them for zero-readback mosaics.</summary>
    public static Bitmap? CreateBitmap(byte[] bgra, int width, int height)
    {
        if (bgra is null || width <= 0 || height <= 0 || bgra.Length < width * height * 4)
        {
            return null;
        }
        var bmp = new Bitmap(new PixelSize(width, height), PixelFormat.Bgra8888);
        int stride = width * 4;
        for (int y = 0; y < height; y++)
        {
            bgra.AsSpan(y * stride, stride).CopyTo(bmp.GetRow(y));
        }
        bmp.Invalidate();
        ImageGenerationMosaic.Register(bmp, bgra, width, height);
        return bmp;
    }

    /// <summary>Stable FNV-1a hash of a string so the same prompt and model always seed the same pictures.</summary>
    public static uint Hash(string text)
    {
        uint hash = 2166136261u;
        if (!string.IsNullOrEmpty(text))
        {
            for (int i = 0; i < text.Length; i++)
            {
                hash = (hash ^ text[i]) * 16777619u;
            }
        }
        return hash;
    }

    private sealed record SampleInfo(ImageGenerationPainter Painter, string Prompt, uint Seed);
}
