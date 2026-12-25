using System;
using System.Globalization;
using AwAUI;

namespace AwA.Arc;

/// <summary>Density mode for <see cref="PropertyGrid"/> matching TKCode.Arc's Regular and Compact tokens.</summary>
public enum PropertyGridDensity
{
    Regular,
    Compact,
}

/// <summary>Row ordering mode for <see cref="PropertyGrid"/>.</summary>
public enum PropertyGridSortMode
{
    Categorized,
    Alphabetical,
}

/// <summary>
/// Resolved geometry and OKLCH palette snapshot for one <see cref="PropertyGrid"/> render.
/// Mirrors <c>TKCode.Arc/Editors/PropertyGrid/PropertyGridToken.cs</c>.
/// </summary>
public sealed class PropertyGridPalette
{
    public bool IsDark { get; init; }
    public PropertyGridDensity Density { get; init; }

    public double RowHeight { get; init; }
    public double CategoryHeaderHeight { get; init; }
    public double DescriptionHeight { get; init; }
    public double DefaultLabelWidth { get; init; }
    public double MinLabelWidth { get; init; }
    public double MinEditorWidth { get; init; }
    public double SplitterWidth { get; init; }
    public double ChevronSize { get; init; }
    public double LabelGap { get; init; }

    public Color SurfaceBackground { get; init; }
    public Color CategoryHeaderBackground { get; init; }
    public Color CategoryHeaderHoverBackground { get; init; }
    public Color RowHoverBackground { get; init; }
    public Color SelectedRowBackground { get; init; }
    public Color DescriptionBackground { get; init; }
    public Color SplitterHairline { get; init; }
    public Color SplitterActiveHairline { get; init; }
    public Color ModifiedDotColor { get; init; }
    public Color DividerColor { get; init; }

    public string SurfaceBgCss { get; init; } = "";
    public string CategoryHeaderBgCss { get; init; } = "";
    public string CategoryHeaderHoverBgCss { get; init; } = "";
    public string RowHoverBgCss { get; init; } = "";
    public string SelectedRowBgCss { get; init; } = "";
    public string DescriptionBgCss { get; init; } = "";
    public string SplitterHairlineCss { get; init; } = "";
    public string SplitterActiveHairlineCss { get; init; } = "";
    public string ModifiedDotCss { get; init; } = "";
    public string DividerCss { get; init; } = "";
}

/// <summary>
/// Official TKCode.Arc <c>PropertyGridToken</c>, <c>PropertyGridItemToken</c>, and
/// <c>PropertyGridCategoryItemToken</c> geometry constants and O(1) reference-cached OKLCH palette resolver.
/// </summary>
public static class PropertyGridTokens
{
    // Regular density (TKCode.Arc PropertyGridToken / PropertyGridItemToken / PropertyGridCategoryItemToken)
    public const double RegularRowHeight = 40.0;
    public const double RegularCategoryHeaderHeight = 34.0;
    public const double RegularDescriptionHeight = 76.0;
    public const double RegularLabelGap = 10.0;

    // Compact density (TKCode.Arc ApplyCompact)
    public const double CompactRowHeight = 30.0;
    public const double CompactCategoryHeaderHeight = 28.0;
    public const double CompactDescriptionHeight = 56.0;
    public const double CompactLabelGap = 8.0;

    // Shared geometry (TKCode.Arc PropertyGrid.cs & PropertyGridItemToken)
    public const double DefaultLabelWidth = 140.0;
    public const double CompactDefaultLabelWidth = 128.0;
    public const double MinLabelWidth = 64.0;
    public const double MinEditorWidth = 96.0;
    public const double SplitterWidth = 7.0;
    public const double ChevronSize = 14.0;
    public const double IndentStep = 14.0;
    public const double ExpanderWidth = 18.0;

    // Single-slot per-density cache keyed by ArcDesignTokens reference (memoized by ArcThemeManager).
    private static ArcDesignTokens? s_cachedRegularTokens;
    private static PropertyGridPalette? s_cachedRegularPalette;
    private static ArcDesignTokens? s_cachedCompactTokens;
    private static PropertyGridPalette? s_cachedCompactPalette;

    /// <summary>Resolves (with O(1) reference caching) the OKLCH palette and geometry for <paramref name="tokens"/> and <paramref name="density"/>.</summary>
    public static PropertyGridPalette ResolvePalette(ArcDesignTokens tokens, PropertyGridDensity density)
    {
        ArgumentNullException.ThrowIfNull(tokens);

        if (density == PropertyGridDensity.Compact)
        {
            if (ReferenceEquals(s_cachedCompactTokens, tokens) && s_cachedCompactPalette is not null)
            {
                return s_cachedCompactPalette;
            }
            var computed = ComputePalette(tokens, density);
            s_cachedCompactTokens = tokens;
            s_cachedCompactPalette = computed;
            return computed;
        }
        else
        {
            if (ReferenceEquals(s_cachedRegularTokens, tokens) && s_cachedRegularPalette is not null)
            {
                return s_cachedRegularPalette;
            }
            var computed = ComputePalette(tokens, density);
            s_cachedRegularTokens = tokens;
            s_cachedRegularPalette = computed;
            return computed;
        }
    }

    private static PropertyGridPalette ComputePalette(ArcDesignTokens tokens, PropertyGridDensity density)
    {
        bool isDark = tokens.IsDark;
        bool compact = density == PropertyGridDensity.Compact;

        Color surfaceBg = tokens.Surface;
        Color catBg = Oklch.MixOklab(tokens.Surface, tokens.SurfaceMuted, isDark ? 0.72 : 0.60);
        Color catHoverBg = Oklch.MixOklab(tokens.SurfaceMuted, tokens.Foreground, isDark ? 0.05 : 0.03);
        Color rowHoverBg = Oklch.MixOklab(tokens.Surface, tokens.Foreground, isDark ? 0.045 : 0.032);
        Color selectedBg = Oklch.MixOklab(tokens.Surface, tokens.Accent, isDark ? 0.16 : 0.10);
        Color descBg = Oklch.MixOklab(tokens.Surface, tokens.SurfaceMuted, isDark ? 0.55 : 0.45);
        Color splitterHairline = tokens.BorderSubtle;
        Color splitterActive = tokens.Accent;
        Color modifiedDot = tokens.Accent;
        Color divider = tokens.BorderSubtle;

        return new PropertyGridPalette
        {
            IsDark = isDark,
            Density = density,
            RowHeight = compact ? CompactRowHeight : RegularRowHeight,
            CategoryHeaderHeight = compact ? CompactCategoryHeaderHeight : RegularCategoryHeaderHeight,
            DescriptionHeight = compact ? CompactDescriptionHeight : RegularDescriptionHeight,
            DefaultLabelWidth = compact ? CompactDefaultLabelWidth : DefaultLabelWidth,
            MinLabelWidth = MinLabelWidth,
            MinEditorWidth = MinEditorWidth,
            SplitterWidth = SplitterWidth,
            ChevronSize = ChevronSize,
            LabelGap = compact ? CompactLabelGap : RegularLabelGap,
            SurfaceBackground = surfaceBg,
            CategoryHeaderBackground = catBg,
            CategoryHeaderHoverBackground = catHoverBg,
            RowHoverBackground = rowHoverBg,
            SelectedRowBackground = selectedBg,
            DescriptionBackground = descBg,
            SplitterHairline = splitterHairline,
            SplitterActiveHairline = splitterActive,
            ModifiedDotColor = modifiedDot,
            DividerColor = divider,
            SurfaceBgCss = FormatCss(surfaceBg),
            CategoryHeaderBgCss = FormatCss(catBg),
            CategoryHeaderHoverBgCss = FormatCss(catHoverBg),
            RowHoverBgCss = FormatCss(rowHoverBg),
            SelectedRowBgCss = FormatCss(selectedBg),
            DescriptionBgCss = FormatCss(descBg),
            SplitterHairlineCss = FormatCss(splitterHairline),
            SplitterActiveHairlineCss = FormatCss(splitterActive),
            ModifiedDotCss = FormatCss(modifiedDot),
            DividerCss = FormatCss(divider),
        };
    }

    internal static string FormatCss(Color c)
    {
        byte r = (byte)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        byte g = (byte)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        byte b = (byte)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        float a = Math.Clamp(c.A, 0f, 1f);
        if (a >= 0.999f)
        {
            return string.Create(CultureInfo.InvariantCulture, $"rgb({r},{g},{b})");
        }
        double alpha = Math.Round(a, 3);
        return string.Create(CultureInfo.InvariantCulture, $"rgba({r},{g},{b},{alpha:0.###})");
    }
}
