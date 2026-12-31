using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

namespace AwA.Arc.Spreadsheet;

/// <summary>
/// Multi-sheet calculable workbook holding worksheets, formula dependency graph,
/// bounded Undo/Redo history, incremental recalculation, and clipboard/fill formula shifting.
/// </summary>
public sealed class SpreadsheetWorkbook
{
    private readonly List<SpreadsheetSheet> _sheets = new();
    private readonly SpreadsheetDependencyGraph _graph = new();
    private readonly SpreadsheetHistory _history;
    private int _activeSheetIndex;
    private long _sheetIdSeq;
    private long _validationIdSeq;
    private int _validationOrderSeq;
    private int _version;

    public IReadOnlyList<SpreadsheetSheet> Sheets => _sheets;
    public SpreadsheetHistory History => _history;
    public int Version => _version;

    public int ActiveSheetIndex
    {
        get => _activeSheetIndex;
        set
        {
            int clamped = Math.Clamp(value, 0, Math.Max(0, _sheets.Count - 1));
            if (clamped == _activeSheetIndex) return;
            _activeSheetIndex = clamped;
            RaiseChanged(SpreadsheetChangeReason.Sheet, ActiveSheet.Id);
        }
    }

    public SpreadsheetSheet ActiveSheet => _sheets[_activeSheetIndex];

    /// <summary>Optional injectable clock used by the <c>TODAY()</c> formula function (defaults to local date).</summary>
    public Func<DateTime> TodayProvider { get; set; } = static () => DateTime.Today;

    /// <summary>Count of formula cells evaluated during the most recent recalculation pass.</summary>
    public int LastRecalculatedCount { get; private set; }

    /// <summary>Exact cells evaluated during the most recent recalculation pass (diagnostics &amp; tests).</summary>
    public IReadOnlyList<SpreadsheetSheetCellRef> LastRecalculatedCells { get; private set; } = Array.Empty<SpreadsheetSheetCellRef>();

    /// <summary>Most recent data validation evaluation outcome for a write attempt.</summary>
    public SpreadsheetDataValidationResult LastValidationResult { get; private set; } = SpreadsheetDataValidationResult.Valid;

    /// <summary>Diagnostics emitted during the most recent OOXML (.xlsx) import.</summary>
    public IReadOnlyList<SpreadsheetXlsxDiagnostic> LastImportDiagnostics { get; internal set; } = Array.Empty<SpreadsheetXlsxDiagnostic>();

    public event Action<SpreadsheetChangeEvent>? Changed;

    /// <summary>Raised whenever a write attempt violates one or more data validation rules.</summary>
    public event Action<SpreadsheetDataValidationResult>? ValidationFailed;

    public SpreadsheetWorkbook(string initialSheetName = "Sheet1", int maxHistory = 200)
    {
        _history = new SpreadsheetHistory(maxHistory);
        AddSheetInternal(SpreadsheetSheet.SanitizeName(initialSheetName, "Sheet1"));
    }

    internal static SpreadsheetWorkbook CreateEmptyForImport(int maxHistory = 200)
    {
        var wb = new SpreadsheetWorkbook("Sheet1", maxHistory);
        wb._sheets.Clear();
        wb._activeSheetIndex = 0;
        return wb;
    }

    private string NextSheetId()
        => "sh-" + Interlocked.Increment(ref _sheetIdSeq).ToString(CultureInfo.InvariantCulture);

    private SpreadsheetSheet AddSheetInternal(string name, int? insertIndex = null)
    {
        var sheet = new SpreadsheetSheet(NextSheetId(), name);
        if (insertIndex.HasValue)
        {
            int idx = Math.Clamp(insertIndex.Value, 0, _sheets.Count);
            _sheets.Insert(idx, sheet);
        }
        else
        {
            _sheets.Add(sheet);
        }
        return sheet;
    }

    public SpreadsheetSheet? GetSheetById(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < _sheets.Count; i++)
        {
            if (string.Equals(_sheets[i].Id, id, StringComparison.Ordinal)) return _sheets[i];
        }
        return null;
    }

    public SpreadsheetSheet? GetSheetByName(string? name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        for (int i = 0; i < _sheets.Count; i++)
        {
            if (string.Equals(_sheets[i].Name, name, StringComparison.OrdinalIgnoreCase)) return _sheets[i];
        }
        return null;
    }

    public int IndexOfSheet(string idOrName)
    {
        for (int i = 0; i < _sheets.Count; i++)
        {
            if (string.Equals(_sheets[i].Id, idOrName, StringComparison.Ordinal) ||
                string.Equals(_sheets[i].Name, idOrName, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }
        return -1;
    }

    public string GenerateUniqueSheetName(string baseName = "Sheet")
    {
        for (int i = 1; i < 10_000; i++)
        {
            string candidate = $"{baseName}{i}";
            if (GetSheetByName(candidate) is null) return candidate;
        }
        return $"Sheet_{Guid.NewGuid():N}"[..SpreadsheetLimits.MaxSheetNameLength];
    }

    private string EnsureUniqueSheetName(string desired)
    {
        string sanitized = SpreadsheetSheet.SanitizeName(desired, "Sheet");
        if (GetSheetByName(sanitized) is null) return sanitized;
        for (int i = 2; i < 10_000; i++)
        {
            string suffix = $" ({i})";
            int maxBase = SpreadsheetLimits.MaxSheetNameLength - suffix.Length;
            string head = sanitized.Length > maxBase ? sanitized[..maxBase].Trim() : sanitized;
            string candidate = head + suffix;
            if (GetSheetByName(candidate) is null) return candidate;
        }
        return GenerateUniqueSheetName();
    }

    // ---- Sheet management ----

    public SpreadsheetSheet AddSheet(string? name = null, int? insertIndex = null, bool switchTo = true)
    {
        string unique = string.IsNullOrWhiteSpace(name)
            ? GenerateUniqueSheetName()
            : EnsureUniqueSheetName(name);
        SpreadsheetSheet sheet = AddSheetInternal(unique, insertIndex);
        if (switchTo) _activeSheetIndex = _sheets.IndexOf(sheet);
        RaiseChanged(SpreadsheetChangeReason.Sheet, sheet.Id);
        return sheet;
    }

    public bool RenameSheet(SpreadsheetSheet sheet, string newName, out string? error)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        if (!SpreadsheetSheet.IsValidName(newName, out error)) return false;
        string trimmed = newName.Trim();
        SpreadsheetSheet? existing = GetSheetByName(trimmed);
        if (existing is not null && !ReferenceEquals(existing, sheet))
        {
            error = $"A sheet named '{trimmed}' already exists.";
            return false;
        }
        string oldName = sheet.Name;
        if (string.Equals(oldName, trimmed, StringComparison.Ordinal))
        {
            error = null;
            return true;
        }

        sheet.Name = trimmed;

        // Rewrite cross-sheet formula references across every sheet
        for (int s = 0; s < _sheets.Count; s++)
        {
            SpreadsheetSheet cur = _sheets[s];
            foreach (KeyValuePair<SpreadsheetAddress, SpreadsheetCell> pair in cur.EnumerateCells())
            {
                if (pair.Value.HasFormula)
                {
                    pair.Value.RawInput = SpreadsheetFormulaParser.RenameSheetInFormula(pair.Value.RawInput, oldName, trimmed);
                }
            }
            RewriteValidationFormulasForRename(cur, oldName, trimmed);
        }

        RebuildGraphAndRecalculateAll();
        RaiseChanged(SpreadsheetChangeReason.Sheet, sheet.Id);
        error = null;
        return true;
    }

    public bool DeleteSheet(SpreadsheetSheet sheet)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        if (_sheets.Count <= 1) return false;
        int idx = _sheets.IndexOf(sheet);
        if (idx < 0) return false;

        string deletedName = sheet.Name;
        _sheets.RemoveAt(idx);
        if (_activeSheetIndex >= _sheets.Count) _activeSheetIndex = _sheets.Count - 1;
        else if (idx < _activeSheetIndex) _activeSheetIndex--;

        // Rewrite formulas referencing the deleted sheet to #REF!
        for (int s = 0; s < _sheets.Count; s++)
        {
            SpreadsheetSheet cur = _sheets[s];
            foreach (KeyValuePair<SpreadsheetAddress, SpreadsheetCell> pair in cur.EnumerateCells())
            {
                if (pair.Value.HasFormula)
                {
                    pair.Value.RawInput = SpreadsheetFormulaParser.InvalidateDeletedSheetInFormula(pair.Value.RawInput, deletedName);
                }
            }
            InvalidateValidationFormulasForDelete(cur, deletedName);
        }

        RebuildGraphAndRecalculateAll();
        RaiseChanged(SpreadsheetChangeReason.Sheet, ActiveSheet.Id);
        return true;
    }

    public bool MoveSheet(int fromIndex, int toIndex)
    {
        if (fromIndex < 0 || fromIndex >= _sheets.Count) return false;
        toIndex = Math.Clamp(toIndex, 0, _sheets.Count - 1);
        if (fromIndex == toIndex) return false;

        SpreadsheetSheet active = ActiveSheet;
        SpreadsheetSheet item = _sheets[fromIndex];
        _sheets.RemoveAt(fromIndex);
        _sheets.Insert(toIndex, item);
        _activeSheetIndex = _sheets.IndexOf(active);
        RaiseChanged(SpreadsheetChangeReason.Sheet, item.Id);
        return true;
    }

    public bool SwitchSheet(string nameOrId)
    {
        int idx = IndexOfSheet(nameOrId);
        if (idx < 0) return false;
        ActiveSheetIndex = idx;
        return true;
    }

    // ---- Data validation rules ----

    public SpreadsheetDataValidationEntry AddDataValidation(
        SpreadsheetSheet sheet,
        SpreadsheetRange range,
        SpreadsheetDataValidation rule,
        bool recordHistory = true,
        string? ruleId = null)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(rule);
        SpreadsheetRange norm = range.Normalize();
        if (!norm.Start.IsValid || !norm.End.IsValid)
        {
            throw new ArgumentOutOfRangeException(nameof(range), $"Invalid validation range: {range}");
        }

        string id = !string.IsNullOrWhiteSpace(ruleId) && sheet.GetDataValidationById(ruleId.Trim()) is null
            ? ruleId.Trim()
            : NextValidationId(sheet);
        int order = Interlocked.Increment(ref _validationOrderSeq);
        var entry = new SpreadsheetDataValidationEntry(id, norm, rule, order);

        if (recordHistory)
        {
            _history.Record(new SpreadsheetDataValidationCommand(
                $"Add validation on {norm.ToA1()}",
                sheet.Id,
                Array.Empty<SpreadsheetDataValidationEntry>(),
                [entry]));
        }
        ApplyDataValidationChange(sheet.Id, Array.Empty<SpreadsheetDataValidationEntry>(), [entry], SpreadsheetChangeReason.DataValidation);
        return entry;
    }

    public SpreadsheetDataValidationEntry AddDataValidation(
        SpreadsheetSheet sheet,
        SpreadsheetAddress address,
        SpreadsheetDataValidation rule,
        bool recordHistory = true,
        string? ruleId = null)
        => AddDataValidation(sheet, new SpreadsheetRange(address, address), rule, recordHistory, ruleId);

    public bool RemoveDataValidation(
        SpreadsheetSheet sheet,
        string ruleId,
        bool recordHistory = true)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        if (string.IsNullOrWhiteSpace(ruleId)) return false;
        SpreadsheetDataValidationEntry? existing = sheet.GetDataValidationById(ruleId);
        if (existing is null) return false;

        if (recordHistory)
        {
            _history.Record(new SpreadsheetDataValidationCommand(
                $"Remove validation {ruleId}",
                sheet.Id,
                [existing],
                Array.Empty<SpreadsheetDataValidationEntry>()));
        }
        ApplyDataValidationChange(sheet.Id, [existing], Array.Empty<SpreadsheetDataValidationEntry>(), SpreadsheetChangeReason.DataValidation);
        return true;
    }

    public int ClearDataValidations(
        SpreadsheetSheet sheet,
        SpreadsheetRange? range = null,
        bool recordHistory = true)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        List<SpreadsheetDataValidationEntry> toRemove = range.HasValue
            ? sheet.GetIntersectingDataValidations(range.Value)
            : new List<SpreadsheetDataValidationEntry>(sheet.DataValidations);
        if (toRemove.Count == 0) return 0;

        if (recordHistory)
        {
            _history.Record(new SpreadsheetDataValidationCommand(
                "Clear data validations",
                sheet.Id,
                toRemove,
                Array.Empty<SpreadsheetDataValidationEntry>()));
        }
        ApplyDataValidationChange(sheet.Id, toRemove, Array.Empty<SpreadsheetDataValidationEntry>(), SpreadsheetChangeReason.DataValidation);
        return toRemove.Count;
    }

    public IReadOnlyList<SpreadsheetDataValidationEntry> GetDataValidations(SpreadsheetSheet sheet, SpreadsheetAddress address)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        return sheet.GetDataValidations(address);
    }

    public IReadOnlyList<SpreadsheetDataValidationEntry> GetDataValidations(SpreadsheetSheet sheet)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        return sheet.DataValidations;
    }

    public SpreadsheetDataValidationPrompt? GetDataValidationPrompt(SpreadsheetSheet sheet, SpreadsheetAddress address)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        return sheet.GetDataValidationPrompt(address);
    }

    public IReadOnlyList<string> ResolveDataValidationListOptions(SpreadsheetSheet sheet, SpreadsheetDataValidation rule)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(rule);
        return SpreadsheetDataValidationEvaluator.ResolveListOptions(this, sheet, rule);
    }

    public SpreadsheetDataValidationResult ValidateCellInput(SpreadsheetSheet sheet, SpreadsheetAddress address, string? rawInput)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        if (!address.IsValid) return SpreadsheetDataValidationResult.Valid;
        return SpreadsheetDataValidationEvaluator.ValidateSingle(this, sheet, address, rawInput);
    }

    public SpreadsheetDataValidationResult ValidateBatch(IReadOnlyList<SpreadsheetCellDelta> deltas)
    {
        ArgumentNullException.ThrowIfNull(deltas);
        return SpreadsheetDataValidationEvaluator.ValidateBatch(this, deltas);
    }

    internal string NextValidationId(SpreadsheetSheet sheet)
    {
        while (true)
        {
            string id = "dv-" + Interlocked.Increment(ref _validationIdSeq).ToString(CultureInfo.InvariantCulture);
            if (sheet.GetDataValidationById(id) is null) return id;
        }
    }

    internal int NextValidationOrder()
        => Interlocked.Increment(ref _validationOrderSeq);

    internal void SyncValidationSequences(string? id, int order)
    {
        if (order > _validationOrderSeq)
        {
            _validationOrderSeq = order;
        }
        if (id is not null && id.StartsWith("dv-", StringComparison.Ordinal) &&
            long.TryParse(id.AsSpan(3), NumberStyles.Integer, CultureInfo.InvariantCulture, out long seq) &&
            seq > _validationIdSeq)
        {
            _validationIdSeq = seq;
        }
    }

    private void RecordValidationOutcome(SpreadsheetDataValidationResult result)
    {
        LastValidationResult = result;
        if (!result.IsValid)
        {
            ValidationFailed?.Invoke(result);
        }
    }

    private static void RewriteValidationFormulasForRename(SpreadsheetSheet sheet, string oldName, string newName)
    {
        for (int i = 0; i < sheet.DataValidations.Count; i++)
        {
            SpreadsheetDataValidationEntry entry = sheet.DataValidations[i];
            string? f1 = RewriteValidationFormula(entry.Rule.Formula1, oldName, newName, deleted: false);
            string? f2 = RewriteValidationFormula(entry.Rule.Formula2, oldName, newName, deleted: false);
            if (!string.Equals(f1, entry.Rule.Formula1, StringComparison.Ordinal) ||
                !string.Equals(f2, entry.Rule.Formula2, StringComparison.Ordinal))
            {
                SpreadsheetDataValidation updatedRule = entry.Rule with { Formula1 = f1, Formula2 = f2 };
                sheet.ReplaceDataValidationInternal(i, new SpreadsheetDataValidationEntry(entry.Id, entry.Range, updatedRule, entry.Order));
            }
        }
    }

    private static void InvalidateValidationFormulasForDelete(SpreadsheetSheet sheet, string deletedName)
    {
        for (int i = 0; i < sheet.DataValidations.Count; i++)
        {
            SpreadsheetDataValidationEntry entry = sheet.DataValidations[i];
            string? f1 = RewriteValidationFormula(entry.Rule.Formula1, deletedName, string.Empty, deleted: true);
            string? f2 = RewriteValidationFormula(entry.Rule.Formula2, deletedName, string.Empty, deleted: true);
            if (!string.Equals(f1, entry.Rule.Formula1, StringComparison.Ordinal) ||
                !string.Equals(f2, entry.Rule.Formula2, StringComparison.Ordinal))
            {
                SpreadsheetDataValidation updatedRule = entry.Rule with { Formula1 = f1, Formula2 = f2 };
                sheet.ReplaceDataValidationInternal(i, new SpreadsheetDataValidationEntry(entry.Id, entry.Range, updatedRule, entry.Order));
            }
        }
    }

    private static string? RewriteValidationFormula(string? formula, string oldName, string newName, bool deleted)
    {
        if (string.IsNullOrWhiteSpace(formula)) return formula;
        string trimmed = formula.Trim();
        if (trimmed.Length >= 2 && trimmed[0] == '"' && trimmed[^1] == '"') return formula;
        bool hadLeadingEquals = trimmed[0] == '=';
        string withEquals = hadLeadingEquals ? trimmed : "=" + trimmed;
        string rewritten = deleted
            ? SpreadsheetFormulaParser.InvalidateDeletedSheetInFormula(withEquals, oldName)
            : SpreadsheetFormulaParser.RenameSheetInFormula(withEquals, oldName, newName);
        if (string.Equals(rewritten, withEquals, StringComparison.Ordinal)) return formula;
        return hadLeadingEquals ? rewritten : rewritten[1..];
    }

    // ---- Cell edits & queries ----

    public bool TrySetCellInput(
        SpreadsheetSheet sheet,
        SpreadsheetAddress address,
        string? rawInput,
        out SpreadsheetDataValidationResult validation,
        bool recordHistory = true,
        bool respectReadOnly = true,
        bool validate = true)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        validation = SpreadsheetDataValidationResult.Valid;
        if (!address.IsValid) return false;
        SpreadsheetAddress anchor = sheet.ResolveAnchor(address.Row, address.Column);
        if (respectReadOnly && sheet.IsCellReadOnly(anchor.Row, anchor.Column)) return false;

        SpreadsheetCell? existing = sheet.GetCell(anchor);
        SpreadsheetCellSnapshot before = SpreadsheetCellSnapshot.FromCell(existing);
        string nextRaw = rawInput ?? string.Empty;
        if (string.Equals(before.RawInput ?? string.Empty, nextRaw, StringComparison.Ordinal))
        {
            LastValidationResult = SpreadsheetDataValidationResult.Valid;
            return false;
        }

        if (validate)
        {
            validation = SpreadsheetDataValidationEvaluator.ValidateSingle(this, sheet, anchor, nextRaw);
            RecordValidationOutcome(validation);
            if (validation.IsBlocked)
            {
                return false;
            }
        }

        var after = new SpreadsheetCellSnapshot(nextRaw, before.Style, before.ReadOnly);
        var deltas = new[] { new SpreadsheetCellDelta(sheet.Id, anchor, before, after) };
        if (recordHistory)
        {
            _history.Record(new SpreadsheetCellBatchCommand($"Edit {anchor.ToA1()}", deltas, SpreadsheetChangeReason.Edit));
        }
        ApplyCellDeltas(deltas, undo: false, SpreadsheetChangeReason.Edit);
        return true;
    }

    public bool SetCellInput(
        SpreadsheetSheet sheet,
        SpreadsheetAddress address,
        string? rawInput,
        bool recordHistory = true,
        bool respectReadOnly = true)
        => TrySetCellInput(sheet, address, rawInput, out _, recordHistory, respectReadOnly, validate: true);

    public bool SetCellInput(string a1OrQualified, string? rawInput, bool recordHistory = true)
    {
        if (!SpreadsheetAddress.TryParseQualified(a1OrQualified.AsSpan(), out string? sheetName, out SpreadsheetAddress addr))
        {
            return false;
        }
        SpreadsheetSheet? sheet = sheetName is null ? ActiveSheet : GetSheetByName(sheetName);
        return sheet is not null && SetCellInput(sheet, addr, rawInput, recordHistory);
    }

    public SpreadsheetValue GetCellValue(string a1OrQualified)
    {
        if (!SpreadsheetAddress.TryParseQualified(a1OrQualified.AsSpan(), out string? sheetName, out SpreadsheetAddress addr))
        {
            return SpreadsheetValue.FromError(SpreadsheetErrorKind.Ref);
        }
        SpreadsheetSheet? sheet = sheetName is null ? ActiveSheet : GetSheetByName(sheetName);
        if (sheet is null) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Ref);
        return sheet.GetValue(sheet.ResolveAnchor(addr.Row, addr.Column));
    }

    public int ClearRange(
        SpreadsheetSheet sheet,
        SpreadsheetRange range,
        bool recordHistory = true,
        SpreadsheetChangeReason reason = SpreadsheetChangeReason.Clear,
        bool validate = true)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        if (sheet.ReadOnly) return 0;
        SpreadsheetRange norm = range.Normalize();
        var deltas = new List<SpreadsheetCellDelta>();

        foreach (KeyValuePair<SpreadsheetAddress, SpreadsheetCell> pair in sheet.EnumerateCellsInRange(norm))
        {
            if (pair.Value.ReadOnly) continue;
            if (pair.Value.RawInput.Length == 0) continue;
            var before = SpreadsheetCellSnapshot.FromCell(pair.Value);
            var after = new SpreadsheetCellSnapshot(string.Empty, before.Style, before.ReadOnly);
            deltas.Add(new SpreadsheetCellDelta(sheet.Id, pair.Key, before, after));
        }

        if (deltas.Count == 0) return 0;
        if (validate)
        {
            SpreadsheetDataValidationResult validation = SpreadsheetDataValidationEvaluator.ValidateBatch(this, deltas);
            RecordValidationOutcome(validation);
            if (validation.IsBlocked) return 0;
        }
        if (recordHistory)
        {
            _history.Record(new SpreadsheetCellBatchCommand(reason == SpreadsheetChangeReason.Cut ? "Cut" : "Clear", deltas, reason));
        }
        ApplyCellDeltas(deltas, undo: false, reason);
        return deltas.Count;
    }

    public int SetRangeStyle(
        SpreadsheetSheet sheet,
        SpreadsheetRange range,
        Func<SpreadsheetCellStyle, SpreadsheetCellStyle> updater,
        bool recordHistory = true,
        string description = "Format cells")
    {
        ArgumentNullException.ThrowIfNull(sheet);
        ArgumentNullException.ThrowIfNull(updater);
        if (sheet.ReadOnly) return 0;
        SpreadsheetRange norm = range.Normalize();
        var deltas = new List<SpreadsheetCellDelta>();

        for (int r = norm.MinRow; r <= norm.MaxRow; r++)
        {
            for (int c = norm.MinColumn; c <= norm.MaxColumn; c++)
            {
                if (sheet.IsCoveredByMerge(r, c)) continue;
                var addr = new SpreadsheetAddress(r, c);
                if (!addr.IsValid) continue;
                SpreadsheetCell? cell = sheet.GetCell(addr);
                if (cell is { ReadOnly: true }) continue;
                SpreadsheetCellSnapshot before = SpreadsheetCellSnapshot.FromCell(cell);
                SpreadsheetCellStyle curStyle = before.Style ?? SpreadsheetCellStyle.Default;
                SpreadsheetCellStyle nextStyle = updater(curStyle);
                SpreadsheetCellStyle? normalized = nextStyle.IsDefault ? null : nextStyle;
                if (Equals(before.Style, normalized)) continue;
                var after = new SpreadsheetCellSnapshot(before.RawInput, normalized, before.ReadOnly, before.CachedValue);
                deltas.Add(new SpreadsheetCellDelta(sheet.Id, addr, before, after));
            }
        }

        if (deltas.Count == 0) return 0;
        if (recordHistory)
        {
            _history.Record(new SpreadsheetCellBatchCommand(description, deltas, SpreadsheetChangeReason.Style));
        }
        ApplyCellDeltas(deltas, undo: false, SpreadsheetChangeReason.Style);
        return deltas.Count;
    }

    public bool SetCellReadOnly(SpreadsheetSheet sheet, SpreadsheetAddress address, bool readOnly)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        if (!address.IsValid) return false;
        SpreadsheetAddress anchor = sheet.ResolveAnchor(address.Row, address.Column);
        SpreadsheetCell cell = sheet.GetOrCreateCell(anchor);
        if (cell.ReadOnly == readOnly) return false;
        cell.ReadOnly = readOnly;
        sheet.RemoveCellIfEmpty(anchor);
        RaiseChanged(SpreadsheetChangeReason.Edit, sheet.Id, 1);
        return true;
    }

    // ---- Merge / Unmerge ----

    public bool MergeCells(SpreadsheetSheet sheet, SpreadsheetRange range, bool recordHistory = true)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        SpreadsheetRange norm = range.Normalize();
        if (!sheet.CanMerge(norm)) return false;

        var merge = SpreadsheetMergeRange.FromRange(norm);
        var deltas = new List<SpreadsheetCellDelta>();

        // Preserve anchor value; clear covered cell raw inputs (undoable)
        for (int r = merge.StartRow; r <= merge.EndRow; r++)
        {
            for (int c = merge.StartColumn; c <= merge.EndColumn; c++)
            {
                if (r == merge.StartRow && c == merge.StartColumn) continue;
                var addr = new SpreadsheetAddress(r, c);
                SpreadsheetCell? covered = sheet.GetCell(addr);
                if (covered is not null && covered.RawInput.Length > 0)
                {
                    var before = SpreadsheetCellSnapshot.FromCell(covered);
                    var after = new SpreadsheetCellSnapshot(string.Empty, before.Style, before.ReadOnly);
                    deltas.Add(new SpreadsheetCellDelta(sheet.Id, addr, before, after));
                }
            }
        }

        if (recordHistory)
        {
            _history.Record(new SpreadsheetMergeCommand("Merge cells", sheet.Id, Array.Empty<SpreadsheetMergeRange>(), [merge], deltas));
        }
        ApplyMergeChange(sheet.Id, Array.Empty<SpreadsheetMergeRange>(), [merge], deltas, undo: false);
        return true;
    }

    public int UnmergeCells(SpreadsheetSheet sheet, SpreadsheetRange range, bool recordHistory = true)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        if (sheet.ReadOnly) return 0;
        List<SpreadsheetMergeRange> removed = sheet.GetIntersectingMerges(range);
        if (removed.Count == 0) return 0;

        if (recordHistory)
        {
            _history.Record(new SpreadsheetMergeCommand("Unmerge cells", sheet.Id, removed, Array.Empty<SpreadsheetMergeRange>(), Array.Empty<SpreadsheetCellDelta>()));
        }
        ApplyMergeChange(sheet.Id, removed, Array.Empty<SpreadsheetMergeRange>(), Array.Empty<SpreadsheetCellDelta>(), undo: false);
        return removed.Count;
    }

    // ---- Freeze / Resize ----

    public void SetFreezePanes(SpreadsheetSheet sheet, int frozenRows, int frozenColumns, bool recordHistory = true)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        int nextR = Math.Clamp(frozenRows, 0, SpreadsheetLimits.MaxRows - 1);
        int nextC = Math.Clamp(frozenColumns, 0, SpreadsheetLimits.MaxColumns - 1);
        if (sheet.FrozenRows == nextR && sheet.FrozenColumns == nextC) return;
        if (recordHistory)
        {
            _history.Record(new SpreadsheetFreezeCommand(sheet.Id, sheet.FrozenRows, sheet.FrozenColumns, nextR, nextC));
        }
        ApplyFreeze(sheet.Id, nextR, nextC, SpreadsheetChangeReason.Freeze);
    }

    public void SetColumnWidth(SpreadsheetSheet sheet, int column, double width, bool recordHistory = true)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        double before = sheet.GetColumnWidth(column);
        double clamped = Math.Clamp(double.IsFinite(width) ? width : sheet.DefaultColumnWidth, SpreadsheetLimits.MinColumnWidth, SpreadsheetLimits.MaxColumnWidth);
        if (Math.Abs(before - clamped) < 0.1) return;
        if (recordHistory)
        {
            _history.Record(new SpreadsheetResizeCommand(sheet.Id, isColumn: true, column, before, clamped));
        }
        ApplyResize(sheet.Id, isColumn: true, column, clamped, SpreadsheetChangeReason.Resize);
    }

    public void SetRowHeight(SpreadsheetSheet sheet, int row, double height, bool recordHistory = true)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        double before = sheet.GetRowHeight(row);
        double clamped = Math.Clamp(double.IsFinite(height) ? height : sheet.DefaultRowHeight, SpreadsheetLimits.MinRowHeight, SpreadsheetLimits.MaxRowHeight);
        if (Math.Abs(before - clamped) < 0.1) return;
        if (recordHistory)
        {
            _history.Record(new SpreadsheetResizeCommand(sheet.Id, isColumn: false, row, before, clamped));
        }
        ApplyResize(sheet.Id, isColumn: false, row, clamped, SpreadsheetChangeReason.Resize);
    }

    // ---- Fill Down / Fill Range (with formula reference shifting & numeric series) ----

    public int FillDown(SpreadsheetSheet sheet, SpreadsheetRange range, bool recordHistory = true)
    {
        SpreadsheetRange norm = range.Normalize();
        if (norm.RowCount <= 1) return 0;
        var src = new SpreadsheetRange(new SpreadsheetAddress(norm.MinRow, norm.MinColumn), new SpreadsheetAddress(norm.MinRow, norm.MaxColumn));
        return FillRange(sheet, src, norm, recordHistory);
    }

    public int FillRange(SpreadsheetSheet sheet, SpreadsheetRange source, SpreadsheetRange target, bool recordHistory = true)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        if (sheet.ReadOnly) return 0;
        SpreadsheetRange src = source.Normalize();
        SpreadsheetRange dst = target.Normalize();
        if (src.RowCount == dst.RowCount && src.ColumnCount == dst.ColumnCount && src.Start == dst.Start) return 0;

        var deltas = new List<SpreadsheetCellDelta>();
        bool fillVertical = dst.MinRow < src.MinRow || dst.MaxRow > src.MaxRow;
        bool fillHorizontal = dst.MinColumn < src.MinColumn || dst.MaxColumn > src.MaxColumn;

        for (int r = dst.MinRow; r <= dst.MaxRow; r++)
        {
            for (int c = dst.MinColumn; c <= dst.MaxColumn; c++)
            {
                if (src.Contains(r, c)) continue;
                var dstAddr = new SpreadsheetAddress(r, c);
                if (!dstAddr.IsValid || sheet.IsCellReadOnly(r, c) || sheet.IsCoveredByMerge(r, c)) continue;

                int srcRowOffset = PositiveMod(r - src.MinRow, src.RowCount);
                int srcColOffset = PositiveMod(c - src.MinColumn, src.ColumnCount);
                int srcR = src.MinRow + srcRowOffset;
                int srcC = src.MinColumn + srcColOffset;

                SpreadsheetCell? srcCell = sheet.GetCell(srcR, srcC);
                SpreadsheetCellSnapshot before = SpreadsheetCellSnapshot.FromCell(sheet.GetCell(dstAddr));
                string nextRaw = string.Empty;

                if (srcCell is not null && srcCell.HasFormula)
                {
                    nextRaw = SpreadsheetFormulaParser.ShiftFormula(srcCell.RawInput, r - srcR, c - srcC);
                }
                else if (fillVertical && !fillHorizontal && src.RowCount >= 2 && TryLinearSeries(sheet, src.MinRow, src.MaxRow, srcC, vertical: true, r - src.MinRow, out double vNum))
                {
                    nextRaw = vNum.ToString("G15", CultureInfo.InvariantCulture);
                }
                else if (fillHorizontal && !fillVertical && src.ColumnCount >= 2 && TryLinearSeries(sheet, src.MinColumn, src.MaxColumn, srcR, vertical: false, c - src.MinColumn, out double hNum))
                {
                    nextRaw = hNum.ToString("G15", CultureInfo.InvariantCulture);
                }
                else if (srcCell is not null)
                {
                    nextRaw = srcCell.RawInput;
                }

                SpreadsheetCellStyle? nextStyle = srcCell?.Style ?? before.Style;
                var after = new SpreadsheetCellSnapshot(nextRaw, nextStyle, before.ReadOnly);
                if (!string.Equals(before.RawInput ?? string.Empty, nextRaw, StringComparison.Ordinal) || !Equals(before.Style, nextStyle))
                {
                    deltas.Add(new SpreadsheetCellDelta(sheet.Id, dstAddr, before, after));
                }
            }
        }

        if (deltas.Count == 0) return 0;
        SpreadsheetDataValidationResult validation = SpreadsheetDataValidationEvaluator.ValidateBatch(this, deltas);
        RecordValidationOutcome(validation);
        if (validation.IsBlocked) return 0;

        if (recordHistory)
        {
            _history.Record(new SpreadsheetCellBatchCommand("Fill cells", deltas, SpreadsheetChangeReason.Fill));
        }
        ApplyCellDeltas(deltas, undo: false, SpreadsheetChangeReason.Fill);
        return deltas.Count;
    }

    private static bool TryLinearSeries(SpreadsheetSheet sheet, int start, int end, int fixedAxis, bool vertical, int offsetFromStart, out double result)
    {
        result = 0.0;
        int len = end - start + 1;
        if (len < 2) return false;
        SpreadsheetValue v0 = vertical ? sheet.GetValue(start, fixedAxis) : sheet.GetValue(fixedAxis, start);
        if (!v0.TryAsStrictNumber(out double first)) return false;
        SpreadsheetValue v1 = vertical ? sheet.GetValue(start + 1, fixedAxis) : sheet.GetValue(fixedAxis, start + 1);
        if (!v1.TryAsStrictNumber(out double second)) return false;
        double step = second - first;
        for (int i = 2; i < len; i++)
        {
            SpreadsheetValue vi = vertical ? sheet.GetValue(start + i, fixedAxis) : sheet.GetValue(fixedAxis, start + i);
            if (!vi.TryAsStrictNumber(out double val) || Math.Abs((val - (first + step * i))) > 1e-9)
            {
                return false;
            }
        }
        result = first + step * offsetFromStart;
        return true;
    }

    private static int PositiveMod(int x, int m)
    {
        int r = x % m;
        return r < 0 ? r + m : r;
    }

    // ---- Clipboard (with relative formula shifting) ----

    public SpreadsheetClipboardPayload CopyRange(SpreadsheetSheet sheet, SpreadsheetRange range, bool isCut = false)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        SpreadsheetRange norm = range.Normalize();
        var cells = new List<(int RowOffset, int ColOffset, SpreadsheetCellSnapshot Snapshot)>();
        var matrix = new string[norm.RowCount][];

        for (int r = 0; r < norm.RowCount; r++)
        {
            var rowArr = new string[norm.ColumnCount];
            for (int c = 0; c < norm.ColumnCount; c++)
            {
                SpreadsheetCell? cell = sheet.GetCell(norm.MinRow + r, norm.MinColumn + c);
                if (cell is not null && !cell.IsEmpty)
                {
                    cells.Add((r, c, SpreadsheetCellSnapshot.FromCell(cell)));
                    rowArr[c] = cell.RawInput.Length > 0 ? cell.RawInput : cell.ToDisplayString();
                }
                else
                {
                    rowArr[c] = string.Empty;
                }
            }
            matrix[r] = rowArr;
        }

        string tsv = SpreadsheetDelimitedCodec.FormatMatrix(matrix, '\t');
        return new SpreadsheetClipboardPayload(sheet.Id, norm, cells, isCut, tsv);
    }

    public SpreadsheetRange? PastePayload(
        SpreadsheetSheet targetSheet,
        SpreadsheetAddress destinationAnchor,
        SpreadsheetClipboardPayload payload,
        bool recordHistory = true)
    {
        ArgumentNullException.ThrowIfNull(targetSheet);
        ArgumentNullException.ThrowIfNull(payload);
        if (targetSheet.ReadOnly || !destinationAnchor.IsValid) return null;

        int rowDelta = destinationAnchor.Row - payload.SourceRange.MinRow;
        int colDelta = destinationAnchor.Column - payload.SourceRange.MinColumn;
        var deltas = new List<SpreadsheetCellDelta>();

        var srcLookup = new Dictionary<(int, int), SpreadsheetCellSnapshot>(payload.Cells.Count);
        for (int i = 0; i < payload.Cells.Count; i++)
        {
            var item = payload.Cells[i];
            srcLookup[(item.RowOffset, item.ColOffset)] = item.Snapshot;
        }

        // If this was a Cut, clear source cells first (skipping cells overwritten in same sheet)
        var overwrittenOnSameSheet = new HashSet<SpreadsheetAddress>();
        for (int r = 0; r < payload.SourceRange.RowCount; r++)
        {
            for (int c = 0; c < payload.SourceRange.ColumnCount; c++)
            {
                var dstAddr = new SpreadsheetAddress(destinationAnchor.Row + r, destinationAnchor.Column + c);
                if (!dstAddr.IsValid || targetSheet.IsCellReadOnly(dstAddr.Row, dstAddr.Column)) continue;
                overwrittenOnSameSheet.Add(dstAddr);

                SpreadsheetCellSnapshot before = SpreadsheetCellSnapshot.FromCell(targetSheet.GetCell(dstAddr));
                SpreadsheetCellSnapshot next;
                if (srcLookup.TryGetValue((r, c), out SpreadsheetCellSnapshot srcSnap))
                {
                    string raw = srcSnap.RawInput ?? string.Empty;
                    // On Cut, Excel keeps references pointing to the moved target unchanged? Wait: standard copy shifts relative refs; cut moves cells without shifting refs.
                    if (!payload.IsCut && raw.Length > 1 && raw[0] == '=')
                    {
                        raw = SpreadsheetFormulaParser.ShiftFormula(raw, rowDelta, colDelta);
                    }
                    next = new SpreadsheetCellSnapshot(raw, srcSnap.Style, before.ReadOnly);
                }
                else
                {
                    next = new SpreadsheetCellSnapshot(string.Empty, before.Style, before.ReadOnly);
                }
                deltas.Add(new SpreadsheetCellDelta(targetSheet.Id, dstAddr, before, next));
            }
        }

        if (payload.IsCut)
        {
            SpreadsheetSheet? srcSheet = GetSheetById(payload.SourceSheetId);
            if (srcSheet is not null && !srcSheet.ReadOnly)
            {
                for (int i = 0; i < payload.Cells.Count; i++)
                {
                    var item = payload.Cells[i];
                    var srcAddr = new SpreadsheetAddress(payload.SourceRange.MinRow + item.RowOffset, payload.SourceRange.MinColumn + item.ColOffset);
                    if (ReferenceEquals(srcSheet, targetSheet) && overwrittenOnSameSheet.Contains(srcAddr)) continue;
                    SpreadsheetCell? cell = srcSheet.GetCell(srcAddr);
                    if (cell is null || cell.ReadOnly) continue;
                    deltas.Add(new SpreadsheetCellDelta(
                        srcSheet.Id,
                        srcAddr,
                        SpreadsheetCellSnapshot.FromCell(cell),
                        SpreadsheetCellSnapshot.Empty));
                }
            }
        }

        if (deltas.Count > 0)
        {
            SpreadsheetDataValidationResult validation = SpreadsheetDataValidationEvaluator.ValidateBatch(this, deltas);
            RecordValidationOutcome(validation);
            if (validation.IsBlocked) return null;

            if (recordHistory)
            {
                _history.Record(new SpreadsheetCellBatchCommand(payload.IsCut ? "Move cells" : "Paste", deltas, SpreadsheetChangeReason.Paste));
            }
            ApplyCellDeltas(deltas, undo: false, SpreadsheetChangeReason.Paste);
        }

        var end = new SpreadsheetAddress(
            Math.Min(SpreadsheetLimits.MaxRows - 1, destinationAnchor.Row + payload.SourceRange.RowCount - 1),
            Math.Min(SpreadsheetLimits.MaxColumns - 1, destinationAnchor.Column + payload.SourceRange.ColumnCount - 1));
        return new SpreadsheetRange(destinationAnchor, end);
    }

    public SpreadsheetRange? PasteDelimitedText(
        SpreadsheetSheet targetSheet,
        SpreadsheetAddress destinationAnchor,
        string text,
        char? delimiter = null,
        bool recordHistory = true)
    {
        ArgumentNullException.ThrowIfNull(targetSheet);
        if (targetSheet.ReadOnly || !destinationAnchor.IsValid || string.IsNullOrEmpty(text)) return null;

        char sep = delimiter ?? (text.Contains('\t') ? '\t' : ',');
        List<string[]> matrix = SpreadsheetDelimitedCodec.ParseMatrix(text, sep);
        if (matrix.Count == 0) return null;

        int maxCols = 0;
        var deltas = new List<SpreadsheetCellDelta>();
        for (int r = 0; r < matrix.Count; r++)
        {
            string[] row = matrix[r];
            if (row.Length > maxCols) maxCols = row.Length;
            for (int c = 0; c < row.Length; c++)
            {
                var addr = new SpreadsheetAddress(destinationAnchor.Row + r, destinationAnchor.Column + c);
                if (!addr.IsValid || targetSheet.IsCellReadOnly(addr.Row, addr.Column)) continue;
                SpreadsheetCellSnapshot before = SpreadsheetCellSnapshot.FromCell(targetSheet.GetCell(addr));
                var after = new SpreadsheetCellSnapshot(row[c], before.Style, before.ReadOnly);
                deltas.Add(new SpreadsheetCellDelta(targetSheet.Id, addr, before, after));
            }
        }

        if (deltas.Count > 0)
        {
            SpreadsheetDataValidationResult validation = SpreadsheetDataValidationEvaluator.ValidateBatch(this, deltas);
            RecordValidationOutcome(validation);
            if (validation.IsBlocked) return null;

            if (recordHistory)
            {
                _history.Record(new SpreadsheetCellBatchCommand("Paste", deltas, SpreadsheetChangeReason.Paste));
            }
            ApplyCellDeltas(deltas, undo: false, SpreadsheetChangeReason.Paste);
        }

        var end = new SpreadsheetAddress(
            Math.Min(SpreadsheetLimits.MaxRows - 1, destinationAnchor.Row + matrix.Count - 1),
            Math.Min(SpreadsheetLimits.MaxColumns - 1, destinationAnchor.Column + Math.Max(0, maxCols - 1)));
        return new SpreadsheetRange(destinationAnchor, end);
    }

    // ---- Undo / Redo ----

    public bool Undo() => _history.Undo(this);

    public bool Redo() => _history.Redo(this);

    // ---- Dependency inspection & recalculation ----

    public IReadOnlyCollection<SpreadsheetSheetCellRef> GetPrecedents(SpreadsheetSheet sheet, SpreadsheetAddress address)
        => _graph.GetPrecedents(new SpreadsheetSheetCellRef(sheet.Name, address.Row, address.Column));

    public IReadOnlyList<SpreadsheetSheetCellRef> GetDependents(SpreadsheetSheet sheet, SpreadsheetAddress address)
        => _graph.GetDirectDependents(new SpreadsheetSheetCellRef(sheet.Name, address.Row, address.Column));

    public void RecalculateAll() => RebuildGraphAndRecalculateAll();

    private void RebuildGraphAndRecalculateAll()
    {
        _graph.Clear();
        for (int s = 0; s < _sheets.Count; s++)
        {
            SpreadsheetSheet sheet = _sheets[s];
            foreach (KeyValuePair<SpreadsheetAddress, SpreadsheetCell> pair in sheet.EnumerateCells())
            {
                var node = new SpreadsheetSheetCellRef(sheet.Name, pair.Key.Row, pair.Key.Column);
                if (pair.Value.HasFormula)
                {
                    _graph.SetFormula(node, pair.Value.RawInput);
                }
                else
                {
                    pair.Value.Value = SpreadsheetValue.ParseLiteral(pair.Value.RawInput);
                }
            }
        }
        (List<SpreadsheetSheetCellRef> order, HashSet<SpreadsheetSheetCellRef> cycles) = _graph.BuildFullEvaluationPlan();
        ExecuteEvaluationPlan(order, cycles);
    }

    private void RecalculateFromRoots(List<SpreadsheetSheetCellRef> dirtyRoots)
    {
        if (dirtyRoots.Count == 0)
        {
            LastRecalculatedCount = 0;
            LastRecalculatedCells = Array.Empty<SpreadsheetSheetCellRef>();
            return;
        }
        (List<SpreadsheetSheetCellRef> order, HashSet<SpreadsheetSheetCellRef> cycles) = _graph.BuildEvaluationPlan(dirtyRoots);
        ExecuteEvaluationPlan(order, cycles);
    }

    private void ExecuteEvaluationPlan(List<SpreadsheetSheetCellRef> evalOrder, HashSet<SpreadsheetSheetCellRef> cycleNodes)
    {
        var evaluated = new List<SpreadsheetSheetCellRef>(evalOrder.Count + cycleNodes.Count);

        // First mark true cycle SCC nodes #CIRCULAR!
        foreach (SpreadsheetSheetCellRef node in cycleNodes)
        {
            SpreadsheetSheet? sheet = GetSheetByName(node.SheetName);
            SpreadsheetCell? cell = sheet?.GetCell(node.Address);
            if (cell is not null && cell.HasFormula)
            {
                cell.Value = SpreadsheetValue.FromError(SpreadsheetErrorKind.Circular, "Circular reference detected.");
                evaluated.Add(node);
            }
        }

        // Evaluate topological order (non-cycle formulas + downstream formulas such as IFERROR(cycle, fallback))
        for (int i = 0; i < evalOrder.Count; i++)
        {
            SpreadsheetSheetCellRef node = evalOrder[i];
            FormulaExpr? ast = _graph.GetAst(node);
            if (ast is null) continue;
            SpreadsheetSheet? sheet = GetSheetByName(node.SheetName);
            SpreadsheetCell? cell = sheet?.GetCell(node.Address);
            if (cell is null || !cell.HasFormula) continue;

            var ctx = new FormulaEvalContext(this, sheet!.Name, TodayProvider);
            cell.Value = ctx.Evaluate(ast);
            evaluated.Add(node);
        }

        LastRecalculatedCount = evaluated.Count;
        LastRecalculatedCells = evaluated;
    }

    // ---- Internal command application hooks ----

    internal void ApplyCellDeltas(IReadOnlyList<SpreadsheetCellDelta> deltas, bool undo, SpreadsheetChangeReason reason)
    {
        if (deltas.Count == 0) return;
        var dirtyRoots = new List<SpreadsheetSheetCellRef>();
        string? primarySheetId = null;

        for (int i = 0; i < deltas.Count; i++)
        {
            SpreadsheetCellDelta delta = deltas[i];
            SpreadsheetSheet? sheet = GetSheetById(delta.SheetId);
            if (sheet is null) continue;
            primarySheetId ??= sheet.Id;

            SpreadsheetCellSnapshot snap = undo ? delta.Before : delta.After;
            string prevRaw = sheet.GetRawInput(delta.Address.Row, delta.Address.Column);
            sheet.SetCellSnapshotInternal(delta.Address, snap);
            string nextRaw = snap.RawInput ?? string.Empty;

            if (!string.Equals(prevRaw, nextRaw, StringComparison.Ordinal))
            {
                var node = new SpreadsheetSheetCellRef(sheet.Name, delta.Address.Row, delta.Address.Column);
                if (nextRaw.Length > 1 && nextRaw[0] == '=')
                {
                    _graph.SetFormula(node, nextRaw);
                }
                else
                {
                    _graph.RemoveFormula(node);
                }
                dirtyRoots.Add(node);
            }
        }

        if (dirtyRoots.Count > 0)
        {
            RecalculateFromRoots(dirtyRoots);
        }
        RaiseChanged(reason, primarySheetId, deltas.Count);
    }

    internal void ApplyMergeChange(
        string sheetId,
        IReadOnlyList<SpreadsheetMergeRange> toRemove,
        IReadOnlyList<SpreadsheetMergeRange> toAdd,
        IReadOnlyList<SpreadsheetCellDelta> cellDeltas,
        bool undo)
    {
        SpreadsheetSheet? sheet = GetSheetById(sheetId);
        if (sheet is null) return;

        for (int i = 0; i < toRemove.Count; i++) sheet.RemoveMergeInternal(toRemove[i]);
        for (int i = 0; i < toAdd.Count; i++) sheet.AddMergeInternal(toAdd[i]);

        if (cellDeltas.Count > 0)
        {
            ApplyCellDeltas(cellDeltas, undo, undo ? SpreadsheetChangeReason.Undo : SpreadsheetChangeReason.Merge);
        }
        else
        {
            RaiseChanged(toAdd.Count > 0 ? SpreadsheetChangeReason.Merge : SpreadsheetChangeReason.Unmerge, sheetId);
        }
    }

    internal void ApplyResize(string sheetId, bool isColumn, int index, double value, SpreadsheetChangeReason reason)
    {
        SpreadsheetSheet? sheet = GetSheetById(sheetId);
        if (sheet is null) return;
        if (isColumn) sheet.SetColumnWidth(index, value);
        else sheet.SetRowHeight(index, value);
        RaiseChanged(reason, sheetId);
    }

    internal void ApplyFreeze(string sheetId, int frozenRows, int frozenCols, SpreadsheetChangeReason reason)
    {
        SpreadsheetSheet? sheet = GetSheetById(sheetId);
        if (sheet is null) return;
        sheet.SetFreezePanes(frozenRows, frozenCols);
        RaiseChanged(reason, sheetId);
    }

    internal void ApplyDataValidationChange(
        string sheetId,
        IReadOnlyList<SpreadsheetDataValidationEntry> toRemove,
        IReadOnlyList<SpreadsheetDataValidationEntry> toAdd,
        SpreadsheetChangeReason reason)
    {
        SpreadsheetSheet? sheet = GetSheetById(sheetId);
        if (sheet is null) return;
        for (int i = 0; i < toRemove.Count; i++)
        {
            sheet.RemoveDataValidationInternal(toRemove[i].Id, out _);
        }
        for (int i = 0; i < toAdd.Count; i++)
        {
            sheet.AddDataValidationInternal(toAdd[i]);
            SyncValidationSequences(toAdd[i].Id, toAdd[i].Order);
        }
        RaiseChanged(reason, sheetId);
    }

    internal void RaiseChanged(SpreadsheetChangeReason reason, string? sheetId = null, int affectedCells = 0)
    {
        _version++;
        Changed?.Invoke(new SpreadsheetChangeEvent(reason, sheetId, affectedCells));
    }

    // ---- Serialization convenience ----

    public string ToJson() => SpreadsheetJson.ToJson(this);

    public static SpreadsheetWorkbook? FromJson(string? json) => SpreadsheetJson.FromJson(json);
}
