using System;
using AwAUI;

namespace AwA.Arc;

/// <summary>Horizontal text and content alignment for a <see cref="TableColumn"/>.</summary>
public enum TableColumnAlignment
{
    Left = 0,
    Center = 1,
    Right = 2,
}

/// <summary>Sort direction of a <see cref="Table"/> column.</summary>
public enum TableSortDirection
{
    /// <summary>Rows preserve their original source order.</summary>
    None = 0,
    Ascending = 1,
    Descending = 2,
}

/// <summary>Vertical row and cell density preset for <see cref="Table"/>.</summary>
public enum TableDensity
{
    /// <summary>Standard Arc density (44px header, 52px rows, 16px inline padding).</summary>
    Default = 0,

    /// <summary>Compact Arc density (34px header, 36px rows, 12px inline padding).</summary>
    Compact = 1,

    /// <summary>Comfortable density (48px header, 56px rows, 18px inline padding).</summary>
    Comfortable = 2,
}

/// <summary>Row selection mode for <see cref="Table"/>.</summary>
public enum TableSelectionMode
{
    None = 0,
    Single = 1,
    Multiple = 2,
}

/// <summary>
/// Official 1:1 geometry constants and cached OKLCH palette resolution for <see cref="Table"/>,
/// matching <c>TKCode.Arc</c>'s <c>TableToken</c> and <c>TablePalette</c> (including <c>c5af74c8</c>
/// palette-caching optimizations that eliminate theme-switch cascades).
/// </summary>
public static class TableTokens
{
    // Standard density (TableToken.CalculateTokenValues)
    public const double HeaderHeight = 44.0;
    public const double RowHeight = 52.0;
    public const double CompactRowHeight = 36.0;
    public const double CompactHeaderHeight = 34.0;
    public const double ComfortableRowHeight = 56.0;
    public const double ComfortableHeaderHeight = 48.0;
    public const double NarrowFoldedRowHeight = 64.0;
    public const double NarrowHeaderHeight = 41.0;

    public const double CellBlockPadding = 14.0;
    public const double CompactCellBlockPadding = 8.0;
    public const double CellInlinePadding = 16.0;
    public const double CompactCellInlinePadding = 12.0;
    public const double ComfortableCellInlinePadding = 18.0;
    public const double PrimaryInsetSelectable = 8.0;
    public const double SelectColumnWidth = 44.0;
    public const double CompactSelectColumnWidth = 36.0;
    public const double EmptyRowHeight = 120.0;

    public const double FooterHeight = 44.0;
    public const double CompactFooterHeight = 34.0;
    public const double ClearButtonHeight = 30.0;
    public const double CompactClearButtonHeight = 24.0;
    public const double MinTableWidth = 560.0;
    public const double CompactBreakpoint = 620.0;

    // Checkbox & sort glyph geometry (TableCheckbox / TableHeaderCell)
    public const double CheckboxExtent = 18.0;
    public const double CheckboxRadius = 5.0;
    public const double SortGlyphExtent = 16.0;
    public const double SortGlyphGap = 6.0;
    public const double MinColumnWidth = 64.0;

    // Virtualization defaults
    public const int VirtualizationThreshold = 60;
    public const double DefaultViewportHeight = 420.0;
    public const int DefaultOverscanRows = 6;

    // Cached palette slot (lock-free atomic reference swap on theme change)
    private static volatile TablePaletteCacheEntry? s_cachedPalette;

    /// <summary>Returns the nominal row height in logical pixels for the given density.</summary>
    public static double RowHeightFor(TableDensity density) => density switch
    {
        TableDensity.Compact => CompactRowHeight,
        TableDensity.Comfortable => ComfortableRowHeight,
        _ => RowHeight,
    };

    /// <summary>Returns the header height in logical pixels for the given density.</summary>
    public static double HeaderHeightFor(TableDensity density) => density switch
    {
        TableDensity.Compact => CompactHeaderHeight,
        TableDensity.Comfortable => ComfortableHeaderHeight,
        _ => HeaderHeight,
    };

    /// <summary>Returns the footer height in logical pixels for the given density.</summary>
    public static double FooterHeightFor(TableDensity density) =>
        density == TableDensity.Compact ? CompactFooterHeight : FooterHeight;

    /// <summary>Returns the checkbox column width in logical pixels for the given density.</summary>
    public static double SelectColumnWidthFor(TableDensity density) =>
        density == TableDensity.Compact ? CompactSelectColumnWidth : SelectColumnWidth;

    /// <summary>
    /// Resolves and caches the OKLCH-mixed <see cref="TablePalette"/> for <paramref name="tokens"/>.
    /// Repeated calls for the same <see cref="ArcDesignTokens"/> instance return the cached snapshot
    /// in O(1) with zero allocations.
    /// </summary>
    public static TablePalette ResolvePalette(ArcDesignTokens tokens)
    {
        ArgumentNullException.ThrowIfNull(tokens);
        var cached = s_cachedPalette;
        if (cached is not null && ReferenceEquals(cached.Tokens, tokens))
        {
            return cached.Palette;
        }

        var palette = BuildPalette(tokens);
        s_cachedPalette = new TablePaletteCacheEntry(tokens, palette);
        return palette;
    }

    /// <summary>
    /// Returns a translucent overlay tint for cells in the active sorted column so row inset focus rings,
    /// hover washes, zebra striping, and selected row tints remain visibly unbroken.
    /// </summary>
    public static string SortedCellOverlayCss(TablePalette palette)
    {
        ArgumentNullException.ThrowIfNull(palette);
        return Oklch.ToCssHex(Oklch.WithAlpha(palette.Foreground, palette.IsDark ? 0.045 : 0.035));
    }

    private static TablePalette BuildPalette(ArcDesignTokens t)
    {
        Color surface = t.Surface;
        Color columnTint = t.SurfaceMuted;
        Color foreground = t.Foreground;
        Color accent = t.Accent;

        Color stripeBase = Oklch.MixOklab(surface, foreground, 0.02);
        Color stripeColumn = Oklch.MixOklab(columnTint, foreground, 0.02);

        Color hoverBase = Oklch.MixOklab(surface, foreground, 0.03);
        Color hoverColumn = Oklch.MixOklab(columnTint, foreground, 0.03);

        Color stripeHoverBase = Oklch.MixOklab(stripeBase, foreground, 0.03);
        Color stripeHoverColumn = Oklch.MixOklab(stripeColumn, foreground, 0.03);

        Color selectedBase = Oklch.MixOklab(surface, accent, 0.08);
        Color selectedColumn = Oklch.MixOklab(columnTint, accent, 0.08);

        Color selectedHoverBase = Oklch.MixOklab(surface, accent, 0.11);
        Color selectedHoverColumn = Oklch.MixOklab(columnTint, accent, 0.11);

        Color skeletonBase = Oklch.MixOklab(surface, foreground, t.IsDark ? 0.08 : 0.06);

        return new TablePalette(
            IsDark: t.IsDark,
            Surface: surface,
            ColumnTint: columnTint,
            Foreground: foreground,
            TextSecondary: t.TextSecondary,
            TextMuted: t.TextMuted,
            Border: t.Border,
            BorderSubtle: t.BorderSubtle,
            BorderStrong: t.BorderStrong,
            Accent: accent,
            AccentForeground: t.AccentForeground,
            StripeBase: stripeBase,
            StripeColumn: stripeColumn,
            HoverBase: hoverBase,
            HoverColumn: hoverColumn,
            StripeHoverBase: stripeHoverBase,
            StripeHoverColumn: stripeHoverColumn,
            SelectedBase: selectedBase,
            SelectedColumn: selectedColumn,
            SelectedHoverBase: selectedHoverBase,
            SelectedHoverColumn: selectedHoverColumn,
            SkeletonBase: skeletonBase,
            SurfaceCss: Oklch.ToCssHex(surface),
            ColumnTintCss: Oklch.ToCssHex(columnTint),
            StripeBaseCss: Oklch.ToCssHex(stripeBase),
            StripeColumnCss: Oklch.ToCssHex(stripeColumn),
            SelectedBaseCss: Oklch.ToCssHex(selectedBase),
            SelectedColumnCss: Oklch.ToCssHex(selectedColumn),
            BorderCss: Oklch.ToCssHex(t.Border),
            BorderSubtleCss: Oklch.ToCssHex(t.BorderSubtle),
            SkeletonBaseCss: Oklch.ToCssHex(skeletonBase));
    }

    private sealed class TablePaletteCacheEntry(ArcDesignTokens tokens, TablePalette palette)
    {
        public readonly ArcDesignTokens Tokens = tokens;
        public readonly TablePalette Palette = palette;
    }
}

/// <summary>Resolved OKLCH color palette and pre-formatted CSS hex values for <see cref="Table"/>.</summary>
public sealed record TablePalette(
    bool IsDark,
    Color Surface,
    Color ColumnTint,
    Color Foreground,
    Color TextSecondary,
    Color TextMuted,
    Color Border,
    Color BorderSubtle,
    Color BorderStrong,
    Color Accent,
    Color AccentForeground,
    Color StripeBase,
    Color StripeColumn,
    Color HoverBase,
    Color HoverColumn,
    Color StripeHoverBase,
    Color StripeHoverColumn,
    Color SelectedBase,
    Color SelectedColumn,
    Color SelectedHoverBase,
    Color SelectedHoverColumn,
    Color SkeletonBase,
    string SurfaceCss,
    string ColumnTintCss,
    string StripeBaseCss,
    string StripeColumnCss,
    string SelectedBaseCss,
    string SelectedColumnCss,
    string BorderCss,
    string BorderSubtleCss,
    string SkeletonBaseCss);
