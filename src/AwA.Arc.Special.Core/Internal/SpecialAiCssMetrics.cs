using System;
using System.Globalization;
using AwAUI.Css;
using AwAUI.Css.Values;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Resolves external CSS typography and icon sizing from <see cref="ComputedStyle"/> (CSS custom properties
/// and direct <c>font-size</c>/<c>line-height</c>/<c>width</c>/<c>height</c> rules) for canvas-drawn AI components,
/// preserving exact default constants when no external override is present.
/// </summary>
internal static class SpecialAiCssMetrics
{
    public static bool TryResolveLengthVar(ComputedStyle? style, string customProperty, out float px)
    {
        px = 0f;
        if (style is null || style.CustomProperties.Count == 0)
        {
            return false;
        }
        if (!style.CustomProperties.TryGetValue(customProperty, out var value) || value is null)
        {
            return false;
        }
        return TryParseLength(value.ToString(), style.FontSize, out px);
    }

    public static float ResolveFontSize(
        ComputedStyle? style,
        string customProperty,
        float defaultFontSize,
        string? fallbackCustomProperty = null)
    {
        if (TryResolveLengthVar(style, customProperty, out float varPx))
        {
            return varPx;
        }
        if (fallbackCustomProperty is not null && TryResolveLengthVar(style, fallbackCustomProperty, out float fbPx))
        {
            return fbPx;
        }
        if (style is not null)
        {
            float fs = style.FontSize;
            if (fs > 0.5f && float.IsFinite(fs))
            {
                return fs;
            }
        }
        return defaultFontSize;
    }

    public static float ResolveLineHeight(
        ComputedStyle? style,
        string customProperty,
        float resolvedFontSize,
        float defaultFontSize,
        float defaultLineHeight)
    {
        if (TryResolveLengthVar(style, customProperty, out float varPx))
        {
            return varPx;
        }
        if (style is not null)
        {
            var lh = style.LineHeight;
            if (lh.Kind == LineHeightKind.Length && lh.Value > 0.5f && float.IsFinite(lh.Value))
            {
                return lh.Value;
            }
            if (lh.Kind == LineHeightKind.Number && lh.Value > 0.1f && float.IsFinite(lh.Value))
            {
                return lh.Value * resolvedFontSize;
            }
        }
        if (defaultFontSize > 0.5f && MathF.Abs(resolvedFontSize - defaultFontSize) > 0.05f)
        {
            return defaultLineHeight * (resolvedFontSize / defaultFontSize);
        }
        return defaultLineHeight;
    }

    public static float ResolveIconSize(
        ComputedStyle? style,
        string customProperty,
        float defaultSize,
        string? fallbackCustomProperty = null)
    {
        if (TryResolveLengthVar(style, customProperty, out float varPx))
        {
            return varPx;
        }
        if (fallbackCustomProperty is not null && TryResolveLengthVar(style, fallbackCustomProperty, out float fbPx))
        {
            return fbPx;
        }
        if (style is not null)
        {
            bool hasW = TryGetDefinitePx(style.Width, out float w);
            bool hasH = TryGetDefinitePx(style.Height, out float h);
            if (hasW && hasH) return MathF.Min(w, h);
            if (hasW) return w;
            if (hasH) return h;
        }
        return defaultSize;
    }

    public static bool TryGetDefinitePx(SizeValue size, out float px)
    {
        px = 0f;
        if (!size.IsLengthPercentage) return false;
        var lp = size.Value;
        if (lp.Percentage != 0f || lp.Calc is not null) return false;
        float v = lp.Length;
        if (v > 0.5f && float.IsFinite(v))
        {
            px = v;
            return true;
        }
        return false;
    }

    private static bool TryParseLength(string? text, float referenceFontSize, out float px)
    {
        px = 0f;
        if (string.IsNullOrWhiteSpace(text)) return false;
        ReadOnlySpan<char> span = text.AsSpan().Trim();
        if (span.Length == 0) return false;

        float scale = 1f;
        if (span.EndsWith("px", StringComparison.OrdinalIgnoreCase))
        {
            span = span[..^2].TrimEnd();
        }
        else if (span.EndsWith("rem", StringComparison.OrdinalIgnoreCase))
        {
            span = span[..^3].TrimEnd();
            scale = 16f;
        }
        else if (span.EndsWith("em", StringComparison.OrdinalIgnoreCase))
        {
            span = span[..^2].TrimEnd();
            scale = referenceFontSize > 0.5f && float.IsFinite(referenceFontSize) ? referenceFontSize : 14f;
        }

        if (float.TryParse(span, NumberStyles.Float, CultureInfo.InvariantCulture, out float v)
            && v > 0.5f
            && float.IsFinite(v))
        {
            px = v * scale;
            return true;
        }
        return false;
    }
}
