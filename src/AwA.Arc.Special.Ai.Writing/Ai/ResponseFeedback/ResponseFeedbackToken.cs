using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, breakpoints, motion curves, spring solvers, and palette helpers for
/// <see cref="ResponseFeedback"/> and <see cref="FeedbackActions"/>
/// (1:1 port of official <c>TKCode.Arc.ResponseFeedbackToken</c> &amp; <c>FeedbackActionsToken</c>).
/// </summary>
internal static class ResponseFeedbackToken
{
    // Card geometry (ResponseFeedbackToken)
    public const float CardMaxWidth = 560f;
    public const float CardCornerRadius = 20f;
    public const float CardPadding = 24f;
    public const float CompactCardPadding = 16f;
    public const float CompactWidth = 480f;
    public const float SectionGap = 16f;
    public const float PromptPaddingX = 14f;
    public const float PromptPaddingY = 9f;
    public const float PromptCornerRadius = 18f;
    public const float PromptInsetLeft = 48f;
    public const float MarkSize = 16f;
    public const float ModelGap = 8f;
    public const float ModelBodyGap = 10f;
    public const float BodyLineHeight = 22f;

    // FeedbackActions geometry (FeedbackActionsToken)
    public const float ActionButtonSize = 36f;
    public const float GlyphSize = 16f;
    public const float ActionGap = 2f;
    public const float NarrowWidth = 400f;
    public const float RowErrorMarginLeft = 8f;
    public const float PanelMarginTop = 8f;
    public const float PanelPaddingX = 14f;
    public const float PanelPaddingY = 12f;
    public const float PanelCornerRadius = 16f;
    public const float PanelGap = 10f;
    public const float NoteMinHeight = 66f;
    public const float ChipHeight = 28f;
    public const float CoarseChipHeight = 32f;
    public const float ChipPaddingX = 12f;
    public const float ChipFontSize = 13f;
    public const float ChipGap = 6f;
    public const float CloseSize = 28f;
    public const float CloseGlyphSize = 14f;
    public const float QuietFontSize = 12f;
    public const float StatusGlyphSize = 14f;
    public const float ThanksBadgeSize = 22f;
    public const float ThanksGlyphSize = 14f;

    // Motion constants (1:1 TKCode.Arc AiHeightBox.PanelSpring, ArcSpring.Snappy, FeedbackPress, FeedbackThanks)
    public const double PressedScale = 0.94;
    public const double PanelSpringDuration = 0.24;
    public const double PanelOmega = 2.0 * Math.PI / (1.2 * PanelSpringDuration);
    public const double SnappyStiffness = 500.0;
    public const double SnappyDamping = 30.0;
    public const double ThumbFillDuration = 0.160;
    public const double CopyMorphOmega = 2.0 * Math.PI / 0.16;
    public const double CopyHoldSeconds = 1.600;
    public const double TickDrawDuration = 0.280;
    public const double SwapOutSeconds = 0.100;
    public const double SwapFadeSeconds = 0.160;
    public const double RegenerateSpinDuration = 0.420;
    public const double DefaultThanksDurationMs = 1600.0;
    public const double DefaultSimulatedDelayMs = 700.0;

    // Estimated panel target heights for smooth spring-height expansion without per-frame DOM layout thrashing
    public const double NegativePanelEstimatedHeight = 248.0;
    public const double NegativePanelNoCommentHeight = 168.0;
    public const double PositivePanelEstimatedHeight = 148.0;
    public const double ThanksPanelEstimatedHeight = 76.0;

    /// <summary>Arc standard easing: <c>cubic-bezier(0.2, 0, 0, 1)</c>.</summary>
    public static double StandardEase(double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - t;
            double bx = 3.0 * inv * inv * t * 0.2 + t * t * t;
            double dx = 3.0 * inv * inv * 0.2 - 6.0 * inv * t * 0.2 + 3.0 * t * t;
            if (Math.Abs(dx) < 1e-6) break;
            t = Math.Clamp(t - (bx - x) / dx, 0.0, 1.0);
        }
        double u = 1.0 - t;
        return 3.0 * u * t * t + t * t * t;
    }

    /// <summary>Analytical critically damped 1D spring step (<c>zeta = 1</c>, bounce 0).</summary>
    public static bool StepCriticallyDamped(
        ref double position,
        ref double velocity,
        double target,
        double dt,
        double omega = PanelOmega,
        double posEps = 0.05,
        double velEps = 0.05)
    {
        double dx = position - target;
        if (Math.Abs(dx) <= posEps && Math.Abs(velocity) <= velEps)
        {
            bool snapped = position != target || velocity != 0.0;
            position = target;
            velocity = 0.0;
            return snapped;
        }

        double exp = Math.Exp(-omega * dt);
        double c1 = dx;
        double c2 = velocity + omega * dx;
        double nextDx = (c1 + c2 * dt) * exp;
        double nextVel = (c2 - omega * (c1 + c2 * dt)) * exp;

        position = target + nextDx;
        velocity = nextVel;

        if (Math.Abs(position - target) <= posEps && Math.Abs(velocity) <= velEps)
        {
            position = target;
            velocity = 0.0;
        }
        return true;
    }

    /// <summary>Semi-implicit damped harmonic spring step matching <c>ArcSpring.Snappy</c> (k=500, c=30).</summary>
    public static bool StepSnappySpring(
        ref double position,
        ref double velocity,
        double target,
        double dt,
        double posEps = 0.001,
        double velEps = 0.005)
    {
        double dx = position - target;
        if (Math.Abs(dx) <= posEps && Math.Abs(velocity) <= velEps)
        {
            bool snapped = position != target || velocity != 0.0;
            position = target;
            velocity = 0.0;
            return snapped;
        }

        // Substep if dt is large so the spring stays unconditionally stable
        double remaining = Math.Min(dt, 0.1);
        const double maxSubStep = 0.016;
        while (remaining > 1e-6)
        {
            double h = Math.Min(remaining, maxSubStep);
            double accel = -SnappyStiffness * (position - target) - SnappyDamping * velocity;
            velocity += accel * h;
            position += velocity * h;
            remaining -= h;
        }

        if (Math.Abs(position - target) <= posEps && Math.Abs(velocity) <= velEps)
        {
            position = target;
            velocity = 0.0;
        }
        return true;
    }

    public static bool IsCompact(double width) => width > 0.5 && width < CompactWidth;

    public static bool IsNarrow(double width) => width > 0.5 && width < NarrowWidth;

    public static bool IsDarkPalette(ArcDesignTokens tokens)
    {
        float luma = 0.2126f * tokens.Background.R + 0.7152f * tokens.Background.G + 0.0722f * tokens.Background.B;
        return luma < 0.5f;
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
