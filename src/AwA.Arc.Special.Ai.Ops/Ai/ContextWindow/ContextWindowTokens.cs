using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, timing, easing, and OKLab color tokens of <see cref="ContextWindow"/>
/// (1:1 port of official <c>TKCode.Arc.ContextWindowToken</c> &amp; <c>ArcEasings</c>).
/// </summary>
internal static class ContextWindowTokens
{
    // Measure the header's content box, which remains visible when the grid wraps.
    public const double StackWidth = 640.0;
    public const double HeaderStackWidth = 420.0;
    public const float TightActionsWidth = 290f;
    public const float CompactActionsWidth = 330f;
    // Explicit width overrides retain their original 24 px inset on each side.
    public const float OverrideInset = 48f;

    // Card frame
    public const float CardPadding = 20f;
    public const float SectionGap = 20f;
    public const float CardMaxWidth = 744f;

    // Readout
    public const float ReadoutNumberSize = 24f;
    public const float ReadoutNumberLineHeight = 26.4f;
    public const float ReadoutNumberLetterSpacing = -0.72f;
    public const float ReadoutLineGap = 4f;
    public const float ReadoutNumberGap = 8f;
    public const float ReadoutPartGap = 6f;
    public const float ReadoutDotSize = 3f;

    // Proportional budget meter bar
    public const float BudgetBarHeight = 5f;
    public const float BudgetBarGapTop = 10f;

    // Typography
    public const float BodyFontSize = 13f;
    public const float BodyLineHeight = 18.85f;
    public const float BodyLetterSpacing = -0.13f;
    public const float SmallFontSize = 12f;
    public const float SmallLineHeight = 17.4f;
    public const float SmallLetterSpacing = -0.12f;

    // Grid & caption
    public const float CellGap = 3f;
    public const float StackedCellGap = 2f;
    public const float CellRadius = 3f;
    public const float StackedCellRadius = 2f;
    public const float ThresholdRowHeight = 5f;
    public const float GridCaptionGap = 12f;
    public const float CaptionColumnGap = 10f;
    public const float CaptionRowGap = 6f;

    // Legend
    public const float LegendWidth = 260f;
    public const float BodyGap = 24f;
    public const float StackedBodyGap = 18f;
    public const float LegendRowHeight = 34f;
    public const float LegendColumnGap = 10f;
    public const float PercentColumnWidth = 44f;
    public const float SwatchSize = 10f;
    public const float SwatchRadius = 3f;

    // Footer & status
    public const float FooterPadTop = 18f;
    public const float FooterGap = 11f;
    public const float ActionGap = 8f;
    public const float StatusIconSize = 15f;
    public const float StatusGap = 8f;
    public const float StatusEnterOffset = 3f;

    // Model pill
    public const float PillHeight = 32f;
    public const float PillPadLeft = 12f;
    public const float PillPadRight = 10f;
    public const float PillGap = 8f;
    public const float PillMarkSize = 16f;
    public const float ChevronSize = 15f;
    public const float PillDisabledOpacity = 0.55f;

    // Dimming opacities
    public const double CellDimOpacity = 0.28;
    public const double RowDimOpacity = 0.45;

    // Motion durations (seconds, exact 1:1 TKCode.Arc)
    public const double NumberDuration = 0.40;
    public const double ColorDuration = 0.24;
    public const double MaxWaveDelay = 0.36;
    public const double FoldDuration = 0.72;
    public const double FoldTurn = 0.55;
    public const double FoldLow = 0.35;
    public const double FoldEnd = 0.50;
    public const double FoldStep = 0.006;
    public const double FoldSpread = 0.42;
    public const double DimDuration = 0.16;
    public const double StatusExitDuration = 0.10;
    public const double StatusEnterDuration = 0.16;
    public const double ChevronSpringDuration = 0.58;

    // Compaction timer delays (1:1 TKCode.Arc)
    public static readonly TimeSpan ThresholdCompactionDelay = TimeSpan.FromMilliseconds(540);
    public static readonly TimeSpan ModelCompactionDelay = TimeSpan.FromMilliseconds(600);
    public static readonly TimeSpan SummarizingDuration = TimeSpan.FromMilliseconds(700);

    public static readonly string[] UiFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    public static readonly string[] DisplayFonts = ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    // Official ArcEasings.CssSpring 37-point piecewise linear() curve (bounce 0.15, 580ms)
    private static readonly double[] s_cssSpringPoints =
    [
        0.0, 0.0258, 0.09, 0.1763, 0.2732, 0.3724, 0.4683, 0.5573, 0.6376, 0.7082, 0.7689, 0.8202, 0.8628, 0.8976,
        0.9256, 0.9476, 0.9648, 0.9778, 0.9875, 0.9945, 0.9994, 1.0026, 1.0047, 1.0058, 1.0062, 1.0062, 1.0059,
        1.0055, 1.0049, 1.0043, 1.0036, 1.0031, 1.0025, 1.002, 1.0016, 1.0013, 1.0,
    ];

    /// <summary>Official <c>ArcEasings.Standard</c>: <c>cubic-bezier(0.22, 1, 0.36, 1)</c>.</summary>
    public static double StandardEase(double x) => EvalCubicBezier(x, 0.22, 1.0, 0.36, 1.0);

    /// <summary>Official <c>CubicEaseOut</c> used for 400ms rolling numbers: <c>1 - (1 - t)^3</c>.</summary>
    public static double CubicEaseOut(double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;
        double inv = 1.0 - x;
        return 1.0 - inv * inv * inv;
    }

    /// <summary>Official <c>ArcEasings.CssSpring</c> piecewise linear curve for the 580ms chevron flip.</summary>
    public static double CssSpringEase(double progress)
    {
        if (progress <= 0.0) return 0.0;
        if (progress >= 1.0) return 1.0;
        double scaled = progress * (s_cssSpringPoints.Length - 1);
        int index = (int)scaled;
        if (index >= s_cssSpringPoints.Length - 1) return 1.0;
        double frac = scaled - index;
        return s_cssSpringPoints[index] + (s_cssSpringPoints[index + 1] - s_cssSpringPoints[index]) * frac;
    }

    /// <summary>Summary color: 42% of Messages (Series1) mixed over Surface in OKLab (1:1 TKCode.Arc).</summary>
    public static Color ResolveSummaryColor(ArcDesignTokens tokens)
        => ContextWindowOklab.MixOklab(tokens.Surface, tokens.Series1, 0.42);

    /// <summary>Free-after-threshold color: SurfaceMuted mixed 55% over Surface in OKLab (1:1 TKCode.Arc).</summary>
    public static Color ResolveFreeAfterColor(ArcDesignTokens tokens)
        => ContextWindowOklab.MixOklab(tokens.Surface, tokens.SurfaceMuted, 0.55);

    private static double EvalCubicBezier(double x, double x1, double y1, double x2, double y2)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;
        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double inv = 1.0 - t;
            double bx = 3.0 * inv * inv * t * x1 + 3.0 * inv * t * t * x2 + t * t * t;
            double dx = 3.0 * inv * inv * x1 + 6.0 * inv * t * (x2 - x1) + 3.0 * t * t * (1.0 - x2);
            if (Math.Abs(dx) < 1e-7) break;
            t = Math.Clamp(t - (bx - x) / dx, 0.0, 1.0);
        }
        double u = 1.0 - t;
        return 3.0 * u * u * t * y1 + 3.0 * u * t * t * y2 + t * t * t;
    }
}
