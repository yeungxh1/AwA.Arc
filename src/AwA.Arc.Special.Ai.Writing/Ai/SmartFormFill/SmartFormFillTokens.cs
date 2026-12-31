using System;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, breakpoints, and motion timing constants for <see cref="SmartFormFill"/>,
/// matching official <c>TKCode.Arc.SmartFormFillToken</c>, <c>SmartFormFillFieldView</c>,
/// <c>SmartFormFill.Behavior</c>, and <c>SmartFormFill.Autoplay</c> 1:1.
/// </summary>
internal static class SmartFormFillTokens
{
    public static readonly string[] UiFonts =
        ["Inter", "-apple-system", "BlinkMacSystemFont", "SF Pro Text", "Segoe UI", "Roboto", "sans-serif"];

    // ---- Card & well geometry (from TKCode.Arc SmartFormFillToken) ----
    public const float CardCornerRadius = 20f;
    public const float CardPadding = 20f;
    public const float SectionGap = 16f;
    public const float TitleFontSize = 15f;
    public const float TitleLineHeight = 17f;
    public const float DescriptionFontSize = 13f;
    public const float DescriptionLineHeight = 20f;
    public const float WellCornerRadius = 14f;
    public const float WellPadding = 12f;
    public const float WellGap = 10f;
    public const float WellHeadingFontSize = 12f;
    public const float EditorHeight = 182f;
    public const float EditorMinHeight = 200f;
    public const float SourcePaddingX = 16f;
    public const float SourcePaddingY = 14f;
    public const float SourceFontSize = 13f;
    public const float SourceLineHeight = 22f;
    public const float HighlightCornerRadius = 4f;
    public const float HighlightOutsetX = 2f;
    public const float HighlightOutsetY = -2f;
    public const double HighlightRestOpacity = 0.60;
    public const float FieldColumnGap = 12f;
    public const float FieldRowGap = 12f;
    public const float LabelFontSize = 12f;
    public const float LabelLineHeight = 18f;
    public const float LabelGap = 6f;
    public const float DotSize = 6f;
    public const float BadgeGap = 5f;
    public const float BadgeFontSize = 12f;
    public const float NoteFontSize = 12f;
    public const float NoteLineHeight = 16f;
    public const float LogoSize = 16f;
    public const float LogoCornerRadius = 6f;
    public const float CheckButtonSize = 32f;
    public const float CheckGlyphSize = 14f;
    public const double TintPeakOpacity = 0.14;
    public const float StatusGlyphSize = 14f;
    public const float StatusFontSize = 12f;
    public const float ProgressHairlineHeight = 2f;

    // ---- Container query breakpoints (from TKCode.Arc SmartFormFill) ----
    /// <summary>From 720 px content width the well sits left of the form; below it stacks on top.</summary>
    public const double SideBySideWidth = 720.0;

    /// <summary>Under 440 px content width every field takes the full row and the footer stacks.</summary>
    public const double SingleColumnWidth = 440.0;

    // ---- Motion timings (1:1 with TKCode.Arc) ----
    /// <summary>Delay between two fields filling in form order: 140 ms.</summary>
    public static readonly TimeSpan FillStagger = TimeSpan.FromMilliseconds(140);

    /// <summary>Simulated read duration: 1100 ms.</summary>
    public static readonly TimeSpan SimulatedReadTime = TimeSpan.FromMilliseconds(1100);

    /// <summary>Simulated save duration: 700 ms.</summary>
    public static readonly TimeSpan SimulatedSaveTime = TimeSpan.FromMilliseconds(700);

    /// <summary>Field arrival tint breathe-in: 180 ms; breathe-out: 720 ms (total 900 ms).</summary>
    public const double TintInSeconds = 0.180;
    public const double TintOutSeconds = 0.720;

    /// <summary>Field arrival value fade-in: 200 ms.</summary>
    public const double ValueFadeSeconds = 0.200;

    /// <summary>Source highlight hover/focus/active opacity transition: 160 ms (ArcMotionPresets.Fast).</summary>
    public const double HighlightFadeSeconds = 0.160;

    /// <summary>Badge &amp; status crossfade: old out 100 ms, new in 160 ms rising 2 px.</summary>
    public const double SwapOutSeconds = 0.100;
    public const double SwapInSeconds = 0.160;
    public const float SwapRisePx = 2f;

    /// <summary>Reading shimmer sweep period: 1.6 s.</summary>
    public const double ShimmerPeriodSeconds = 1.600;

    /// <summary>Status spinner full turn: 800 ms (half speed in Reduced motion).</summary>
    public const double SpinnerTurnSeconds = 0.800;

    /// <summary>Status checkmark stroke draw-in: 240 ms.</summary>
    public const double CheckDrawSeconds = 0.240;

    /// <summary>Progress hairline ease-out duration: 240 ms.</summary>
    public const double ProgressEaseSeconds = 0.240;

    // ---- Autoplay delays (1:1 with TKCode.Arc SmartFormFill.Autoplay) ----
    // The contact preview highlights the ambiguous field before marking it as checked.
    public static readonly TimeSpan ContactInitialDelay = TimeSpan.FromMilliseconds(700);
    public static readonly TimeSpan ContactReadTime = TimeSpan.FromMilliseconds(700);
    public static readonly TimeSpan ContactArrivalHold = TimeSpan.FromMilliseconds(240);
    public static readonly TimeSpan ContactInspectDelay = TimeSpan.FromMilliseconds(1700);
    public static readonly TimeSpan ContactCheckDelay = TimeSpan.FromMilliseconds(750);
    public static readonly TimeSpan ContactUndoDelay = TimeSpan.FromMilliseconds(1800);
    public static readonly TimeSpan ContactNextDelay = TimeSpan.FromMilliseconds(600);

    public static readonly TimeSpan AutoplayPasteDelay = TimeSpan.FromMilliseconds(900);
    public static readonly TimeSpan AutoplayReviewDelay = TimeSpan.FromMilliseconds(2200);
    public static readonly TimeSpan AutoplayUndoDelay = TimeSpan.FromMilliseconds(1600);
    public static readonly TimeSpan AutoplayClearDelay = TimeSpan.FromMilliseconds(1600);

    public static SmartFormFillLayout LayoutFor(double contentWidth) =>
        contentWidth < SingleColumnWidth - 0.01 ? SmartFormFillLayout.SingleColumn
        : contentWidth < SideBySideWidth - 0.01 ? SmartFormFillLayout.Stacked
        : SmartFormFillLayout.SideBySide;
}
