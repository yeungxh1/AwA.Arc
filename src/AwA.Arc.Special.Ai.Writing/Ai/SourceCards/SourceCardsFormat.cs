using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Pure rules of <see cref="SourceCards"/> (1:1 port of official <c>TKCode.Arc.SourceCardsFormat</c>):
/// domain and monogram extraction, duration formatting, responsive column count, grid cell planning,
/// site summary joining, and inline citation token parsing. No state, no UI.
/// </summary>
public static class SourceCardsFormat
{
    private const long TenthsPerMinute = 600;
    private static readonly SearchValues<char> s_hostDelims = SearchValues.Create("/?#:");

    /// <summary>Below this width (px) the grid has two columns (Arc's container query).</summary>
    public const double NarrowWidth = 540.0;

    /// <summary>The host of <paramref name="url"/> without "www.", or the text itself when it is not an address.</summary>
    public static string Domain(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return string.Empty;
        }
        ReadOnlySpan<char> span = url.AsSpan().Trim();
        // Fast path for standard http(s)://host/... URLs (avoids System.Uri + UriInfo allocations)
        int schemeIdx = span.IndexOf("://", StringComparison.Ordinal);
        if (schemeIdx > 0)
        {
            ReadOnlySpan<char> scheme = span[..schemeIdx];
            if (scheme.Equals("https", StringComparison.OrdinalIgnoreCase)
                || scheme.Equals("http", StringComparison.OrdinalIgnoreCase))
            {
                ReadOnlySpan<char> rest = span[(schemeIdx + 3)..];
                int end = rest.IndexOfAny(s_hostDelims);
                ReadOnlySpan<char> hostSpan = end < 0 ? rest : rest[..end];
                if (hostSpan.Length > 0 && !hostSpan.Contains('@') && !hostSpan.Contains('['))
                {
                    if (hostSpan.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
                    {
                        hostSpan = hostSpan[4..];
                    }
                    bool hasUpper = false;
                    for (int i = 0; i < hostSpan.Length; i++)
                    {
                        if ((uint)(hostSpan[i] - 'A') <= ('Z' - 'A'))
                        {
                            hasUpper = true;
                            break;
                        }
                    }
                    return hasUpper ? hostSpan.ToString().ToLowerInvariant() : hostSpan.ToString();
                }
            }
        }

        string text = span.Length == url.Length ? url : span.ToString();
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || string.IsNullOrEmpty(uri.Host))
        {
            Uri.TryCreate("https://" + text, UriKind.Absolute, out uri);
        }
        string? host = uri?.Host;
        if (string.IsNullOrEmpty(host))
        {
            return text;
        }
        return host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? host[4..] : host;
    }

    /// <summary>
    /// The letter of the disc drawn for a source without an icon: the first letter of the site's name part of the domain
    /// ("developer.webref.example" gives W, "edgehost.example" gives E), or of the title when there is no domain.
    /// </summary>
    public static string Monogram(string? domain, string? title = null)
    {
        if (!string.IsNullOrEmpty(domain))
        {
            string[] parts = domain.Split('.', StringSplitOptions.RemoveEmptyEntries);
            string name = parts.Length >= 2 ? parts[^2] : parts.Length == 1 ? parts[0] : string.Empty;
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                if (char.IsLetterOrDigit(c))
                {
                    return char.ToUpperInvariant(c).ToString();
                }
            }
        }
        if (!string.IsNullOrEmpty(title))
        {
            for (int i = 0; i < title.Length; i++)
            {
                char c = title[i];
                if (char.IsLetterOrDigit(c))
                {
                    return char.ToUpperInvariant(c).ToString();
                }
            }
        }
        return "?";
    }

    /// <summary>Search time: tenths of a second under a minute ("2.1s", "0.8s"), then minutes and seconds ("1m 5s").</summary>
    public static string Duration(TimeSpan time)
    {
        if (time < TimeSpan.Zero)
        {
            time = TimeSpan.Zero;
        }
        long ms = Math.Max(0, (long)Math.Round(time.TotalMilliseconds, MidpointRounding.AwayFromZero));
        long tenths = (ms + 50) / 100;
        if (tenths < TenthsPerMinute)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{tenths / 10}.{tenths % 10}s");
        }
        long totalSeconds = Math.Max(0, (long)Math.Floor(time.TotalMilliseconds / 1000.0 + 0.5));
        return string.Create(CultureInfo.InvariantCulture, $"{totalSeconds / 60}m {totalSeconds % 60}s");
    }

    /// <summary>The columns at <paramref name="width"/>: <paramref name="max"/> + 1, or two below <see cref="NarrowWidth"/>.</summary>
    public static int Columns(double width, int max, double narrowWidth = NarrowWidth)
    {
        int wide = Math.Max(1, max) + 1;
        return width < narrowWidth ? Math.Min(2, wide) : wide;
    }

    /// <summary>
    /// What each cell shows. <paramref name="arrived"/> sources are here and <paramref name="reserved"/> slots are held for
    /// the total (the larger of the two counts). Collapsed with more slots than <paramref name="max"/>, the first
    /// <paramref name="max"/> cells show their card or slot and the next cell shows the stack once a source past them has
    /// arrived (a slot until then). Expanded, or within <paramref name="max"/>, every slot has its cell.
    /// </summary>
    internal static List<SourceCardsCell> Plan(int arrived, int reserved, int max, bool expanded)
    {
        max = Math.Max(1, max);
        arrived = Math.Max(0, arrived);
        int slots = Math.Max(arrived, reserved);
        var cells = new List<SourceCardsCell>(Math.Min(slots, 64) + 1);
        int shown = expanded || slots <= max ? slots : max;
        for (int i = 0; i < shown; i++)
        {
            cells.Add(new SourceCardsCell(i < arrived ? SourceCardsCellKind.Card : SourceCardsCellKind.Skeleton, i));
        }
        if (shown < slots)
        {
            cells.Add(arrived > max
                ? new SourceCardsCell(SourceCardsCellKind.Stack, max)
                : new SourceCardsCell(SourceCardsCellKind.Skeleton, max));
        }
        return cells;
    }

    /// <summary>The number of rows <paramref name="cells"/> take in <paramref name="columns"/> columns.</summary>
    public static int Rows(int cells, int columns)
        => cells <= 0 ? 0 : (cells + Math.Max(1, columns) - 1) / Math.Max(1, columns);

    /// <summary>Joins up to three distinct site names for the stack ("WebRef, DevAnswers, Edgehost Docs"), with ", …" past them.</summary>
    public static string Sites(IEnumerable<string> names)
    {
        var list = new List<string>(4);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool overflow = false;
        foreach (string name in names)
        {
            if (string.IsNullOrWhiteSpace(name)) continue;
            if (!seen.Add(name)) continue;
            if (list.Count < 3)
            {
                list.Add(name);
            }
            else
            {
                overflow = true;
                break;
            }
        }
        string text = string.Join(", ", list);
        return overflow ? text + ", …" : text;
    }

    /// <summary>Invariant integer text.</summary>
    public static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// The citation number of a word of a simulated answer ("[3]", "[6].", "[4];"), with the punctuation after it in
    /// <paramref name="trailing"/>, or null for a plain word.
    /// </summary>
    public static int? CitationOf(string token, out string trailing)
    {
        trailing = string.Empty;
        if (string.IsNullOrEmpty(token) || token.Length < 3 || token[0] != '[')
        {
            return null;
        }
        int close = token.IndexOf(']');
        if (close < 2 || !int.TryParse(token.AsSpan(1, close - 1), NumberStyles.None, CultureInfo.InvariantCulture, out int n))
        {
            return null;
        }
        trailing = token[(close + 1)..];
        return n;
    }
}
