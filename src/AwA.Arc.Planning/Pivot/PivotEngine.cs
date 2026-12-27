using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc.Planning;

/// <summary>
/// Pure, zero-reflection pivoting engine supporting nested multi-dimension rows &amp; columns,
/// expand/collapse subtrees, subtotals &amp; grand totals, Top N filtering, sort &amp; value filters,
/// and drill-down row extraction.
/// </summary>
public static class PivotEngine
{
    private const char PathSep = '\u001F';

    public static string JoinPath(IReadOnlyList<string> path)
        => path.Count == 0 ? "__GRAND_TOTAL__" : string.Join(PathSep, path);

    /// <summary>Computes a complete <see cref="PivotResult"/> from in-memory rows.</summary>
    public static PivotResult Compute(
        IReadOnlyList<object> rows,
        IReadOnlyList<PivotField> fields,
        PivotTopNFilter? topN = null,
        IReadOnlySet<string>? collapsedRowPaths = null,
        IReadOnlySet<string>? collapsedColPaths = null)
    {
        var rowDims = new List<PivotField>();
        var colDims = new List<PivotField>();
        var values = new List<PivotField>();
        var filters = new List<PivotField>();

        for (int i = 0; i < fields.Count; i++)
        {
            var f = fields[i];
            switch (f.Zone)
            {
                case PivotZone.Rows: rowDims.Add(f); break;
                case PivotZone.Columns: colDims.Add(f); break;
                case PivotZone.Values: values.Add(f); break;
                case PivotZone.Filters: filters.Add(f); break;
            }
        }

        // Apply dimension member filters + measure value filters
        var filtered = new List<object>(rows.Count);
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            if (!PassesFilters(r, filters, rowDims, colDims, values)) continue;
            filtered.Add(r);
        }

        // Apply Top N filter on target dimension if configured
        if (topN is { Count: > 0 })
        {
            filtered = ApplyTopN(filtered, fields, topN);
        }

        var rowNodes = BuildAxisNodes(filtered, rowDims, collapsedRowPaths, values, isRow: true);
        var colNodes = BuildAxisNodes(filtered, colDims, collapsedColPaths, values, isRow: false);

        int measureCount = Math.Max(1, values.Count);
        var matrix = new double?[rowNodes.Count, colNodes.Count * measureCount];
        var formatted = new string?[rowNodes.Count, colNodes.Count * measureCount];

        // Evaluate cells directly (clean, accurate for DistinctCount/Average/Min/Max/Sum/Count)
        for (int r = 0; r < rowNodes.Count; r++)
        {
            var rn = rowNodes[r];
            for (int c = 0; c < colNodes.Count; c++)
            {
                var cn = colNodes[c];
                if (values.Count == 0)
                {
                    double cnt = FilterByPaths(filtered, rowDims, rn.Path, colDims, cn.Path).Count;
                    matrix[r, c] = cnt;
                    formatted[r, c] = cnt.ToString("N0", CultureInfo.InvariantCulture);
                }
                else
                {
                    var subset = FilterByPaths(filtered, rowDims, rn.Path, colDims, cn.Path);
                    for (int m = 0; m < values.Count; m++)
                    {
                        var mf = values[m];
                        double? agg = AggregateRows(subset, mf);
                        int colSlot = c * values.Count + m;
                        matrix[r, colSlot] = agg;
                        formatted[r, colSlot] = FormatMeasure(agg, mf);
                    }
                }
            }
        }

        return new PivotResult(rowNodes, colNodes, values, matrix, formatted, filtered.Count, rows.Count);
    }

    /// <summary>Returns the exact underlying fact rows backing any pivot cell (including subtotals &amp; grand totals).</summary>
    public static List<object> DrillDown(
        IReadOnlyList<object> rows,
        IReadOnlyList<PivotField> fields,
        IReadOnlyList<string> rowPath,
        IReadOnlyList<string> colPath,
        PivotTopNFilter? topN = null)
    {
        var rowDims = new List<PivotField>();
        var colDims = new List<PivotField>();
        var values = new List<PivotField>();
        var filters = new List<PivotField>();
        for (int i = 0; i < fields.Count; i++)
        {
            switch (fields[i].Zone)
            {
                case PivotZone.Rows: rowDims.Add(fields[i]); break;
                case PivotZone.Columns: colDims.Add(fields[i]); break;
                case PivotZone.Values: values.Add(fields[i]); break;
                case PivotZone.Filters: filters.Add(fields[i]); break;
            }
        }

        var filtered = new List<object>(rows.Count);
        for (int i = 0; i < rows.Count; i++)
        {
            if (PassesFilters(rows[i], filters, rowDims, colDims, values)) filtered.Add(rows[i]);
        }
        if (topN is { Count: > 0 }) filtered = ApplyTopN(filtered, fields, topN);
        return FilterByPaths(filtered, rowDims, rowPath, colDims, colPath);
    }

    private static bool PassesFilters(
        object row,
        List<PivotField> filters,
        List<PivotField> rowDims,
        List<PivotField> colDims,
        List<PivotField> values)
    {
        for (int i = 0; i < filters.Count; i++)
        {
            if (filters[i].IncludedMembers is { Count: > 0 } inc && !inc.Contains(filters[i].ReadDimensionValue(row))) return false;
        }
        for (int i = 0; i < rowDims.Count; i++)
        {
            if (rowDims[i].IncludedMembers is { Count: > 0 } inc && !inc.Contains(rowDims[i].ReadDimensionValue(row))) return false;
        }
        for (int i = 0; i < colDims.Count; i++)
        {
            if (colDims[i].IncludedMembers is { Count: > 0 } inc && !inc.Contains(colDims[i].ReadDimensionValue(row))) return false;
        }
        for (int i = 0; i < values.Count; i++)
        {
            var vf = values[i];
            if (vf.MinValue is null && vf.MaxValue is null) continue;
            if (vf.Aggregate == PivotAggregate.Custom && vf.NumericGetter is null && vf.Getter is null) continue;
            double? num = vf.ReadNumericValue(row);
            if (num is null) return false;
            if (vf.MinValue is { } min && num.Value < min) return false;
            if (vf.MaxValue is { } max && num.Value > max) return false;
        }
        return true;
    }

    private static List<object> ApplyTopN(List<object> rows, IReadOnlyList<PivotField> fields, PivotTopNFilter topN)
    {
        PivotField? dim = null;
        PivotField? meas = null;
        for (int i = 0; i < fields.Count; i++)
        {
            if (string.Equals(fields[i].Key, topN.DimensionKey, StringComparison.Ordinal)) dim = fields[i];
            if (string.Equals(fields[i].Key, topN.MeasureKey, StringComparison.Ordinal)) meas = fields[i];
        }
        if (dim is null) return rows;

        var buckets = new Dictionary<string, List<object>>(StringComparer.Ordinal);
        for (int i = 0; i < rows.Count; i++)
        {
            string k = dim.ReadDimensionValue(rows[i]);
            if (!buckets.TryGetValue(k, out var list))
            {
                list = [];
                buckets[k] = list;
            }
            list.Add(rows[i]);
        }

        var scored = new List<(string Key, double Score)>(buckets.Count);
        foreach (var kv in buckets)
        {
            double score = meas is not null ? (AggregateRows(kv.Value, meas) ?? 0.0) : kv.Value.Count;
            scored.Add((kv.Key, score));
        }

        scored.Sort((a, b) =>
        {
            int cmp = topN.Ascending ? a.Score.CompareTo(b.Score) : b.Score.CompareTo(a.Score);
            return cmp != 0 ? cmp : string.Compare(a.Key, b.Key, StringComparison.Ordinal);
        });

        var kept = new HashSet<string>(StringComparer.Ordinal);
        int take = Math.Min(topN.Count, scored.Count);
        for (int i = 0; i < take; i++) kept.Add(scored[i].Key);

        var result = new List<object>(rows.Count);
        for (int i = 0; i < rows.Count; i++)
        {
            if (kept.Contains(dim.ReadDimensionValue(rows[i]))) result.Add(rows[i]);
        }
        return result;
    }

    private static List<PivotAxisNode> BuildAxisNodes(
        List<object> rows,
        List<PivotField> dims,
        IReadOnlySet<string>? collapsed,
        List<PivotField> measures,
        bool isRow)
    {
        var nodes = new List<PivotAxisNode>();
        if (dims.Count > 0)
        {
            EmitLevel(rows, dims, 0, Array.Empty<string>(), collapsed, nodes);
        }
        nodes.Add(new PivotAxisNode(
            "__GRAND_TOTAL__",
            isRow ? "Grand Total" : "Total",
            Array.Empty<string>(),
            0,
            IsSubtotal: false,
            IsGrandTotal: true,
            HasChildren: false,
            IsCollapsed: false));
        _ = measures;
        return nodes;
    }

    private static void EmitLevel(
        List<object> subset,
        List<PivotField> dims,
        int level,
        string[] prefix,
        IReadOnlySet<string>? collapsed,
        List<PivotAxisNode> output)
    {
        var dim = dims[level];
        var groups = new Dictionary<string, List<object>>(StringComparer.Ordinal);
        for (int i = 0; i < subset.Count; i++)
        {
            string val = dim.ReadDimensionValue(subset[i]);
            if (!groups.TryGetValue(val, out var list))
            {
                list = [];
                groups[val] = list;
            }
            list.Add(subset[i]);
        }

        var keys = new List<string>(groups.Keys);
        if (dim.SortDirection == PivotSortDirection.Descending)
        {
            keys.Sort(static (a, b) => string.Compare(b, a, StringComparison.Ordinal));
        }
        else
        {
            keys.Sort(StringComparer.Ordinal);
        }

        bool hasMoreLevels = level + 1 < dims.Count;
        for (int i = 0; i < keys.Count; i++)
        {
            string key = keys[i];
            var path = new string[prefix.Length + 1];
            Array.Copy(prefix, path, prefix.Length);
            path[^1] = key;
            string pathKey = JoinPath(path);
            bool isCollapsed = hasMoreLevels && (collapsed?.Contains(pathKey) ?? false);

            output.Add(new PivotAxisNode(
                pathKey,
                key,
                path,
                level,
                IsSubtotal: hasMoreLevels,
                IsGrandTotal: false,
                HasChildren: hasMoreLevels,
                IsCollapsed: isCollapsed));

            if (hasMoreLevels && !isCollapsed)
            {
                EmitLevel(groups[key], dims, level + 1, path, collapsed, output);
            }
        }
    }

    private static List<object> FilterByPaths(
        List<object> rows,
        List<PivotField> rowDims,
        IReadOnlyList<string> rowPath,
        List<PivotField> colDims,
        IReadOnlyList<string> colPath)
    {
        if (rowPath.Count == 0 && colPath.Count == 0) return rows;
        var result = new List<object>();
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            bool match = true;
            for (int d = 0; d < rowPath.Count && d < rowDims.Count; d++)
            {
                if (!string.Equals(rowDims[d].ReadDimensionValue(r), rowPath[d], StringComparison.Ordinal))
                {
                    match = false;
                    break;
                }
            }
            if (!match) continue;
            for (int d = 0; d < colPath.Count && d < colDims.Count; d++)
            {
                if (!string.Equals(colDims[d].ReadDimensionValue(r), colPath[d], StringComparison.Ordinal))
                {
                    match = false;
                    break;
                }
            }
            if (match) result.Add(r);
        }
        return result;
    }

    public static double? AggregateRows(IReadOnlyList<object> rows, PivotField measure)
    {
        if (measure.Aggregate == PivotAggregate.Custom)
        {
            if (measure.CustomAggregate is not { } custom) return null;
            double? customVal = custom(rows);
            return customVal is { } d && double.IsFinite(d) ? d : null;
        }
        if (rows.Count == 0) return measure.Aggregate == PivotAggregate.Count ? 0 : null;
        if (measure.Aggregate == PivotAggregate.Count) return rows.Count;
        if (measure.Aggregate == PivotAggregate.DistinctCount)
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < rows.Count; i++) set.Add(measure.ReadDimensionValue(rows[i]));
            return set.Count;
        }

        double sum = 0;
        double min = double.PositiveInfinity;
        double max = double.NegativeInfinity;
        int count = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            double? v = measure.ReadNumericValue(rows[i]);
            if (v is null) continue;
            double d = v.Value;
            sum += d;
            if (d < min) min = d;
            if (d > max) max = d;
            count++;
        }
        if (count == 0) return null;
        return measure.Aggregate switch
        {
            PivotAggregate.Average => sum / count,
            PivotAggregate.Min => min,
            PivotAggregate.Max => max,
            _ => sum,
        };
    }

    private static string FormatMeasure(double? value, PivotField measure)
    {
        if (value is null) return "—";
        if (measure.Aggregate is PivotAggregate.Count or PivotAggregate.DistinctCount)
        {
            return value.Value.ToString("N0", CultureInfo.InvariantCulture);
        }
        return value.Value.ToString(measure.NumberFormat ?? "N2", CultureInfo.InvariantCulture);
    }
}
