using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, motion timing, easing, and color helpers for <see cref="ReferralCard"/>
/// (1:1 port of official <c>TKCode.Arc.ReferralCardToken</c>).
/// </summary>
internal static class ReferralCardToken
{
    // Geometry (matches official ReferralCardToken.CalculateTokenValues)
    public const float CardMaxWidth = 560f;
    public const float NarrowWidth = 470f;
    public const float MarkSize = 40f;
    public const float MarkGlyphSize = 20f;
    public const float FieldHeight = 44f;
    public const float ShareSize = 44f;
    public const float ShareGlyphSize = 16f;
    public const float ChipHeight = 28f;
    public const float ChipGap = 4f;
    public const float ChipFontSize = 13f;
    public const float HintLineHeight = 20f;
    public const float HintGlyphSize = 14f;
    public const float NumberFontSize = 22f;
    public const float NumberHeight = 30f;
    public const float LabelFontSize = 12f;
    public const float SegmentHeight = 8f;
    public const float SegmentGap = 4f;
    public const float SegmentRadius = 4f;
    public const float MilestoneLineHeight = 20f;
    public const float RowHeight = 52f;
    public const float ListRowGap = 2f;
    public const float ListHeight = 4f * RowHeight + 3f * ListRowGap; // 214px
    public const float StageWidth = 112f;
    public const float StageGlyphSize = 14f;
    public const float RowFontSize = 14f;
    public const float RowDetailFontSize = 12f;

    // Motion durations (seconds)
    public const double NumberRollSeconds = 0.600;
    public const double MilestoneFillSeconds = 0.240;
    public const double CopyMorphSeconds = 0.220;
    public const double CopyConfirmHoldSeconds = 1.800;
    public const double ShareConfirmHoldSeconds = 1.600;
    public const double ShareSwapSeconds = 0.180;
    public const double SwapOutSeconds = 0.100;
    public const double SwapInSeconds = 0.160;
    public const double SendCheckHoldSeconds = 0.900;
    public const double SimulatedSendSeconds = 0.900;
    public const double SimulatedStageStepSeconds = 2.600;
    public const double PressedScale = 0.94;

    public static readonly string[] UiFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "Helvetica Neue", "sans-serif"];
    public static readonly string[] DisplayFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "Helvetica Neue", "sans-serif"];

    /// <summary>Arc standard cubic-bezier approximation (fast out, smooth settle).</summary>
    public static double EaseStandard(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        // Smooth cubic ease-out matching cubic-bezier(0.2, 0.0, 0.0, 1.0) closely
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv;
    }

    /// <summary>Ease-in-out curve for smooth color and crossfade transitions.</summary>
    public static double EaseInOut(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        return t * t * (3.0 - 2.0 * t);
    }

    /// <summary>Critically damped / snappy spring step (stiffness 420, damping 30).</summary>
    public static bool StepSnappySpring(ref double value, ref double velocity, double target, double dt)
    {
        const double stiffness = 420.0;
        const double damping = 30.0;
        double clampedDt = Math.Min(dt, 0.05);
        double accel = stiffness * (target - value) - damping * velocity;
        velocity += accel * clampedDt;
        value += velocity * clampedDt;
        if (Math.Abs(value - target) < 0.001 && Math.Abs(velocity) < 0.005)
        {
            value = target;
            velocity = 0.0;
            return true;
        }
        return true;
    }

    /// <summary>Bounce-free panel height spring (stiffness 340, damping 37).</summary>
    public static bool StepHeightSpring(ref double value, ref double velocity, double target, double dt)
    {
        const double stiffness = 340.0;
        const double damping = 37.0;
        double clampedDt = Math.Min(dt, 0.05);
        double accel = stiffness * (target - value) - damping * velocity;
        velocity += accel * clampedDt;
        value += velocity * clampedDt;
        if (Math.Abs(value - target) < 0.002 && Math.Abs(velocity) < 0.01)
        {
            value = target;
            velocity = 0.0;
            return true;
        }
        return true;
    }

    public static Color LerpColor(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return new Color(
            a.R + (b.R - a.R) * t,
            a.G + (b.G - a.G) * t,
            a.B + (b.B - a.B) * t,
            a.A + (b.A - a.A) * t);
    }

    public static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }

    /// <summary>Deterministic OKLCH-balanced avatar fill &amp; ink pair from an email/name string.</summary>
    public static (Color Fill, Color Ink) AvatarPalette(string seed, ArcDesignTokens tokens)
    {
        uint hash = 2166136261u;
        for (int i = 0; i < seed.Length; i++)
        {
            hash ^= char.ToLowerInvariant(seed[i]);
            hash *= 16777619u;
        }

        Color accent = (hash % 5) switch
        {
            0 => tokens.Accent,
            1 => tokens.Series1,
            2 => tokens.Series2,
            3 => tokens.Series3,
            _ => tokens.Series4,
        };
        return (ArcSpecialAiParts.WithAlpha(accent, 0.15f), accent);
    }
}
