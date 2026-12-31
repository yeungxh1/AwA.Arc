using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Spreadsheet;

/// <summary>
/// Calculable multi-sheet Excel-style Spreadsheet control for AwAUI:
/// sparse cell model, merged cells, sticky frozen panes, virtualized grid viewport,
/// formula bar with cell-address name box, sheet tab bar, formatting/merge/freeze toolbar,
/// relative-shifting copy/cut/paste and fill handle, Undo/Redo, keyboard navigation,
/// zero-dependency OOXML <c>.xlsx</c> import/export, CSV/TSV, and AOT-safe JSON snapshots.
/// </summary>
public sealed partial class Spreadsheet : Component
{
    private const double RowHeaderWidth = 48.0;
    private const double ColumnHeaderHeight = 28.0;
    private const int RowOverscan = 5;
    private const int ColOverscan = 2;

    private readonly SpreadsheetWorkbook _internalWorkbook = new();
    private SpreadsheetWorkbook? _boundWorkbook;
    private readonly SpreadsheetSelection _selection = new();
    private SpreadsheetClipboardPayload? _clipboard;

    // Reactive UI state (NEVER written inside Build())
    private readonly State<int> _revision = new(0);
    private readonly State<double> _measuredViewportWidth = new(0.0);
    private readonly State<bool> _editing = new(false);
    private readonly State<bool> _editingInFormulaBar = new(false);
    private readonly State<string> _editDraft = new(string.Empty);
    private readonly State<string> _nameBoxDraft = new(string.Empty);
    private readonly State<bool> _nameBoxFocused = new(false);
    private readonly State<bool> _fgPaletteOpen = new(false);
    private readonly State<bool> _bgPaletteOpen = new(false);
    private readonly State<bool> _exportMenuOpen = new(false);
    private readonly State<string?> _renamingSheetId = new((string?)null);
    private readonly State<string> _renameDraft = new(string.Empty);
    private readonly State<string?> _statusMessage = new((string?)null);
    private readonly State<SpreadsheetDataValidationViolation?> _validationAlert = new((SpreadsheetDataValidationViolation?)null);
    private readonly State<bool> _listDropdownOpen = new(false);

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _viewportRef = new();
    private readonly Ref<Element> _inlineEditorRef = new();

    // Pointer interaction state
    private bool _draggingSelection;
    private bool _draggingFill;
    private SpreadsheetAddress? _fillTarget;
    private SpreadsheetAddress? _lastDragCell;
    private long? _dragPointerId;
    private double _lastClickMs = -1000.0;
    private SpreadsheetAddress? _lastClickAddr;
    private int _resizingColIndex = -1;
    private int _resizingRowIndex = -1;
    private double _resizeStartPos;
    private double _resizeStartSize;
    private long? _resizePointerId;

    private readonly AxisOffsets _colOffsets = new();
    private readonly AxisOffsets _rowOffsets = new();
    private int _buildCount;

    internal int BuildCount => _buildCount;

    /// <summary>Optional external workbook to bind directly.</summary>
    public SpreadsheetWorkbook? Workbook { get; set; }

    public string AriaLabel { get; set; } = "Spreadsheet";

    public float Height { get; set; } = 520f;

    /// <summary>Optional explicit viewport width in pixels for deterministic horizontal virtualization.</summary>
    public double ViewportWidth { get; set; }

    public bool ShowToolbar { get; set; } = true;

    public bool ShowFormulaBar { get; set; } = true;

    public bool ShowSheetTabs { get; set; } = true;

    public bool ShowStatusBar { get; set; } = true;

    public bool ReadOnly { get; set; }

    public CultureInfo? Culture { get; set; }

    // Host hooks for clipboard / file import / export
    public Func<string?>? ReadSystemClipboard { get; set; }

    public Action<string>? WriteSystemClipboard { get; set; }

    public Action? OnImportRequested { get; set; }

    public Action<byte[]>? OnExportXlsx { get; set; }

    public Action<string>? OnExportCsv { get; set; }

    public Action<string>? OnExportTsv { get; set; }

    public Action<string>? OnExportJson { get; set; }

    public Action<SpreadsheetChangeEvent>? OnWorkbookChanged { get; set; }

    public Action<SpreadsheetSelection>? OnSelectionChanged { get; set; }

    /// <summary>Invoked when a cell edit, paste, fill, or clear violates a data validation rule.</summary>
    public Action<SpreadsheetDataValidationResult>? OnValidationFailed { get; set; }

    public SpreadsheetDataValidationViolation? ActiveValidationAlert => _validationAlert.Peek();

    public void DismissValidationAlert() => _validationAlert.Value = null;

    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    public SpreadsheetWorkbook ActiveWorkbook => Workbook ?? _internalWorkbook;

    public SpreadsheetSheet ActiveSheet => ActiveWorkbook.ActiveSheet;

    public SpreadsheetSelection Selection => _selection;

    public bool IsEditing => _editing.Peek();

    public bool CanUndo => ActiveWorkbook.History.CanUndo;

    public bool CanRedo => ActiveWorkbook.History.CanRedo;

    private CultureInfo EffectiveCulture => Culture ?? CultureInfo.InvariantCulture;

    private void SyncWorkbookBinding()
    {
        SpreadsheetWorkbook target = ActiveWorkbook;
        if (ReferenceEquals(_boundWorkbook, target)) return;
        if (_boundWorkbook is not null)
        {
            _boundWorkbook.Changed -= HandleWorkbookChanged;
            _boundWorkbook.ValidationFailed -= HandleWorkbookValidationFailed;
        }
        _boundWorkbook = target;
        _boundWorkbook.Changed += HandleWorkbookChanged;
        _boundWorkbook.ValidationFailed += HandleWorkbookValidationFailed;
        _selection.Clamp(target.ActiveSheet);
    }

    private void HandleWorkbookChanged(SpreadsheetChangeEvent evt)
    {
        _selection.Clamp(ActiveSheet);
        OnWorkbookChanged?.Invoke(evt);
        BumpRevision();
    }

    private void HandleWorkbookValidationFailed(SpreadsheetDataValidationResult result)
    {
        SpreadsheetDataValidationViolation? primary = result.PrimaryViolation;
        if (primary is not null)
        {
            if (primary.ShowAlert)
            {
                _validationAlert.Value = primary;
            }
            _statusMessage.Value = string.IsNullOrEmpty(primary.Title)
                ? primary.Message
                : $"{primary.Title}: {primary.Message}";
        }
        OnValidationFailed?.Invoke(result);
        BumpRevision();
    }

    protected override void OnUnmount()
    {
        ClearCellCache();
        _colOffsets.Clear();
        _rowOffsets.Clear();
        if (_boundWorkbook is not null)
        {
            _boundWorkbook.Changed -= HandleWorkbookChanged;
            _boundWorkbook.ValidationFailed -= HandleWorkbookValidationFailed;
            _boundWorkbook = null;
        }
        base.OnUnmount();
    }

    private void BumpRevision() => _revision.Value = _revision.Peek() + 1;

    // Store prefix corrections only for explicitly sized rows/columns. A large
    // sparse sheet needs no per-row arrays. Changing cell contents or extending
    // the grid does not invalidate the offsets of the existing rows.
    private sealed class AxisOffsets
    {
        private IReadOnlyDictionary<int, double>? _sizes;
        private int _version;
        private double _step;
        private int[] _indices = [];
        private double[] _corrections = [];

        public int Count { get; private set; }

        public void Clear()
        {
            _sizes = null;
            _indices = [];
            _corrections = [];
        }

        public void Update(int count, double step, IReadOnlyDictionary<int, double> sizes, int version)
        {
            Count = count;
            if (ReferenceEquals(sizes, _sizes) && _version == version && _step == step) return;
            if (_indices.Length != sizes.Count)
            {
                _indices = new int[sizes.Count];
                _corrections = new double[sizes.Count];
            }
            int n = 0;
            foreach (int index in sizes.Keys) _indices[n++] = index;
            Array.Sort(_indices);
            double delta = 0;
            for (int i = 0; i < n; i++)
            {
                delta += sizes[_indices[i]] - step;
                _corrections[i] = delta;
            }
            _sizes = sizes;
            _version = version;
            _step = step;
        }

        public double this[int boundary]
        {
            get
            {
                double baseline = boundary * _step;
                if (_indices.Length == 0 || boundary <= _indices[0]) return baseline;
                if (boundary > _indices[^1]) return baseline + _corrections[^1];
                // A size override changes the next boundary, never its own.
                int index = Array.BinarySearch(_indices, boundary);
                int previous = (index < 0 ? ~index : index) - 1;
                return baseline + _corrections[previous];
            }
        }
    }

    private void EnsureAxisCaches(SpreadsheetSheet sheet)
    {
        _colOffsets.Update(sheet.ColumnCount, sheet.DefaultColumnWidth, sheet.ColumnWidths, sheet.ColumnSizeVersion);
        _rowOffsets.Update(sheet.RowCount, sheet.DefaultRowHeight, sheet.RowHeights, sheet.RowSizeVersion);
    }

    private static int FindIndexAtOffset(AxisOffsets offsets, int count, double pos)
    {
        if (count <= 0) return 0;
        if (pos <= 0.0) return 0;
        int lo = 0;
        int hi = count - 1;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) >> 1;
            if (offsets[mid] <= pos) lo = mid;
            else hi = mid - 1;
        }
        return lo;
    }

    private double MergedWidth(SpreadsheetMergeRange merge)
        => _colOffsets[Math.Min(merge.EndColumn + 1, _colOffsets.Count)] - _colOffsets[merge.StartColumn];

    private double MergedHeight(SpreadsheetMergeRange merge)
        => _rowOffsets[Math.Min(merge.EndRow + 1, _rowOffsets.Count)] - _rowOffsets[merge.StartRow];

    // ---- Public imperative actions ----

    public bool Undo()
    {
        CancelEdit();
        bool ok = ActiveWorkbook.Undo();
        if (ok) _statusMessage.Value = "Undone";
        return ok;
    }

    public bool Redo()
    {
        CancelEdit();
        bool ok = ActiveWorkbook.Redo();
        if (ok) _statusMessage.Value = "Redone";
        return ok;
    }

    public void Copy()
    {
        SpreadsheetSheet sheet = ActiveSheet;
        _clipboard = ActiveWorkbook.CopyRange(sheet, _selection.Range, isCut: false);
        WriteSystemClipboard?.Invoke(_clipboard.Text);
        OnCopyText?.Invoke(_clipboard.Text);
        _statusMessage.Value = $"Copied {_selection.Range.ToA1()}";
    }

    public void Cut()
    {
        if (ReadOnly || ActiveSheet.ReadOnly) return;
        SpreadsheetSheet sheet = ActiveSheet;
        _clipboard = ActiveWorkbook.CopyRange(sheet, _selection.Range, isCut: true);
        WriteSystemClipboard?.Invoke(_clipboard.Text);
        OnCopyText?.Invoke(_clipboard.Text);
        _statusMessage.Value = $"Cut {_selection.Range.ToA1()}";
    }

    public void Paste(string? externalText = null)
    {
        if (ReadOnly || ActiveSheet.ReadOnly) return;
        SpreadsheetSheet sheet = ActiveSheet;
        SpreadsheetAddress dest = _selection.ActiveCell;

        string? sysText = externalText ?? ReadSystemClipboard?.Invoke() ?? OnPasteTextRequested?.Invoke();
        SpreadsheetRange? pasted = null;

        if (_clipboard is not null && (sysText is null || string.Equals(sysText, _clipboard.Text, StringComparison.Ordinal)))
        {
            pasted = ActiveWorkbook.PastePayload(sheet, dest, _clipboard);
            if (pasted.HasValue && _clipboard.IsCut) _clipboard = null;
        }
        else if (!string.IsNullOrEmpty(sysText))
        {
            pasted = ActiveWorkbook.PasteDelimitedText(sheet, dest, sysText);
        }

        if (pasted.HasValue)
        {
            if (ActiveWorkbook.LastValidationResult.IsValid) _validationAlert.Value = null;
            _selection.SelectRange(sheet, pasted.Value);
            OnSelectionChanged?.Invoke(_selection);
            if (ActiveWorkbook.LastValidationResult.IsValid) _statusMessage.Value = $"Pasted {pasted.Value.ToA1()}";
            BumpRevision();
        }
    }

    public Func<string?>? OnPasteTextRequested { get; set; }

    public Action<string>? OnCopyText { get; set; }

    public int FillDown()
    {
        if (ReadOnly || ActiveSheet.ReadOnly) return 0;
        int filled = ActiveWorkbook.FillDown(ActiveSheet, _selection.Range);
        if (filled > 0 && ActiveWorkbook.LastValidationResult.IsValid)
        {
            _validationAlert.Value = null;
            _statusMessage.Value = $"Filled {filled} cell(s)";
        }
        return filled;
    }

    public bool ToggleMerge()
    {
        if (ReadOnly || ActiveSheet.ReadOnly) return false;
        SpreadsheetSheet sheet = ActiveSheet;
        SpreadsheetRange range = _selection.Range;
        if (sheet.IntersectsMerge(range))
        {
            int removed = ActiveWorkbook.UnmergeCells(sheet, range);
            _selection.Clamp(sheet);
            _statusMessage.Value = removed > 0 ? "Unmerged cells" : null;
            return removed > 0;
        }
        bool merged = ActiveWorkbook.MergeCells(sheet, range);
        if (merged)
        {
            _selection.SelectCell(sheet, range.MinRow, range.MinColumn);
            _statusMessage.Value = $"Merged {range.ToA1()}";
        }
        return merged;
    }

    public void ToggleFreezeAtActive()
    {
        SpreadsheetSheet sheet = ActiveSheet;
        if (sheet.FrozenRows > 0 || sheet.FrozenColumns > 0)
        {
            ActiveWorkbook.SetFreezePanes(sheet, 0, 0);
            _statusMessage.Value = "Unfroze panes";
        }
        else
        {
            int fr = _selection.ActiveCell.Row;
            int fc = _selection.ActiveCell.Column;
            if (fr == 0 && fc == 0) fr = 1;
            ActiveWorkbook.SetFreezePanes(sheet, fr, fc);
            _statusMessage.Value = $"Froze {fr} row(s), {fc} col(s)";
        }
    }

    public void ToggleBold()
    {
        if (ReadOnly || ActiveSheet.ReadOnly) return;
        SpreadsheetCellStyle cur = ActiveSheet.GetStyle(_selection.ActiveCell.Row, _selection.ActiveCell.Column) ?? SpreadsheetCellStyle.Default;
        bool next = !cur.Bold;
        ActiveWorkbook.SetRangeStyle(ActiveSheet, _selection.Range, s => s with { Bold = next }, description: next ? "Bold" : "Remove bold");
    }

    public void ToggleItalic()
    {
        if (ReadOnly || ActiveSheet.ReadOnly) return;
        SpreadsheetCellStyle cur = ActiveSheet.GetStyle(_selection.ActiveCell.Row, _selection.ActiveCell.Column) ?? SpreadsheetCellStyle.Default;
        bool next = !cur.Italic;
        ActiveWorkbook.SetRangeStyle(ActiveSheet, _selection.Range, s => s with { Italic = next }, description: next ? "Italic" : "Remove italic");
    }

    public void ToggleUnderline()
    {
        if (ReadOnly || ActiveSheet.ReadOnly) return;
        SpreadsheetCellStyle cur = ActiveSheet.GetStyle(_selection.ActiveCell.Row, _selection.ActiveCell.Column) ?? SpreadsheetCellStyle.Default;
        bool next = !cur.Underline;
        ActiveWorkbook.SetRangeStyle(ActiveSheet, _selection.Range, s => s with { Underline = next }, description: next ? "Underline" : "Remove underline");
    }

    public void SetHorizontalAlign(SpreadsheetHorizontalAlign align)
    {
        if (ReadOnly || ActiveSheet.ReadOnly) return;
        ActiveWorkbook.SetRangeStyle(ActiveSheet, _selection.Range, s => s with { HorizontalAlign = align }, description: "Align cells");
    }

    public void SetTextColor(string? color)
    {
        if (ReadOnly || ActiveSheet.ReadOnly) return;
        ActiveWorkbook.SetRangeStyle(ActiveSheet, _selection.Range, s => s with { TextColor = color }, description: "Text color");
        _fgPaletteOpen.Value = false;
    }

    public void SetBackgroundColor(string? color)
    {
        if (ReadOnly || ActiveSheet.ReadOnly) return;
        ActiveWorkbook.SetRangeStyle(ActiveSheet, _selection.Range, s => s with { BackgroundColor = color }, description: "Fill color");
        _bgPaletteOpen.Value = false;
    }

    public void BeginEdit(string? initialDraft = null, bool inFormulaBar = false)
    {
        if (ReadOnly || ActiveSheet.IsCellReadOnly(_selection.ActiveCell.Row, _selection.ActiveCell.Column)) return;
        _listDropdownOpen.Value = false;
        _validationAlert.Value = null;
        _editDraft.Value = initialDraft ?? ActiveSheet.GetRawInput(_selection.ActiveCell.Row, _selection.ActiveCell.Column);
        _editingInFormulaBar.Value = inFormulaBar;
        _editing.Value = true;
        if (!inFormulaBar)
        {
            RevealCell(ActiveSheet, _selection.ActiveCell);
            Root?.RequestAfterLayout(FocusInlineEditor);
        }
    }

    private void FocusInlineEditor()
    {
        if (!_editing.Peek() || _editingInFormulaBar.Peek() ||
            _inlineEditorRef.Current is not InputElement { IsAttached: true } input) return;
        input.Focus();
        input.SetSelectionRange(input.Value.Length, input.Value.Length);
    }

    public void CommitEdit(bool moveDown = false, bool moveRight = false, bool moveLeft = false)
    {
        if (!_editing.Peek()) return;
        string draft = _editDraft.Peek();
        SpreadsheetAddress addr = _selection.ActiveCell;
        _editing.Value = false;
        _editingInFormulaBar.Value = false;

        ActiveWorkbook.TrySetCellInput(ActiveSheet, addr, draft, out SpreadsheetDataValidationResult validation);
        if (validation.IsBlocked)
        {
            OnSelectionChanged?.Invoke(_selection);
            BumpRevision();
            return;
        }
        if (validation.IsValid)
        {
            _validationAlert.Value = null;
        }
        if (moveDown) _selection.Navigate(ActiveSheet, SpreadsheetNavKey.Enter);
        else if (moveRight) _selection.Navigate(ActiveSheet, SpreadsheetNavKey.Tab);
        else if (moveLeft) _selection.Navigate(ActiveSheet, SpreadsheetNavKey.ShiftTab);
        if (moveDown || moveRight || moveLeft) RevealCell(ActiveSheet, _selection.ActiveCell);
        OnSelectionChanged?.Invoke(_selection);
        BumpRevision();
    }

    public void CancelEdit()
    {
        if (!_editing.Peek()) return;
        _editing.Value = false;
        _editingInFormulaBar.Value = false;
        _editDraft.Value = string.Empty;
    }

    public byte[] ExportXlsxBytes()
    {
        byte[] bytes = SpreadsheetXlsx.ToBytes(ActiveWorkbook);
        OnExportXlsx?.Invoke(bytes);
        _exportMenuOpen.Value = false;
        _statusMessage.Value = $"Exported XLSX ({bytes.Length:N0} bytes)";
        return bytes;
    }

    public void ImportXlsxBytes(byte[] bytes)
    {
        SpreadsheetWorkbook imported = SpreadsheetXlsx.FromBytes(bytes);
        if (Workbook is not null)
        {
            // Restore snapshot into internal state if external workbook isn't replaceable, otherwise expose status
            _statusMessage.Value = $"Loaded {imported.Sheets.Count} sheet(s) from XLSX";
        }
        else
        {
            CopyIntoWorkbook(_internalWorkbook, imported);
            _selection.SelectCell(_internalWorkbook.ActiveSheet, 0, 0);
            _statusMessage.Value = $"Imported {imported.Sheets.Count} sheet(s) from XLSX";
        }
    }

    public string ExportCsv(bool includeFormulas = false)
    {
        string csv = SpreadsheetDelimitedCodec.ExportCsv(ActiveSheet, includeFormulas, EffectiveCulture);
        OnExportCsv?.Invoke(csv);
        _exportMenuOpen.Value = false;
        _statusMessage.Value = "Exported CSV";
        return csv;
    }

    public void ImportCsv(string csv, bool clearExisting = false)
    {
        SpreadsheetDelimitedCodec.ImportCsv(ActiveWorkbook, ActiveSheet, csv, clearExisting);
        _statusMessage.Value = "Imported CSV";
    }

    public string ExportTsv(bool includeFormulas = false)
    {
        string tsv = SpreadsheetDelimitedCodec.ExportTsv(ActiveSheet, includeFormulas, EffectiveCulture);
        OnExportTsv?.Invoke(tsv);
        _exportMenuOpen.Value = false;
        _statusMessage.Value = "Exported TSV";
        return tsv;
    }

    public void ImportTsv(string tsv, bool clearExisting = false)
    {
        SpreadsheetDelimitedCodec.ImportTsv(ActiveWorkbook, ActiveSheet, tsv, clearExisting);
        _statusMessage.Value = "Imported TSV";
    }

    public string ExportJson()
    {
        string json = ActiveWorkbook.ToJson();
        OnExportJson?.Invoke(json);
        _exportMenuOpen.Value = false;
        _statusMessage.Value = "Exported JSON snapshot";
        return json;
    }

    private static void CopyIntoWorkbook(SpreadsheetWorkbook dst, SpreadsheetWorkbook src)
    {
        string json = src.ToJson();
        SpreadsheetWorkbook? cloned = SpreadsheetWorkbook.FromJson(json);
        if (cloned is null) return;
        SpreadsheetWorkbookSnapshot snap = SpreadsheetJson.Capture(cloned);
        while (dst.Sheets.Count > 1) dst.DeleteSheet(dst.Sheets[^1]);
        SpreadsheetSheet first = dst.Sheets[0];
        SpreadsheetRange? used = first.GetUsedRange();
        if (used.HasValue) dst.ClearRange(first, used.Value, recordHistory: false, validate: false);
        dst.UnmergeCells(first, new SpreadsheetRange(new SpreadsheetAddress(0, 0), new SpreadsheetAddress(first.RowCount - 1, first.ColumnCount - 1)), recordHistory: false);
        first.ClearDataValidationsInternal();
        first.SetFreezePanes(0, 0);

        for (int s = 0; s < snap.Sheets.Count; s++)
        {
            SpreadsheetSheetSnapshot ss = snap.Sheets[s];
            SpreadsheetSheet sheet = s == 0 ? first : dst.AddSheet(ss.Name, switchTo: false);
            if (s == 0) dst.RenameSheet(sheet, ss.Name, out _);
            sheet.ResetDimensions(ss.DefaultColumnWidth, ss.DefaultRowHeight);
            sheet.ReadOnly = ss.ReadOnly;
            sheet.TabColor = ss.TabColor;
            sheet.GridLinesVisible = ss.GridLinesVisible;
            sheet.SetFreezePanes(ss.FrozenRows, ss.FrozenColumns);
            if (ss.ColumnWidths is not null)
            {
                foreach (KeyValuePair<int, double> kv in ss.ColumnWidths) sheet.SetColumnWidth(kv.Key, kv.Value);
            }
            if (ss.RowHeights is not null)
            {
                foreach (KeyValuePair<int, double> kv in ss.RowHeights) sheet.SetRowHeight(kv.Key, kv.Value);
            }
            for (int m = 0; m < ss.Merges.Count; m++)
            {
                SpreadsheetMergeSnapshot ms = ss.Merges[m];
                sheet.AddMergeInternal(new SpreadsheetMergeRange(ms.StartRow, ms.StartColumn, ms.RowSpan, ms.ColSpan));
            }
            for (int v = 0; v < ss.DataValidations.Count; v++)
            {
                SpreadsheetDataValidationSnapshot dv = ss.DataValidations[v];
                var range = new SpreadsheetRange(new SpreadsheetAddress(dv.StartRow, dv.StartColumn), new SpreadsheetAddress(dv.EndRow, dv.EndColumn)).Normalize();
                if (!range.Start.IsValid || !range.End.IsValid) continue;
                string id = !string.IsNullOrWhiteSpace(dv.Id) ? dv.Id.Trim() : dst.NextValidationId(sheet);
                int order = dv.Order > 0 ? dv.Order : dst.NextValidationOrder();
                var entry = new SpreadsheetDataValidationEntry(id, range, dv.ToRule(), order);
                sheet.AddDataValidationInternal(entry);
                dst.SyncValidationSequences(entry.Id, entry.Order);
            }
            for (int i = 0; i < ss.Cells.Count; i++)
            {
                SpreadsheetCellEntrySnapshot ce = ss.Cells[i];
                sheet.SetCellSnapshotInternal(new SpreadsheetAddress(ce.Row, ce.Column), new SpreadsheetCellSnapshot(ce.RawInput, ce.Style?.ToStyle(), ce.ReadOnly));
            }
        }
        dst.ActiveSheetIndex = Math.Clamp(snap.ActiveSheetIndex, 0, dst.Sheets.Count - 1);
        dst.History.Clear();
        dst.RecalculateAll();
        dst.RaiseChanged(SpreadsheetChangeReason.Import, dst.ActiveSheet.Id);
    }

    private void SyncMeasuredViewportWidth()
    {
        if (ViewportWidth > 0 && double.IsFinite(ViewportWidth)) return;
        if (_viewportRef.Current is { } el)
        {
            double w = el.BoundingRect.Width;
            if (double.IsFinite(w) && w > 0.0 && Math.Abs(w - _measuredViewportWidth.Peek()) >= 4.0)
            {
                _measuredViewportWidth.Value = w;
            }
        }
    }

    private double EffectiveViewportWidth
    {
        get
        {
            if (ViewportWidth > 0.0 && double.IsFinite(ViewportWidth)) return ViewportWidth;
            double measured = _measuredViewportWidth.Peek();
            return measured > 0.0 && double.IsFinite(measured) ? measured : 960.0;
        }
    }

    protected override Node Build()
    {
        _buildCount++;
        SyncWorkbookBinding();

        // Subscribe to reactive state (STRICTLY NO state writes in Build())
        _ = _revision.Value;
        var scroll = _viewportRef.Current?.ScrollController;
        double scrollTop = scroll?.OffsetY ?? 0;
        double scrollLeft = scroll?.OffsetX ?? 0;
        _ = _measuredViewportWidth.Value;
        bool editing = _editing.Value;
        bool editingInBar = _editingInFormulaBar.Value;
        bool fgOpen = _fgPaletteOpen.Value;
        bool bgOpen = _bgPaletteOpen.Value;
        bool exportOpen = _exportMenuOpen.Value;
        string? renamingSheetId = _renamingSheetId.Value;
        string renameDraft = _renameDraft.Value;
        string? statusMsg = _statusMessage.Value;
        SpreadsheetDataValidationViolation? validationAlert = _validationAlert.Value;
        bool listDropdownOpen = _listDropdownOpen.Value;

        SpreadsheetWorkbook wb = ActiveWorkbook;
        SpreadsheetSheet sheet = wb.ActiveSheet;
        EnsureAxisCaches(sheet);
        SpreadsheetDataValidationPrompt? activePrompt = sheet.GetDataValidationPrompt(_selection.ActiveCell);

        double vpWidth = EffectiveViewportWidth;
        double gridHeight = Math.Max(160.0, Height - (ShowToolbar ? 40.0 : 0.0) - (ShowFormulaBar ? 34.0 : 0.0) - (ShowSheetTabs ? 32.0 : 0.0) - (ShowStatusBar ? 28.0 : 0.0));

        var children = new NodeList();
        if (ShowToolbar)
        {
            children.Add(BuildToolbar(wb, sheet, fgOpen, bgOpen, exportOpen));
        }
        if (ShowFormulaBar)
        {
            children.Add(new SpreadsheetEditView
            {
                Content = () => BuildFormulaBar(sheet, editing, editingInBar, _editDraft.Value,
                    _nameBoxFocused.Value, _nameBoxDraft.Value),
            });
        }
        children.Add(BuildGridViewport(wb, sheet, scrollTop, scrollLeft, vpWidth, gridHeight, editing, editingInBar, listDropdownOpen));
        if (validationAlert is not null)
        {
            children.Add(BuildValidationAlertBar(validationAlert));
        }
        if (activePrompt.HasValue)
        {
            children.Add(BuildValidationPromptBar(activePrompt.Value));
        }
        if (ShowSheetTabs)
        {
            children.Add(BuildSheetTabs(wb, renamingSheetId, renameDraft));
        }
        if (ShowStatusBar)
        {
            children.Add(BuildStatusBar(sheet, statusMsg));
        }

        var root = new Div
        {
            Ref = _rootRef,
            Class = "relative flex w-full flex-col overflow-hidden rounded-panel border border-border bg-surface text-foreground shadow-resting",
            Children = children,
        };
        root.Attributes["role"] = "region";
        root.Attributes["aria-label"] = AriaLabel;
        return ArcSpreadsheetParts.Style(root, "arc-spreadsheet", root.Class.Text, Class, Rest);
    }

    private Node BuildStatusBar(SpreadsheetSheet sheet, string? statusMsg)
    {
        SpreadsheetRange norm = _selection.Range.Normalize();
        int cellCount = 0;
        int numCount = 0;
        double sum = 0.0;
        long capped = Math.Min(norm.CellCount, 4096);
        if (capped == norm.CellCount)
        {
            for (int r = norm.MinRow; r <= norm.MaxRow; r++)
            {
                for (int c = norm.MinColumn; c <= norm.MaxColumn; c++)
                {
                    if (sheet.IsCoveredByMerge(r, c)) continue;
                    cellCount++;
                    SpreadsheetValue v = sheet.GetValue(r, c);
                    if (v.TryAsStrictNumber(out double n))
                    {
                        sum += n;
                        numCount++;
                    }
                }
            }
        }

        var leftKids = new NodeList();
        leftKids.Add(new Span(_selection.FormatAddress(sheet))
        {
            Class = "font-mono text-[11px] font-medium text-foreground tabular-nums",
        });

        if (numCount > 0)
        {
            string stats = FormattableString.Invariant($"Count: {cellCount}  ·  Sum: {sum:G10}  ·  Avg: {sum / numCount:G10}");
            leftKids.Add(new UIText(stats) { Class = "text-[11px] text-muted tabular-nums pl-2" });
        }
        else if (cellCount > 1)
        {
            leftKids.Add(new UIText(FormattableString.Invariant($"Count: {cellCount}")) { Class = "text-[11px] text-muted tabular-nums pl-2" });
        }

        if (sheet.FrozenRows > 0 || sheet.FrozenColumns > 0)
        {
            leftKids.Add(new Span(FormattableString.Invariant($"Frozen {sheet.FrozenRows}R×{sheet.FrozenColumns}C"))
            {
                Class = "ml-2 rounded-control bg-accent-subtle px-1.5 py-0.5 text-[10px] font-medium text-accent",
            });
        }
        if (sheet.ReadOnly || ReadOnly)
        {
            leftKids.Add(new Span("Read-only")
            {
                Class = "ml-2 rounded-control bg-surface-muted px-1.5 py-0.5 text-[10px] font-medium text-muted",
            });
        }

        var rightKids = new NodeList();
        if (!string.IsNullOrEmpty(statusMsg))
        {
            rightKids.Add(new UIText(statusMsg) { Class = "text-[11px] text-secondary truncate max-w-[280px]" });
        }

        var bar = new Div
        {
            Class = "flex min-h-7 items-center justify-between gap-2 border-t border-border-subtle bg-surface-muted/35 px-3 py-0.5",
            Children =
            [
                new Div { Class = "flex flex-wrap items-center gap-1 min-w-0", Children = leftKids },
                new Div { Class = "flex items-center gap-2 shrink-0", Children = rightKids },
            ],
        };
        bar.Attributes["data-slot"] = "arc-spreadsheet-statusbar";
        return bar;
    }

    private Node BuildValidationAlertBar(SpreadsheetDataValidationViolation alert)
    {
        (AwAUI.Svg.SvgDocument icon, string toneCls, string severityAttr) = alert.Severity switch
        {
            SpreadsheetDataValidationErrorStyle.Warning => (ArcIcons.TriangleAlert, "border-warning/30 bg-warning-subtle/60 text-warning", "warning"),
            SpreadsheetDataValidationErrorStyle.Info => (ArcIcons.Info, "border-accent/30 bg-accent-subtle/60 text-accent", "info"),
            _ => (ArcIcons.CircleAlert, "border-danger/30 bg-danger-subtle/60 text-danger", "stop"),
        };

        var msgKids = new NodeList
        {
            ArcSpreadsheetParts.Glyph(icon, "size-3.5 shrink-0"),
        };
        if (!string.IsNullOrEmpty(alert.Title))
        {
            msgKids.Add(new Span(alert.Title) { Class = "text-[11px] font-semibold shrink-0" });
        }
        if (!string.IsNullOrEmpty(alert.Message))
        {
            msgKids.Add(new UIText(alert.Message) { Class = "text-[11px] text-foreground truncate min-w-0" });
        }

        var dismissBtn = new UIButton
        {
            Class = "arc-ss-btn inline-flex size-5 shrink-0 items-center justify-center rounded-control border-0 bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => _validationAlert.Value = null,
            Children = [ArcSpreadsheetParts.Glyph(ArcIcons.X, "size-3")],
        };
        dismissBtn.Attributes["type"] = "button";
        dismissBtn.Attributes["aria-label"] = "Dismiss validation alert";

        var bar = new Div
        {
            Class = $"flex min-h-7 items-center justify-between gap-2 border-t px-3 py-1 {toneCls}",
            Children =
            [
                new Div { Class = "flex items-center gap-1.5 min-w-0", Children = msgKids },
                dismissBtn,
            ],
        };
        bar.Attributes["role"] = "alert";
        bar.Attributes["data-slot"] = "arc-spreadsheet-validation-alert";
        bar.Attributes["data-severity"] = severityAttr;
        bar.Attributes["data-rule-id"] = alert.RuleId;
        return bar;
    }

    private static Node BuildValidationPromptBar(SpreadsheetDataValidationPrompt prompt)
    {
        var kids = new NodeList
        {
            ArcSpreadsheetParts.Glyph(ArcIcons.Info, "size-3.5 shrink-0 text-accent"),
        };
        if (!string.IsNullOrEmpty(prompt.Title))
        {
            kids.Add(new Span(prompt.Title) { Class = "text-[11px] font-semibold text-foreground shrink-0" });
        }
        if (!string.IsNullOrEmpty(prompt.Message))
        {
            kids.Add(new UIText(prompt.Message) { Class = "text-[11px] text-secondary truncate min-w-0" });
        }

        var bar = new Div
        {
            Class = "flex min-h-7 items-center gap-1.5 border-t border-border-subtle bg-accent-subtle/40 px-3 py-1",
            Children = kids,
        };
        bar.Attributes["role"] = "note";
        bar.Attributes["data-slot"] = "arc-spreadsheet-validation-prompt";
        bar.Attributes["data-rule-id"] = prompt.RuleId;
        return bar;
    }

    private static UIButton MakeToolBtn(
        AwAUI.Svg.SvgDocument icon,
        string label,
        Action onClick,
        bool active = false,
        bool disabled = false)
    {
        string cls = active
            ? "arc-ss-btn inline-flex h-7 w-7 items-center justify-center rounded-control border border-accent/40 bg-accent-subtle text-accent cursor-pointer transition-colors"
            : disabled
                ? "arc-ss-btn inline-flex h-7 w-7 items-center justify-center rounded-control border border-transparent bg-transparent text-muted/45 cursor-not-allowed"
                : "arc-ss-btn inline-flex h-7 w-7 items-center justify-center rounded-control border border-transparent bg-transparent text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer transition-colors";
        var btn = new UIButton
        {
            Class = cls,
            Disabled = disabled,
            OnClick = _ =>
            {
                if (!disabled) onClick();
            },
            Children = [ArcSpreadsheetParts.Glyph(icon, "size-3.5 shrink-0 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["title"] = label;
        btn.Attributes["aria-label"] = label;
        if (active) btn.Attributes["aria-pressed"] = "true";
        return btn;
    }
}

// A keystroke changes the inline editor and its formula-bar mirror, not the grid.
// Read the draft state here so both inputs stay controlled without rebuilding rows.
internal sealed partial class SpreadsheetEditView : Component
{
    public required Func<Node> Content { get; set; }

    protected override Node Build() => Content();
}
