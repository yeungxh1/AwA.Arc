using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

namespace AwA.Arc.Planning;

/// <summary>Aggregation function supported by <see cref="PivotGrid"/>.</summary>
public enum PivotAggregate
{
    Sum,
    Average,
    Count,
    Min,
    Max,
    DistinctCount,
    Custom,
}

/// <summary>Zone where a <see cref="PivotField"/> is placed.</summary>
public enum PivotZone
{
    Unused,
    Rows,
    Columns,
    Values,
    Filters,
}

/// <summary>Sort ordering for pivot headers and measures.</summary>
public enum PivotSortDirection
{
    None,
    Ascending,
    Descending,
}

/// <summary>
/// Generic pivot schema field accepting either strongly-typed getters (zero reflection!)
/// or automatic <see cref="IDictionary{TKey,TValue}"/> / <see cref="IReadOnlyDictionary{TKey,TValue}"/> lookup when <see cref="Getter"/> is null.
/// </summary>
public sealed record PivotField(
    string Key,
    string Label,
    PivotZone Zone = PivotZone.Unused,
    PivotAggregate Aggregate = PivotAggregate.Sum,
    string? NumberFormat = null,
    Func<object, object?>? Getter = null,
    Func<object, double?>? NumericGetter = null,
    PivotSortDirection SortDirection = PivotSortDirection.None,
    IReadOnlySet<string>? IncludedMembers = null,
    double? MinValue = null,
    double? MaxValue = null,
    Func<IReadOnlyList<object>, double?>? CustomAggregate = null)
{
    /// <summary>Creates a dimension field bound to a strongly-typed row getter (zero reflection).</summary>
    public static PivotField Dimension<TRow>(
        string key,
        string label,
        Func<TRow, object?> getter,
        PivotZone zone = PivotZone.Rows,
        PivotSortDirection sortDirection = PivotSortDirection.Ascending,
        IReadOnlySet<string>? includedMembers = null)
        => new(key, label, zone, PivotAggregate.Count, null, r => r is TRow t ? getter(t) : null, null, sortDirection, includedMembers);

    /// <summary>Creates a numeric measure field bound to a strongly-typed row getter (zero reflection).</summary>
    public static PivotField Measure<TRow>(
        string key,
        string label,
        Func<TRow, double> getter,
        PivotAggregate aggregate = PivotAggregate.Sum,
        string? numberFormat = "N2",
        double? minValue = null,
        double? maxValue = null)
        => new(key, label, PivotZone.Values, aggregate, numberFormat, r => r is TRow t ? getter(t) : null, r => r is TRow t ? getter(t) : null, PivotSortDirection.None, null, minValue, maxValue);

    /// <summary>
    /// Creates a measure field whose value is computed from the matched cell's raw row collection
    /// (for ratios like gross margin, budget execution rate, or weighted averages across body, subtotal,
    /// grand total, and Top N calculations; zero reflection).
    /// </summary>
    public static PivotField CustomMeasure<TRow>(
        string key,
        string label,
        Func<IReadOnlyList<TRow>, double?> aggregator,
        string? numberFormat = "N2",
        double? minValue = null,
        double? maxValue = null)
    {
        ArgumentNullException.ThrowIfNull(aggregator);
        return new(
            key,
            label,
            PivotZone.Values,
            PivotAggregate.Custom,
            numberFormat,
            null,
            null,
            PivotSortDirection.None,
            null,
            minValue,
            maxValue,
            rows =>
            {
                var typed = new List<TRow>(rows.Count);
                for (int i = 0; i < rows.Count; i++)
                {
                    if (rows[i] is TRow item) typed.Add(item);
                }
                return aggregator(typed);
            });
    }

    /// <summary>Reads a dimension label from a typed object or dictionary row.</summary>
    public string ReadDimensionValue(object row)
    {
        object? raw = ReadRaw(row);
        return raw switch
        {
            null => "(blank)",
            string s => s.Length > 0 ? s : "(blank)",
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => raw.ToString() ?? "(blank)",
        };
    }

    /// <summary>Reads a numeric measure value from a typed object or dictionary row.</summary>
    public double? ReadNumericValue(object row)
    {
        if (NumericGetter is not null) return NumericGetter(row);
        object? raw = ReadRaw(row);
        return raw switch
        {
            null => null,
            double d => double.IsFinite(d) ? d : null,
            float f => float.IsFinite(f) ? f : null,
            decimal dec => (double)dec,
            int i => i,
            long l => l,
            short s => s,
            byte b => b,
            string str when double.TryParse(str, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out double parsed) => parsed,
            _ => null,
        };
    }

    private object? ReadRaw(object row)
    {
        if (Getter is not null) return Getter(row);
        if (row is IDictionary<string, object?> dict && dict.TryGetValue(Key, out var v1)) return v1;
        if (row is IReadOnlyDictionary<string, object?> roDict && roDict.TryGetValue(Key, out var v2)) return v2;
        return null;
    }
}

/// <summary>Top N / Bottom N ranking filter applied to a dimension by a measure.</summary>
public sealed record PivotTopNFilter(
    string DimensionKey,
    string MeasureKey,
    int Count,
    bool Ascending = false);

/// <summary>Hierarchical row or column axis node produced by <see cref="PivotEngine"/>.</summary>
public sealed record PivotAxisNode(
    string PathKey,
    string Label,
    IReadOnlyList<string> Path,
    int Depth,
    bool IsSubtotal,
    bool IsGrandTotal,
    bool HasChildren,
    bool IsCollapsed);

/// <summary>Computed pivot matrix ready for rendering or remote transport.</summary>
public sealed record PivotResult(
    IReadOnlyList<PivotAxisNode> Rows,
    IReadOnlyList<PivotAxisNode> Columns,
    IReadOnlyList<PivotField> MeasureFields,
    double?[,] Values,
    string?[,] FormattedValues,
    int FilteredRowCount,
    int TotalRowCount);

/// <summary>Payload emitted when a user clicks a data/subtotal/grand-total cell to drill down.</summary>
public sealed record PivotDrillDownArgs(
    IReadOnlyList<string> RowPath,
    IReadOnlyList<string> ColumnPath,
    string MeasureKey,
    double? Value,
    IReadOnlyList<object> MatchingRows);

/// <summary>Request sent to an async <see cref="IPivotRemoteSource"/>.</summary>
public sealed record PivotRemoteRequest(
    IReadOnlyList<PivotField> Fields,
    PivotTopNFilter? TopN,
    IReadOnlySet<string> CollapsedRowPaths,
    IReadOnlySet<string> CollapsedColumnPaths);

/// <summary>Pluggable async backend adapter enabling remote/server-side pivoting with cancellation, loading, error, and retry.</summary>
public interface IPivotRemoteSource
{
    Task<PivotResult> QueryAsync(PivotRemoteRequest request, CancellationToken cancellationToken);
}
