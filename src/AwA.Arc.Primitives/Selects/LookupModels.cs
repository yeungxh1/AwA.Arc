using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;

namespace AwA.Arc;

/// <summary>Presentation surface mode for <see cref="Lookup"/>.</summary>
public enum LookupMode
{
    /// <summary>Anchored multi-column dropdown table.</summary>
    Dropdown,

    /// <summary>Centered modal dialog with multi-column table picker.</summary>
    Modal,
}

/// <summary>Selection cardinality for <see cref="Lookup"/>.</summary>
public enum LookupSelectionMode
{
    Single,
    Multiple,
}

/// <summary>Filter scope tab inside <see cref="Lookup"/>.</summary>
public enum LookupFilterTab
{
    All,
    Recent,
    Favorites,
}

/// <summary>Policy governing existing selections and modal drafts when <see cref="Lookup.QueryContext"/> changes.</summary>
public enum LookupContextChangePolicy
{
    /// <summary>Preserve existing selections and modal drafts unchanged (default).</summary>
    Keep,

    /// <summary>
    /// Clear only selected values and modal drafts that no longer match the new context
    /// (in local mode via <see cref="Lookup.ContextFilter"/> and current <see cref="Lookup.Items"/>;
    /// in remote mode via <see cref="Lookup.ContextFilter"/> when supplied, or clearing all stale remote keys otherwise).
    /// </summary>
    ClearInvalid,

    /// <summary>Unconditionally clear selected values and modal drafts whenever <see cref="Lookup.QueryContext"/> changes.</summary>
    ClearAll,
}

/// <summary>Column definition for the multi-column table inside <see cref="Lookup"/>.</summary>
public sealed record LookupColumn(
    string Key,
    string Header,
    string? Width = null,
    bool AlignEnd = false,
    Func<LookupItem, string>? ValueAccessor = null);

/// <summary>Reflection-free row item model for <see cref="Lookup"/>.</summary>
public sealed record LookupItem(
    string Key,
    string Code,
    string Name,
    string? Mnemonic = null,
    string? Description = null,
    bool IsEnabled = true,
    IReadOnlyDictionary<string, string?>? Fields = null)
{
    /// <summary>Resolves cell text for a column key without runtime reflection.</summary>
    public string GetField(string columnKey)
    {
        if (string.Equals(columnKey, "code", StringComparison.OrdinalIgnoreCase)) return Code;
        if (string.Equals(columnKey, "name", StringComparison.OrdinalIgnoreCase)) return Name;
        if (string.Equals(columnKey, "mnemonic", StringComparison.OrdinalIgnoreCase)) return Mnemonic ?? string.Empty;
        if (string.Equals(columnKey, "description", StringComparison.OrdinalIgnoreCase)) return Description ?? string.Empty;
        if (Fields is not null && Fields.TryGetValue(columnKey, out var value) && value is not null)
        {
            return value;
        }
        return string.Empty;
    }

    /// <summary>Default substring match across code, name, mnemonic, description, and extra fields.</summary>
    public bool MatchesDefault(string query)
    {
        if (query.Length == 0) return true;
        if (Code.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            Name.Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        if (Mnemonic is not null && Mnemonic.Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        if (Description is not null && Description.Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        if (Fields is not null)
        {
            foreach (var kv in Fields)
            {
                if (kv.Value is not null && kv.Value.Contains(query, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }
        return false;
    }
}

/// <summary>Paging, search, and contextual filter parameters passed to <see cref="LookupAsyncLoader"/>.</summary>
public sealed record LookupQuery(string SearchText, int PageIndex, int PageSize)
{
    /// <summary>Shared empty immutable context dictionary.</summary>
    public static IReadOnlyDictionary<string, string?> EmptyContext => LookupContextUtility.Empty;

    /// <summary>Immutable snapshot of contextual filter values for this query (empty when no context is set).</summary>
    [AllowNull]
    public IReadOnlyDictionary<string, string?> Context
    {
        get => field;
        init => field = LookupContextUtility.Snapshot(value);
    } = LookupContextUtility.Empty;

    /// <summary>Initializes a <see cref="LookupQuery"/> with optional contextual filter values.</summary>
    public LookupQuery(
        string searchText,
        int pageIndex,
        int pageSize,
        IReadOnlyDictionary<string, string?>? context)
        : this(searchText, pageIndex, pageSize)
    {
        Context = context;
    }

    /// <summary>Compares two <see cref="LookupQuery"/> instances including contextual filter entries by value.</summary>
    public bool Equals(LookupQuery? other)
    {
        if (ReferenceEquals(this, other)) return true;
        if (other is null) return false;
        return string.Equals(SearchText, other.SearchText, StringComparison.Ordinal)
            && PageIndex == other.PageIndex
            && PageSize == other.PageSize
            && LookupContextUtility.AreEqual(Context, other.Context);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(SearchText, StringComparer.Ordinal);
        hash.Add(PageIndex);
        hash.Add(PageSize);
        hash.Add(LookupContextUtility.GetHashCode(Context));
        return hash.ToHashCode();
    }
}

/// <summary>Result page returned by <see cref="LookupAsyncLoader"/>.</summary>
public sealed record LookupPageResult(IReadOnlyList<LookupItem> Items, int TotalCount);

/// <summary>Cancellable async page loader callback for remote <see cref="Lookup"/> queries.</summary>
public delegate Task<LookupPageResult> LookupAsyncLoader(LookupQuery query, CancellationToken cancellationToken);

internal sealed class LookupContextSnapshot : ReadOnlyDictionary<string, string?>
{
    internal LookupContextSnapshot(IDictionary<string, string?> dictionary)
        : base(dictionary)
    {
    }
}

internal static class LookupContextUtility
{
    internal static IReadOnlyDictionary<string, string?> Empty { get; } =
        new LookupContextSnapshot(new Dictionary<string, string?>(0, StringComparer.Ordinal));

    internal static IReadOnlyDictionary<string, string?> Snapshot(IReadOnlyDictionary<string, string?>? source)
    {
        if (source is null || source.Count == 0)
        {
            return Empty;
        }

        if (source is LookupContextSnapshot existing)
        {
            return existing;
        }

        var copy = new Dictionary<string, string?>(source.Count, StringComparer.Ordinal);
        foreach (var kv in source)
        {
            copy[kv.Key] = kv.Value;
        }
        return new LookupContextSnapshot(copy);
    }

    /// <summary>
    /// Compares an immutable Ordinal <paramref name="snapshot"/> against a candidate dictionary by value equality.
    /// Null and empty dictionaries are treated as equal.
    /// </summary>
    internal static bool AreEqual(
        IReadOnlyDictionary<string, string?>? snapshot,
        IReadOnlyDictionary<string, string?>? candidate)
    {
        if (ReferenceEquals(snapshot, candidate))
        {
            return true;
        }

        int leftCount = snapshot?.Count ?? 0;
        int rightCount = candidate?.Count ?? 0;
        if (leftCount != rightCount)
        {
            return false;
        }

        if (leftCount == 0)
        {
            return true;
        }

        foreach (var kv in candidate!)
        {
            if (!snapshot!.TryGetValue(kv.Key, out var expected)
                || !string.Equals(expected, kv.Value, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    internal static int GetHashCode(IReadOnlyDictionary<string, string?>? context)
    {
        if (context is null || context.Count == 0)
        {
            return 0;
        }

        int acc = 0;
        foreach (var kv in context)
        {
            acc ^= HashCode.Combine(
                StringComparer.Ordinal.GetHashCode(kv.Key),
                kv.Value is null ? 0 : StringComparer.Ordinal.GetHashCode(kv.Value));
        }
        return HashCode.Combine(context.Count, acc);
    }
}
