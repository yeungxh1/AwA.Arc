using System;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word <see cref="ImageReveal"/> shows or says, in English by default. Replace the whole object to localize or
/// reword; the counts are format functions. <see cref="ImageReveal.QueueLabel"/> and <see cref="ImageReveal.ErrorMessage"/>
/// override the queued chip and the error message for one job.
/// </summary>
public sealed class ImageRevealLabels
{
    /// <summary>The English defaults.</summary>
    public static ImageRevealLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static ImageRevealLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static ImageRevealLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static ImageRevealLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new ImageRevealLabels
        {
            Queued = ArcLocalization.Text(localization, "arc.ImageReveal.Queued", d.Queued),
            Decoding = ArcLocalization.Text(localization, "arc.ImageReveal.Decoding", d.Decoding),
            Generating = ArcLocalization.Text(localization, "arc.ImageReveal.Generating", d.Generating),
            Done = ArcLocalization.Text(localization, "arc.ImageReveal.Done", d.Done),
            Failed = ArcLocalization.Text(localization, "arc.ImageReveal.Failed", d.Failed),
            Retry = ArcLocalization.Text(localization, "arc.ImageReveal.Retry", d.Retry),
            Replay = ArcLocalization.Text(localization, "arc.ImageReveal.Replay", d.Replay),
            Pause = ArcLocalization.Text(localization, "arc.ImageReveal.Pause", d.Pause),
            Resume = ArcLocalization.Text(localization, "arc.ImageReveal.Resume", d.Resume),
            GeneratedImage = ArcLocalization.Text(localization, "arc.ImageReveal.GeneratedImage", d.GeneratedImage),
            GeneratingImage = ArcLocalization.Text(localization, "arc.ImageReveal.GeneratingImage", d.GeneratingImage),
            ImageReady = ArcLocalization.Text(localization, "arc.ImageReveal.ImageReady", d.ImageReady),
            NoImage = ArcLocalization.Text(localization, "arc.ImageReveal.NoImage", d.NoImage),
            Idle = ArcLocalization.Text(localization, "arc.ImageReveal.Idle", d.Idle),
            Simulated = ArcLocalization.Text(localization, "arc.ImageReveal.Simulated", d.Simulated),
            Count = (step, total) => ArcLocalization.Text(localization, "arc.ImageReveal.Count", "{0} / {1}", step, total),
            StepOf = (step, total) => ArcLocalization.Text(localization, "arc.ImageReveal.StepOf", "Step {0} of {1}", step, total),
        };
    }

    /// <summary>The chip while queued.</summary>
    public string Queued { get; init; } = "Queued";

    /// <summary>The chip after the last simulated step, before the full image appears.</summary>
    public string Decoding { get; init; } = "Decoding";

    /// <summary>The pill's label while generating (sizes Medium and Large).</summary>
    public string Generating { get; init; } = "Generating";

    /// <summary>The pill's label once the image has resolved, beside the check.</summary>
    public string Done { get; init; } = "Done";

    /// <summary>The message of the error state when <see cref="ImageReveal.ErrorMessage"/> is not set.</summary>
    public string Failed { get; init; } = "Generation failed";

    /// <summary>The Retry button in the error state.</summary>
    public string Retry { get; init; } = "Retry";

    /// <summary>The Replay button when optional transport controls are shown.</summary>
    public string Replay { get; init; } = "Replay";

    /// <summary>The Pause button when optional transport controls are shown.</summary>
    public string Pause { get; init; } = "Pause";

    /// <summary>The Resume button when optional transport controls are shown.</summary>
    public string Resume { get; init; } = "Resume";

    /// <summary>The image's name once done when <see cref="ImageReveal.AltText"/> is not set.</summary>
    public string GeneratedImage { get; init; } = "Generated image";

    /// <summary>The canvas name and the announcement while generating.</summary>
    public string GeneratingImage { get; init; } = "Generating image";

    /// <summary>The announcement once the image has resolved.</summary>
    public string ImageReady { get; init; } = "Image ready";

    /// <summary>The canvas's name while it has nothing to show (no status, generator, image or simulation).</summary>
    public string NoImage { get; init; } = "No image";

    /// <summary>The canvas's name while explicitly idle.</summary>
    public string Idle { get; init; } = "Idle";

    /// <summary>Appended to announcements while the control plays a <see cref="ImageReveal.Simulation"/>.</summary>
    public string Simulated { get; init; } = "simulated";

    /// <summary>The step count in the pill, from the step and the total: "18 / 30".</summary>
    public Func<int, int, string> Count { get; init; } = static (step, total) => step + " / " + total;

    /// <summary>The progress bar's spoken value, from the step and the total: "Step 18 of 30".</summary>
    public Func<int, int, string> StepOf { get; init; } = static (step, total) => "Step " + step + " of " + total;
}
