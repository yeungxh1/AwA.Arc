using System;
using System.Threading;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Presentation of the four variations in an image generation batch.</summary>
public enum ImageGenerationLayout
{
    /// <summary>Four equally sized tiles.</summary>
    Grid,
    /// <summary>One large preview with a strip of selectable thumbnails below.</summary>
    Filmstrip,
}

/// <summary>Selectable image generation model option offered as a chip on <see cref="ImageGeneration"/>.</summary>
public sealed record ImageGenerationModel(string Id, string Name, string? Detail = null)
{
    /// <summary>
    /// Optional 16 px SVG mark (24 × 24 stroked glyph). When <see langword="null"/>, the chip draws the first letter of
    /// <see cref="Name"/> as a monogram.
    /// </summary>
    public SvgDocument? Mark { get; init; }
}

/// <summary>Selectable output aspect ratio option offered as a chip on <see cref="ImageGeneration"/>.</summary>
public sealed record ImageGenerationAspect(string Id, string Label, float Ratio)
{
    /// <summary>Explicit pixel width a generation returns. When 0 or less, derived from <see cref="Ratio"/>.</summary>
    public int Width { get; init; }

    /// <summary>Explicit pixel height a generation returns. When 0 or less, derived from <see cref="Ratio"/>.</summary>
    public int Height { get; init; }

    /// <summary>Creates an aspect option from explicit pixel dimensions.</summary>
    public static ImageGenerationAspect FromSize(string id, string label, int width, int height)
    {
        int w = Math.Max(1, width);
        int h = Math.Max(1, height);
        return new ImageGenerationAspect(id, label, (float)w / h) { Width = w, Height = h };
    }

    /// <summary>Resolves the effective output pixel width.</summary>
    public int EffectiveWidth => ResolvePixelSize().Width;

    /// <summary>Resolves the effective output pixel height.</summary>
    public int EffectiveHeight => ResolvePixelSize().Height;

    /// <summary>Height divided by width (matches official <c>TKCode.Arc.ImageGenerationGrid</c> ratio convention).</summary>
    public double HeightOverWidth
    {
        get
        {
            if (Width > 0 && Height > 0)
            {
                return (double)Height / Width;
            }
            float r = float.IsFinite(Ratio) && Ratio > 0.05f ? Ratio : 1f;
            return 1.0 / r;
        }
    }

    /// <summary>Resolves the effective pixel width and height for this aspect ratio.</summary>
    public (int Width, int Height) ResolvePixelSize()
    {
        if (Width > 0 && Height > 0)
        {
            return (Width, Height);
        }

        float r = float.IsFinite(Ratio) && Ratio > 0.05f ? Ratio : 1f;
        // Standard canonical resolutions for common ratios
        if (MathF.Abs(r - 1f) < 0.01f) return (1024, 1024);
        if (MathF.Abs(r - 0.8f) < 0.01f) return (896, 1120);
        if (MathF.Abs(r - (16f / 9f)) < 0.02f) return (1344, 756);
        if (MathF.Abs(r - (4f / 3f)) < 0.02f) return (1152, 864);
        if (MathF.Abs(r - (3f / 4f)) < 0.02f) return (864, 1152);

        double area = 1024.0 * 1024.0;
        int w = Math.Max(64, (int)Math.Round(Math.Sqrt(area * r) / 8.0) * 8);
        int h = Math.Max(64, (int)Math.Round(Math.Sqrt(area / r) / 8.0) * 8);
        return (w, h);
    }
}

/// <summary>Generated artwork variant displayed in <see cref="ImageGeneration"/>.</summary>
public sealed record ImageGenerationImage(
    string Id,
    string Prompt,
    string ModelName,
    string AspectLabel,
    int Seed,
    bool IsUpscaled = false)
{
    /// <summary>The rasterized bitmap drawn cropped-to-cover inside the tile (optional for custom metadata-only images).</summary>
    public Bitmap? Source { get; init; }

    /// <summary>Accessible description of what the image depicts; defaults to <see cref="Prompt"/>.</summary>
    public string? Description { get; init; }

    /// <summary>Creates a caller-owned, cover-cropped raster at the declared output dimensions.</summary>
    public Bitmap? RenderOutput()
    {
        if (Source is not { IsDisposed: false } source || Width <= 0 || Height <= 0) return null;
        var crop = ImageRevealChain.CoverCrop(new Size(source.Width, source.Height), Width / (double)Height);
        if (Width <= crop.Width && Height <= crop.Height)
            return ImageRevealChain.ResampleArea(source, crop, Width, Height);
        using var original = ImageRevealChain.ResampleArea(source, crop, Math.Max(1, (int)crop.Width), Math.Max(1, (int)crop.Height));
        return ImageRevealChain.UpscaleBilinear(original, Width, Height);
    }

    /// <summary>Optional elapsed generation time, displayed alongside the seed.</summary>
    public TimeSpan? Duration { get; init; }

    /// <summary>Real pixel width of the image, shown in the footer and used in the download file name.</summary>
    public int Width { get; init; } = 1024;

    /// <summary>Real pixel height of the image, shown in the footer and used in the download file name.</summary>
    public int Height { get; init; } = 1024;

    /// <summary>Effective accessible description (<see cref="Description"/> or <see cref="Prompt"/>).</summary>
    public string EffectiveDescription => !string.IsNullOrEmpty(Description) ? Description : Prompt;
}

/// <summary>Request passed to <see cref="ImageGeneration.Generator"/> for one tile of a batch.</summary>
public sealed class ImageGenerationRequest
{
    /// <summary>The trimmed prompt text.</summary>
    public string Prompt { get; init; } = string.Empty;

    /// <summary>The selected model.</summary>
    public required ImageGenerationModel Model { get; init; }

    /// <summary>The selected aspect ratio.</summary>
    public required ImageGenerationAspect Aspect { get; init; }

    /// <summary>The tile index, 0 to 3.</summary>
    public int Index { get; init; }

    /// <summary>Zero-based number of the batch. Retrying a tile preserves this value.</summary>
    public int Batch { get; init; }

    /// <summary>The reference image Vary started from, or <see langword="null"/> for Generate.</summary>
    public ImageGenerationImage? VariationOf { get; init; }
}

/// <summary>Progress and cancellation handle handed to a generator or upscaler.</summary>
public sealed class ImageGenerationContext
{
    private readonly Action<double, Bitmap?> _report;

    internal ImageGenerationContext(CancellationToken cancellationToken, Action<double, Bitmap?> report)
    {
        CancellationToken = cancellationToken;
        _report = report;
    }

    /// <summary>Cancelled when the user presses Stop, closes the expanded image, or starts a new batch.</summary>
    public CancellationToken CancellationToken { get; }

    /// <summary>
    /// Reports progress from 0 to 1, optionally with a preview <see cref="Bitmap"/> the 5-level pixel mosaic resolves from.
    /// Without reports, the tile estimates progress smoothly so the ring is never frozen.
    /// </summary>
    public void ReportProgress(double progress, Bitmap? preview = null)
    {
        _report(progress, preview);
    }
}

/// <summary>Payload describing a tile selection change in <see cref="ImageGeneration"/>.</summary>
public sealed record ImageGenerationSelectionChangedEventArgs(ImageGenerationImage? Image, int Index);

/// <summary>Payload describing a download request in <see cref="ImageGeneration"/>.</summary>
public sealed record ImageGenerationDownloadEventArgs(ImageGenerationImage Image, int Index, string FileName);

/// <summary>Lifecycle state of a single tile inside <see cref="ImageGeneration"/>.</summary>
public enum ImageGenerationTileState
{
    Idle,
    Running,
    Done,
    Failed,
    Stopped,
}
