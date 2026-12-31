using System;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, typography, motion, and OKLCH palette tokens of <see cref="UpgradePrompt"/>
/// (1:1 port of official <c>TKCode.Arc.UpgradePromptToken</c>).
/// </summary>
internal static class UpgradePromptTokens
{
    // Card geometry
    public const float CardMaxWidth = 440f;
    public const float CardPadding = 24f;
    public const float NarrowCardPadding = 20f;
    public const float NarrowWidth = 420f;
    public const float SectionGap = 20f;

    // Header
    public const float BadgeSize = 36f;
    public const float BadgeRadius = 10f;
    public const float BadgeGlyphSize = 18f;
    public const float HeaderGap = 14f;
    public const float HeaderHeight = 68f; // 24px title + 4px gap + 40px 2-line description

    // Typography
    public const float TitleFontSize = 18f;
    public const float TitleLineHeight = 24f;
    public const float TitleLetterSpacing = -0.27f;
    public const float BodyFontSize = 14f;
    public const float BodyLineHeight = 20f;
    public const float SmallFontSize = 12f;
    public const float SmallLineHeight = 16f;

    // Meter
    public const float MeterHeight = 8f;
    public const float MeterGap = 8f;
    public const float StatusIconSize = 14f;
    public const float StatusGap = 6f;
    public const float MeterSurfaceHeight = 60f; // 20px label row + 8px gap + 8px bar + 8px gap + 16px status row

    // Price & billing toggle
    public const float PriceFontSize = 32f;
    public const float PriceHeight = 40f;
    public const float PeriodGap = 6f;
    public const float PriceToggleGap = 12f;
    public const float PriceSurfaceHeight = 62f; // 20px plan name + 2px gap + 40px price line
    public const float NoteSurfaceHeight = 34f;  // 2 reserved 16px lines + 2px breathing room
    public const float ToggleHeight = 32f;
    public const float TogglePadding = 2f;

    // Lists of unlocks and limits
    public const float RowHeight = 28f;
    public const float RowGap = 10f;
    public const float MarkTileSize = 28f;
    public const float MarkTileRadius = 8f;
    public const float MarkSize = 16f;
    public const float MarkGap = 12f;

    // Footer
    public const float ButtonGap = 10f;
    public const float CtaSurfaceHeight = 20f;

    // Motion timings (1:1 TKCode.Arc UpgradePromptParts / UpgradePrompt.Build)
    public const double PanelFadeOutSeconds = 0.100;
    public const double PanelFadeInSeconds = 0.160;
    public const double PanelReducedSeconds = 0.120;
    public const float PanelRisePx = 4f;

    public const double TextOutSeconds = 0.100;
    public const double TextInSeconds = 0.160;
    public const double TextReducedSeconds = 0.120;
    public const float TextRisePx = 2f;

    public const double BadgePopSeconds = 0.180;
    public const double SpinnerPeriodSeconds = 0.850;
    public const double ToneBlendSeconds = 0.220;

    /// <summary>The usage bar fill spring: visual duration 0.5s, no bounce (1:1 TKCode.Arc).</summary>
    public static readonly SpringSpec FillSpring = SpringSpec.FromVisual(0.50, 0.0);

    /// <summary>The price reels travel roughly 96% in 300 ms and settle in about 600 ms.</summary>
    public static readonly SpringSpec PriceRollSpring = SpringSpec.FromVisual(0.30, 0.0);

    /// <summary>The Monthly ↔ Yearly gliding pill spring: visual duration 0.24s, no bounce.</summary>
    public static readonly SpringSpec ToggleGlideSpring = SpringSpec.FromVisual(0.24, 0.0);

    public static readonly string[] UiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    public static readonly string[] DisplayFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    public static Color MixLinear(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new Color(
            a.R + (b.R - a.R) * t,
            a.G + (b.G - a.G) * t,
            a.B + (b.B - a.B) * t,
            a.A + (b.A - a.A) * t);
    }

    /// <summary>The 28px mark tile fill: SurfaceMuted mixed 25% toward Surface (matching <c>Oklch.MixOklab(SurfaceMuted, Surface, 0.25)</c>).</summary>
    public static Color MarkTileFill(ArcDesignTokens t) => MixLinear(t.SurfaceMuted, t.Surface, 0.25f);

    /// <summary>Arc enter easing (<c>cubic-bezier(0.16, 1, 0.3, 1)</c>).</summary>
    public static double EaseEnter(double t) => CubicBezierY(Math.Clamp(t, 0.0, 1.0), 0.16, 1.0, 0.3, 1.0);

    /// <summary>Arc exit easing (<c>cubic-bezier(0.4, 0, 1, 1)</c>).</summary>
    public static double EaseExit(double t) => CubicBezierY(Math.Clamp(t, 0.0, 1.0), 0.4, 0.0, 1.0, 1.0);

    private static double CubicBezierY(double x, double x1, double y1, double x2, double y2)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;
        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - t;
            double bx = 3.0 * inv * inv * t * x1 + 3.0 * inv * t * t * x2 + t * t * t;
            double dx = 3.0 * inv * inv * x1 + 6.0 * inv * t * (x2 - x1) + 3.0 * t * t * (1.0 - x2);
            if (Math.Abs(dx) < 1e-6) break;
            t = Math.Clamp(t - (bx - x) / dx, 0.0, 1.0);
        }
        double u = 1.0 - t;
        return 3.0 * u * u * t * y1 + 3.0 * u * t * t * y2 + t * t * t;
    }
}
