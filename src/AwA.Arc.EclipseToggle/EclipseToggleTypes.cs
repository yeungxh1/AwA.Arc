using System;

namespace AwA.Arc.EclipseToggle;

/// <summary>Display presentation mode for <see cref="EclipseToggle"/>.</summary>
public enum EclipseToggleMode
{
    /// <summary>
    /// Full cinematic stage matching the reference showcase: dynamic atmospheric sky backdrop,
    /// wide radial solar wash, full-stage twinkling starfield, and full-viewport swirling spiral vortex.
    /// </summary>
    Stage = 0,

    /// <summary>
    /// Standalone toggle control sized around the recessed pill track with transparent exterior
    /// (optional overflowing corona and vortex particles around the pill).
    /// </summary>
    Compact = 1,
}

/// <summary>Immutable state snapshot reported by <see cref="EclipseToggle"/>.</summary>
public readonly record struct EclipseToggleState(
    bool IsDark,
    double Progress,
    double SkyDarkness,
    double SunriseWarmth,
    double CoronaIntensity,
    int ActiveParticleCount);

/// <summary>Shared geometric ratios, colors, and defaults for <see cref="EclipseToggle"/>.</summary>
public static class EclipseToggleDefaults
{
    public const string DefaultLabel = "Dark / light solar eclipse toggle";

    /// <summary>Exact pill track aspect ratio (Width / Height) measured from the reference showcase.</summary>
    public const float TrackAspectRatio = 2.06f;

    /// <summary>Default stage canvas width (4:3 aspect ratio matching 2304x1728 reference).</summary>
    public const float DefaultStageWidth = 640f;

    /// <summary>Default stage canvas height (4:3 aspect ratio matching 2304x1728 reference).</summary>
    public const float DefaultStageHeight = 480f;

    /// <summary>Default track height fraction inside Stage mode (692 / 1728 = 0.400).</summary>
    public const float StageTrackHeightRatio = 0.400f;

    /// <summary>Default compact toggle track width.</summary>
    public const float DefaultCompactTrackWidth = 148f;

    /// <summary>Default compact toggle track height.</summary>
    public const float DefaultCompactTrackHeight = 72f;

    /// <summary>Moon diameter relative to track height (606 / 692 = 0.876).</summary>
    public const float MoonDiameterRatio = 0.876f;

    /// <summary>Sun diameter relative to track height (572 / 692 = 0.827).</summary>
    public const float SunDiameterRatio = 0.827f;

    /// <summary>Moon horizontal center offset from track outer edge relative to track height (concentric with endcap).</summary>
    public const float EndcapCenterRatio = 0.500f;
}
