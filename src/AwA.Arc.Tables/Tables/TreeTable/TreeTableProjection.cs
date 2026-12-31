using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc;

/// <summary>One pre-order flattened visible row in a <see cref="TreeTable"/> (value type for zero-allocation projection).</summary>
internal readonly struct TreeTableLine
{
    public required TreeTableRow Row { get; init; }
    public required int Depth { get; init; }
    public string? ParentId { get; init; }
    public required string[] AncestorIds { get; init; }
    public required int PositionInSet { get; init; }
    public required int SizeOfSet { get; init; }
    public required bool HasChildren { get; init; }
    public required bool Expanded { get; init; }
    public required int VisibleIndex { get; init; }
}

/// <summary>
/// High-performance tree indexing, ancestor-preserving search filtering, hierarchy-preserving sorting,
/// flat visible-row projection, and cascading tri-state selection engine for <see cref="TreeTable"/>.
/// Separates one-time tree indexing (when <c>Rows</c> changes) from sub-millisecond struct projection
/// (when expansion/sort/filter changes), and skips projection entirely during scroll/hover/focus.
/// </summary>
internal sealed class TreeTableProjectionEngine
{
    private static readonly string[] s_emptyAncestors = Array.Empty<string>();

    // Indexed full tree (rebuilt ONLY when Rows changes)
    private readonly Dictionary<string, TreeTableRow> _rowById = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string?> _parentOf = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> _childIds = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string[]> _ancestorsById = new(StringComparer.Ordinal);
    private readonly List<string> _allIds = new();
    private readonly List<string> _rootIds = new();
    private readonly List<string> _expandableIds = new();
    private IReadOnlyList<TreeTableRow>? _indexedRows;
    private int _indexedRowsCount = -1;

    // Flattened visible lines (value-type list: zero per-row heap allocations!)
    private readonly List<TreeTableLine> _lines = new();
    private readonly Dictionary<string, int> _visibleIndexById = new(StringComparer.Ordinal);

    // Filter match tracking
    private readonly HashSet<string> _filterIncluded = new(StringComparer.Ordinal);
    private readonly HashSet<string> _filterDirectMatches = new(StringComparer.Ordinal);

    // Selection mixed (indeterminate) cache
    private readonly HashSet<string> _mixed = new(StringComparer.Ordinal);

    // Cache keys for avoiding redundant tree projection during scroll/hover/focus
    private IReadOnlyList<TreeTableRow>? _lastRows;
    private int _lastRowsCount = -1;
    private string? _lastSortKey;
    private TreeTableSortDirection _lastSortDir;
    private string _lastFilterQuery = "";
    private int _lastExpandedVersion = -1;
    private int _lastLoadVersion = -1;
    private IReadOnlyList<TreeTableColumn>? _lastColumns;
    private int _lastColumnsCount = -1;
    private IReadOnlyCollection<string>? _lastControlledExpanded;
    private int _lastControlledExpandedCount = -1;
    private IReadOnlyCollection<string>? _lastDefaultExpanded;
    private HashSet<string>? _cachedDefaultExpandedSet;
    private bool _hasProjected;
    private int _lastEditVersion;
    private Func<TreeTableRow, string, string>? _resolveCellValue;

    // Lazy-loaded children & subtree roll-up aggregate caches
    private IReadOnlyDictionary<string, IReadOnlyList<TreeTableRow>>? _loadedChildren;
    private readonly Dictionary<string, Dictionary<string, string>> _aggregatedValues = new(StringComparer.Ordinal);
    private bool _hasAggregates;

    private readonly record struct NumericAccumulator(bool HasNum, double Sum, int NumCount, double Min, double Max, int LeafCount)
    {
        public static NumericAccumulator Combine(in NumericAccumulator a, in NumericAccumulator b)
        {
            if (!a.HasNum && !b.HasNum)
            {
                return new NumericAccumulator(false, 0.0, 0, 0.0, 0.0, a.LeafCount + b.LeafCount);
            }
            if (!a.HasNum)
            {
                return b with { LeafCount = a.LeafCount + b.LeafCount };
            }
            if (!b.HasNum)
            {
                return a with { LeafCount = a.LeafCount + b.LeafCount };
            }
            return new NumericAccumulator(
                HasNum: true,
                Sum: a.Sum + b.Sum,
                NumCount: a.NumCount + b.NumCount,
                Min: Math.Min(a.Min, b.Min),
                Max: Math.Max(a.Max, b.Max),
                LeafCount: a.LeafCount + b.LeafCount);
        }
    }

    public IReadOnlyList<TreeTableLine> Lines => _lines;
    public IReadOnlyList<string> ExpandableIds => _expandableIds;
    public IReadOnlyList<string> AllIds => _allIds;
    public IReadOnlyList<string> RootIds => _rootIds;
    public int DirectFilterMatchCount => _filterDirectMatches.Count;
    public int ProjectionCount { get; private set; }
    public bool EveryExpandableOpen { get; private set; }

    public void EnsureProjected(
        IReadOnlyList<TreeTableRow> roots,
        string? sortKey,
        TreeTableSortDirection sortDir,
        string filterQuery,
        IReadOnlyCollection<string>? controlledExpanded,
        IReadOnlyCollection<string>? defaultExpanded,
        Dictionary<string, bool> overrides,
        int expandedVersion,
        IReadOnlyList<TreeTableColumn>? columns = null,
        IReadOnlyDictionary<string, IReadOnlyList<TreeTableRow>>? loadedChildren = null,
        int loadVersion = 0,
        int editVersion = 0,
        Func<TreeTableRow, string, string>? resolveCellValue = null)
    {
        string normalizedFilter = string.IsNullOrWhiteSpace(filterQuery) ? "" : filterQuery.Trim();
        int controlledCount = controlledExpanded?.Count ?? -1;
        int columnsCount = columns?.Count ?? -1;

        bool cacheHit = _hasProjected
            && ReferenceEquals(_lastRows, roots)
            && _lastRowsCount == roots.Count
            && string.Equals(_lastSortKey, sortKey, StringComparison.Ordinal)
            && _lastSortDir == sortDir
            && string.Equals(_lastFilterQuery, normalizedFilter, StringComparison.Ordinal)
            && _lastExpandedVersion == expandedVersion
            && _lastLoadVersion == loadVersion
            && _lastEditVersion == editVersion
            && ReferenceEquals(_lastColumns, columns)
            && _lastColumnsCount == columnsCount
            && ReferenceEquals(_lastControlledExpanded, controlledExpanded)
            && _lastControlledExpandedCount == controlledCount
            && ReferenceEquals(_lastDefaultExpanded, defaultExpanded);

        if (cacheHit)
        {
            return;
        }

        // Cache DefaultExpandedIds HashSet across toggles when reference is unchanged
        if (!ReferenceEquals(_lastDefaultExpanded, defaultExpanded))
        {
            _cachedDefaultExpandedSet = defaultExpanded is { Count: > 0 }
                ? (defaultExpanded as HashSet<string> ?? new HashSet<string>(defaultExpanded, StringComparer.Ordinal))
                : null;
        }

        bool treeDataChanged = !ReferenceEquals(_indexedRows, roots)
            || _indexedRowsCount != roots.Count
            || _lastLoadVersion != loadVersion;
        bool columnsChanged = !ReferenceEquals(_lastColumns, columns) || _lastColumnsCount != columnsCount;

        _hasProjected = true;
        _lastEditVersion = editVersion;
        _resolveCellValue = resolveCellValue;
        _lastRows = roots;
        _lastRowsCount = roots.Count;
        _lastSortKey = sortKey;
        _lastSortDir = sortDir;
        _lastFilterQuery = normalizedFilter;
        _lastExpandedVersion = expandedVersion;
        _lastLoadVersion = loadVersion;
        _lastColumns = columns;
        _lastColumnsCount = columnsCount;
        _lastControlledExpanded = controlledExpanded;
        _lastControlledExpandedCount = controlledCount;
        _lastDefaultExpanded = defaultExpanded;
        _loadedChildren = loadedChildren is { Count: > 0 } ? loadedChildren : null;
        ProjectionCount++;

        // 1. Index full tree ONLY when Rows or lazy-loaded children change (precomputes ancestor chains once!)
        if (treeDataChanged)
        {
            _indexedRows = roots;
            _indexedRowsCount = roots.Count;
            _rowById.Clear();
            _parentOf.Clear();
            _childIds.Clear();
            _ancestorsById.Clear();
            _allIds.Clear();
            _rootIds.Clear();
            _expandableIds.Clear();
            IndexRows(roots, parentId: null, ancestors: s_emptyAncestors);
        }

        // 1b. Compute subtree roll-up aggregates ONLY when data or column definitions change
        if (treeDataChanged || columnsChanged)
        {
            ComputeAggregates(roots, columns);
        }

        // 2. Fast lookup sets for expanded IDs
        HashSet<string>? controlledSet = controlledExpanded is null
            ? null
            : controlledExpanded as HashSet<string> ?? new HashSet<string>(controlledExpanded, StringComparer.Ordinal);
        HashSet<string>? defaultSet = controlledSet is null ? _cachedDefaultExpandedSet : null;

        // 3. Ancestor-preserving filter pass when query is active
        bool isFiltering = normalizedFilter.Length > 0;
        _filterIncluded.Clear();
        _filterDirectMatches.Clear();
        if (isFiltering)
        {
            MarkFilterMatches(roots, normalizedFilter);
        }

        // 4. Flatten visible rows in pre-order (zero per-row class/array allocations!)
        _lines.Clear();
        _visibleIndexById.Clear();
        FlattenRows(
            roots,
            depth: 0,
            parentId: null,
            sortKey: sortKey,
            sortDir: sortDir,
            isFiltering: isFiltering,
            controlledSet: controlledSet,
            defaultSet: defaultSet,
            overrides: overrides);

        // 5. Compute EveryExpandableOpen
        if (_expandableIds.Count == 0)
        {
            EveryExpandableOpen = false;
        }
        else
        {
            bool allOpen = true;
            for (int i = 0; i < _expandableIds.Count; i++)
            {
                if (!IsRowExpanded(_expandableIds[i], controlledSet, defaultSet, overrides))
                {
                    allOpen = false;
                    break;
                }
            }
            EveryExpandableOpen = allOpen;
        }
    }

    public void InvalidateCache()
    {
        _hasProjected = false;
        _indexedRows = null;
        _indexedRowsCount = -1;
        _lastLoadVersion = -1;
        _lastColumns = null;
        _lastColumnsCount = -1;
        _cachedDefaultExpandedSet = null;
        _loadedChildren = null;
        _aggregatedValues.Clear();
        _hasAggregates = false;
    }

    public string? GetAggregatedValue(string rowId, string columnKey)
    {
        if (!_hasAggregates) return null;
        return _aggregatedValues.TryGetValue(rowId, out var map) && map.TryGetValue(columnKey, out var value)
            ? value
            : null;
    }

    private IReadOnlyList<TreeTableRow>? GetEffectiveChildren(TreeTableRow row)
    {
        if (row.Children is { Count: > 0 } staticKids)
        {
            return staticKids;
        }
        if (_loadedChildren is not null
            && _loadedChildren.TryGetValue(row.Id, out var lazyKids)
            && lazyKids.Count > 0)
        {
            return lazyKids;
        }
        return null;
    }

    private void ComputeAggregates(IReadOnlyList<TreeTableRow> roots, IReadOnlyList<TreeTableColumn>? columns)
    {
        _aggregatedValues.Clear();
        _hasAggregates = false;
        if (columns is null || columns.Count == 0 || roots.Count == 0)
        {
            return;
        }

        List<TreeTableColumn>? aggCols = null;
        for (int i = 0; i < columns.Count; i++)
        {
            var col = columns[i];
            if (col.Aggregate != TreeTableAggregateKind.None)
            {
                aggCols ??= new List<TreeTableColumn>(columns.Count);
                aggCols.Add(col);
            }
        }
        if (aggCols is null)
        {
            return;
        }

        _hasAggregates = true;
        for (int c = 0; c < aggCols.Count; c++)
        {
            var col = aggCols[c];
            if (col.Aggregate == TreeTableAggregateKind.Custom)
            {
                if (col.AggregateReducer is not null)
                {
                    for (int i = 0; i < roots.Count; i++)
                    {
                        ComputeCustomAggregateSubtree(roots[i], col);
                    }
                }
            }
            else
            {
                for (int i = 0; i < roots.Count; i++)
                {
                    ComputeNumericAggregateSubtree(roots[i], col);
                }
            }
        }
    }

    private NumericAccumulator ComputeNumericAggregateSubtree(TreeTableRow row, TreeTableColumn col)
    {
        var kids = GetEffectiveChildren(row);
        if (kids is null || kids.Count == 0)
        {
            if (row.Cells.TryGetValue(col.Key, out string? raw) && TryParseNumeric(raw ?? "", out double v))
            {
                return new NumericAccumulator(HasNum: true, Sum: v, NumCount: 1, Min: v, Max: v, LeafCount: 1);
            }
            return new NumericAccumulator(HasNum: false, Sum: 0.0, NumCount: 0, Min: 0.0, Max: 0.0, LeafCount: 1);
        }

        var acc = ComputeNumericAggregateSubtree(kids[0], col);
        for (int i = 1; i < kids.Count; i++)
        {
            acc = NumericAccumulator.Combine(acc, ComputeNumericAggregateSubtree(kids[i], col));
        }

        string? formatted = null;
        switch (col.Aggregate)
        {
            case TreeTableAggregateKind.Count:
                formatted = !string.IsNullOrEmpty(col.AggregateFormat)
                    ? ((double)acc.LeafCount).ToString(col.AggregateFormat, CultureInfo.InvariantCulture)
                    : acc.LeafCount.ToString("N0", CultureInfo.InvariantCulture);
                break;
            case TreeTableAggregateKind.Sum when acc.HasNum:
                formatted = FormatAggregateNumber(acc.Sum, col.AggregateFormat);
                break;
            case TreeTableAggregateKind.Avg when acc.HasNum && acc.NumCount > 0:
                formatted = FormatAggregateNumber(acc.Sum / acc.NumCount, col.AggregateFormat);
                break;
            case TreeTableAggregateKind.Min when acc.HasNum:
                formatted = FormatAggregateNumber(acc.Min, col.AggregateFormat);
                break;
            case TreeTableAggregateKind.Max when acc.HasNum:
                formatted = FormatAggregateNumber(acc.Max, col.AggregateFormat);
                break;
        }

        if (formatted is not null)
        {
            SetAggregatedValue(row.Id, col.Key, formatted);
        }
        return acc;
    }

    private void ComputeCustomAggregateSubtree(TreeTableRow row, TreeTableColumn col)
    {
        var kids = GetEffectiveChildren(row);
        if (kids is null || kids.Count == 0)
        {
            return;
        }

        var descendants = new List<TreeTableRow>(kids.Count);
        CollectDescendantsForAggregate(kids, descendants);
        string reduced = col.AggregateReducer!(descendants);
        SetAggregatedValue(row.Id, col.Key, reduced);

        for (int i = 0; i < kids.Count; i++)
        {
            ComputeCustomAggregateSubtree(kids[i], col);
        }
    }

    private void CollectDescendantsForAggregate(IReadOnlyList<TreeTableRow> rows, List<TreeTableRow> target)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            target.Add(r);
            var kids = GetEffectiveChildren(r);
            if (kids is not null)
            {
                CollectDescendantsForAggregate(kids, target);
            }
        }
    }

    private void SetAggregatedValue(string rowId, string columnKey, string value)
    {
        if (!_aggregatedValues.TryGetValue(rowId, out var map))
        {
            map = new Dictionary<string, string>(StringComparer.Ordinal);
            _aggregatedValues[rowId] = map;
        }
        map[columnKey] = value;
    }

    private static string FormatAggregateNumber(double value, string? format)
    {
        if (!string.IsNullOrEmpty(format))
        {
            return value.ToString(format, CultureInfo.InvariantCulture);
        }
        return value.ToString("#,##0.##", CultureInfo.InvariantCulture);
    }

    public bool TryGetVisibleIndex(string id, out int index) => _visibleIndexById.TryGetValue(id, out index);

    public string? GetParentId(string id) => _parentOf.TryGetValue(id, out string? p) ? p : null;

    public bool TryGetRow(string id, out TreeTableRow? row) => _rowById.TryGetValue(id, out row);

    /// <summary>
    /// 1:1 TKCode.Arc <c>ComputeBranch</c>: the branch whose vertical indent guides highlight.
    /// Returns the hovered (else focused) row if it is expanded, otherwise its parent.
    /// </summary>
    public string? ComputeActiveBranch(string? hoverId, string? focusedId)
    {
        string? active = hoverId ?? focusedId;
        if (active is not null && _visibleIndexById.TryGetValue(active, out int idx) && idx >= 0 && idx < _lines.Count)
        {
            var line = _lines[idx];
            return line.Expanded ? active : line.ParentId;
        }
        return null;
    }

    /// <summary>Computes the set of ancestor rows that have partial selection (indeterminate state).</summary>
    public HashSet<string> ComputeMixed(HashSet<string> selected)
    {
        _mixed.Clear();
        if (selected.Count == 0 || _rootIds.Count == 0)
        {
            return _mixed;
        }

        for (int i = 0; i < _rootIds.Count; i++)
        {
            VisitMixed(_rootIds[i], selected);
        }
        return _mixed;
    }

    private bool VisitMixed(string id, HashSet<string> selected)
    {
        bool any = selected.Contains(id);
        if (_childIds.TryGetValue(id, out var kids))
        {
            for (int i = 0; i < kids.Count; i++)
            {
                if (VisitMixed(kids[i], selected))
                {
                    any = true;
                }
            }
        }
        if (any && !selected.Contains(id))
        {
            _mixed.Add(id);
        }
        return any;
    }

    public TreeTableCheckState GetRowCheckState(string id, HashSet<string> selected)
    {
        if (selected.Contains(id)) return TreeTableCheckState.Checked;
        if (_mixed.Contains(id)) return TreeTableCheckState.Indeterminate;
        return TreeTableCheckState.Unchecked;
    }

    public TreeTableCheckState GetHeaderSelectAllState(HashSet<string> selected)
    {
        if (_lines.Count == 0) return TreeTableCheckState.Unchecked;
        if (selected.Count == 0) return TreeTableCheckState.Unchecked;

        int selectableCount = 0;
        int selectedCount = 0;
        for (int i = 0; i < _lines.Count; i++)
        {
            var row = _lines[i].Row;
            if (row.Disabled) continue;
            selectableCount++;
            if (selected.Contains(row.Id))
            {
                selectedCount++;
            }
        }
        if (selectableCount == 0 || selectedCount == 0) return TreeTableCheckState.Unchecked;
        return selectedCount == selectableCount ? TreeTableCheckState.Checked : TreeTableCheckState.Indeterminate;
    }

    /// <summary>
    /// Toggles selection for <paramref name="id"/>. When <paramref name="cascade"/> is true,
    /// cascades down to all non-disabled descendants and normalizes ancestors bottom-up
    /// (matching TKCode.Arc <c>ToggleSelect</c> + <c>Normalize</c>).
    /// </summary>
    public HashSet<string> ComputeToggledSelection(string id, HashSet<string> current, bool cascade)
    {
        var next = new HashSet<string>(current, StringComparer.Ordinal);
        bool turnOn = !current.Contains(id);

        if (!cascade)
        {
            if (turnOn) next.Add(id);
            else next.Remove(id);
            return next;
        }

        SetSubtreeSelection(id, turnOn, next);
        NormalizeSelection(next);
        return next;
    }

    private void SetSubtreeSelection(string id, bool turnOn, HashSet<string> target)
    {
        if (_rowById.TryGetValue(id, out var row) && !row.Disabled)
        {
            if (turnOn) target.Add(id);
            else target.Remove(id);
        }
        if (_childIds.TryGetValue(id, out var kids))
        {
            for (int i = 0; i < kids.Count; i++)
            {
                SetSubtreeSelection(kids[i], turnOn, target);
            }
        }
    }

    public void NormalizeSelection(HashSet<string> next)
    {
        for (int i = 0; i < _rootIds.Count; i++)
        {
            SettleNode(_rootIds[i], next);
        }
    }

    private bool SettleNode(string id, HashSet<string> next)
    {
        if (!_childIds.TryGetValue(id, out var kids) || kids.Count == 0)
        {
            return next.Contains(id);
        }

        bool anySelectable = false;
        bool allSelected = true;
        for (int i = 0; i < kids.Count; i++)
        {
            string kidId = kids[i];
            if (_rowById.TryGetValue(kidId, out var kidRow) && kidRow.Disabled)
            {
                continue;
            }
            anySelectable = true;
            if (!SettleNode(kidId, next))
            {
                allSelected = false;
            }
        }

        if (anySelectable && (!_rowById.TryGetValue(id, out var selfRow) || !selfRow.Disabled))
        {
            if (allSelected) next.Add(id);
            else next.Remove(id);
        }
        return allSelected && anySelectable;
    }

    public List<string> CollectAllExpandedIds(
        IReadOnlyCollection<string>? controlledExpanded,
        IReadOnlyCollection<string>? defaultExpanded,
        Dictionary<string, bool> overrides)
    {
        HashSet<string>? controlledSet = controlledExpanded is null
            ? null
            : controlledExpanded as HashSet<string> ?? new HashSet<string>(controlledExpanded, StringComparer.Ordinal);
        HashSet<string>? defaultSet = controlledSet is null
            ? (ReferenceEquals(defaultExpanded, _lastDefaultExpanded)
                ? _cachedDefaultExpandedSet
                : (defaultExpanded is { Count: > 0 } ? new HashSet<string>(defaultExpanded, StringComparer.Ordinal) : null))
            : null;

        var result = new List<string>(_expandableIds.Count);
        for (int i = 0; i < _expandableIds.Count; i++)
        {
            string id = _expandableIds[i];
            if (IsRowExpanded(id, controlledSet, defaultSet, overrides))
            {
                result.Add(id);
            }
        }
        return result;
    }

    private void IndexRows(IReadOnlyList<TreeTableRow> rows, string? parentId, string[] ancestors)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            if (_rowById.ContainsKey(r.Id))
            {
                continue;
            }
            _rowById[r.Id] = r;
            _parentOf[r.Id] = parentId;
            _ancestorsById[r.Id] = ancestors;
            _allIds.Add(r.Id);
            if (parentId is null)
            {
                _rootIds.Add(r.Id);
            }
            var kids = GetEffectiveChildren(r);
            if (kids is { Count: > 0 })
            {
                var kidIds = new List<string>(kids.Count);
                for (int k = 0; k < kids.Count; k++)
                {
                    kidIds.Add(kids[k].Id);
                }
                _childIds[r.Id] = kidIds;
                _expandableIds.Add(r.Id);

                var nextAncestors = new string[ancestors.Length + 1];
                if (ancestors.Length > 0)
                {
                    Array.Copy(ancestors, nextAncestors, ancestors.Length);
                }
                nextAncestors[ancestors.Length] = r.Id;
                IndexRows(kids, r.Id, nextAncestors);
            }
            else if (r.HasChildren)
            {
                _expandableIds.Add(r.Id);
            }
        }
    }

    private bool MarkFilterMatches(IReadOnlyList<TreeTableRow> rows, string query)
    {
        bool anyMatched = false;
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            bool selfMatch = RowMatchesQuery(r, query);
            var kids = GetEffectiveChildren(r);
            bool childMatch = kids is { Count: > 0 } && MarkFilterMatches(kids, query);
            if (selfMatch)
            {
                _filterDirectMatches.Add(r.Id);
            }
            if (selfMatch || childMatch)
            {
                _filterIncluded.Add(r.Id);
                anyMatched = true;
            }
        }
        return anyMatched;
    }

    private static bool RowMatchesQuery(TreeTableRow row, string query)
    {
        if (row.Id.Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        if (!string.IsNullOrEmpty(row.Badge) && row.Badge.Contains(query, StringComparison.OrdinalIgnoreCase))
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

    private void FlattenRows(
        IReadOnlyList<TreeTableRow> rows,
        int depth,
        string? parentId,
        string? sortKey,
        TreeTableSortDirection sortDir,
        bool isFiltering,
        HashSet<string>? controlledSet,
        HashSet<string>? defaultSet,
        Dictionary<string, bool> overrides)
    {
        IReadOnlyList<TreeTableRow> source = rows;

        if (isFiltering)
        {
            List<TreeTableRow>? filtered = null;
            for (int i = 0; i < rows.Count; i++)
            {
                if (_filterIncluded.Contains(rows[i].Id))
                {
                    filtered ??= new List<TreeTableRow>(rows.Count);
                    filtered.Add(rows[i]);
                }
            }
            if (filtered is null || filtered.Count == 0)
            {
                return;
            }
            source = filtered;
        }

        IReadOnlyList<TreeTableRow> ordered = source;
        if (!string.IsNullOrEmpty(sortKey) && sortDir != TreeTableSortDirection.None && source.Count > 1)
        {
            var keyed = new List<(TreeTableRow Row, int OriginalIndex)>(source.Count);
            for (int i = 0; i < source.Count; i++)
            {
                keyed.Add((source[i], i));
            }
            int sign = sortDir == TreeTableSortDirection.Descending ? -1 : 1;
            keyed.Sort((a, b) =>
            {
                string? av = GetAggregatedValue(a.Row.Id, sortKey) ?? _resolveCellValue?.Invoke(a.Row, sortKey);
                if (av is null) a.Row.Cells.TryGetValue(sortKey, out av);
                string? bv = GetAggregatedValue(b.Row.Id, sortKey) ?? _resolveCellValue?.Invoke(b.Row, sortKey);
                if (bv is null) b.Row.Cells.TryGetValue(sortKey, out bv);
                int cmp = CompareCellValues(av ?? "", bv ?? "");
                return cmp == 0 ? a.OriginalIndex.CompareTo(b.OriginalIndex) : sign * cmp;
            });
            var sortedList = new TreeTableRow[keyed.Count];
            for (int i = 0; i < keyed.Count; i++)
            {
                sortedList[i] = keyed[i].Row;
            }
            ordered = sortedList;
        }

        int siblingCount = ordered.Count;
        bool hasLazy = _loadedChildren is not null;
        for (int i = 0; i < siblingCount; i++)
        {
            var r = ordered[i];
            var kids = r.Children;
            bool hasLoadedChildren = kids is { Count: > 0 };
            if (!hasLoadedChildren && hasLazy && _loadedChildren!.TryGetValue(r.Id, out var lazyKids) && lazyKids.Count > 0)
            {
                kids = lazyKids;
                hasLoadedChildren = true;
            }
            bool hasChildren = hasLoadedChildren || r.HasChildren;
            bool hasVisibleChildren = hasLoadedChildren;
            if (isFiltering && hasLoadedChildren)
            {
                hasVisibleChildren = false;
                for (int k = 0; k < kids!.Count; k++)
                {
                    if (_filterIncluded.Contains(kids[k].Id))
                    {
                        hasVisibleChildren = true;
                        break;
                    }
                }
            }

            bool expanded = hasChildren && (
                (isFiltering && hasVisibleChildren) ||
                IsRowExpanded(r.Id, controlledSet, defaultSet, overrides));

            int visibleIdx = _lines.Count;
            _lines.Add(new TreeTableLine
            {
                Row = r,
                Depth = depth,
                ParentId = parentId,
                AncestorIds = _ancestorsById.TryGetValue(r.Id, out var anc) ? anc : s_emptyAncestors,
                PositionInSet = i + 1,
                SizeOfSet = siblingCount,
                HasChildren = hasChildren,
                Expanded = expanded,
                VisibleIndex = visibleIdx,
            });
            _visibleIndexById[r.Id] = visibleIdx;

            if (expanded && hasLoadedChildren)
            {
                FlattenRows(
                    kids!,
                    depth + 1,
                    r.Id,
                    sortKey,
                    sortDir,
                    isFiltering,
                    controlledSet,
                    defaultSet,
                    overrides);
            }
        }
    }

    private static bool IsRowExpanded(
        string id,
        HashSet<string>? controlledSet,
        HashSet<string>? defaultSet,
        Dictionary<string, bool> overrides)
    {
        if (controlledSet is not null)
        {
            return controlledSet.Contains(id);
        }
        if (overrides.TryGetValue(id, out bool custom))
        {
            return custom;
        }
        return defaultSet is not null && defaultSet.Contains(id);
    }

    internal static int CompareCellValues(string a, string b)
    {
        if (TryParseNumeric(a, out double da) && TryParseNumeric(b, out double db))
        {
            return da.CompareTo(db);
        }
        return StringComparer.OrdinalIgnoreCase.Compare(a, b);
    }

    private static bool TryParseNumeric(string s, out double value)
    {
        if (string.IsNullOrWhiteSpace(s))
        {
            value = 0;
            return false;
        }
        return double.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }
}
