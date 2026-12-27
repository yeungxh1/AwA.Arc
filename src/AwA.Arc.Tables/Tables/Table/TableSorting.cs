using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc;

/// <summary>
/// 1:1 port of <c>TKCode.Arc</c>'s <c>TableValues</c>: numeric parsing, natural text collation
/// (digit runs compared numerically, case/accent-insensitive with AOT invariant fallback),
/// and empty-last sorting semantics.
/// </summary>
public static class TableValues
{
    private static readonly CompareInfo s_compare = global::AwA.Arc.ArcCulture.Get("en").CompareInfo;
    private static readonly CompareOptions s_options = ProbeOptions();

    /// <summary>Returns true when a cell string is null or empty.</summary>
    public static bool IsEmpty(string? value) => string.IsNullOrEmpty(value);

    /// <summary>
    /// Attempts to parse a formatted numeric cell string (supporting leading currency symbols,
    /// trailing percent sign, sign prefix, and thousands separators).
    /// </summary>
    public static bool TryParseNumeric(string? value, out double number)
    {
        number = 0;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        ReadOnlySpan<char> span = value.AsSpan().Trim();
        if (span.Length == 0)
        {
            return false;
        }

        bool negative = false;
        if (span[0] == '-' || span[0] == '\u2212')
        {
            negative = true;
            span = span[1..].TrimStart();
        }
        else if (span[0] == '+')
        {
            span = span[1..].TrimStart();
        }

        if (span.Length > 0 && (span[0] == '$' || span[0] == '€' || span[0] == '£' || span[0] == '¥'))
        {
            span = span[1..].TrimStart();
        }

        if (span.Length > 0 && span[^1] == '%')
        {
            span = span[..^1].TrimEnd();
        }

        if (span.Length == 0)
        {
            return false;
        }

        if (!double.TryParse(span, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out double parsed))
        {
            return false;
        }

        number = negative ? -parsed : parsed;
        return true;
    }

    /// <summary>
    /// Compares two cell values in ascending order: numbers numerically, everything else with
    /// <see cref="CompareNatural"/>. Empty values always sort last regardless of direction when
    /// used with <see cref="CompareForSort"/>.
    /// </summary>
    public static int Compare(string a, string b, Func<string, string, int>? customComparer = null)
    {
        if (customComparer is not null)
        {
            return customComparer(a, b);
        }

        if (TryParseNumeric(a, out double da) && TryParseNumeric(b, out double db))
        {
            return da.CompareTo(db);
        }

        return CompareNatural(a, b);
    }

    /// <summary>
    /// Compares two cell values for table sorting with stability tie-breaker and empty-values-last
    /// in both ascending and descending directions (matching <c>TKCode.Arc</c>).
    /// When <paramref name="customComparer"/> is provided, it receives empty values as <see cref="string.Empty"/>
    /// directly so callers can implement custom empty ordering such as <c>NULLS FIRST</c>.
    /// </summary>
    public static int CompareForSort(
        string? left,
        string? right,
        int leftOriginalIndex,
        int rightOriginalIndex,
        bool descending,
        Func<string, string, int>? customComparer = null)
    {
        if (customComparer is not null)
        {
            int customCmp = customComparer(left ?? string.Empty, right ?? string.Empty);
            if (descending)
            {
                customCmp = -customCmp;
            }
            return customCmp != 0 ? customCmp : leftOriginalIndex.CompareTo(rightOriginalIndex);
        }

        bool emptyLeft = IsEmpty(left);
        bool emptyRight = IsEmpty(right);
        if (emptyLeft || emptyRight)
        {
            return emptyLeft == emptyRight
                ? leftOriginalIndex.CompareTo(rightOriginalIndex)
                : emptyLeft ? 1 : -1;
        }

        int cmp = Compare(left!, right!);
        if (descending)
        {
            cmp = -cmp;
        }

        return cmp != 0 ? cmp : leftOriginalIndex.CompareTo(rightOriginalIndex);
    }

    /// <summary>
    /// Natural text order: digit runs compare as arbitrarily long unsigned integers, digits sort
    /// before letters, and text runs compare case- and accent-insensitively.
    /// </summary>
    public static int CompareNatural(string a, string b)
    {
        int i = 0;
        int j = 0;
        while (i < a.Length && j < b.Length)
        {
            bool digitA = char.IsAsciiDigit(a[i]);
            bool digitB = char.IsAsciiDigit(b[j]);
            if (digitA && digitB)
            {
                int si = i;
                int sj = j;
                while (i < a.Length && char.IsAsciiDigit(a[i]))
                {
                    i++;
                }
                while (j < b.Length && char.IsAsciiDigit(b[j]))
                {
                    j++;
                }

                ReadOnlySpan<char> runA = a.AsSpan(si, i - si).TrimStart('0');
                ReadOnlySpan<char> runB = b.AsSpan(sj, j - sj).TrimStart('0');
                if (runA.Length != runB.Length)
                {
                    return runA.Length.CompareTo(runB.Length);
                }

                int digits = runA.SequenceCompareTo(runB);
                if (digits != 0)
                {
                    return Math.Sign(digits);
                }

                continue;
            }

            if (digitA != digitB)
            {
                return digitA ? -1 : 1;
            }

            int startA = i;
            int startB = j;
            while (i < a.Length && !char.IsAsciiDigit(a[i]))
            {
                i++;
            }
            while (j < b.Length && !char.IsAsciiDigit(b[j]))
            {
                j++;
            }

            int text = s_compare.Compare(a, startA, i - startA, b, startB, j - startB, s_options);
            if (text != 0)
            {
                return Math.Sign(text);
            }
        }

        return (a.Length - i).CompareTo(b.Length - j);
    }

    private static CompareOptions ProbeOptions()
    {
        try
        {
            _ = global::AwA.Arc.ArcCulture.Get("en").CompareInfo.Compare(
                "a", "B", CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace);
            return CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        }
        catch (Exception)
        {
            return CompareOptions.OrdinalIgnoreCase;
        }
    }
}

/// <summary>Result of viewport window calculation for virtualized <see cref="Table"/> rendering.</summary>
public readonly record struct TableViewportWindow(
    int StartIndex,
    int EndIndex,
    double TopSpacerHeight,
    double BottomSpacerHeight,
    double TotalHeight)
{
    public int VisibleCount => Math.Max(0, EndIndex - StartIndex);
}

/// <summary>
/// Memoized sort/filter index and O(1) virtualization window calculator for <see cref="Table"/>.
/// Eliminates O(N log N) re-sorting and O(N) list allocations on scroll, hover, focus, or selection updates.
/// </summary>
internal sealed class TableViewIndex
{
    private IReadOnlyList<TableRow>? _cachedRows;
    private int _cachedRowCount = -1;
    private string? _cachedSortKey;
    private TableSortDirection _cachedSortDirection;
    private Func<string, string, int>? _cachedComparer;
    private string? _cachedFilterQuery;
    private Func<TableRow, bool>? _cachedFilterPredicate;
    private bool _cachedExternalSort;

    private int[] _order = [];
    private int[] _positionBySource = [];
    private readonly Dictionary<string, int> _sourceIndexById = new(StringComparer.Ordinal);

    /// <summary>Display-order array of source row indices.</summary>
    public int[] Order => _order;

    /// <summary>Total number of visible (post-filter) rows.</summary>
    public int Count => _order.Length;

    /// <summary>Ensures the cached display order matches the current rows, sort, and filter inputs.</summary>
    public void Ensure(
        IReadOnlyList<TableRow> rows,
        string? sortKey,
        TableSortDirection sortDirection,
        Func<string, string, int>? customComparer,
        string? filterQuery,
        Func<TableRow, bool>? filterPredicate,
        bool externalSort = false)
    {
        bool sameInputs =
            ReferenceEquals(_cachedRows, rows) &&
            _cachedRowCount == rows.Count &&
            string.Equals(_cachedSortKey, sortKey, StringComparison.Ordinal) &&
            _cachedSortDirection == sortDirection &&
            ReferenceEquals(_cachedComparer, customComparer) &&
            string.Equals(_cachedFilterQuery, filterQuery, StringComparison.Ordinal) &&
            ReferenceEquals(_cachedFilterPredicate, filterPredicate) &&
            _cachedExternalSort == externalSort;

        if (sameInputs)
        {
            return;
        }

        _cachedRows = rows;
        _cachedRowCount = rows.Count;
        _cachedSortKey = sortKey;
        _cachedSortDirection = sortDirection;
        _cachedComparer = customComparer;
        _cachedFilterQuery = filterQuery;
        _cachedFilterPredicate = filterPredicate;
        _cachedExternalSort = externalSort;

        int sourceCount = rows.Count;
        _sourceIndexById.Clear();
        if (_positionBySource.Length != sourceCount)
        {
            _positionBySource = new int[sourceCount];
        }
        Array.Fill(_positionBySource, -1);

        bool hasQuery = !string.IsNullOrWhiteSpace(filterQuery);
        string query = hasQuery ? filterQuery!.Trim() : string.Empty;

        int[] order;
        if (!hasQuery && filterPredicate is null)
        {
            order = new int[sourceCount];
            for (int i = 0; i < sourceCount; i++)
            {
                order[i] = i;
                _sourceIndexById[rows[i].Id] = i;
            }
        }
        else
        {
            var matched = new List<int>(sourceCount);
            for (int i = 0; i < sourceCount; i++)
            {
                var row = rows[i];
                _sourceIndexById[row.Id] = i;
                if (filterPredicate is not null && !filterPredicate(row))
                {
                    continue;
                }
                if (hasQuery && !MatchesQuery(row, query))
                {
                    continue;
                }
                matched.Add(i);
            }
            order = matched.ToArray();
        }

        if (!externalSort && !string.IsNullOrEmpty(sortKey) && sortDirection != TableSortDirection.None && order.Length > 1)
        {
            string key = sortKey;
            bool desc = sortDirection == TableSortDirection.Descending;
            // Pre-extract sort strings once (O(N)) to avoid repeated dictionary lookups in O(N log N) comparisons.
            var keys = new string?[sourceCount];
            for (int i = 0; i < order.Length; i++)
            {
                int src = order[i];
                keys[src] = rows[src].Cells.TryGetValue(key, out var val) ? val : null;
            }

            Array.Sort(order, (a, b) => TableValues.CompareForSort(keys[a], keys[b], a, b, desc, customComparer));
        }

        for (int displayIdx = 0; displayIdx < order.Length; displayIdx++)
        {
            _positionBySource[order[displayIdx]] = displayIdx;
        }

        _order = order;
    }

    public bool TryGetDisplayIndex(string rowId, out int displayIndex)
    {
        if (_sourceIndexById.TryGetValue(rowId, out int sourceIndex) &&
            (uint)sourceIndex < (uint)_positionBySource.Length)
        {
            displayIndex = _positionBySource[sourceIndex];
            return displayIndex >= 0;
        }

        displayIndex = -1;
        return false;
    }

    public bool TryGetSourceIndex(string rowId, out int sourceIndex) =>
        _sourceIndexById.TryGetValue(rowId, out sourceIndex);

    /// <summary>Computes the visible row slice and top/bottom spacer heights in O(1).</summary>
    public static TableViewportWindow ComputeWindow(
        int totalRows,
        double scrollOffsetY,
        double viewportHeight,
        double rowHeight,
        int overscanRows)
    {
        if (totalRows <= 0)
        {
            return new TableViewportWindow(0, 0, 0, 0, 0);
        }

        double safeRowHeight = Math.Max(16.0, rowHeight);
        double safeViewport = Math.Max(safeRowHeight, viewportHeight);
        double totalHeight = totalRows * safeRowHeight;
        double clampedOffset = Math.Clamp(scrollOffsetY, 0.0, Math.Max(0.0, totalHeight - safeViewport));
        int overscan = Math.Max(0, overscanRows);

        int firstVisible = (int)Math.Floor(clampedOffset / safeRowHeight);
        int visibleCount = (int)Math.Ceiling(safeViewport / safeRowHeight) + 1;

        int start = Math.Max(0, firstVisible - overscan);
        int end = Math.Min(totalRows, firstVisible + visibleCount + overscan);

        double topSpacer = start * safeRowHeight;
        double bottomSpacer = Math.Max(0.0, (totalRows - end) * safeRowHeight);

        return new TableViewportWindow(start, end, topSpacer, bottomSpacer, totalHeight);
    }

    private static bool MatchesQuery(TableRow row, string query)
    {
        if (row.Id.Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        foreach (var kv in row.Cells)
        {
            if (!string.IsNullOrEmpty(kv.Value) && kv.Value.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
}
