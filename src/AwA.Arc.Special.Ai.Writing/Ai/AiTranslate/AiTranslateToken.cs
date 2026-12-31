using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, breakpoints, typography, timings, springs, easing, and Light/Dark OKLCH helpers
/// for <see cref="AiTranslate"/> (1:1 port of official <c>TKCode.Arc.AiTranslateToken</c>).
/// </summary>
internal static class AiTranslateToken
{
    // Card geometry & responsive breakpoints
    public const float CardCornerRadius = 16f;
    public const float CardPaddingX = 20f;
    public const float CardPaddingTop = 18f;
    public const float CardPaddingBottom = 14f;
    public const float CardPaddingNarrowX = 16f;
    public const float CardPaddingNarrowTop = 16f;
    public const float CardPaddingNarrowBottom = 12f;
    public const float CardMaxWidth = 620f;
    public const double NarrowBreakpoint = 470.0;
    public const double CompactBreakpoint = 380.0;

    // Typography & spacing
    public const float SectionGap = 14f;
    public const float BylineGap = 10f;
    public const float NameFontSize = 14f;
    public const float MetaFontSize = 12f;
    public const float TextFontSize = 15f;
    public const float TextLineHeight = 24f;
    public const float DimOpacity = 0.45f;

    // Action & pill geometry
    public const float PillTrackPadding = 3f;
    public const float PillTrackRadius = 999f;
    public const float PillHeight = 28f;
    public const float PillFontSize = 12f;
    public const float ActionHeight = 32f;
    public const float ActionFontSize = 13f;
    public const float ActionGlyphSize = 15f;
    public const float StatusFontSize = 12f;
    public const float StatusMarkSize = 14f;
    public const float StatusGap = 6f;

    // Streaming & autoplay timings (exact TKCode.Arc AiTranslate constants)
    public const double ChunkInterval = 0.034;
    public const double SimulatedLatency = 0.32;
    public const double AutoPlayStart = 1.2;
    public const double AutoPlayDwell = 2.6;

    // Paragraph & slot motion timings (exact TKCode.Arc AiTranslateParagraph / AiTranslateSlot constants)
    public const double ChunkFade = 0.14;
    public const double DimDuration = 0.20;
    public const double LeaveDuration = 0.10;
    public const double EnterDuration = 0.16;
    public const float Rise = 2f;

    // Springs (critically damped, bounce = 0)
    public const double HeightSpringVisualDuration = 0.24;
    public const double HeightSpringOmega = 2.0 * Math.PI / HeightSpringVisualDuration;
    public const double GlideVisualDuration = 0.24;
    public const double GlideOmega = 2.0 * Math.PI / GlideVisualDuration;
    public const double CopyHoldSeconds = 1.8;
    public const double CopyMorphOmega = 2.0 * Math.PI / 0.16;

    public static readonly SpringSpec HeightSpring = SpringSpec.FromVisual(HeightSpringVisualDuration, 0.0);
    public static readonly SpringSpec GlideSpring = SpringSpec.FromVisual(GlideVisualDuration, 0.0);

    public static readonly string[] UiFonts =
        ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "Hiragino Sans", "Yu Gothic UI", "Noto Sans CJK JP", "system-ui", "sans-serif"];

    /// <summary>Arc standard easing: <c>cubic-bezier(0.2, 0, 0, 1)</c>.</summary>
    public static double StandardEase(double x) => CubicBezier(x, 0.2, 0.0, 0.0, 1.0);

    /// <summary>Arc enter easing: <c>cubic-bezier(0, 0, 0.2, 1)</c>.</summary>
    public static double EnterEase(double x) => CubicBezier(x, 0.0, 0.0, 0.2, 1.0);

    private static double CubicBezier(double x, double x1, double y1, double x2, double y2)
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

    /// <summary>Analytical critically damped 1D spring step (<c>zeta = 1</c>, bounce 0).</summary>
    public static bool StepCriticallyDamped(
        ref double position,
        ref double velocity,
        double target,
        double dt,
        double omega = HeightSpringOmega,
        double posEps = 0.05,
        double velEps = 0.05)
    {
        double disp = position - target;
        if (Math.Abs(disp) < posEps && Math.Abs(velocity) < velEps)
        {
            position = target;
            velocity = 0.0;
            return false;
        }

        double a = disp;
        double b = velocity + omega * disp;
        double exp = Math.Exp(-omega * dt);
        position = target + (a + b * dt) * exp;
        velocity = (b - omega * (a + b * dt)) * exp;

        if (Math.Abs(position - target) < posEps && Math.Abs(velocity) < velEps)
        {
            position = target;
            velocity = 0.0;
            return false;
        }
        return true;
    }

    public static bool IsDarkPalette(ArcDesignTokens tokens)
    {
        float lum = 0.2126f * tokens.Surface.R + 0.7152f * tokens.Surface.G + 0.0722f * tokens.Surface.B;
        return lum < 0.45f;
    }

    public static Color LerpColor(Color a, Color b, float t)
    {
        float u = Math.Clamp(t, 0f, 1f);
        return new Color(
            a.R + (b.R - a.R) * u,
            a.G + (b.G - a.G) * u,
            a.B + (b.B - a.B) * u,
            a.A + (b.A - a.A) * u);
    }

    public static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }
}
