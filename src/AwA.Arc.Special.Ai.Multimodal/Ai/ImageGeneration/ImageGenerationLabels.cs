using System;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="ImageGeneration"/> shows or announces, in English by default. Replace the whole object to localize
/// or reword; text with numbers comes from format functions. Image numbers start at 1.
/// Mirrors official <c>TKCode.Arc.ImageGenerationLabels</c> 1:1.
/// </summary>
public sealed class ImageGenerationLabels
{
    /// <summary>The English defaults.</summary>
    public static ImageGenerationLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static ImageGenerationLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static ImageGenerationLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static ImageGenerationLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new ImageGenerationLabels
        {
            Placeholder = ArcLocalization.Text(localization, "arc.ImageGeneration.Placeholder", d.Placeholder),
            Prompt = ArcLocalization.Text(localization, "arc.ImageGeneration.Prompt", d.Prompt),
            Models = ArcLocalization.Text(localization, "arc.ImageGeneration.Models", d.Models),
            AspectRatios = ArcLocalization.Text(localization, "arc.ImageGeneration.AspectRatios", d.AspectRatios),
            Generate = ArcLocalization.Text(localization, "arc.ImageGeneration.Generate", d.Generate),
            Stop = ArcLocalization.Text(localization, "arc.ImageGeneration.Stop", d.Stop),
            Upscale = ArcLocalization.Text(localization, "arc.ImageGeneration.Upscale", d.Upscale),
            Upscaling = ArcLocalization.Text(localization, "arc.ImageGeneration.Upscaling", d.Upscaling),
            Upscaled = ArcLocalization.Text(localization, "arc.ImageGeneration.Upscaled", d.Upscaled),
            Vary = ArcLocalization.Text(localization, "arc.ImageGeneration.Vary", d.Vary),
            Download = ArcLocalization.Text(localization, "arc.ImageGeneration.Download", d.Download),
            Saved = ArcLocalization.Text(localization, "arc.ImageGeneration.Saved", d.Saved),
            Close = ArcLocalization.Text(localization, "arc.ImageGeneration.Close", d.Close),
            Suggestions = ArcLocalization.Text(localization, "arc.ImageGeneration.Suggestions", d.Suggestions),
            Failed = ArcLocalization.Text(localization, "arc.ImageGeneration.Failed", d.Failed),
            Stopped = ArcLocalization.Text(localization, "arc.ImageGeneration.Stopped", d.Stopped),
            Retry = ArcLocalization.Text(localization, "arc.ImageGeneration.Retry", d.Retry),
            Simulated = ArcLocalization.Text(localization, "arc.ImageGeneration.Simulated", d.Simulated),
            Image = (number, description) => string.IsNullOrEmpty(description)
                ? ArcLocalization.Text(localization, "arc.ImageGeneration.Image", "Image {0}", number)
                : ArcLocalization.Text(localization, "arc.ImageGeneration.ImageWithDescription", "Image {0}, {1}", number, description),
            ImageRunning = number => ArcLocalization.Text(localization, "arc.ImageGeneration.ImageRunning", "Image {0}, generating", number),
            ImageFailed = number => ArcLocalization.Text(localization, "arc.ImageGeneration.ImageFailed", "Image {0} failed, press to retry", number),
            ImageStopped = number => ArcLocalization.Text(localization, "arc.ImageGeneration.ImageStopped", "Image {0} stopped, press to retry", number),
            Empty = ArcLocalization.Text(localization, "arc.ImageGeneration.Empty", d.Empty),
            InProgress = ArcLocalization.Text(localization, "arc.ImageGeneration.InProgress", d.InProgress),
            Seed = ArcLocalization.Text(localization, "arc.ImageGeneration.Seed", d.Seed),
            Generating = (count, model) => ArcLocalization.Text(localization, "arc.ImageGeneration.Generating", "Generating {0} images with {1}", count, model),
            Ready = (done, total) => done == total
                ? ArcLocalization.Text(localization, "arc.ImageGeneration.ReadyAll", "{0} images ready, pick one", done)
                : ArcLocalization.Text(localization, "arc.ImageGeneration.Ready", "{0} of {1} images ready", done, total),
            StoppedStatus = (done, total) => ArcLocalization.Text(localization, "arc.ImageGeneration.StoppedStatus", "Stopped, {0} of {1} finished", done, total),
            Selected = (number, width, height) => ArcLocalization.Text(localization, "arc.ImageGeneration.Selected", "Image {0} · {1} × {2}", number, width, height),
            UpscalingStatus = number => ArcLocalization.Text(localization, "arc.ImageGeneration.UpscalingStatus", "Upscaling image {0}", number),
            UpscaledStatus = (number, width, height) => ArcLocalization.Text(localization, "arc.ImageGeneration.UpscaledStatus", "Image {0} upscaled to {1} × {2}", number, width, height),
            FailedStatus = number => ArcLocalization.Text(localization, "arc.ImageGeneration.FailedStatus", "Image {0} failed", number),
            UpscaleFailed = number => ArcLocalization.Text(localization, "arc.ImageGeneration.UpscaleFailed", "Upscaling image {0} failed", number),
            Downloaded = number => ArcLocalization.Text(localization, "arc.ImageGeneration.Downloaded", "Downloaded image {0}", number),
        };
    }

    /// <summary>The prompt field's placeholder.</summary>
    public string Placeholder { get; init; } = "Describe the image you want";

    /// <summary>The prompt field's accessible name.</summary>
    public string Prompt { get; init; } = "Prompt";

    /// <summary>The accessible name of the model chips.</summary>
    public string Models { get; init; } = "Model";

    /// <summary>The accessible name of the aspect chips.</summary>
    public string AspectRatios { get; init; } = "Aspect ratio";

    /// <summary>The Generate button.</summary>
    public string Generate { get; init; } = "Generate";

    /// <summary>The Generate button while images are being made.</summary>
    public string Stop { get; init; } = "Stop";

    /// <summary>The Upscale button.</summary>
    public string Upscale { get; init; } = "Upscale";

    /// <summary>The Upscale button while the image is upscaled.</summary>
    public string Upscaling { get; init; } = "Upscaling";

    /// <summary>The Upscale button once the image is upscaled.</summary>
    public string Upscaled { get; init; } = "Upscaled";

    /// <summary>The Vary button.</summary>
    public string Vary { get; init; } = "Vary";

    /// <summary>The Download button.</summary>
    public string Download { get; init; } = "Download";

    /// <summary>The Download button for a moment after a download.</summary>
    public string Saved { get; init; } = "Saved";

    /// <summary>The button that closes the expanded image.</summary>
    public string Close { get; init; } = "Back to all images";

    /// <summary>The line above the suggestions in the empty grid.</summary>
    public string Suggestions { get; init; } = "Try a prompt";

    /// <summary>The current progress label in the large preview.</summary>
    public string InProgress { get; init; } = "Generating";

    /// <summary>Prefix for the identifier of a generation seed.</summary>
    public string Seed { get; init; } = "seed";

    /// <summary>A tile that failed.</summary>
    public string Failed { get; init; } = "Failed";

    /// <summary>A tile that was stopped.</summary>
    public string Stopped { get; init; } = "Stopped";

    /// <summary>The hint under a failed or stopped tile (pressing it tries again).</summary>
    public string Retry { get; init; } = "Retry";

    /// <summary>Added to announcements while the built-in simulation makes the images.</summary>
    public string Simulated { get; init; } = "Simulated results";

    /// <summary>A finished tile's name, from its number and the image's description.</summary>
    public Func<int, string?, string> Image { get; init; } =
        static (number, description) => string.IsNullOrEmpty(description) ? $"Image {number}" : $"Image {number}, {description}";

    /// <summary>A running tile's name, from its number.</summary>
    public Func<int, string> ImageRunning { get; init; } = static number => $"Image {number}, generating";

    /// <summary>A failed tile's name, from its number.</summary>
    public Func<int, string> ImageFailed { get; init; } = static number => $"Image {number} failed, press to retry";

    /// <summary>A stopped tile's name, from its number.</summary>
    public Func<int, string> ImageStopped { get; init; } = static number => $"Image {number} stopped, press to retry";

    /// <summary>The footer before the first generation.</summary>
    public string Empty { get; init; } = "Write a prompt or pick one to start";

    /// <summary>The footer and the announcement while a batch runs, from the number of images and the model's name.</summary>
    public Func<int, string, string> Generating { get; init; } = static (count, model) => $"Generating {count} images with {model}";

    /// <summary>The footer and the announcement of a finished batch, from the images that finished and the batch's size.</summary>
    public Func<int, int, string> Ready { get; init; } =
        static (done, total) => done == total ? $"{done} images ready, pick one" : $"{done} of {total} images ready";

    /// <summary>The footer of a stopped batch, from the images that finished and the batch's size.</summary>
    public Func<int, int, string> StoppedStatus { get; init; } = static (done, total) => $"Stopped, {done} of {total} finished";

    /// <summary>The footer with an image picked, from its number, width and height.</summary>
    public Func<int, int, int, string> Selected { get; init; } = static (number, width, height) => $"Image {number} · {width} × {height}";

    /// <summary>The footer and the announcement while an image is upscaled, from its number.</summary>
    public Func<int, string> UpscalingStatus { get; init; } = static number => $"Upscaling image {number}";

    /// <summary>The footer and the announcement once an image is upscaled, from its number, width and height.</summary>
    public Func<int, int, int, string> UpscaledStatus { get; init; } =
        static (number, width, height) => $"Image {number} upscaled to {width} × {height}";

    /// <summary>The announcement of a tile that failed, from its number.</summary>
    public Func<int, string> FailedStatus { get; init; } = static number => $"Image {number} failed";

    /// <summary>The announcement of an upscale that failed, from the image's number.</summary>
    public Func<int, string> UpscaleFailed { get; init; } = static number => $"Upscaling image {number} failed";

    /// <summary>The announcement of a download, from the image's number.</summary>
    public Func<int, string> Downloaded { get; init; } = static number => $"Downloaded image {number}";
}
