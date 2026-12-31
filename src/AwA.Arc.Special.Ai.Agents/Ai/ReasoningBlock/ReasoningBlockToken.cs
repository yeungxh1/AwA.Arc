using System;
using AwA.Arc.Motion;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, typography, and motion tokens for <see cref="ReasoningBlock"/>
/// (1:1 port of <c>TKCode.Arc.ReasoningBlockToken</c>, <c>ReasoningBlockTheme.axaml</c>, and <c>AiGlyphMotion</c>).
/// </summary>
internal static class ReasoningBlockTokens
{
    // Card & head geometry (exact ReasoningBlockToken.cs)
    public const float CardCornerRadius = 16f;
    public const float HeadHeight = 44f;
    public const float CardPadLeft = 16f;
    public const float CardPadRight = 16f;
    public const float HeadGap = 8f;
    public const float LabelTimeGap = 5f;
    public const float MarkSize = 18f;
    public const float ChevronSize = 16f;

    // Label & time typography (14/20, -0.14 tracking)
    public const float LabelFontSize = 13f;
    public const float LabelLineHeight = 20f;
    public const float LabelLetterSpacing = -0.14f;

    // Live 2-line streaming preview (13/20, 40px fixed height, aligned 26px from left)
    public const int PreviewCharacters = 220;
    public const float PreviewFontSize = 13f;
    public const float PreviewLineHeight = 20f;
    public const int PreviewMaxLines = 2;
    public const float PreviewHeight = PreviewMaxLines * PreviewLineHeight; // 40px
    public const float PreviewMarginLeft = 26f;
    public const float PreviewMarginBottom = 12f;

    // Open body & steps rail (exact ReasoningBlockToken.cs)
    public const float BodyPadTop = 4f;
    public const float BodyPadBottom = 6f;
    public const float StepFontSize = 13f;
    public const float StepHeadingLineHeight = 14.3f;
    public const float StepTextLineHeight = 22f;
    public const float StepTextGap = 2f;
    public const float StepParagraphGap = 8f;
    public const float StepGap = 16f;
    public const float RailWidth = 20f;
    public const float RailTextGap = 10f;
    public const float RailLineWidth = 1f;
    public const float DotSize = 7f;
    public const float DotTop = 7f;
    public const float DotStrokeWidth = 1.5f;
    public const float RailCenter = DotTop + DotSize * 0.5f; // 10.5px

    // Footer (32px height, 14px status glyph, 12px status text, 28px copy button)
    public const float FooterHeight = 32f;
    public const float FooterMarginTop = 12f;
    public const float FooterMarginBottom = 6f;
    public const float StatusFontSize = 12f;
    public const float StatusGlyphSize = 14f;
    public const float StatusGap = 16f;

    // Actions & hover
    public const float ActionHeight = 28f;
    public const float ActionPadX = 10f;
    public const float HoverOpacity = 0.60f;

    // Springs (exact TKCode.Arc AiGlyphMotion.Settle & ReasoningBlock.s_glideSpring)
    /// <summary>Critically damped 0.26 s settle spring used for body & preview height drawers.</summary>
    public static readonly SpringSpec SettleSpring = SpringSpec.FromVisual(0.26, 0.0);

    /// <summary>Bounce-free 0.24 s glide spring used when streaming preview wraps a new line.</summary>
    public static readonly SpringSpec GlideSpring = SpringSpec.FromVisual(0.24, 0.0);

    // Durations (exact TKCode.Arc measured timings)
    public const double FadeInSec = 0.160;
    public const double BodyFadeOutSec = 0.160;
    public const double PreviewFadeOutSec = 0.120;
    public const double StepFadeSec = 0.160;
    public const double ChunkFadeSec = 0.140;
    public const double MarkColorSec = 0.240;
    public const double HoverFadeSec = 0.160;

    public static readonly TimeSpan DefaultAutoCollapseDelay = TimeSpan.FromMilliseconds(450);
}
