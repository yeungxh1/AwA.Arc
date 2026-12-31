using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using AwAUI.UI;

namespace AwA.Arc.DataGrid;

/// <summary>
/// Rich <see cref="Lookup"/> picker configuration attached to a <see cref="DataGridColumn"/> via
/// <see cref="DataGridColumn.LookupEditor"/>. Reuses the standalone <see cref="Lookup"/> component and
/// models (<see cref="LookupColumn"/>, <see cref="LookupItem"/>, <see cref="LookupMode"/>,
/// <see cref="LookupSelectionMode"/>, <see cref="LookupAsyncLoader"/>) from <c>AwA.Arc.Primitives</c>.
/// </summary>
public sealed class DataGridLookupEditorOptions
{
    private readonly Lock _knownItemsLock = new();
    private readonly Dictionary<string, LookupItem> _knownItems = new(StringComparer.Ordinal);

    /// <summary>Table columns rendered inside the <see cref="Lookup"/> picker (defaults to Code, Name, Mnemonic).</summary>
    public IReadOnlyList<LookupColumn>? Columns { get; set; }

    /// <summary>Presentation surface mode: <see cref="LookupMode.Dropdown"/> (default) or <see cref="LookupMode.Modal"/>.</summary>
    public LookupMode Mode { get; set; } = LookupMode.Dropdown;

    /// <summary>When in <see cref="LookupMode.Dropdown"/> mode, shows a button to expand the picker into a modal dialog.</summary>
    public bool AllowExpandToModal { get; set; } = true;

    /// <summary>Local item source used when <see cref="LoadAsync"/> is null, and for display/recent/favorite label resolution.</summary>
    public IReadOnlyList<LookupItem>? Items { get; set; }

    /// <summary>Optional async remote page loader with debounced cancellable server paging.</summary>
    public LookupAsyncLoader? LoadAsync { get; set; }

    /// <summary>Optional custom mnemonic/pinyin-initials match callback forwarded to <see cref="Lookup.MnemonicMatcher"/>.</summary>
    public Func<LookupItem, string, bool>? MnemonicMatcher { get; set; }

    /// <summary>
    /// Selection cardinality: <see cref="LookupSelectionMode.Single"/> (default) stores <see cref="LookupItem.Key"/> as a string.
    /// <para>
    /// In <see cref="LookupSelectionMode.Multiple"/> mode, selected keys are encoded as a delimited string using
    /// <see cref="MultiValueSeparator"/> (default <c>","</c>) unless custom <see cref="FormatMultiValues"/> /
    /// <see cref="ParseMultiValues"/> codecs are supplied. Use <see cref="LookupMode.Modal"/> for batched multi-select confirmation.
    /// </para>
    /// </summary>
    public LookupSelectionMode SelectionMode { get; set; } = LookupSelectionMode.Single;

    /// <summary>Delimiter used to encode/decode multiple selected keys when <see cref="SelectionMode"/> is <see cref="LookupSelectionMode.Multiple"/> (default <c>","</c>).</summary>
    public string MultiValueSeparator { get; set; } = ",";

    /// <summary>Optional custom decoder converting a stored cell value into selected keys in <see cref="LookupSelectionMode.Multiple"/> mode.</summary>
    public Func<object?, IReadOnlyList<string>>? ParseMultiValues { get; set; }

    /// <summary>Optional custom encoder converting selected keys into the stored cell value in <see cref="LookupSelectionMode.Multiple"/> mode.</summary>
    public Func<IReadOnlyList<string>, object?>? FormatMultiValues { get; set; }

    /// <summary>
    /// Recent item keys forwarded to <see cref="Lookup"/>. When <see cref="RecentKeysChanged"/> is set, acts as controlled state;
    /// otherwise seeds the column's initial recent items.
    /// </summary>
    public IReadOnlyList<string>? RecentKeys { get; set; }

    /// <summary>Callback invoked when recent item keys update.</summary>
    public Action<IReadOnlyList<string>>? RecentKeysChanged { get; set; }

    /// <summary>Maximum number of recent items tracked (default 5).</summary>
    public int MaxRecentItems { get; set; } = 5;

    /// <summary>Shows the Recent filter tab inside the picker (default true).</summary>
    public bool ShowRecent { get; set; } = true;

    /// <summary>
    /// Favorite item keys forwarded to <see cref="Lookup"/>. When <see cref="FavoriteKeysChanged"/> is set, acts as controlled state;
    /// otherwise seeds the column's initial favorite items.
    /// </summary>
    public IReadOnlyList<string>? FavoriteKeys { get; set; }

    /// <summary>Callback invoked when favorite item keys toggle.</summary>
    public Action<IReadOnlyList<string>>? FavoriteKeysChanged { get; set; }

    /// <summary>Shows favorite star toggles and the Favorites filter tab inside the picker (default true).</summary>
    public bool ShowFavorites { get; set; } = true;

    /// <summary>Debounce delay in milliseconds for async remote queries (default 150ms; 0 runs immediately).</summary>
    public int DebounceMs { get; set; } = 150;

    /// <summary>Items per page (default 10; 0 or negative disables local pagination).</summary>
    public int PageSize { get; set; } = 10;

    /// <summary>Maximum chips shown in Multiple mode trigger before folding into "+N".</summary>
    public int MaxVisibleChips { get; set; } = 2;

    /// <summary>Shows a clear button in the lookup trigger when a selection exists (default true).</summary>
    public bool IsClearable { get; set; } = true;

    /// <summary>Label for the quick-create footer button displayed when <see cref="OnQuickCreate"/> is set.</summary>
    public string QuickCreateLabel { get; set; } = "Create new";

    /// <summary>Optional quick-create callback receiving the current search query.</summary>
    public Action<string>? OnQuickCreate { get; set; }

    /// <summary>Optional custom quick-create node factory receiving the current search query.</summary>
    public Func<string, Node>? QuickCreateSlot { get; set; }

    /// <summary>Trigger placeholder text when no record is selected.</summary>
    public string Placeholder { get; set; } = "Select record...";

    /// <summary>Search input placeholder inside the picker.</summary>
    public string SearchPlaceholder { get; set; } = "Search code, name, mnemonic...";

    /// <summary>Empty state text shown when no items match.</summary>
    public string EmptyText { get; set; } = "No matching records.";

    /// <summary>Title displayed in the modal header when <see cref="Mode"/> is <see cref="LookupMode.Modal"/> or expanded.</summary>
    public string ModalTitle { get; set; } = "Select Record";

    /// <summary>
    /// Optional display label resolver receiving the stored cell value (e.g. primary key) and the resolved
    /// <see cref="LookupItem"/> (when known from <see cref="Items"/> or prior selection). Returns the label
    /// displayed in non-editing cells so labels resolve cleanly even after reload without opening the picker.
    /// </summary>
    public Func<object?, LookupItem?, string?>? DisplayResolver { get; set; }

    /// <summary>
    /// Optional row-aware display formatter receiving the <see cref="DataGridRow"/>, stored cell value, and
    /// resolved <see cref="LookupItem"/> (if known). Takes precedence over <see cref="DisplayResolver"/> when returning a non-null string.
    /// </summary>
    public Func<DataGridRow, object?, LookupItem?, string?>? FormatDisplay { get; set; }

    /// <summary>
    /// Declarative multi-field writeback mapping from a <see cref="LookupItem"/> source field
    /// (<c>"key"</c>, <c>"code"</c>, <c>"name"</c>, <c>"mnemonic"</c>, <c>"description"</c>, or a key in <see cref="LookupItem.Fields"/>)
    /// to a target <see cref="DataGridColumn.Key"/> in the same <see cref="DataGridRow"/>.
    /// All mapped columns commit atomically with the primary cell as a single Undo/Redo transaction.
    /// </summary>
    public IReadOnlyDictionary<string, string>? ReturnFieldMap { get; set; }

    /// <summary>
    /// Optional custom writeback callback invoked when a lookup selection is committed.
    /// Call <see cref="DataGridLookupSelectionContext.SetField(string, object?)"/> to write related columns atomically
    /// with the primary cell in a single Undo/Redo transaction, or <see cref="DataGridLookupSelectionContext.Reject(string)"/>
    /// to cancel the commit without mutating the row.
    /// </summary>
    public Action<DataGridLookupSelectionContext>? OnLookupSelected { get; set; }

    /// <summary>
    /// When true (default), clearing a single-value lookup also clears columns targeted by <see cref="ReturnFieldMap"/>
    /// (writing <see langword="null"/>) in the same atomic transaction.
    /// </summary>
    public bool ClearMappedFieldsOnClear { get; set; } = true;

    /// <summary>Caches a loaded or selected <see cref="LookupItem"/> so its display label remains resolvable after remote queries.</summary>
    public void RememberItem(LookupItem? item)
    {
        if (item is null || string.IsNullOrEmpty(item.Key))
        {
            return;
        }
        lock (_knownItemsLock)
        {
            _knownItems[item.Key] = item;
        }
    }

    /// <summary>Caches a batch of <see cref="LookupItem"/> records for subsequent display label resolution.</summary>
    public void RememberItems(IReadOnlyList<LookupItem>? items)
    {
        if (items is null || items.Count == 0)
        {
            return;
        }
        lock (_knownItemsLock)
        {
            for (int i = 0; i < items.Count; i++)
            {
                LookupItem item = items[i];
                if (!string.IsNullOrEmpty(item.Key))
                {
                    _knownItems[item.Key] = item;
                }
            }
        }
    }

    /// <summary>Looks up a known <see cref="LookupItem"/> by <paramref name="key"/> from <see cref="Items"/> or cached remote results.</summary>
    public LookupItem? ResolveItem(string? key)
    {
        if (string.IsNullOrEmpty(key))
        {
            return null;
        }
        if (Items is { Count: > 0 } local)
        {
            for (int i = 0; i < local.Count; i++)
            {
                if (string.Equals(local[i].Key, key, StringComparison.Ordinal))
                {
                    return local[i];
                }
            }
        }
        lock (_knownItemsLock)
        {
            return _knownItems.TryGetValue(key, out LookupItem? cached) ? cached : null;
        }
    }

    /// <summary>Decodes a stored cell value into selected item keys for <see cref="LookupSelectionMode.Multiple"/>.</summary>
    public IReadOnlyList<string> DecodeMultiValues(object? value)
    {
        if (ParseMultiValues is { } customParser)
        {
            return customParser(value) ?? Array.Empty<string>();
        }
        if (value is null)
        {
            return Array.Empty<string>();
        }
        if (value is IReadOnlyList<string> list)
        {
            return list;
        }
        string raw = value as string ?? (value is IFormattable f ? f.ToString(null, CultureInfo.InvariantCulture) : value.ToString() ?? string.Empty);
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Array.Empty<string>();
        }
        string sep = string.IsNullOrEmpty(MultiValueSeparator) ? "," : MultiValueSeparator;
        string[] parts = raw.Split(sep, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts;
    }

    /// <summary>Encodes selected item keys into a stored cell value for <see cref="LookupSelectionMode.Multiple"/>.</summary>
    public object? EncodeMultiValues(IReadOnlyList<string>? keys)
    {
        IReadOnlyList<string> effective = keys ?? Array.Empty<string>();
        if (FormatMultiValues is { } customFormatter)
        {
            return customFormatter(effective);
        }
        if (effective.Count == 0)
        {
            return null;
        }
        string sep = string.IsNullOrEmpty(MultiValueSeparator) ? "," : MultiValueSeparator;
        return string.Join(sep, effective);
    }

    /// <summary>Resolves the display label rendered in a grid cell for <paramref name="value"/>.</summary>
    public string ResolveDisplayText(object? value, DataGridRow? row = null)
    {
        if (SelectionMode == LookupSelectionMode.Multiple)
        {
            IReadOnlyList<string> keys = DecodeMultiValues(value);
            LookupItem? firstItem = keys.Count > 0 ? ResolveItem(keys[0]) : null;
            if (FormatDisplay is not null && row is not null && FormatDisplay(row, value, firstItem) is { } rowFormatted)
            {
                return rowFormatted;
            }
            if (DisplayResolver is not null && DisplayResolver(value, firstItem) is { } resolved)
            {
                return resolved;
            }
            if (keys.Count == 0)
            {
                return string.Empty;
            }
            var labels = new string[keys.Count];
            for (int i = 0; i < keys.Count; i++)
            {
                string k = keys[i];
                LookupItem? item = ResolveItem(k);
                labels[i] = item is not null
                    ? (item.Name.Length > 0 ? item.Name : (item.Code.Length > 0 ? item.Code : k))
                    : k;
            }
            return string.Join(", ", labels);
        }

        string singleKey = ValueToKey(value);
        LookupItem? resolvedItem = singleKey.Length > 0 ? ResolveItem(singleKey) : null;
        if (FormatDisplay is not null && row is not null && FormatDisplay(row, value, resolvedItem) is { } formattedByRow)
        {
            return formattedByRow;
        }
        if (DisplayResolver is not null && DisplayResolver(value, resolvedItem) is { } resolvedLabel)
        {
            return resolvedLabel;
        }
        if (singleKey.Length == 0)
        {
            return string.Empty;
        }
        if (resolvedItem is not null)
        {
            if (resolvedItem.Code.Length > 0 && resolvedItem.Name.Length > 0)
            {
                return resolvedItem.Code + " · " + resolvedItem.Name;
            }
            if (resolvedItem.Name.Length > 0)
            {
                return resolvedItem.Name;
            }
            if (resolvedItem.Code.Length > 0)
            {
                return resolvedItem.Code;
            }
        }
        return singleKey;
    }

    internal static string ValueToKey(object? value) => value switch
    {
        null => string.Empty,
        string s => s,
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty,
    };

    internal static bool TryExtractFieldValue(LookupItem item, string fieldName, out string? value)
    {
        if (string.Equals(fieldName, "key", StringComparison.OrdinalIgnoreCase))
        {
            value = item.Key;
            return true;
        }
        if (string.Equals(fieldName, "code", StringComparison.OrdinalIgnoreCase))
        {
            value = item.Code;
            return true;
        }
        if (string.Equals(fieldName, "name", StringComparison.OrdinalIgnoreCase))
        {
            value = item.Name;
            return true;
        }
        if (string.Equals(fieldName, "mnemonic", StringComparison.OrdinalIgnoreCase))
        {
            value = item.Mnemonic;
            return true;
        }
        if (string.Equals(fieldName, "description", StringComparison.OrdinalIgnoreCase))
        {
            value = item.Description;
            return true;
        }
        if (item.Fields is not null)
        {
            if (item.Fields.TryGetValue(fieldName, out value))
            {
                return true;
            }
            foreach (KeyValuePair<string, string?> kv in item.Fields)
            {
                if (string.Equals(kv.Key, fieldName, StringComparison.OrdinalIgnoreCase))
                {
                    value = kv.Value;
                    return true;
                }
            }
        }
        value = null;
        return false;
    }
}

/// <summary>
/// Context passed to <see cref="DataGridLookupEditorOptions.OnLookupSelected"/> when a user commits
/// a lookup selection in <see cref="DataGrid"/>. Additional column updates added via
/// <see cref="SetField(string, object?)"/> commit atomically with the primary cell in one Undo/Redo transaction.
/// </summary>
public sealed class DataGridLookupSelectionContext
{
    private readonly Dictionary<string, object?> _fieldUpdates;

    internal DataGridLookupSelectionContext(
        DataGridRow row,
        DataGridColumn column,
        DataGridStore store,
        LookupItem? selectedItem,
        IReadOnlyList<LookupItem> selectedItems,
        object? primaryValue,
        Dictionary<string, object?> fieldUpdates)
    {
        Row = row;
        Column = column;
        Store = store;
        SelectedItem = selectedItem;
        SelectedItems = selectedItems;
        PrimaryValue = primaryValue;
        _fieldUpdates = fieldUpdates;
    }

    /// <summary>The row currently being edited.</summary>
    public DataGridRow Row { get; }

    /// <summary>The lookup column being edited.</summary>
    public DataGridColumn Column { get; }

    /// <summary>The backing <see cref="DataGridStore"/>.</summary>
    public DataGridStore Store { get; }

    /// <summary>The selected <see cref="LookupItem"/> in Single mode (or null when cleared; first selected item in Multiple mode).</summary>
    public LookupItem? SelectedItem { get; }

    /// <summary>All resolved <see cref="LookupItem"/> records for the committed selection (empty when cleared).</summary>
    public IReadOnlyList<LookupItem> SelectedItems { get; }

    /// <summary>The candidate primary cell value to write into <see cref="Column"/>.</summary>
    public object? PrimaryValue { get; set; }

    /// <summary>Pending sibling column updates keyed by target <see cref="DataGridColumn.Key"/>.</summary>
    public IReadOnlyDictionary<string, object?> FieldUpdates => _fieldUpdates;

    /// <summary>Validation error message when <see cref="Reject(string)"/> was invoked.</summary>
    public string? RejectionError { get; private set; }

    /// <summary>True when <see cref="Reject(string)"/> was called to abort the commit.</summary>
    public bool IsRejected => RejectionError is not null;

    /// <summary>Schedules a sibling column value to be written atomically with the primary lookup cell.</summary>
    public void SetField(string targetColumnKey, object? value)
    {
        if (string.IsNullOrEmpty(targetColumnKey))
        {
            throw new ArgumentException("Target column key cannot be null or empty.", nameof(targetColumnKey));
        }
        _fieldUpdates[targetColumnKey] = value;
    }

    /// <summary>Removes a previously scheduled sibling column update.</summary>
    public bool RemoveField(string targetColumnKey) => _fieldUpdates.Remove(targetColumnKey);

    /// <summary>Rejects the entire lookup commit with <paramref name="errorMessage"/>, leaving the row completely untouched.</summary>
    public void Reject(string errorMessage)
    {
        RejectionError = string.IsNullOrWhiteSpace(errorMessage) ? "Lookup selection rejected." : errorMessage;
    }
}
