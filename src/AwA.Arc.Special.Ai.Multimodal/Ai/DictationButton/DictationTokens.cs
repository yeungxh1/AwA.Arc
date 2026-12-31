using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, responsive breakpoints, and OKLCH-derived colors for <see cref="DictationButton"/> and
/// <see cref="DictationControl"/>, mirroring official <c>DictationButtonToken</c> and <c>DictationControlToken</c> 1:1.
/// </summary>
internal readonly record struct DictationTokens(
    Color InterimForeground,
    Color HoverBorder,
    Color HoverBackground,
    Color PressedBackground,
    Color RecordingRing)
{
    // Card & field geometry (DictationButtonToken)
    public const float CardPadding = 10f;
    public const float FieldFontSize = 13f;
    public const float FieldLineHeight = 22f;
    public const float FieldPadX = 8f;
    public const float FieldPadY = 7f;
    public const int FieldMaxLines = 6;
    public const float FieldMinHeight = FieldLineHeight + FieldPadY * 2f; // 36px
    public const float FieldMaxHeight = FieldMaxLines * FieldLineHeight + FieldPadY * 2f; // 146px

    // Toolbar & labels
    public const float ToolbarHeight = 36f;
    public const float ToolbarMarginTop = 4f;
    public const float DictationMarginX = 8f;
    public const float LabelFontSize = 13f;
    public const float LabelGlyphSize = 16f;
    public const float LabelMarginLeft = 6f;

    // Keyboard hints
    public const float KeyFontSize = 11f;
    public const float KeyPadX = 5f;
    public const float KeyPadY = 1f;
    public const float KeyCornerRadius = 6f;
    public const float HintFontSize = 12f;
    public const float HintGap = 5f;

    // Container breakpoints
    public const double NarrowWidth = 460.0;
    public const double CompactWidth = 400.0;
    public const double TinyWidth = 360.0;

    // Control & pill geometry (DictationControlToken)
    public const float ButtonSize = 36f;
    public const float IconSize = 18f;
    public const float PillWidth = 216f;
    public const float PillPadding = 4f;
    public const float PillButtonSize = 28f;
    public const float PillIconSize = 16f;
    public const float WaveformHeight = 18f;
    public const float WaveformMarginX = 8f;
    public const float BarWidth = 3f;
    public const float BarGap = 2f;
    public const float BarMinHeight = 3f;
    public const float TimerFontSize = 12f;
    public const float TimerWidth = 34f;
    public const float TimerMarginRight = 8f;
    public const float RetryPadLeft = 10f;
    public const float RetryPadRight = 14f;
    public const float RetryGap = 6f;
    public const float RetryFontSize = 13f;

    /// <summary>Computes OKLCH-mixed colors matching Light and Dark mode themes 1:1.</summary>
    public static DictationTokens Compute(ArcDesignTokens tokens)
    {
        return new DictationTokens(
            InterimForeground: Oklch.MixOklab(tokens.TextMuted, tokens.TextSecondary, 0.5),
            HoverBorder: Oklch.MixOklab(tokens.Border, tokens.BorderStrong, 0.45),
            HoverBackground: Oklch.WithAlpha(tokens.Foreground, 0.06),
            PressedBackground: Oklch.WithAlpha(tokens.Foreground, 0.10),
            RecordingRing: Oklch.WithAlpha(tokens.Accent, 0.24));
    }
}
