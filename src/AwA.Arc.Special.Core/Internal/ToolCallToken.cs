using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Css;
using AwAUI.Css.Values;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, typography, easing, icons, and DisplayList caching for <see cref="ToolCall"/> and
/// <see cref="ToolCallGroup"/> (1:1 port of <c>TKCode.Arc.ToolCallToken</c>, <c>ToolCallGroupToken</c>,
/// <c>ToolCallHeadPanel</c>, <c>ToolCallMarkStack</c>, <c>ToolCallStatusGlyph</c>, and <c>ToolCallText</c>).
/// </summary>
internal static class ToolCallTokens
{
    // Breakpoints (exact TKCode.Arc ToolCall.cs values)
    public const double CompactWidth = 440.0;
    public const double TightWidth = 370.0;

    // Row & standalone frame geometry (exact ToolCallToken.cs)
    public const float RowCornerRadius = 12f;
    public const float FrameCornerRadius = 16f;
    public const float FramePadding = 4f;
    public const float ActionHeight = 28f;
    public const float ActionInlinePaddingX = 12f;
    public const float ActionGap = 6f;
    public const float ActionIconSize = 14f;

    // Head layout geometry (exact ToolCallHeadPanel.cs)
    public const float HeadPaddingX = 12f;
    public const float HeadPaddingY = 6f;
    public const float HeadGap = 10f;
    public const float HeadCell = 16f;
    public const float TitleLeft = HeadPaddingX + HeadCell + HeadGap; // 38px
    public const float LineHeight = 24f;
    public const float ActionLineHeight = 28f;
    public const float CompactLineHeight = 20f;
    public const float Strip = 4f;
    public const float NoteLineHeight = 18f;
    public const float ActionsGap = 6f;

    // Typography (exact ToolCallToken / ToolCallGroupToken)
    public const float TitleFontSize = 14f;
    public const float TitleLineHeight = 20f;
    public const float TitleLetterSpacing = -0.14f;
    public const float NoteFontSize = 12f;
    public const float MetaFontSize = 12f;
    public const float MetaLineHeight = 16.8f;
    public const float MetaGap = 6f;
    public const float GroupLabelLineHeight = 19.6f;

    // Surface / tint / outline opacities
    public const float ApprovalTintOpacity = 0.03f;
    public const float ApprovalOutlineOpacity = 0.50f;
    public const float HoverOpacity = 0.75f;

    // Group geometry (exact ToolCallGroupToken.cs)
    public const float GroupCardCornerRadius = 16f;
    public const float GroupHeadOuterPadding = 4f;
    public const float GroupHeadButtonHeight = 40f;
    public const float GroupHeadInlinePaddingX = 12f;
    public const float GroupHeadGap = 10f;
    public const float GroupListPadding = 4f;
    public const float GroupSettleOffsetPx = 6f;
    public const double GroupStaggerStepSec = 0.020;
    public static readonly TimeSpan DefaultAutoCollapseDelay = TimeSpan.FromMilliseconds(450);

    // Mark stack geometry (exact ToolCallMarkStack.cs)
    public const int MarkStackMaxDiscs = 4;
    public const float MarkStackDiscSize = 20f;
    public const float MarkStackOverlap = 4f;
    public const float MarkStackMarkSize = 12f;

    // Body / well / fold geometry (exact ToolCallBodyBuilder & ToolCallJsonView)
    public const int FoldRows = 5;
    public const int FoldLines = 10;
    public const float ListRowHeight = 32f;
    public const float TableRowHeight = 30f;
    public const float JsonLineHeight = 20f;
    public const float JsonTextSize = 12f;
    public const float SectionGap = 10f;
    public const float SectionHeadHeight = 28f;
    public const float WellCornerRadius = 10f;

    // Copy button (exact ToolCallCopyButton.cs)
    public const float CopyButtonSize = 28f;
    public const float CopyIconSize = 16f;
    public static readonly TimeSpan CopyHoldDuration = TimeSpan.FromMilliseconds(1900);

    // Font stacks
    internal static readonly string[] UiFonts = ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    internal static readonly string[] MonoFonts = ["Geist Mono", "JetBrains Mono", "SF Mono", "Menlo", "Consolas", "ui-monospace", "monospace"];

    // Motion constants (exact TKCode.Arc measured timings & springs)
    public const double SpinTurnSeconds = 0.8;
    public const double StatusSwapFadeSec = 0.120;
    public const double CheckDrawSec = 0.330;
    public const double CheckDelaySec = 0.050;
    public const double HoverFadeSec = 0.160;
    public const double ApprovalFadeSec = 0.240;
    public const double EntranceFadeSec = 0.240;

    // Shimmer text constants (exact ToolCallText.cs)
    public const double ShimmerBandEm = 2.2;
    public const double ShimmerSweepSec = 1.8;
    public const double ShimmerRestSec = 0.6;
    public const double ShimmerFirstDelaySec = 0.3;
    public const double ShimmerSettleSec = 0.360;
    public const double TextRiseEnterSec = 0.240;
    public const double TextRiseExitSec = 0.160;
    public const double TextLiftExitSec = 0.100;
    public const double TextFadeSec = 0.160;
    public const double TextReducedExitSec = 0.130;

    // Springs (exact TKCode.Arc specs)
    public static readonly SpringSpec SwapSpring = SpringSpec.FromVisual(0.26, 0.0);
    public static readonly SpringSpec JoinSpring = SpringSpec.FromVisual(0.42, 0.0);
    public static readonly SpringSpec GroupSettleSpring = SpringSpec.FromVisual(0.27, 0.04);
    public static readonly SpringSpec HeightSpring = ArcMotionPresets.Smooth;
    public static readonly SpringSpec ChevronSpring = ArcMotionPresets.Smooth;
    public static readonly SpringSpec CopySpring = ArcMotionPresets.Quick;

    /// <summary>Lucide <c>shield-question-mark</c> path (exact match to <c>TKCode.Arc.ToolCallStatusGlyph</c>).</summary>
    private const string ShieldQuestionData =
        "M20 13c0 5-3.5 7.5-7.66 8.95a1 1 0 0 1-.67-.01C7.5 20.5 4 18 4 13V6a1 1 0 0 1 1-1c2 0 4.5-1.2 6.24-2.72a1.17 1.17 0 0 1 1.52 0C14.51 3.81 17 5 19 5a1 1 0 0 1 1 1z " +
        "M9.1 9a3 3 0 0 1 5.82 1c0 2-3 3-3 3 M12 17h.01";

    private static SvgDocument? s_shieldQuestion;
    public static SvgDocument ShieldQuestion => s_shieldQuestion ??= ParseLucide(ShieldQuestionData, 1.75f);

    private static SvgDocument ParseLucide(string pathData, float strokeWidth)
        => SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"none\" stroke=\"currentColor\" stroke-width=\"" + strokeWidth.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
            "<path d=\"" + pathData + "\"/></svg>");

    public static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (r << 24) | (g << 16) | (b << 8) | a;
    }

    /// <summary>Arc standard easing: <c>cubic-bezier(0.2, 0, 0, 1)</c>.</summary>
    public static double StandardEase(double x) => EvalCubicBezier(x, 0.2, 0.0, 0.0, 1.0);

    /// <summary>Arc enter easing: <c>cubic-bezier(0, 0, 0.2, 1)</c>.</summary>
    public static double EnterEase(double x) => EvalCubicBezier(x, 0.0, 0.0, 0.2, 1.0);

    /// <summary>CSS ease-out: <c>cubic-bezier(0, 0, 0.58, 1)</c>.</summary>
    public static double EaseOut(double x) => EvalCubicBezier(x, 0.0, 0.0, 0.58, 1.0);

    /// <summary>Reduced-motion busy pulse opacity (0.45..1.0 sine breath over 1.8 s).</summary>
    public static double BusyPulseOpacity(double phaseSeconds)
    {
        const double period = 1.8;
        double wave = 0.5 + 0.5 * Math.Cos((phaseSeconds % period) / period * Math.Tau);
        return 0.45 + 0.55 * wave;
    }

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
            if (Math.Abs(dx) < 1e-6) break;
            t = Math.Clamp(t - (bx - x) / dx, 0.0, 1.0);
        }

        double u = 1.0 - t;
        return 3.0 * u * u * t * y1 + 3.0 * u * t * t * y2 + t * t * t;
    }

    internal static bool TryParseCssPx(string? raw, float rootFontSize, out float px)
    {
        px = 0f;
        if (string.IsNullOrWhiteSpace(raw)) return false;
        ReadOnlySpan<char> span = raw.AsSpan().Trim();
        float scale = 1f;
        if (span.EndsWith("px", StringComparison.OrdinalIgnoreCase))
        {
            span = span[..^2].TrimEnd();
        }
        else if (span.EndsWith("rem", StringComparison.OrdinalIgnoreCase))
        {
            span = span[..^3].TrimEnd();
            scale = rootFontSize > 0f ? rootFontSize : 16f;
        }
        else if (span.EndsWith("em", StringComparison.OrdinalIgnoreCase))
        {
            span = span[..^2].TrimEnd();
            scale = rootFontSize > 0f ? rootFontSize : 16f;
        }
        if (float.TryParse(span, NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed) && float.IsFinite(parsed) && parsed > 0f)
        {
            px = parsed * scale;
            return true;
        }
        return false;
    }

    internal static float ResolveCssPx(ComputedStyle? style, string customProp, float fallback)
    {
        if (style is null) return fallback;
        string? raw = style.GetCustomPropertyText(customProp);
        if (TryParseCssPx(raw, style.FontSize > 0f ? style.FontSize : 16f, out float px))
        {
            return px;
        }
        return fallback;
    }

    internal static (float FontSize, float LineHeight) ResolveFontMetrics(
        ComputedStyle? style,
        string sizeProp,
        string lineHeightProp,
        float defaultSize,
        float defaultLineHeight)
    {
        if (style is null)
        {
            return (defaultSize, defaultLineHeight);
        }

        float fontSize = defaultSize;
        bool customSize = TryParseCssPx(style.GetCustomPropertyText(sizeProp), 16f, out float customFontPx);
        if (customSize)
        {
            fontSize = customFontPx;
        }
        else if (style.FontSize > 0.5f && float.IsFinite(style.FontSize))
        {
            fontSize = style.FontSize;
        }

        float lineHeight = defaultLineHeight;
        if (TryParseCssPx(style.GetCustomPropertyText(lineHeightProp), fontSize, out float customLhPx))
        {
            lineHeight = customLhPx;
        }
        else if (!customSize && style.LineHeight.Kind != LineHeightKind.Normal)
        {
            float resolved = style.LineHeight.Resolve(fontSize, defaultLineHeight / MathF.Max(1f, defaultSize));
            if (resolved > 0.5f && float.IsFinite(resolved))
            {
                lineHeight = resolved;
            }
        }
        else if (MathF.Abs(fontSize - defaultSize) > 0.05f)
        {
            lineHeight = MathF.Round(defaultLineHeight * (fontSize / MathF.Max(1f, defaultSize)) * 10f) / 10f;
        }

        return (fontSize, lineHeight);
    }

    internal static float ResolveIconSize(ComputedStyle? style, string primaryProp, string? secondaryProp, float fallback)
    {
        if (style is null) return fallback;
        if (TryParseCssPx(style.GetCustomPropertyText(primaryProp), 16f, out float px1))
        {
            return px1;
        }
        if (secondaryProp is not null && TryParseCssPx(style.GetCustomPropertyText(secondaryProp), 16f, out float px2))
        {
            return px2;
        }
        if (style.Width.Kind == SizeKind.LengthPercentage)
        {
            var lp = style.Width.Value;
            if (lp.IsFixed && lp.Length > 0.5f && float.IsFinite(lp.Length))
            {
                return lp.Length;
            }
        }
        if (style.Height.Kind == SizeKind.LengthPercentage)
        {
            var lp = style.Height.Value;
            if (lp.IsFixed && lp.Length > 0.5f && float.IsFinite(lp.Length))
            {
                return lp.Length;
            }
        }
        return fallback;
    }
}
