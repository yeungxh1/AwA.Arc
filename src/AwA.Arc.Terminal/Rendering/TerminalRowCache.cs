using System.Collections.Generic;

namespace AwA.Arc.Terminal;

/// <summary>Content-hash keyed row cache avoiding redundant color/run resolution for unchanged rows.</summary>
public sealed class TerminalRowCache
{
    public readonly record struct CellRun(
        int StartCol,
        int SpanCols,
        TerminalRgb Background,
        TerminalRgb Foreground,
        TerminalRgb UnderlineColor,
        StyleFlags Flags,
        UnderlineStyle Underline,
        bool HasCustomBackground,
        bool HasHyperlink);

    public sealed record CachedRow(ulong RowId, ulong ContentHash, CellRun[] Runs);

    private readonly Dictionary<ulong, CachedRow> _entries = new();
    private readonly int _maxEntries;
    private TerminalPalette? _ownerPalette;

    public TerminalRowCache(int maxEntries = 256)
    {
        _maxEntries = maxEntries > 16 ? maxEntries : 256;
    }

    public long Hits { get; private set; }
    public long Misses { get; private set; }
    public int Count => _entries.Count;

    public void Clear()
    {
        _entries.Clear();
        _ownerPalette = null;
    }

    public CachedRow GetOrBuild(
        RowSnapshot row,
        TerminalPalette palette,
        bool boldIsBright,
        double minimumContrastRatio)
    {
        if (!ReferenceEquals(_ownerPalette, palette))
        {
            _entries.Clear();
            _ownerPalette = palette;
        }

        ulong key = row.ContentHash ^ (boldIsBright ? 0x9E3779B97F4A7C15UL : 0UL) ^ (ulong)(minimumContrastRatio * 1000.0);
        if (_entries.TryGetValue(row.RowId, out var cached) && cached.ContentHash == key)
        {
            Hits++;
            return cached;
        }

        Misses++;
        var runs = BuildRuns(row, palette, boldIsBright, minimumContrastRatio);
        cached = new CachedRow(row.RowId, key, runs);
        if (_entries.Count >= _maxEntries)
        {
            _entries.Clear();
        }
        _entries[row.RowId] = cached;
        return cached;
    }

    private static CellRun[] BuildRuns(
        RowSnapshot row,
        TerminalPalette palette,
        bool boldIsBright,
        double minimumContrastRatio)
    {
        var runs = new List<CellRun>(row.Cells.Length / 4 + 1);
        int cols = row.Cells.Length;
        int col = 0;
        while (col < cols)
        {
            int styleIdx = TCell.StyleIndex(row.Cells[col]);
            var style = (uint)styleIdx < (uint)row.Styles.Length ? row.Styles[styleIdx] : ResolvedStyle.Default;
            int start = col;
            col++;
            while (col < cols && TCell.StyleIndex(row.Cells[col]) == styleIdx)
            {
                col++;
            }

            ResolveColors(style, palette, boldIsBright, minimumContrastRatio, out var fg, out var bg, out var ul, out bool hasCustomBg);
            runs.Add(new CellRun(start, col - start, bg, fg, ul, style.Flags, style.Underline, hasCustomBg, style.HyperlinkId > 0));
        }

        return runs.ToArray();
    }

    internal static void ResolveColors(
        in ResolvedStyle style,
        TerminalPalette palette,
        bool boldIsBright,
        double minimumContrastRatio,
        out TerminalRgb fg,
        out TerminalRgb bg,
        out TerminalRgb ul,
        out bool hasCustomBg)
    {
        var fgColor = style.Foreground;
        if (boldIsBright && (style.Flags & StyleFlags.Bold) != 0 && fgColor.IsPalette && fgColor.PaletteIndex < 8)
        {
            fgColor = TerminalColor.Palette((byte)(fgColor.PaletteIndex + 8));
        }

        fg = palette.Resolve(fgColor, isForeground: true);
        bg = palette.Resolve(style.Background, isForeground: false);
        hasCustomBg = !style.Background.IsDefault;

        if ((style.Flags & StyleFlags.Inverse) != 0)
        {
            (fg, bg) = (bg, fg);
            hasCustomBg = true;
        }

        if ((style.Flags & StyleFlags.Faint) != 0)
        {
            fg = TerminalColorMath.Mix(fg, bg, 0.45);
        }

        if (minimumContrastRatio > 1.0)
        {
            fg = TerminalColorMath.EnsureContrast(fg, bg, minimumContrastRatio);
        }

        ul = style.UnderlineColor.IsDefault ? fg : palette.Resolve(style.UnderlineColor, isForeground: true);
    }
}
