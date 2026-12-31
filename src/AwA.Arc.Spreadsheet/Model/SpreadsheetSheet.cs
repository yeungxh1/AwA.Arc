using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc.Spreadsheet;

/// <summary>
/// Single worksheet with sparse cell storage, merged cell ranges, freeze panes,
/// per-column widths, per-row heights, and read-only protection.
/// </summary>
public sealed class SpreadsheetSheet
{
    private readonly Dictionary<SpreadsheetAddress, SpreadsheetCell> _cells = new();
    private readonly Dictionary<int, double> _columnWidths = new();
    private readonly Dictionary<int, double> _rowHeights = new();
    private readonly List<SpreadsheetMergeRange> _merges = new();
    private readonly Dictionary<SpreadsheetAddress, SpreadsheetMergeRange> _mergeByCell = new();
    private readonly List<SpreadsheetDataValidationEntry> _dataValidations = new();

    private int _minRows = SpreadsheetLimits.DefaultSheetRows;
    private int _minColumns = SpreadsheetLimits.DefaultSheetColumns;
    private int _maxUsedRow = -1;
    private int _maxUsedCol = -1;
    private bool _boundsDirty;

    public string Id { get; }
    public string Name { get; internal set; }
    public bool ReadOnly { get; set; }
    public string? TabColor { get; set; }
    public bool GridLinesVisible { get; set; } = true;
    // Cell edits change Workbook.Version, but leave the viewport's axis offsets intact.
    internal int ColumnSizeVersion { get; private set; }
    internal int RowSizeVersion { get; private set; }
    internal int DataValidationVersion { get; private set; }
    public double DefaultColumnWidth { get; set; } = SpreadsheetLimits.DefaultColumnWidth;
    public double DefaultRowHeight { get; set; } = SpreadsheetLimits.DefaultRowHeight;
    public int FrozenRows { get; internal set; }
    public int FrozenColumns { get; internal set; }

    public int PopulatedCellCount => _cells.Count;
    public IReadOnlyList<SpreadsheetMergeRange> MergedRanges => _merges;
    public IReadOnlyList<SpreadsheetDataValidationEntry> DataValidations => _dataValidations;
    public IReadOnlyDictionary<int, double> ColumnWidths => _columnWidths;
    public IReadOnlyDictionary<int, double> RowHeights => _rowHeights;

    /// <summary>Visible grid row count (at least <see cref="SpreadsheetLimits.DefaultSheetRows"/>, expands with content).</summary>
    public int RowCount
    {
        get
        {
            EnsureBounds();
            return Math.Min(SpreadsheetLimits.MaxRows, Math.Max(_minRows, _maxUsedRow + 11));
        }
        set => _minRows = Math.Clamp(value, 1, SpreadsheetLimits.MaxRows);
    }

    /// <summary>Visible grid column count (at least <see cref="SpreadsheetLimits.DefaultSheetColumns"/>, expands with content).</summary>
    public int ColumnCount
    {
        get
        {
            EnsureBounds();
            return Math.Min(SpreadsheetLimits.MaxColumns, Math.Max(_minColumns, _maxUsedCol + 5));
        }
        set => _minColumns = Math.Clamp(value, 1, SpreadsheetLimits.MaxColumns);
    }

    internal SpreadsheetSheet(string id, string name)
    {
        Id = id;
        Name = name;
    }

    /// <summary>Sanitizes and validates a candidate Excel worksheet name.</summary>
    public static string SanitizeName(string? name, string fallback = "Sheet1")
    {
        if (string.IsNullOrWhiteSpace(name)) return fallback;
        Span<char> buf = stackalloc char[Math.Min(name.Length, SpreadsheetLimits.MaxSheetNameLength)];
        int len = 0;
        string trimmed = name.Trim();
        for (int i = 0; i < trimmed.Length && len < buf.Length; i++)
        {
            char ch = trimmed[i];
            buf[len++] = ch is ':' or '\\' or '/' or '?' or '*' or '[' or ']' ? ' ' : ch;
        }
        string cleaned = new string(buf[..len]).Trim().Trim('\'');
        if (cleaned.Length == 0) return fallback;
        return cleaned.Length > SpreadsheetLimits.MaxSheetNameLength
            ? cleaned[..SpreadsheetLimits.MaxSheetNameLength].Trim()
            : cleaned;
    }

    public static bool IsValidName(string? name, out string? error)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            error = "Sheet name cannot be empty.";
            return false;
        }
        string trimmed = name.Trim();
        if (trimmed.Length > SpreadsheetLimits.MaxSheetNameLength)
        {
            error = $"Sheet name cannot exceed {SpreadsheetLimits.MaxSheetNameLength} characters.";
            return false;
        }
        if (trimmed[0] == '\'' || trimmed[^1] == '\'')
        {
            error = "Sheet name cannot start or end with a single quote.";
            return false;
        }
        for (int i = 0; i < trimmed.Length; i++)
        {
            if (trimmed[i] is ':' or '\\' or '/' or '?' or '*' or '[' or ']')
            {
                error = $"Sheet name cannot contain '{trimmed[i]}'.";
                return false;
            }
        }
        error = null;
        return true;
    }

    public SpreadsheetCell? GetCell(SpreadsheetAddress address)
        => _cells.TryGetValue(address, out SpreadsheetCell? cell) ? cell : null;

    public SpreadsheetCell? GetCell(int row, int column)
        => GetCell(new SpreadsheetAddress(row, column));

    public string GetRawInput(int row, int column)
        => _cells.TryGetValue(new SpreadsheetAddress(row, column), out SpreadsheetCell? cell) ? cell.RawInput : string.Empty;

    public SpreadsheetValue GetValue(int row, int column)
        => _cells.TryGetValue(new SpreadsheetAddress(row, column), out SpreadsheetCell? cell) ? cell.Value : SpreadsheetValue.Empty;

    public SpreadsheetValue GetValue(SpreadsheetAddress address)
        => _cells.TryGetValue(address, out SpreadsheetCell? cell) ? cell.Value : SpreadsheetValue.Empty;

    public SpreadsheetCellStyle? GetStyle(int row, int column)
        => _cells.TryGetValue(new SpreadsheetAddress(row, column), out SpreadsheetCell? cell) ? cell.Style : null;

    public string GetFormattedValue(int row, int column, CultureInfo? culture = null)
        => _cells.TryGetValue(new SpreadsheetAddress(row, column), out SpreadsheetCell? cell)
            ? cell.ToDisplayString(culture)
            : string.Empty;

    public bool IsCellReadOnly(int row, int column)
    {
        if (ReadOnly) return true;
        SpreadsheetAddress anchor = ResolveAnchor(row, column);
        return _cells.TryGetValue(anchor, out SpreadsheetCell? cell) && cell.ReadOnly;
    }

    public SpreadsheetCell GetOrCreateCell(SpreadsheetAddress address)
    {
        if (!address.IsValid)
        {
            throw new ArgumentOutOfRangeException(nameof(address), $"Invalid cell address: {address.Row},{address.Column}");
        }
        if (!_cells.TryGetValue(address, out SpreadsheetCell? cell))
        {
            cell = new SpreadsheetCell();
            _cells[address] = cell;
            if (address.Row > _maxUsedRow) _maxUsedRow = address.Row;
            if (address.Column > _maxUsedCol) _maxUsedCol = address.Column;
        }
        return cell;
    }

    internal void SetCellSnapshotInternal(SpreadsheetAddress address, SpreadsheetCellSnapshot snapshot)
    {
        if (!address.IsValid) return;
        if (snapshot.IsEmpty)
        {
            if (_cells.Remove(address))
            {
                if (address.Row == _maxUsedRow || address.Column == _maxUsedCol) _boundsDirty = true;
            }
            return;
        }
        SpreadsheetCell cell = GetOrCreateCell(address);
        cell.RawInput = snapshot.RawInput ?? string.Empty;
        cell.Style = snapshot.Style is { IsDefault: false } st ? st : null;
        cell.ReadOnly = snapshot.ReadOnly;
        if (snapshot.CachedValue.HasValue && cell.HasFormula)
        {
            cell.Value = snapshot.CachedValue.Value;
        }
        else if (!cell.HasFormula)
        {
            cell.Value = SpreadsheetValue.ParseLiteral(cell.RawInput);
        }
    }

    internal void RemoveCellIfEmpty(SpreadsheetAddress address)
    {
        if (_cells.TryGetValue(address, out SpreadsheetCell? cell) && cell.IsEmpty)
        {
            _cells.Remove(address);
            if (address.Row == _maxUsedRow || address.Column == _maxUsedCol) _boundsDirty = true;
        }
    }

    public IEnumerable<KeyValuePair<SpreadsheetAddress, SpreadsheetCell>> EnumerateCells() => _cells;

    public IEnumerable<KeyValuePair<SpreadsheetAddress, SpreadsheetCell>> EnumerateCellsInRange(SpreadsheetRange range)
    {
        SpreadsheetRange norm = range.Normalize();
        foreach (KeyValuePair<SpreadsheetAddress, SpreadsheetCell> pair in _cells)
        {
            if (norm.Contains(pair.Key))
            {
                yield return pair;
            }
        }
    }

    public SpreadsheetRange? GetUsedRange()
    {
        if (_cells.Count == 0 && _merges.Count == 0) return null;
        int minR = int.MaxValue;
        int minC = int.MaxValue;
        int maxR = -1;
        int maxC = -1;
        foreach (SpreadsheetAddress addr in _cells.Keys)
        {
            if (addr.Row < minR) minR = addr.Row;
            if (addr.Column < minC) minC = addr.Column;
            if (addr.Row > maxR) maxR = addr.Row;
            if (addr.Column > maxC) maxC = addr.Column;
        }
        for (int i = 0; i < _merges.Count; i++)
        {
            SpreadsheetMergeRange m = _merges[i];
            if (m.StartRow < minR) minR = m.StartRow;
            if (m.StartColumn < minC) minC = m.StartColumn;
            if (m.EndRow > maxR) maxR = m.EndRow;
            if (m.EndColumn > maxC) maxC = m.EndColumn;
        }
        return maxR < 0 ? null : new SpreadsheetRange(new SpreadsheetAddress(minR, minC), new SpreadsheetAddress(maxR, maxC));
    }

    internal void ResetDimensions(double defaultColumnWidth, double defaultRowHeight)
    {
        if (_columnWidths.Count != 0) ColumnSizeVersion++;
        if (_rowHeights.Count != 0) RowSizeVersion++;
        _columnWidths.Clear();
        _rowHeights.Clear();
        DefaultColumnWidth = defaultColumnWidth;
        DefaultRowHeight = defaultRowHeight;
    }

    public double GetColumnWidth(int column)
        => _columnWidths.TryGetValue(column, out double w) ? w : DefaultColumnWidth;

    public void SetColumnWidth(int column, double width)
    {
        if (column < 0 || column >= SpreadsheetLimits.MaxColumns) return;
        double clamped = Math.Clamp(double.IsFinite(width) ? width : DefaultColumnWidth, SpreadsheetLimits.MinColumnWidth, SpreadsheetLimits.MaxColumnWidth);
        if (Math.Abs(clamped - DefaultColumnWidth) < 0.01)
        {
            if (_columnWidths.Remove(column)) ColumnSizeVersion++;
        }
        else if (!_columnWidths.TryGetValue(column, out double previous) || previous != clamped)
        {
            _columnWidths[column] = clamped;
            ColumnSizeVersion++;
        }
        if (column > _maxUsedCol) _maxUsedCol = column;
    }

    public double GetRowHeight(int row)
        => _rowHeights.TryGetValue(row, out double h) ? h : DefaultRowHeight;

    public void SetRowHeight(int row, double height)
    {
        if (row < 0 || row >= SpreadsheetLimits.MaxRows) return;
        double clamped = Math.Clamp(double.IsFinite(height) ? height : DefaultRowHeight, SpreadsheetLimits.MinRowHeight, SpreadsheetLimits.MaxRowHeight);
        if (Math.Abs(clamped - DefaultRowHeight) < 0.01)
        {
            if (_rowHeights.Remove(row)) RowSizeVersion++;
        }
        else if (!_rowHeights.TryGetValue(row, out double previous) || previous != clamped)
        {
            _rowHeights[row] = clamped;
            RowSizeVersion++;
        }
        if (row > _maxUsedRow) _maxUsedRow = row;
    }

    public void SetFreezePanes(int frozenRows, int frozenColumns)
    {
        FrozenRows = Math.Clamp(frozenRows, 0, SpreadsheetLimits.MaxRows - 1);
        FrozenColumns = Math.Clamp(frozenColumns, 0, SpreadsheetLimits.MaxColumns - 1);
    }

    // ---- Merged cells ----

    public SpreadsheetMergeRange? GetMergedRangeAt(int row, int column)
        => _mergeByCell.TryGetValue(new SpreadsheetAddress(row, column), out SpreadsheetMergeRange merge) ? merge : null;

    public SpreadsheetMergeRange? GetMergedRangeAt(SpreadsheetAddress address)
        => _mergeByCell.TryGetValue(address, out SpreadsheetMergeRange merge) ? merge : null;

    public bool IsCoveredByMerge(int row, int column)
        => _mergeByCell.TryGetValue(new SpreadsheetAddress(row, column), out SpreadsheetMergeRange merge) &&
           !merge.IsAnchor(row, column);

    /// <summary>If (row, col) lies inside a merge range, returns its top-left anchor; otherwise returns (row, col).</summary>
    public SpreadsheetAddress ResolveAnchor(int row, int column)
        => _mergeByCell.TryGetValue(new SpreadsheetAddress(row, column), out SpreadsheetMergeRange merge)
            ? merge.Anchor
            : new SpreadsheetAddress(row, column);

    /// <summary>Checks whether the range can be merged without clearing any read-only input.</summary>
    public bool CanMerge(SpreadsheetRange range)
    {
        if (ReadOnly) return false;
        SpreadsheetRange norm = range.Normalize();
        if (!norm.Start.IsValid || !norm.End.IsValid) return false;
        if (norm.IsSingleCell) return false;
        if (norm.CellCount > 10_000) return false;
        for (int i = 0; i < _merges.Count; i++)
        {
            if (_merges[i].Intersects(norm)) return false;
        }

        // The top-left cell keeps its input. Every other input, including a formula displaying blank, is cleared.
        for (int r = norm.Start.Row; r <= norm.End.Row; r++)
        {
            for (int c = norm.Start.Column; c <= norm.End.Column; c++)
            {
                if (r == norm.Start.Row && c == norm.Start.Column) continue;
                if (GetCell(r, c) is { ReadOnly: true, RawInput.Length: > 0 }) return false;
            }
        }
        return true;
    }

    internal bool AddMergeInternal(SpreadsheetMergeRange merge)
    {
        if (!merge.IsValid) return false;
        SpreadsheetRange range = merge.ToRange();
        if (!range.Start.IsValid || !range.End.IsValid) return false;
        for (int i = 0; i < _merges.Count; i++)
        {
            if (_merges[i].Intersects(range)) return false;
        }
        _merges.Add(merge);
        for (int r = merge.StartRow; r <= merge.EndRow; r++)
        {
            for (int c = merge.StartColumn; c <= merge.EndColumn; c++)
            {
                _mergeByCell[new SpreadsheetAddress(r, c)] = merge;
            }
        }
        if (merge.EndRow > _maxUsedRow) _maxUsedRow = merge.EndRow;
        if (merge.EndColumn > _maxUsedCol) _maxUsedCol = merge.EndColumn;
        return true;
    }

    internal bool RemoveMergeInternal(SpreadsheetMergeRange merge)
    {
        int idx = _merges.IndexOf(merge);
        if (idx < 0) return false;
        _merges.RemoveAt(idx);
        for (int r = merge.StartRow; r <= merge.EndRow; r++)
        {
            for (int c = merge.StartColumn; c <= merge.EndColumn; c++)
            {
                _mergeByCell.Remove(new SpreadsheetAddress(r, c));
            }
        }
        _boundsDirty = true;
        return true;
    }

    internal bool IntersectsMerge(SpreadsheetRange range)
    {
        var norm = range.Normalize();
        for (int i = 0; i < _merges.Count; i++)
            if (_merges[i].Intersects(norm)) return true;
        return false;
    }

    internal List<SpreadsheetMergeRange> GetIntersectingMerges(SpreadsheetRange range)
    {
        SpreadsheetRange norm = range.Normalize();
        var list = new List<SpreadsheetMergeRange>();
        for (int i = 0; i < _merges.Count; i++)
        {
            if (_merges[i].Intersects(norm)) list.Add(_merges[i]);
        }
        return list;
    }

    /// <summary>Expands a selection range to fully include any partially overlapping merged regions.</summary>
    public SpreadsheetRange ExpandToMerges(SpreadsheetRange range)
    {
        SpreadsheetRange norm = range.Normalize();
        bool changed = true;
        int minR = norm.MinRow;
        int maxR = norm.MaxRow;
        int minC = norm.MinColumn;
        int maxC = norm.MaxColumn;
        while (changed)
        {
            changed = false;
            var cur = new SpreadsheetRange(new SpreadsheetAddress(minR, minC), new SpreadsheetAddress(maxR, maxC));
            for (int i = 0; i < _merges.Count; i++)
            {
                SpreadsheetMergeRange m = _merges[i];
                if (m.Intersects(cur))
                {
                    if (m.StartRow < minR) { minR = m.StartRow; changed = true; }
                    if (m.EndRow > maxR) { maxR = m.EndRow; changed = true; }
                    if (m.StartColumn < minC) { minC = m.StartColumn; changed = true; }
                    if (m.EndColumn > maxC) { maxC = m.EndColumn; changed = true; }
                }
            }
        }
        return new SpreadsheetRange(new SpreadsheetAddress(minR, minC), new SpreadsheetAddress(maxR, maxC));
    }

    // ---- Data validation ----

    public IReadOnlyList<SpreadsheetDataValidationEntry> GetDataValidations(SpreadsheetAddress address)
    {
        if (_dataValidations.Count == 0 || !address.IsValid)
        {
            return Array.Empty<SpreadsheetDataValidationEntry>();
        }
        SpreadsheetAddress anchor = ResolveAnchor(address.Row, address.Column);
        List<SpreadsheetDataValidationEntry>? matches = null;
        for (int i = 0; i < _dataValidations.Count; i++)
        {
            SpreadsheetDataValidationEntry entry = _dataValidations[i];
            if (entry.Contains(anchor))
            {
                matches ??= new List<SpreadsheetDataValidationEntry>();
                matches.Add(entry);
            }
        }
        return matches is null ? Array.Empty<SpreadsheetDataValidationEntry>() : matches;
    }

    public IReadOnlyList<SpreadsheetDataValidationEntry> GetDataValidations(int row, int column)
        => GetDataValidations(new SpreadsheetAddress(row, column));

    public SpreadsheetDataValidationEntry? GetDataValidationById(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < _dataValidations.Count; i++)
        {
            if (string.Equals(_dataValidations[i].Id, id, StringComparison.Ordinal))
            {
                return _dataValidations[i];
            }
        }
        return null;
    }

    public bool HasDataValidation(int row, int column)
        => HasDataValidation(new SpreadsheetAddress(row, column));

    public bool HasDataValidation(SpreadsheetAddress address)
    {
        if (_dataValidations.Count == 0 || !address.IsValid) return false;
        SpreadsheetAddress anchor = ResolveAnchor(address.Row, address.Column);
        for (int i = 0; i < _dataValidations.Count; i++)
        {
            if (_dataValidations[i].Contains(anchor)) return true;
        }
        return false;
    }

    public SpreadsheetDataValidationPrompt? GetDataValidationPrompt(SpreadsheetAddress address)
    {
        if (_dataValidations.Count == 0 || !address.IsValid) return null;
        SpreadsheetAddress anchor = ResolveAnchor(address.Row, address.Column);
        for (int i = 0; i < _dataValidations.Count; i++)
        {
            SpreadsheetDataValidationEntry entry = _dataValidations[i];
            if (entry.Contains(anchor) && entry.Rule.HasInputPrompt)
            {
                return new SpreadsheetDataValidationPrompt(
                    entry.Id,
                    entry.Rule.InputTitle ?? string.Empty,
                    entry.Rule.InputMessage ?? string.Empty);
            }
        }
        return null;
    }

    public SpreadsheetDataValidationEntry? GetPrimaryListValidation(SpreadsheetAddress address)
    {
        if (_dataValidations.Count == 0 || !address.IsValid) return null;
        SpreadsheetAddress anchor = ResolveAnchor(address.Row, address.Column);
        for (int i = 0; i < _dataValidations.Count; i++)
        {
            SpreadsheetDataValidationEntry entry = _dataValidations[i];
            if (entry.Contains(anchor) &&
                entry.Rule.Type == SpreadsheetDataValidationType.List &&
                entry.Rule.ShowDropDown)
            {
                return entry;
            }
        }
        return null;
    }

    internal bool AddDataValidationInternal(SpreadsheetDataValidationEntry entry)
    {
        if (!entry.Range.Start.IsValid || !entry.Range.End.IsValid) return false;
        for (int i = 0; i < _dataValidations.Count; i++)
        {
            if (string.Equals(_dataValidations[i].Id, entry.Id, StringComparison.Ordinal))
            {
                return false;
            }
        }
        int insertAt = _dataValidations.Count;
        while (insertAt > 0 && SpreadsheetDataValidationEntry.CompareDeterministic(_dataValidations[insertAt - 1], entry) > 0)
        {
            insertAt--;
        }
        _dataValidations.Insert(insertAt, entry);
        DataValidationVersion++;
        return true;
    }

    internal bool RemoveDataValidationInternal(string ruleId, out SpreadsheetDataValidationEntry? removed)
    {
        for (int i = 0; i < _dataValidations.Count; i++)
        {
            if (string.Equals(_dataValidations[i].Id, ruleId, StringComparison.Ordinal))
            {
                removed = _dataValidations[i];
                _dataValidations.RemoveAt(i);
                DataValidationVersion++;
                return true;
            }
        }
        removed = null;
        return false;
    }

    internal List<SpreadsheetDataValidationEntry> GetIntersectingDataValidations(SpreadsheetRange range)
    {
        SpreadsheetRange norm = range.Normalize();
        var list = new List<SpreadsheetDataValidationEntry>();
        for (int i = 0; i < _dataValidations.Count; i++)
        {
            if (_dataValidations[i].Range.Intersects(norm))
            {
                list.Add(_dataValidations[i]);
            }
        }
        return list;
    }

    internal void ReplaceDataValidationInternal(int index, SpreadsheetDataValidationEntry replacement)
    {
        _dataValidations[index] = replacement;
        DataValidationVersion++;
    }

    internal void ClearDataValidationsInternal()
    {
        if (_dataValidations.Count == 0) return;
        _dataValidations.Clear();
        DataValidationVersion++;
    }

    private void EnsureBounds()
    {
        if (!_boundsDirty) return;
        _boundsDirty = false;
        int maxR = -1;
        int maxC = -1;
        foreach (SpreadsheetAddress addr in _cells.Keys)
        {
            if (addr.Row > maxR) maxR = addr.Row;
            if (addr.Column > maxC) maxC = addr.Column;
        }
        for (int i = 0; i < _merges.Count; i++)
        {
            SpreadsheetMergeRange m = _merges[i];
            if (m.EndRow > maxR) maxR = m.EndRow;
            if (m.EndColumn > maxC) maxC = m.EndColumn;
        }
        foreach (int c in _columnWidths.Keys)
        {
            if (c > maxC) maxC = c;
        }
        foreach (int r in _rowHeights.Keys)
        {
            if (r > maxR) maxR = r;
        }
        _maxUsedRow = maxR;
        _maxUsedCol = maxC;
    }
}
