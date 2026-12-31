using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using DialogPrimitive = AwAUI.Controls.Primitives.Dialog;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Reusable master-detail record editor container with header fields, editable detail lines
/// (insert/delete/duplicate/lookup), live dependency-ordered recalculation &amp; totals summary,
/// status bar, action bar, Create/Edit/View modes, dirty tracking, unsaved-changes confirmation guard,
/// validation error summary with jump-to-first-error, async save lifecycle, custom templates,
/// and reflection-free binding to ordinary objects or <see cref="IDictionary{TKey, TValue}"/>.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Active save CancellationTokenSource is disposed in OnUnmount.")]
public sealed partial class RecordEditor : Component
{
    private ControllableState<RecordEditorMode> _mode => field ??= new();
    private State<int> _revision => field ??= new(0);
    private State<RecordSaveState> _saveState => field ??= new(RecordSaveState.Idle);
    private State<string?> _saveMessage => field ??= new((string?)null);
    private State<IReadOnlyList<RecordValidationError>> _errors => field ??= new(() => Array.Empty<RecordValidationError>());
    private State<bool> _unsavedPromptOpen => field ??= new(false);

    private Dictionary<string, Ref<Element>> _fieldRefs => field ??= new(StringComparer.Ordinal);
    private Dictionary<string, EffectiveFieldState> _headerStates => field ??= new(StringComparer.Ordinal);
    private List<Dictionary<string, EffectiveFieldState>> _detailRowStates => field ??= new();
    private FieldRulePlan? _headerRulePlan;
    private FieldRulePlan? _detailRulePlan;
    private IReadOnlyList<RecordFieldDefinition>? _compiledHeaderFields;
    private int _compiledHeaderRuleHash;
    private IReadOnlyList<RecordDetailColumnDefinition>? _compiledDetailColumns;
    private int _compiledDetailRuleHash;
    private IReadOnlyList<FieldRuleDiagnostic> _ruleDiagnostics = Array.Empty<FieldRuleDiagnostic>();
    private IReadOnlyList<FieldRuleDiagnostic> _lastNotifiedDiagnostics = Array.Empty<FieldRuleDiagnostic>();
    private bool _rulesInitializedForDoc;
    private string? _pendingFocusKey;
    private RecordDocument? _lastDocument;
    private RecordDocumentSnapshot? _baseline;
    private RecordEditorMode _lastMode = RecordEditorMode.Edit;
    private bool _lastDirty;
    private Action? _pendingGuardAction;
    private string _pendingGuardLabel = "continue";
    private CancellationTokenSource? _saveCts;
    private long _saveVersion;
    private bool _readyNotified;

    /// <summary>Bound master-detail document (dictionary- or typed-object-backed, zero reflection).</summary>
    public RecordDocument? Document { get; set; }

    /// <summary>Title displayed in the editor header bar.</summary>
    public string? Title { get; set; }

    /// <summary>Optional subtitle or document code shown beside the title.</summary>
    public string? Subtitle { get; set; }

    /// <summary>Header / master field definitions.</summary>
    public IReadOnlyList<RecordFieldDefinition> HeaderFields { get; set; } = Array.Empty<RecordFieldDefinition>();

    /// <summary>Number of grid columns for header fields (1..4, default 2).</summary>
    public int HeaderColumns { get; set; } = 2;

    /// <summary>Detail line column definitions.</summary>
    public IReadOnlyList<RecordDetailColumnDefinition> DetailColumns { get; set; } = Array.Empty<RecordDetailColumnDefinition>();

    /// <summary>Optional summary total definitions.</summary>
    public IReadOnlyList<RecordTotalDefinition> Totals { get; set; } = Array.Empty<RecordTotalDefinition>();

    /// <summary>Optional title for the detail lines section.</summary>
    public string DetailTitle { get; set; } = "Line Items";

    /// <summary>Controlled editor mode (Create, Edit, View).</summary>
    public RecordEditorMode? Mode { get; set; }

    /// <summary>Initial mode when uncontrolled (default Edit).</summary>
    public RecordEditorMode DefaultMode { get; set; } = RecordEditorMode.Edit;

    /// <summary>Callback invoked when editor mode changes.</summary>
    public Action<RecordEditorMode>? ModeChanged { get; set; }

    /// <summary>Shows an Edit / View toggle button in the action bar (default true).</summary>
    public bool AllowModeToggle { get; set; } = true;

    /// <summary>Enables Prev/Next record navigation buttons.</summary>
    public bool CanNavigatePrev { get; set; }

    /// <summary>Enables Next record navigation button.</summary>
    public bool CanNavigateNext { get; set; }

    /// <summary>Shows the Close button in the action bar (default true).</summary>
    public bool ShowCloseButton { get; set; } = true;

    /// <summary>Shows the Detail lines section (default true when columns or template are supplied).</summary>
    public bool ShowDetailSection { get; set; } = true;

    /// <summary>Factory invoked when inserting a new detail line.</summary>
    public Func<IRecordData>? LineFactory { get; set; }

    /// <summary>Cloner invoked when duplicating an existing detail line.</summary>
    public Func<IRecordData, IRecordData>? LineCloner { get; set; }

    /// <summary>Optional dependency-ordered calculation engine run against each line on edit.</summary>
    public CalculatedFieldsEngine? LineCalculations { get; set; }

    /// <summary>Optional dependency-ordered calculation engine run against the header on edit.</summary>
    public CalculatedFieldsEngine? HeaderCalculations { get; set; }

    /// <summary>Optional custom recalculation callback invoked after any header/line mutation.</summary>
    public Action<RecordDocument>? OnRecalculate { get; set; }

    /// <summary>Optional document-level validation callback returning additional errors.</summary>
    public Func<RecordDocument, IReadOnlyList<RecordValidationError>>? ValidateRecord { get; set; }

    /// <summary>Optional guard callback invoked before <see cref="OnSaveAsync"/>; returning false cancels saving.</summary>
    public Func<RecordDocument, CancellationToken, Task<bool>>? OnBeforeSave { get; set; }

    /// <summary>Async save callback invoked on Save.</summary>
    public Func<RecordDocument, CancellationToken, Task<RecordSaveResult>>? OnSaveAsync { get; set; }

    /// <summary>Lifecycle hook invoked after a save completes successfully.</summary>
    public Action<RecordDocument, RecordSaveResult>? OnAfterSave { get; set; }

    /// <summary>Lifecycle hook invoked when dirty state toggles.</summary>
    public Action<bool>? OnDirtyChanged { get; set; }

    /// <summary>Lifecycle hook invoked when a new line is inserted (index, line).</summary>
    public Action<int, IRecordData>? OnLineInserted { get; set; }

    /// <summary>Lifecycle hook invoked when a line is deleted (index, line).</summary>
    public Action<int, IRecordData>? OnLineDeleted { get; set; }

    /// <summary>Lifecycle hook invoked when a line is duplicated (newIndex, copy).</summary>
    public Action<int, IRecordData>? OnLineDuplicated { get; set; }

    /// <summary>Lifecycle hook invoked when a lookup item is chosen for a detail line.</summary>
    public Action<IRecordData, int, string, LookupItem>? OnLineLookupSelected { get; set; }

    /// <summary>Optional callback invoked after Prev navigation passes the unsaved-changes guard.</summary>
    public Action? OnNavigatePrev { get; set; }

    /// <summary>Optional callback invoked after Next navigation passes the unsaved-changes guard.</summary>
    public Action? OnNavigateNext { get; set; }

    /// <summary>Optional callback invoked after Cancel passes the unsaved-changes guard.</summary>
    public Action? OnCancel { get; set; }

    /// <summary>Optional callback invoked after Close passes the unsaved-changes guard.</summary>
    public Action? OnClose { get; set; }

    /// <summary>Optional custom header fields template.</summary>
    public Func<RecordDocument, RecordEditorMode, Node>? HeaderTemplate { get; set; }

    /// <summary>Optional custom header fields template receiving effective field states and rule diagnostics.</summary>
    public Func<RecordEditorHeaderContext, Node>? HeaderSectionTemplate { get; set; }

    /// <summary>Optional callback invoked whenever conditional rule diagnostics change.</summary>
    public Action<IReadOnlyList<FieldRuleDiagnostic>>? OnRuleDiagnosticsChanged { get; set; }

    /// <summary>Optional custom detail lines template.</summary>
    public Func<RecordEditorDetailContext, Node>? DetailTemplate { get; set; }

    /// <summary>Optional custom totals summary template.</summary>
    public Func<RecordEditorTotalsContext, Node>? TotalsTemplate { get; set; }

    /// <summary>Optional custom status bar template.</summary>
    public Func<RecordEditorStatusContext, Node>? StatusBarTemplate { get; set; }

    /// <summary>Optional custom action bar template.</summary>
    public Func<RecordEditorActionsContext, Node>? ActionBarTemplate { get; set; }

    /// <summary>Optional callback invoked once mounted and ready.</summary>
    public Action<RecordEditor>? OnReady { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>True when header or detail lines differ from the last clean snapshot.</summary>
    public bool IsDirty => Document is { } doc && _baseline is not null && doc.DiffersFrom(_baseline);

    /// <summary>Current async save state.</summary>
    public RecordSaveState SaveState => _saveState.Peek();

    /// <summary>Most recently computed validation errors.</summary>
    public IReadOnlyList<RecordValidationError> Errors => _errors.Peek();

    /// <summary>True while the unsaved-changes confirmation dialog is open.</summary>
    public bool IsUnsavedPromptOpen => _unsavedPromptOpen.Peek();

    /// <summary>Current effective states for header fields after evaluating conditional rules.</summary>
    public IReadOnlyDictionary<string, EffectiveFieldState> HeaderFieldStates
    {
        get
        {
            EnsureRulePlansAndEvaluate(Document, applyClearWhenHidden: false);
            return new Dictionary<string, EffectiveFieldState>(_headerStates, StringComparer.Ordinal);
        }
    }

    /// <summary>Structured diagnostics reported by header and detail conditional field rules.</summary>
    public IReadOnlyList<FieldRuleDiagnostic> RuleDiagnostics
    {
        get
        {
            EnsureRulePlansAndEvaluate(Document, applyClearWhenHidden: false);
            return _ruleDiagnostics;
        }
    }

    /// <summary>Returns the current effective state for header field <paramref name="key"/>.</summary>
    public EffectiveFieldState GetHeaderFieldState(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return EffectiveFieldState.Default;
        EnsureRulePlansAndEvaluate(Document, applyClearWhenHidden: false);
        return _headerStates.TryGetValue(key, out var state) ? state : EffectiveFieldState.Default;
    }

    /// <summary>Returns the current effective states for all detail columns on row <paramref name="lineIndex"/>.</summary>
    public IReadOnlyDictionary<string, EffectiveFieldState> GetDetailRowStates(int lineIndex)
    {
        EnsureRulePlansAndEvaluate(Document, applyClearWhenHidden: false);
        if ((uint)lineIndex >= (uint)_detailRowStates.Count)
        {
            return new Dictionary<string, EffectiveFieldState>(0, StringComparer.Ordinal);
        }
        return new Dictionary<string, EffectiveFieldState>(_detailRowStates[lineIndex], StringComparer.Ordinal);
    }

    /// <summary>Returns the current effective state for detail cell (<paramref name="lineIndex"/>, <paramref name="columnKey"/>).</summary>
    public EffectiveFieldState GetDetailFieldState(int lineIndex, string columnKey)
    {
        if (string.IsNullOrWhiteSpace(columnKey)) return EffectiveFieldState.Default;
        EnsureRulePlansAndEvaluate(Document, applyClearWhenHidden: false);
        if ((uint)lineIndex >= (uint)_detailRowStates.Count) return EffectiveFieldState.Default;
        return _detailRowStates[lineIndex].TryGetValue(columnKey, out var state) ? state : EffectiveFieldState.Default;
    }

    /// <summary>Marks the current document state as clean (resets dirty baseline).</summary>
    public void MarkClean()
    {
        if (Document is not { } doc) return;
        _baseline = doc.CaptureSnapshot();
        NotifyDirtyIfChanged(false);
        _revision.Update(r => r + 1);
    }

    /// <summary>Updates a header field value, runs calculations, updates dirty tracking, and refreshes the view.</summary>
    public void SetHeaderValue(string key, object? value)
    {
        if (Document is not { } doc || IsCurrentReadOnly()) return;
        EnsureRulePlansAndEvaluate(doc, applyClearWhenHidden: false);
        if (_headerStates.TryGetValue(key, out var targetState) && (!targetState.Enabled || targetState.ReadOnly))
        {
            return;
        }
        EnsureBaseline(doc);
        doc.Header.SetValue(key, value);
        var calcUpdated = HeaderCalculations?.Recalculate(doc.Header, key);
        OnRecalculate?.Invoke(doc);
        EvaluateAfterHeaderMutation(doc, key, calcUpdated);
        NotifyDirtyIfChanged(doc.DiffersFrom(_baseline!));
        if (_saveState.Peek() == RecordSaveState.Saved) _saveState.Value = RecordSaveState.Idle;
        _revision.Update(r => r + 1);
    }

    /// <summary>Updates a detail line column value, runs line &amp; header calculations, and refreshes the view.</summary>
    public void SetLineValue(int lineIndex, string columnKey, object? value)
    {
        if (Document is not { } doc || IsCurrentReadOnly()) return;
        if ((uint)lineIndex >= (uint)doc.Lines.Count) return;
        EnsureRulePlansAndEvaluate(doc, applyClearWhenHidden: false);
        if ((uint)lineIndex < (uint)_detailRowStates.Count
            && _detailRowStates[lineIndex].TryGetValue(columnKey, out var cellState)
            && (!cellState.Enabled || cellState.ReadOnly))
        {
            return;
        }
        EnsureBaseline(doc);
        var line = doc.Lines[lineIndex];
        line.SetValue(columnKey, value);
        var lineCalcUpdated = LineCalculations?.Recalculate(line, columnKey);
        var hdrCalcUpdated = HeaderCalculations?.Recalculate(doc.Header);
        OnRecalculate?.Invoke(doc);
        EvaluateAfterLineMutation(doc, lineIndex, columnKey, lineCalcUpdated, hdrCalcUpdated);
        NotifyDirtyIfChanged(doc.DiffersFrom(_baseline!));
        if (_saveState.Peek() == RecordSaveState.Saved) _saveState.Value = RecordSaveState.Idle;
        _revision.Update(r => r + 1);
    }

    /// <summary>Inserts a new detail line at <paramref name="index"/> (or appends when null).</summary>
    public IRecordData? InsertLine(int? index = null)
    {
        if (Document is not { } doc || IsCurrentReadOnly()) return null;
        EnsureBaseline(doc);
        var line = CreateDefaultLine();
        int targetIndex = index.HasValue ? Math.Clamp(index.Value, 0, doc.Lines.Count) : doc.Lines.Count;
        doc.Lines.Insert(targetIndex, line);
        LineCalculations?.Recalculate(line);
        HeaderCalculations?.Recalculate(doc.Header);
        OnRecalculate?.Invoke(doc);
        ReevaluateAllRules(doc, applyClearWhenHidden: true, pruneStaleErrors: true);
        OnLineInserted?.Invoke(targetIndex, line);
        NotifyDirtyIfChanged(doc.DiffersFrom(_baseline!));
        _revision.Update(r => r + 1);
        return line;
    }

    /// <summary>Deletes the detail line at <paramref name="index"/>.</summary>
    public bool DeleteLine(int index)
    {
        if (Document is not { } doc || IsCurrentReadOnly()) return false;
        if ((uint)index >= (uint)doc.Lines.Count) return false;
        EnsureBaseline(doc);
        var removed = doc.Lines[index];
        doc.Lines.RemoveAt(index);
        HeaderCalculations?.Recalculate(doc.Header);
        OnRecalculate?.Invoke(doc);
        PruneErrorsForRemovedLine(index);
        ReevaluateAllRules(doc, applyClearWhenHidden: true, pruneStaleErrors: true);
        OnLineDeleted?.Invoke(index, removed);
        NotifyDirtyIfChanged(doc.DiffersFrom(_baseline!));
        _revision.Update(r => r + 1);
        return true;
    }

    /// <summary>Duplicates the detail line at <paramref name="index"/> immediately below it.</summary>
    public IRecordData? DuplicateLine(int index)
    {
        if (Document is not { } doc || IsCurrentReadOnly()) return null;
        if ((uint)index >= (uint)doc.Lines.Count) return null;
        EnsureBaseline(doc);
        var copy = CloneLine(doc.Lines[index]);
        int newIdx = index + 1;
        doc.Lines.Insert(newIdx, copy);
        LineCalculations?.Recalculate(copy);
        HeaderCalculations?.Recalculate(doc.Header);
        OnRecalculate?.Invoke(doc);
        ReevaluateAllRules(doc, applyClearWhenHidden: true, pruneStaleErrors: true);
        OnLineDuplicated?.Invoke(newIdx, copy);
        NotifyDirtyIfChanged(doc.DiffersFrom(_baseline!));
        _revision.Update(r => r + 1);
        return copy;
    }

    /// <summary>Reverts header and detail lines back to the last clean snapshot.</summary>
    public void Revert()
    {
        if (Document is not { } doc || _baseline is null) return;
        doc.Header.RestoreSnapshot(_baseline.Header);
        doc.Lines.Clear();
        for (int i = 0; i < _baseline.Lines.Count; i++)
        {
            var line = CreateDefaultLine();
            line.RestoreSnapshot(_baseline.Lines[i]);
            doc.Lines.Add(line);
        }
        _errors.Value = Array.Empty<RecordValidationError>();
        _saveState.Value = RecordSaveState.Idle;
        _saveMessage.Value = null;
        NotifyDirtyIfChanged(false);
        OnRecalculate?.Invoke(doc);
        ReevaluateAllRules(doc, applyClearWhenHidden: false, pruneStaleErrors: false);
        _revision.Update(r => r + 1);
    }

    /// <summary>Runs declarative, field, column, and document validation and updates the error summary panel.</summary>
    public IReadOnlyList<RecordValidationError> Validate() => Validate(focusFirstError: false);

    /// <summary>Runs validation against currently visible fields/cells and optionally focuses the first offending control.</summary>
    public IReadOnlyList<RecordValidationError> Validate(bool focusFirstError)
    {
        if (Document is not { } doc)
        {
            _errors.Value = Array.Empty<RecordValidationError>();
            return Array.Empty<RecordValidationError>();
        }

        ReevaluateAllRules(doc, applyClearWhenHidden: false, pruneStaleErrors: false);

        var list = new List<RecordValidationError>();
        for (int i = 0; i < HeaderFields.Count; i++)
        {
            var f = HeaderFields[i];
            var state = _headerStates.TryGetValue(f.Key, out var st) ? st : BaseHeaderState(f);
            if (!state.Visible) continue;

            object? val = doc.Header.GetValue(f.Key);
            string? err = ValidateValue(f.Label, f.Type, state.Required, f.Min, f.Max, val)
                ?? f.Validator?.Invoke(val, doc);
            if (!string.IsNullOrEmpty(err))
            {
                list.Add(new RecordValidationError(f.Key, err, f.Label));
            }
        }

        for (int r = 0; r < doc.Lines.Count; r++)
        {
            var line = doc.Lines[r];
            var rowStates = r < _detailRowStates.Count ? _detailRowStates[r] : null;
            for (int c = 0; c < DetailColumns.Count; c++)
            {
                var col = DetailColumns[c];
                var state = rowStates is not null && rowStates.TryGetValue(col.Key, out var st) ? st : BaseDetailState(col);
                if (!state.Visible) continue;

                object? val = line.GetValue(col.Key);
                string? err = ValidateValue(col.Header, col.Type, state.Required, col.Min, col.Max, val)
                    ?? col.Validator?.Invoke(val, line, r, doc);
                if (!string.IsNullOrEmpty(err))
                {
                    list.Add(new RecordValidationError(
                        col.Key,
                        err,
                        $"Row {(r + 1).ToString(CultureInfo.InvariantCulture)} · {col.Header}",
                        LineIndex: r,
                        ColumnKey: col.Key));
                }
            }
        }

        if (ValidateRecord is not null)
        {
            var extra = ValidateRecord(doc);
            if (extra is { Count: > 0 })
            {
                for (int i = 0; i < extra.Count; i++) list.Add(extra[i]);
            }
        }

        _errors.Value = list;
        if (focusFirstError && list.Count > 0)
        {
            FocusError(list[0]);
        }
        return list;
    }

    /// <summary>Focuses the input corresponding to <paramref name="error"/> (or the first error when null).</summary>
    public bool FocusError(RecordValidationError? error = null)
    {
        var list = _errors.Peek();
        var target = error ?? (list.Count > 0 ? list[0] : null);
        if (target is null) return false;
        if (_fieldRefs.TryGetValue(target.FocusKey, out var r) && r.Current is { IsAttached: true } el)
        {
            var focusTarget = FindFocusableElement(el) ?? el;
            focusTarget.Focus();
            _pendingFocusKey = null;
            return true;
        }
        if (IsMounted)
        {
            _pendingFocusKey = target.FocusKey;
        }
        return false;
    }

    /// <summary>Validates, invokes lifecycle hooks, runs <see cref="OnSaveAsync"/>, and updates save feedback state.</summary>
    public async Task<bool> SaveAsync()
    {
        if (Document is not { } doc || IsCurrentReadOnly()) return false;
        EnsureBaseline(doc);
        if (LineCalculations is not null) LineCalculations.RecalculateAll(doc.Lines);
        HeaderCalculations?.Recalculate(doc.Header);
        OnRecalculate?.Invoke(doc);

        var validationErrors = Validate(focusFirstError: true);
        if (validationErrors.Count > 0)
        {
            _saveState.Value = RecordSaveState.Error;
            _saveMessage.Value = $"{validationErrors.Count.ToString(CultureInfo.InvariantCulture)} validation error(s) found.";
            return false;
        }

        CancelPendingSave();
        long version = ++_saveVersion;
        var cts = new CancellationTokenSource();
        _saveCts = cts;

        try
        {
            if (OnBeforeSave is { } before && !await before(doc, cts.Token).ConfigureAwait(true))
            {
                return false;
            }
            if (!IsCurrentSave(version)) return false;

            _saveState.Value = RecordSaveState.Saving;
            _saveMessage.Value = "Saving...";

            RecordSaveResult result;
            if (OnSaveAsync is { } saver)
            {
                result = await saver(doc, cts.Token).ConfigureAwait(true);
            }
            else
            {
                result = new RecordSaveResult(true, SavedTimestamp: DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture));
            }

            if (!IsCurrentSave(version)) return false;

            if (!result.Success)
            {
                _saveState.Value = RecordSaveState.Error;
                _saveMessage.Value = string.IsNullOrEmpty(result.ErrorMessage) ? "Failed to save record." : result.ErrorMessage;
                return false;
            }

            _baseline = doc.CaptureSnapshot();
            _saveState.Value = RecordSaveState.Saved;
            _saveMessage.Value = string.IsNullOrEmpty(result.SavedTimestamp) ? "Saved" : "Saved at " + result.SavedTimestamp;
            NotifyDirtyIfChanged(false);
            OnAfterSave?.Invoke(doc, result);
            _revision.Update(r => r + 1);
            return true;
        }
        catch (OperationCanceledException)
        {
            if (IsCurrentSave(version))
            {
                _saveState.Value = RecordSaveState.Idle;
                _saveMessage.Value = null;
            }
            return false;
        }
        catch (Exception ex)
        {
            if (IsCurrentSave(version))
            {
                _saveState.Value = RecordSaveState.Error;
                _saveMessage.Value = ex.Message;
            }
            return false;
        }
        finally
        {
            if (_saveVersion == version && ReferenceEquals(_saveCts, cts))
            {
                _saveCts = null;
            }
            cts.Dispose();
        }
    }

    /// <summary>Requests switching to the previous record, prompting if dirty.</summary>
    public void RequestNavigatePrev()
        => RunGuarded("move to the previous record", () => OnNavigatePrev?.Invoke());

    /// <summary>Requests switching to the next record, prompting if dirty.</summary>
    public void RequestNavigateNext()
        => RunGuarded("move to the next record", () => OnNavigateNext?.Invoke());

    /// <summary>Requests closing the editor, prompting if dirty.</summary>
    public void RequestClose()
        => RunGuarded("close", () => OnClose?.Invoke());

    /// <summary>Requests cancelling edits, prompting if dirty.</summary>
    public void RequestCancel()
        => RunGuarded("cancel", () =>
        {
            Revert();
            OnCancel?.Invoke();
        });

    /// <summary>Requests switching to another record via <paramref name="switchAction"/>, prompting if dirty.</summary>
    public void RequestSwitchRecord(Action switchAction)
    {
        ArgumentNullException.ThrowIfNull(switchAction);
        RunGuarded("switch records", switchAction);
    }

    /// <summary>Confirms discarding unsaved changes and executes the pending guarded action.</summary>
    public void ConfirmDiscardAndContinue()
    {
        var action = _pendingGuardAction;
        _pendingGuardAction = null;
        _unsavedPromptOpen.Value = false;
        Revert();
        action?.Invoke();
    }

    /// <summary>Saves changes and, if valid and saved, executes the pending guarded action.</summary>
    public async Task<bool> ConfirmSaveAndContinueAsync()
    {
        var action = _pendingGuardAction;
        bool saved = await SaveAsync().ConfigureAwait(true);
        if (!saved) return false;
        _pendingGuardAction = null;
        _unsavedPromptOpen.Value = false;
        action?.Invoke();
        return true;
    }

    /// <summary>Dismisses the unsaved-changes confirmation dialog and keeps editing.</summary>
    public void DismissUnsavedPrompt()
    {
        _pendingGuardAction = null;
        _unsavedPromptOpen.Value = false;
    }

    protected override void OnUnmount()
    {
        CancelPendingSave();
    }

    protected override Node Build()
    {
        _ = _revision.Value; // subscribe to local document mutation ticks
        var themeTokens = ArcThemeManager.Tokens;
        var doc = Document;
        if (!ReferenceEquals(doc, _lastDocument))
        {
            _lastDocument = doc;
            _baseline = doc?.CaptureSnapshot();
            _lastDirty = false;
            _rulesInitializedForDoc = false;
            _headerStates.Clear();
            _detailRowStates.Clear();
            _fieldRefs.Clear();
        }

        EnsureRulePlansAndEvaluate(doc, applyClearWhenHidden: false);

        var mode = _mode.Sync(Mode.HasValue, Mode ?? DefaultMode, DefaultMode, ModeChanged);
        _lastMode = mode;
        bool isReadOnly = mode == RecordEditorMode.View;
        bool isDirty = doc is not null && _baseline is not null && doc.DiffersFrom(_baseline);
        var saveState = _saveState.Value;
        string? saveMessage = _saveMessage.Value;
        var errors = _errors.Value;
        bool promptOpen = _unsavedPromptOpen.Value;

        UseEffect(() =>
        {
            if (!_readyNotified)
            {
                _readyNotified = true;
                OnReady?.Invoke(this);
            }
            if (_pendingFocusKey is { } focusKey
                && _fieldRefs.TryGetValue(focusKey, out var r)
                && r.Current is { IsAttached: true } el)
            {
                _pendingFocusKey = null;
                (FindFocusableElement(el) ?? el).Focus();
            }
            return null;
        });

        if (doc is null)
        {
            return ArcParts.Style(
                new Div { Children = [new UIText("No record loaded.") { Class = "py-8 text-center text-sm text-muted" }] },
                "arc-record-editor",
                "flex w-full flex-col rounded-surface border border-border bg-surface p-6 text-foreground",
                Class,
                Rest);
        }

        var errorByKey = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 0; i < errors.Count; i++)
        {
            errorByKey.TryAdd(errors[i].FocusKey, errors[i].Message);
        }

        var rootChildren = new NodeList();

        // 1. Action bar (header title + navigation + mode toggle + save/revert/close)
        rootChildren.Add(BuildActionBar(mode, isDirty, saveState));

        // 2. Error summary panel
        if (errors.Count > 0)
        {
            rootChildren.Add(BuildErrorSummary(errors));
        }

        // 3. Header / master fields
        if (HeaderSectionTemplate is not null)
        {
            var hdrCtx = new RecordEditorHeaderContext(
                doc,
                mode,
                isReadOnly,
                new Dictionary<string, EffectiveFieldState>(_headerStates, StringComparer.Ordinal),
                _ruleDiagnostics,
                SetHeaderValue);
            var customHeader = new Div { Key = "arc-record-editor-header", Class = "px-5 py-4", Children = [HeaderSectionTemplate(hdrCtx)] };
            customHeader.Attributes["data-slot"] = "arc-record-editor-header";
            rootChildren.Add(customHeader);
        }
        else if (HeaderTemplate is not null)
        {
            var customHeader = new Div { Key = "arc-record-editor-header", Class = "px-5 py-4", Children = [HeaderTemplate(doc, mode)] };
            customHeader.Attributes["data-slot"] = "arc-record-editor-header";
            rootChildren.Add(customHeader);
        }
        else if (HeaderFields.Count > 0)
        {
            rootChildren.Add(BuildHeaderFields(doc, mode, isReadOnly, errorByKey, themeTokens));
        }

        // 4. Detail lines section
        if (ShowDetailSection && (DetailTemplate is not null || DetailColumns.Count > 0))
        {
            if (DetailTemplate is not null)
            {
                var detailSnapshots = new IReadOnlyDictionary<string, EffectiveFieldState>[_detailRowStates.Count];
                for (int i = 0; i < _detailRowStates.Count; i++)
                {
                    detailSnapshots[i] = new Dictionary<string, EffectiveFieldState>(_detailRowStates[i], StringComparer.Ordinal);
                }
                var ctx = new RecordEditorDetailContext(
                    doc,
                    mode,
                    isReadOnly,
                    idx => InsertLine(idx),
                    idx => DeleteLine(idx),
                    idx => DuplicateLine(idx))
                {
                    HeaderFieldStates = new Dictionary<string, EffectiveFieldState>(_headerStates, StringComparer.Ordinal),
                    DetailFieldStates = detailSnapshots,
                    RuleDiagnostics = _ruleDiagnostics,
                };
                var customDetail = new Div { Key = "arc-record-editor-details", Class = "border-t border-border-subtle px-5 py-4", Children = [DetailTemplate(ctx)] };
                customDetail.Attributes["data-slot"] = "arc-record-editor-details";
                rootChildren.Add(customDetail);
            }
            else
            {
                rootChildren.Add(BuildDetailSection(doc, mode, isReadOnly, errorByKey, themeTokens));
            }
        }

        // 5. Totals summary
        if (TotalsTemplate is not null || Totals.Count > 0)
        {
            var computed = new (RecordTotalDefinition Definition, decimal Value)[Totals.Count];
            for (int i = 0; i < Totals.Count; i++)
            {
                computed[i] = (Totals[i], Totals[i].Compute(doc));
            }
            if (TotalsTemplate is not null)
            {
                var customTotals = new Div { Key = "arc-record-editor-totals", Class = "border-t border-border-subtle px-5 py-3.5", Children = [TotalsTemplate(new RecordEditorTotalsContext(doc, computed))] };
                customTotals.Attributes["data-slot"] = "arc-record-editor-totals";
                rootChildren.Add(customTotals);
            }
            else
            {
                rootChildren.Add(BuildTotalsSection(computed));
            }
        }

        // 6. Status bar
        if (StatusBarTemplate is not null)
        {
            var statusCtx = new RecordEditorStatusContext(mode, isDirty, saveState, saveMessage, doc.Lines.Count, errors.Count);
            var customStatus = new Div { Key = "arc-record-editor-status", Class = "border-t border-border-subtle bg-surface-muted/40 px-5 py-2", Children = [StatusBarTemplate(statusCtx)] };
            customStatus.Attributes["data-slot"] = "arc-record-editor-status";
            rootChildren.Add(customStatus);
        }
        else
        {
            rootChildren.Add(BuildStatusBar(mode, isDirty, saveState, saveMessage, doc.Lines.Count));
        }

        // 7. Unsaved-changes confirmation dialog
        if (promptOpen)
        {
            rootChildren.Add(BuildUnsavedDialog(saveState));
        }

        var root = ArcParts.Style(
            new Div
            {
                Role = Role.Region,
                OnKeyDown = e =>
                {
                    if (!isReadOnly &&
                        string.Equals(e.Key, "s", StringComparison.OrdinalIgnoreCase) &&
                        ArcPlatformShortcuts.HasPrimaryModifier(e))
                    {
                        e.PreventDefault();
                        _ = SaveAsync();
                    }
                },
                Children = rootChildren,
            },
            "arc-record-editor",
            "flex w-full flex-col overflow-hidden rounded-surface border border-border bg-surface text-foreground shadow-resting",
            Class,
            Rest);
        root.Attributes["aria-label"] = Title ?? "Record editor";
        root.Attributes["data-mode"] = mode.ToString().ToLowerInvariant();
        root.Attributes["data-dirty"] = isDirty ? "true" : "false";
        root.Attributes["data-save-state"] = saveState.ToString().ToLowerInvariant();
        return root;
    }

    private Node BuildActionBar(RecordEditorMode mode, bool isDirty, RecordSaveState saveState)
    {
        if (ActionBarTemplate is not null)
        {
            var ctx = new RecordEditorActionsContext(
                mode,
                isDirty,
                saveState,
                CanNavigatePrev,
                CanNavigateNext,
                Save: () => _ = SaveAsync(),
                Revert: Revert,
                Cancel: RequestCancel,
                Close: RequestClose,
                Prev: RequestNavigatePrev,
                Next: RequestNavigateNext,
                SetMode: next => _mode.Set(next));
            var custom = new Div { Key = "arc-record-editor-actions", Class = "border-b border-border-subtle px-5 py-3", Children = [ActionBarTemplate(ctx)] };
            custom.Attributes["data-slot"] = "arc-record-editor-actions";
            return custom;
        }

        bool isReadOnly = mode == RecordEditorMode.View;
        bool saving = saveState == RecordSaveState.Saving;

        var titleArea = new Div { Class = "flex min-w-0 flex-wrap items-baseline gap-2" };
        if (!string.IsNullOrEmpty(Title))
        {
            titleArea.Children.Add(new UIText(Title) { Class = "truncate text-base font-semibold text-foreground" });
        }
        if (!string.IsNullOrEmpty(Subtitle))
        {
            titleArea.Children.Add(new Span(Subtitle) { Class = "text-xs font-medium tabular-nums text-muted" });
        }
        if (isDirty)
        {
            var dot = new Span("Unsaved")
            {
                Class = "inline-flex items-center rounded-pill bg-warning-subtle px-2 py-0.5 text-[11px] font-medium text-warning",
            };
            dot.Attributes["data-slot"] = "arc-record-editor-dirty-badge";
            titleArea.Children.Add(dot);
        }

        var actions = new Div { Class = "flex flex-wrap items-center gap-1.5" };
        if (OnNavigatePrev is not null || CanNavigatePrev)
        {
            var prevBtn = ArcParts.IconButton(ArcIcons.ChevronLeft, "Previous record", _ => RequestNavigatePrev(), "size-8 rounded-control border border-border bg-surface", disabled: !CanNavigatePrev || saving);
            prevBtn.Attributes["data-slot"] = "arc-record-editor-prev";
            actions.Children.Add(prevBtn);
        }
        if (OnNavigateNext is not null || CanNavigateNext)
        {
            var nextBtn = ArcParts.IconButton(ArcIcons.ChevronRight, "Next record", _ => RequestNavigateNext(), "size-8 rounded-control border border-border bg-surface", disabled: !CanNavigateNext || saving);
            nextBtn.Attributes["data-slot"] = "arc-record-editor-next";
            actions.Children.Add(nextBtn);
        }
        if (AllowModeToggle)
        {
            var modeBtn = SmallButton(
                isReadOnly ? "Edit" : "View",
                primary: false,
                disabled: saving,
                slot: "arc-record-editor-mode-toggle",
                onClick: _ => _mode.Set(isReadOnly ? RecordEditorMode.Edit : RecordEditorMode.View));
            actions.Children.Add(modeBtn);
        }
        if (!isReadOnly)
        {
            var revertBtn = SmallButton("Revert", primary: false, disabled: !isDirty || saving, slot: "arc-record-editor-revert", onClick: _ => Revert());
            actions.Children.Add(revertBtn);

            var saveBtn = SmallButton(saving ? "Saving..." : "Save", primary: true, disabled: saving, slot: "arc-record-editor-save", onClick: e => { _ = SaveAsync(); });
            if (saving) saveBtn.Attributes["aria-busy"] = "true";
            actions.Children.Add(saveBtn);
        }
        if (ShowCloseButton)
        {
            var closeBtn = ArcParts.IconButton(ArcIcons.X, "Close editor", _ => RequestClose(), "size-8 rounded-pill", disabled: saving);
            closeBtn.Attributes["data-slot"] = "arc-record-editor-close";
            actions.Children.Add(closeBtn);
        }

        var bar = new Div
        {
            Key = "arc-record-editor-actions",
            Class = "flex flex-wrap items-center justify-between gap-3 border-b border-border-subtle px-5 py-3",
            Children = [titleArea, actions],
        };
        bar.Attributes["data-slot"] = "arc-record-editor-actions";
        return bar;
    }

    private Node BuildErrorSummary(IReadOnlyList<RecordValidationError> errors)
    {
        var jumpBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center rounded-control border border-danger/40 bg-surface px-2.5 text-xs font-medium text-danger hover:bg-danger-subtle cursor-pointer",
            OnClick = _ => FocusError(errors[0]),
            Children = [new UIText("Jump to first error")],
        };
        jumpBtn.Attributes["type"] = "button";
        jumpBtn.Attributes["data-slot"] = "arc-record-editor-jump-error";

        var items = new NodeList(errors.Count);
        for (int i = 0; i < errors.Count; i++)
        {
            var err = errors[i];
            var link = new UIButton
            {
                Class = "text-left text-xs text-danger underline-offset-2 hover:underline cursor-pointer",
                OnClick = _ => FocusError(err),
                Children = [new UIText(string.IsNullOrEmpty(err.Label) ? err.Message : $"{err.Label}: {err.Message}")],
            };
            link.Attributes["type"] = "button";
            link.Attributes["data-slot"] = "arc-record-editor-error-item";
            items.Add(link);
        }

        var panel = new Div
        {
            Key = "arc-record-editor-error-summary",
            Role = Role.Alert,
            Class = "mx-5 mt-4 flex flex-col gap-2 rounded-control border border-danger/40 bg-danger-subtle px-4 py-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2 text-xs font-semibold text-danger",
                            Children =
                            [
                                ArcParts.Glyph(ArcIcons.CircleAlert, "size-4 shrink-0 pointer-events-none"),
                                new UIText($"{errors.Count.ToString(CultureInfo.InvariantCulture)} validation error(s)"),
                            ],
                        },
                        jumpBtn,
                    ],
                },
                new Div { Class = "flex flex-col gap-1 pl-6", Children = items },
            ],
        };
        panel.Attributes["data-slot"] = "arc-record-editor-error-summary";
        return panel;
    }

    private Node BuildHeaderFields(
        RecordDocument doc,
        RecordEditorMode mode,
        bool isReadOnly,
        Dictionary<string, string> errorByKey,
        object? themeTokens)
    {
        int cols = Math.Clamp(HeaderColumns, 1, 4);
        var grid = new Div
        {
            Key = "arc-record-editor-header",
            Class = "grid gap-4 px-5 py-4",
            Style = "grid-template-columns: repeat(" + cols.ToString(CultureInfo.InvariantCulture) + ", minmax(0, 1fr));",
        };
        grid.Attributes["data-slot"] = "arc-record-editor-header";

        for (int i = 0; i < HeaderFields.Count; i++)
        {
            var f = HeaderFields[i];
            var fieldState = _headerStates.TryGetValue(f.Key, out var st) ? st : BaseHeaderState(f);
            string focusKey = "header:" + f.Key;

            if (!fieldState.Visible)
            {
                _fieldRefs.Remove(focusKey);
                continue;
            }

            errorByKey.TryGetValue(focusKey, out var err);
            object? value = doc.Header.GetValue(f.Key);
            var elRef = GetOrCreateFieldRef(focusKey);

            grid.Children.Add(new RecordHeaderFieldHost
            {
                Key = focusKey,
                Owner = this,
                Field = f,
                FocusKey = focusKey,
                FocusRef = elRef,
                Value = value,
                Document = doc,
                Mode = mode,
                EditorReadOnly = isReadOnly,
                FieldState = fieldState,
                Error = err,
                Cols = cols,
                ThemeTokens = themeTokens,
                RuleDiagnostics = _ruleDiagnostics,
            });
        }

        return grid;
    }

    private Node BuildDetailSection(
        RecordDocument doc,
        RecordEditorMode mode,
        bool isReadOnly,
        Dictionary<string, string> errorByKey,
        object? themeTokens)
    {
        var headerRow = new NodeList
        {
            new UIText(DetailTitle) { Class = "text-sm font-semibold text-foreground" },
        };
        if (!isReadOnly)
        {
            var addBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center justify-center gap-1 rounded-control border border-border bg-surface px-3 text-xs font-medium text-foreground transition-colors hover:bg-surface-muted outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                OnClick = _ => InsertLine(null),
                Children = [ArcParts.Glyph(ArcIcons.Plus, "size-3.5 pointer-events-none"), new UIText("Add line")],
            };
            addBtn.Attributes["type"] = "button";
            addBtn.Attributes["data-slot"] = "arc-record-editor-add-line";
            headerRow.Add(addBtn);
        }

        var tableChildren = new NodeList();
        var rowNumHdr = new Div { Class = "w-10 shrink-0 text-center text-xs font-semibold text-muted", Children = [new UIText("#")] };
        rowNumHdr.Attributes["role"] = "columnheader";
        var colHeaders = new NodeList { rowNumHdr };
        for (int c = 0; c < DetailColumns.Count; c++)
        {
            var col = DetailColumns[c];
            var colHdr = new Div
            {
                Class = ArcParts.Cn(
                    "truncate text-xs font-semibold text-muted",
                    col.Width is null ? "min-w-0 flex-1" : "shrink-0",
                    col.AlignEnd ? "text-right" : "text-left"),
                Style = col.Width is not null ? "width: " + col.Width + ";" : null,
                Children = [new UIText(col.Header)],
            };
            colHdr.Attributes["role"] = "columnheader";
            colHeaders.Add(colHdr);
        }
        if (!isReadOnly)
        {
            var actionsHdr = new Div { Class = "w-24 shrink-0 text-right text-xs font-semibold text-muted", Children = [new UIText("Actions")] };
            actionsHdr.Attributes["role"] = "columnheader";
            colHeaders.Add(actionsHdr);
        }
        tableChildren.Add(new Div { Role = Role.Row, Class = "flex items-center gap-2 border-b border-border-subtle bg-surface-muted/60 px-3 py-2", Children = colHeaders });

        if (doc.Lines.Count == 0)
        {
            var empty = new Div
            {
                Class = "py-6 text-center text-xs text-muted",
                Children = [new UIText("No detail lines yet.")],
            };
            empty.Attributes["data-slot"] = "arc-record-editor-lines-empty";
            tableChildren.Add(empty);
        }
        else
        {
            for (int r = 0; r < doc.Lines.Count; r++)
            {
                int rowIdx = r;
                var line = doc.Lines[r];
                var rowStates = r < _detailRowStates.Count ? _detailRowStates[r] : null;
                var rowNumCell = new Div { Class = "w-10 shrink-0 text-center text-xs tabular-nums text-muted", Children = [new UIText((r + 1).ToString(CultureInfo.InvariantCulture))] };
                rowNumCell.Attributes["role"] = "gridcell";
                var cells = new NodeList { rowNumCell };

                for (int c = 0; c < DetailColumns.Count; c++)
                {
                    var col = DetailColumns[c];
                    string focusKey = $"line:{r.ToString(CultureInfo.InvariantCulture)}:{col.Key}";
                    var cellState = rowStates is not null && rowStates.TryGetValue(col.Key, out var st) ? st : BaseDetailState(col);

                    if (!cellState.Visible)
                    {
                        _fieldRefs.Remove(focusKey);
                        var hiddenCell = new Div
                        {
                            Key = focusKey,
                            Class = ArcParts.Cn(
                                "flex min-w-0 flex-col gap-0.5",
                                col.Width is null ? "flex-1" : "shrink-0"),
                            Style = col.Width is not null ? "width: " + col.Width + ";" : null,
                        };
                        hiddenCell.Attributes["role"] = "gridcell";
                        hiddenCell.Attributes["data-slot"] = "arc-record-editor-detail-cell";
                        hiddenCell.Attributes["data-field-key"] = col.Key;
                        hiddenCell.Attributes["data-line-index"] = r.ToString(CultureInfo.InvariantCulture);
                        hiddenCell.Attributes["data-field-hidden"] = "true";
                        hiddenCell.Attributes["aria-hidden"] = "true";
                        cells.Add(hiddenCell);
                        continue;
                    }

                    errorByKey.TryGetValue(focusKey, out var err);
                    object? val = line.GetValue(col.Key);
                    var elRef = GetOrCreateFieldRef(focusKey);

                    cells.Add(new RecordDetailCellHost
                    {
                        Key = focusKey,
                        Owner = this,
                        Column = col,
                        Line = line,
                        LineIndex = rowIdx,
                        FocusKey = focusKey,
                        FocusRef = elRef,
                        Value = val,
                        Document = doc,
                        Mode = mode,
                        EditorReadOnly = isReadOnly,
                        FieldState = cellState,
                        Error = err,
                        ThemeTokens = themeTokens,
                        RuleDiagnostics = _ruleDiagnostics,
                    });
                }

                if (!isReadOnly)
                {
                    var insertBtn = ArcParts.IconButton(ArcIcons.Plus, "Insert line below", _ => InsertLine(rowIdx + 1), "size-7 rounded-control");
                    insertBtn.Attributes["data-slot"] = "arc-record-editor-line-insert";

                    var dupBtn = ArcParts.IconButton(ArcIcons.Copy, "Duplicate line", _ => DuplicateLine(rowIdx), "size-7 rounded-control");
                    dupBtn.Attributes["data-slot"] = "arc-record-editor-line-duplicate";

                    var delBtn = ArcParts.IconButton(ArcIcons.Trash2, "Delete line", _ => DeleteLine(rowIdx), "size-7 rounded-control text-danger hover:text-danger");
                    delBtn.Attributes["data-slot"] = "arc-record-editor-line-delete";

                    var actionCell = new Div { Class = "flex w-24 shrink-0 items-center justify-end gap-0.5", Children = [insertBtn, dupBtn, delBtn] };
                    actionCell.Attributes["role"] = "gridcell";
                    cells.Add(actionCell);
                }

                var row = new Div
                {
                    Key = "line-row-" + r.ToString(CultureInfo.InvariantCulture),
                    Role = Role.Row,
                    Class = "flex items-center gap-2 border-b border-border-subtle px-3 py-2 last:border-b-0",
                    Children = cells,
                };
                row.Attributes["data-slot"] = "arc-record-editor-line";
                row.Attributes["data-line-index"] = r.ToString(CultureInfo.InvariantCulture);
                tableChildren.Add(row);
            }
        }

        var grid = new Div
        {
            Role = Role.Grid,
            Class = "overflow-x-auto rounded-control border border-border-subtle bg-surface",
            Children = tableChildren,
        };
        grid.Attributes["data-slot"] = "arc-record-editor-lines-grid";

        var section = new Div
        {
            Key = "arc-record-editor-details",
            Class = "flex flex-col gap-3 border-t border-border-subtle px-5 py-4",
            Children =
            [
                new Div { Class = "flex items-center justify-between gap-2", Children = headerRow },
                grid,
            ],
        };
        section.Attributes["data-slot"] = "arc-record-editor-details";
        return section;
    }

    internal static Node BuildEditorControl(
        string focusKey,
        Ref<Element> elRef,
        RecordFieldType type,
        object? value,
        bool isReadOnly,
        bool isDisabled,
        bool isRequired,
        string? error,
        string? placeholder,
        IReadOnlyList<SelectOption>? options,
        IReadOnlyList<LookupItem>? lookupItems,
        IReadOnlyList<LookupColumn>? lookupColumns,
        LookupAsyncLoader? lookupLoader,
        string currency,
        int? displayDigits,
        int? storageDigits,
        int? precision,
        double? min,
        double? max,
        double step,
        bool allowNegative,
        string? unit,
        Action<object?> onValueChanged,
        Action<LookupItem?> onLookupPicked)
    {
        bool cannotEdit = isDisabled || isReadOnly;

        switch (type)
        {
            case RecordFieldType.Multiline:
            {
                var ta = new TextArea
                {
                    Ref = elRef,
                    Value = RecordValueConvert.ToDisplayString(value),
                    Placeholder = placeholder,
                    ReadOnly = isReadOnly,
                    Disabled = isDisabled,
                    Class = ArcParts.Cn(
                        "min-h-[68px] w-full rounded-control border bg-surface px-3 py-2 text-sm text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:cursor-not-allowed disabled:bg-surface-muted disabled:opacity-60",
                        !string.IsNullOrEmpty(error) ? "border-danger" : "border-border"),
                    OnInput = e => onValueChanged(e.Value),
                };
                ta.Attributes["data-focus-key"] = focusKey;
                if (isRequired) ta.Attributes["aria-required"] = "true";
                if (!string.IsNullOrEmpty(error)) ta.Attributes["aria-invalid"] = "true";
                if (isReadOnly) ta.Attributes["aria-readonly"] = "true";
                return ta;
            }
            case RecordFieldType.Number:
                return WrapFocusableControl(focusKey, elRef, new NumberField
                {
                    Value = RecordValueConvert.ToDouble(value) ?? 0,
                    Min = min,
                    Max = max,
                    Step = step,
                    Precision = precision,
                    Unit = unit,
                    AllowNegative = allowNegative,
                    Size = ControlSize.Small,
                    ShowSteppers = false,
                    Disabled = cannotEdit,
                    ValueChanged = next => onValueChanged(next),
                });
            case RecordFieldType.Money:
                return WrapFocusableControl(focusKey, elRef, new MoneyInput
                {
                    Value = RecordValueConvert.ToDecimal(value),
                    DefaultCurrency = currency,
                    Currencies = [currency],
                    DisplayDigits = displayDigits,
                    StorageDigits = storageDigits,
                    AllowNegative = allowNegative,
                    QuickAddAmounts = Array.Empty<decimal>(),
                    Size = ControlSize.Small,
                    ReadOnly = isReadOnly,
                    Disabled = isDisabled,
                    ValueChanged = next => onValueChanged(next),
                });
            case RecordFieldType.Date:
                return WrapFocusableControl(focusKey, elRef, new DatePicker
                {
                    SelectedDate = RecordValueConvert.ToDateOnly(value),
                    Size = ControlSize.Small,
                    Disabled = cannotEdit,
                    SelectedDateChanged = next => onValueChanged(next),
                });
            case RecordFieldType.Select:
                return WrapFocusableControl(focusKey, elRef, new Select
                {
                    Options = options ?? Array.Empty<SelectOption>(),
                    Value = RecordValueConvert.ToDisplayString(value),
                    Size = ControlSize.Small,
                    Disabled = cannotEdit,
                    ValueChanged = next => onValueChanged(next),
                });
            case RecordFieldType.Boolean:
            {
                bool checkedVal = RecordValueConvert.ToBoolean(value);
                var toggle = new Checkbox
                {
                    Ref = elRef,
                    Checked = checkedVal,
                    Disabled = cannotEdit,
                    CheckedChanged = next => onValueChanged(next),
                };
                return toggle;
            }
            case RecordFieldType.Lookup:
                return WrapFocusableControl(focusKey, elRef, new Lookup
                {
                    Items = lookupItems ?? Array.Empty<LookupItem>(),
                    Columns = lookupColumns,
                    LoadAsync = lookupLoader,
                    Value = RecordValueConvert.ToDisplayString(value),
                    Mode = LookupMode.Modal,
                    Size = ControlSize.Small,
                    Disabled = cannotEdit,
                    ItemSelected = onLookupPicked,
                    ValueChanged = key =>
                    {
                        if (string.IsNullOrEmpty(key)) onLookupPicked(null);
                    },
                });
            default:
            {
                var input = new UIInput
                {
                    Ref = elRef,
                    Value = RecordValueConvert.ToDisplayString(value),
                    Placeholder = placeholder,
                    ReadOnly = isReadOnly,
                    Disabled = isDisabled,
                    Class = ArcParts.Cn(
                        "h-[var(--arc-control-sm)] w-full min-w-0 rounded-control border bg-surface px-2.5 text-sm text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:cursor-not-allowed disabled:bg-surface-muted disabled:opacity-60",
                        !string.IsNullOrEmpty(error) ? "border-danger" : "border-border"),
                    OnInput = e => onValueChanged(e.Value),
                };
                input.Attributes["data-focus-key"] = focusKey;
                if (isRequired) input.Attributes["aria-required"] = "true";
                if (!string.IsNullOrEmpty(error)) input.Attributes["aria-invalid"] = "true";
                if (isReadOnly) input.Attributes["aria-readonly"] = "true";
                return input;
            }
        }
    }

    private static Div WrapFocusableControl(string focusKey, Ref<Element> elRef, Node child)
    {
        var wrap = new Div
        {
            Ref = elRef,
            Class = "w-full min-w-0",
            Children = [child],
        };
        wrap.Attributes["data-focus-key"] = focusKey;
        return wrap;
    }

    internal void HandleHeaderLookupPicked(RecordFieldDefinition field, RecordDocument doc, LookupItem? item)
    {
        SetHeaderValue(field.Key, item?.Key ?? "");
        if (item is not null)
        {
            field.OnLookupSelected?.Invoke(doc.Header, item);
            HeaderCalculations?.Recalculate(doc.Header);
            OnRecalculate?.Invoke(doc);
            ReevaluateAllRules(doc, applyClearWhenHidden: true, pruneStaleErrors: true);
            _revision.Update(x => x + 1);
        }
    }

    internal void HandleDetailLookupPicked(RecordDetailColumnDefinition col, IRecordData line, int rowIdx, RecordDocument doc, LookupItem? item)
    {
        SetLineValue(rowIdx, col.Key, item?.Key ?? "");
        if (item is not null)
        {
            col.OnLookupSelected?.Invoke(line, item);
            OnLineLookupSelected?.Invoke(line, rowIdx, col.Key, item);
            LineCalculations?.Recalculate(line);
            HeaderCalculations?.Recalculate(doc.Header);
            OnRecalculate?.Invoke(doc);
            ReevaluateAllRules(doc, applyClearWhenHidden: true, pruneStaleErrors: true);
            _revision.Update(x => x + 1);
        }
    }

    private Node BuildTotalsSection(IReadOnlyList<(RecordTotalDefinition Definition, decimal Value)> computed)
    {
        var rows = new NodeList(computed.Count);
        for (int i = 0; i < computed.Count; i++)
        {
            var (def, val) = computed[i];
            string formatted = !string.IsNullOrEmpty(def.Currency)
                ? MoneyCurrencies.Format(val, def.Currency)
                : !string.IsNullOrEmpty(def.Format)
                    ? val.ToString(def.Format, CultureInfo.InvariantCulture)
                    : val.ToString("N2", CultureInfo.InvariantCulture);

            var row = new Div
            {
                Class = ArcParts.Cn(
                    "flex flex-wrap items-baseline justify-end gap-4",
                    def.IsGrandTotal ? "border-t border-border-subtle pt-2 text-base font-semibold text-foreground" : "text-sm text-secondary"),
                Children =
                [
                    new UIText(def.Label),
                    new UIText(formatted) { Class = "min-w-[112px] text-right tabular-nums text-foreground" },
                ],
            };
            row.Attributes["data-slot"] = "arc-record-editor-total";
            row.Attributes["data-total-key"] = def.Key;
            rows.Add(row);

            if (def.ShowChineseUppercase)
            {
                var cnRow = new Div
                {
                    Class = "flex justify-end",
                    Children = [new ChineseCurrencyDisplay { Amount = val, Label = "大写：", Class = "text-xs text-muted" }],
                };
                rows.Add(cnRow);
            }
        }

        var panel = new Div
        {
            Key = "arc-record-editor-totals",
            Class = "flex flex-col gap-1.5 border-t border-border-subtle bg-surface-muted/30 px-5 py-3.5",
            Children = rows,
        };
        panel.Attributes["data-slot"] = "arc-record-editor-totals";
        return panel;
    }

    private Node BuildStatusBar(
        RecordEditorMode mode,
        bool isDirty,
        RecordSaveState saveState,
        string? saveMessage,
        int lineCount)
    {
        var left = new Div
        {
            Class = "flex items-center gap-3 text-xs text-secondary",
            Children =
            [
                new Span("Mode: " + mode.ToString()) { Class = "font-medium text-foreground" },
                new Span(isDirty ? "Unsaved changes" : "All changes saved") { Class = isDirty ? "font-medium text-warning" : "text-muted" },
                new Span(lineCount.ToString(CultureInfo.InvariantCulture) + " line(s)") { Class = "tabular-nums text-muted" },
            ],
        };

        var right = new Div { Class = "flex items-center gap-1.5 text-xs" };
        if (saveState == RecordSaveState.Saving)
        {
            right.Children.Add(new ArcSpinner { Class = "size-3.5 text-accent pointer-events-none" });
            right.Children.Add(new UIText(saveMessage ?? "Saving...") { Class = "text-accent" });
        }
        else if (saveState == RecordSaveState.Saved)
        {
            right.Children.Add(ArcParts.Glyph(ArcIcons.CircleCheck, "size-3.5 text-success pointer-events-none"));
            right.Children.Add(new UIText(saveMessage ?? "Saved") { Class = "text-success" });
        }
        else if (saveState == RecordSaveState.Error)
        {
            right.Children.Add(ArcParts.Glyph(ArcIcons.CircleAlert, "size-3.5 text-danger pointer-events-none"));
            right.Children.Add(new UIText(saveMessage ?? "Save failed") { Class = "text-danger" });
        }

        var bar = new Div
        {
            Key = "arc-record-editor-status",
            Role = Role.Status,
            Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle bg-surface-muted/40 px-5 py-2",
            Children = [left, right],
        };
        bar.Attributes["data-slot"] = "arc-record-editor-status";
        bar.Attributes["aria-live"] = "polite";
        return bar;
    }

    private Node BuildUnsavedDialog(RecordSaveState saveState)
    {
        bool saving = saveState == RecordSaveState.Saving;
        return new DialogPrimitive.Root
        {
            Open = true,
            Modal = true,
            OnOpenChange = next => { if (!next && !saving) DismissUnsavedPrompt(); },
            Children =
            [
                new DialogPrimitive.Portal
                {
                    Children =
                    [
                        new DialogPrimitive.Overlay
                        {
                            Attributes = ArcParts.AttributesFor("arc-record-editor-unsaved-backdrop", "fixed inset-0 z-50 bg-scrim", null, null),
                        },
                        new DialogPrimitive.Content
                        {
                            Attributes = ArcParts.AttributesFor(
                                "arc-record-editor-unsaved-dialog",
                                "fixed top-1/2 left-1/2 z-50 flex w-full max-w-[min(420px,calc(100%-2rem))] -translate-x-1/2 -translate-y-1/2 " +
                                "flex-col gap-4 rounded-surface border border-border bg-surface-raised p-6 text-foreground shadow-floating outline-none",
                                null,
                                null),
                            Children =
                            [
                                new DialogPrimitive.Title
                                {
                                    Attributes = ArcParts.AttributesFor("arc-record-editor-unsaved-title", "text-base font-semibold text-foreground", null, null),
                                    Children = [new UIText("Unsaved changes")],
                                },
                                new DialogPrimitive.Description
                                {
                                    Attributes = ArcParts.AttributesFor("arc-record-editor-unsaved-desc", "text-sm text-secondary", null, null),
                                    Children = [new UIText($"You have unsaved changes. Save before you {_pendingGuardLabel}?")],
                                },
                                new Div
                                {
                                    Class = "flex flex-wrap items-center justify-end gap-2 pt-1",
                                    Children =
                                    [
                                        SmallButton("Keep editing", primary: false, disabled: saving, slot: "arc-record-editor-unsaved-cancel", onClick: _ => DismissUnsavedPrompt()),
                                        SmallButton("Discard", primary: false, disabled: saving, slot: "arc-record-editor-unsaved-discard", onClick: _ => ConfirmDiscardAndContinue()),
                                        SmallButton(saving ? "Saving..." : "Save & continue", primary: true, disabled: saving, slot: "arc-record-editor-unsaved-save", onClick: e => { _ = ConfirmSaveAndContinueAsync(); }),
                                    ],
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private void RunGuarded(string verb, Action action)
    {
        if (IsDirty)
        {
            _pendingGuardLabel = verb;
            _pendingGuardAction = action;
            _unsavedPromptOpen.Value = true;
            return;
        }
        action();
    }

    private void EnsureBaseline(RecordDocument doc)
    {
        _baseline ??= doc.CaptureSnapshot();
    }

    private void NotifyDirtyIfChanged(bool dirty)
    {
        if (_lastDirty == dirty) return;
        _lastDirty = dirty;
        OnDirtyChanged?.Invoke(dirty);
    }

    private bool IsCurrentReadOnly()
        => _lastMode == RecordEditorMode.View;

    private bool IsCurrentSave(long version)
        => IsMounted && _saveVersion == version;

    private void CancelPendingSave()
    {
        _saveVersion++;
        var cts = _saveCts;
        _saveCts = null;
        if (cts is not null)
        {
            try { cts.Cancel(); }
            finally { cts.Dispose(); }
        }
    }

    private IRecordData CreateDefaultLine()
    {
        if (LineFactory is not null) return LineFactory();
        var dict = new Dictionary<string, object?>(StringComparer.Ordinal);
        for (int i = 0; i < DetailColumns.Count; i++)
        {
            var col = DetailColumns[i];
            dict[col.Key] = col.DefaultValue;
        }
        return new DictionaryRecordData(dict);
    }

    private IRecordData CloneLine(IRecordData source)
    {
        if (LineCloner is not null) return LineCloner(source);
        var copy = CreateDefaultLine();
        copy.RestoreSnapshot(source.CreateSnapshot());
        return copy;
    }

    private static string? ValidateValue(
        string label,
        RecordFieldType type,
        bool required,
        double? min,
        double? max,
        object? value)
    {
        if (required)
        {
            bool empty = value is null || (value is string s && string.IsNullOrWhiteSpace(s));
            if (empty) return $"{label} is required.";
        }
        if (value is not null && type is RecordFieldType.Number or RecordFieldType.Money)
        {
            var num = RecordValueConvert.ToDouble(value);
            if (num.HasValue)
            {
                if (min.HasValue && num.Value < min.Value) return $"{label} must be at least {min.Value.ToString("G", CultureInfo.InvariantCulture)}.";
                if (max.HasValue && num.Value > max.Value) return $"{label} must be at most {max.Value.ToString("G", CultureInfo.InvariantCulture)}.";
            }
        }
        return null;
    }

    private Ref<Element> GetOrCreateFieldRef(string focusKey)
    {
        if (!_fieldRefs.TryGetValue(focusKey, out var elRef))
        {
            elRef = new Ref<Element>();
            _fieldRefs[focusKey] = elRef;
        }
        return elRef;
    }

    private static EffectiveFieldState BaseHeaderState(RecordFieldDefinition f)
        => new(f.Visible, f.Enabled, f.Required, f.ReadOnly, f.ClearWhenHidden);

    private static EffectiveFieldState BaseDetailState(RecordDetailColumnDefinition c)
        => new(c.Visible, c.Enabled, c.Required, c.ReadOnly, c.ClearWhenHidden);

    private bool EnsurePlansCompiled()
    {
        int hdrHash = ComputeHeaderRuleHash(HeaderFields);
        int dtlHash = ComputeDetailRuleHash(DetailColumns);
        bool hdrChanged = _headerRulePlan is null
            || !ReferenceEquals(_compiledHeaderFields, HeaderFields)
            || _compiledHeaderRuleHash != hdrHash;
        bool dtlChanged = _detailRulePlan is null
            || hdrChanged
            || !ReferenceEquals(_compiledDetailColumns, DetailColumns)
            || _compiledDetailRuleHash != dtlHash;

        if (!hdrChanged && !dtlChanged) return false;

        if (hdrChanged)
        {
            var hdrDescs = new FieldRuleDescriptor[HeaderFields.Count];
            for (int i = 0; i < HeaderFields.Count; i++)
            {
                var f = HeaderFields[i];
                hdrDescs[i] = new FieldRuleDescriptor(f.Key, BaseHeaderState(f), f.Rules);
            }
            _headerRulePlan = FieldRuleEngine.Compile(hdrDescs, FieldRuleScope.Header, comparer: StringComparer.Ordinal);
            _compiledHeaderFields = HeaderFields;
            _compiledHeaderRuleHash = hdrHash;
        }

        if (dtlChanged)
        {
            var hdrKeys = new string[HeaderFields.Count];
            for (int i = 0; i < HeaderFields.Count; i++) hdrKeys[i] = HeaderFields[i].Key;
            var dtlDescs = new FieldRuleDescriptor[DetailColumns.Count];
            for (int i = 0; i < DetailColumns.Count; i++)
            {
                var col = DetailColumns[i];
                dtlDescs[i] = new FieldRuleDescriptor(col.Key, BaseDetailState(col), col.Rules);
            }
            _detailRulePlan = FieldRuleEngine.Compile(dtlDescs, FieldRuleScope.DetailRow, outerHeaderKeys: hdrKeys, comparer: StringComparer.Ordinal);
            _compiledDetailColumns = DetailColumns;
            _compiledDetailRuleHash = dtlHash;
        }

        return true;
    }

    private void EnsureRulePlansAndEvaluate(RecordDocument? doc, bool applyClearWhenHidden)
    {
        bool planRebuilt = EnsurePlansCompiled();
        if (doc is null)
        {
            UpdateRuleDiagnostics(CombinePlanDiagnostics(_headerRulePlan!.StaticDiagnostics, _detailRulePlan!.StaticDiagnostics));
            return;
        }

        if (planRebuilt || !_rulesInitializedForDoc || _detailRowStates.Count != doc.Lines.Count)
        {
            ReevaluateAllRules(doc, applyClearWhenHidden: applyClearWhenHidden, pruneStaleErrors: false);
            _rulesInitializedForDoc = true;
        }
    }

    private void ReevaluateAllRules(RecordDocument doc, bool applyClearWhenHidden, bool pruneStaleErrors)
    {
        EnsurePlansCompiled();
        var prevHeader = pruneStaleErrors
            ? new Dictionary<string, EffectiveFieldState>(_headerStates, StringComparer.Ordinal)
            : null;
        var prevRows = pruneStaleErrors
            ? CopyDetailStates(_detailRowStates)
            : null;

        var hdrResult = _headerRulePlan!.EvaluateAll(
            currentScopeValueReader: k => doc.Header.GetValue(k),
            headerValueReader: k => doc.Header.GetValue(k),
            lineIndex: null,
            header: doc.Header,
            row: null,
            document: doc,
            onClearHiddenField: applyClearWhenHidden ? k => doc.Header.SetValue(k, null) : null);

        _headerStates.Clear();
        foreach (var kv in hdrResult.States) _headerStates[kv.Key] = kv.Value;

        var allDiagnostics = new List<FieldRuleDiagnostic>(hdrResult.Diagnostics.Count + _detailRulePlan!.StaticDiagnostics.Count);
        allDiagnostics.AddRange(hdrResult.Diagnostics);
        allDiagnostics.AddRange(_detailRulePlan.StaticDiagnostics);

        while (_detailRowStates.Count > doc.Lines.Count)
        {
            _detailRowStates.RemoveAt(_detailRowStates.Count - 1);
        }
        while (_detailRowStates.Count < doc.Lines.Count)
        {
            _detailRowStates.Add(new Dictionary<string, EffectiveFieldState>(StringComparer.Ordinal));
        }

        for (int r = 0; r < doc.Lines.Count; r++)
        {
            var line = doc.Lines[r];
            var rowResult = _detailRulePlan.EvaluateAll(
                currentScopeValueReader: k => line.GetValue(k),
                headerValueReader: k => doc.Header.GetValue(k),
                lineIndex: r,
                header: doc.Header,
                row: line,
                document: doc,
                onClearHiddenField: applyClearWhenHidden ? k => line.SetValue(k, null) : null);

            var rowMap = _detailRowStates[r];
            rowMap.Clear();
            foreach (var kv in rowResult.States) rowMap[kv.Key] = kv.Value;

            // Append any runtime (non-static) predicate diagnostics from this row
            for (int d = _detailRulePlan.StaticDiagnostics.Count; d < rowResult.Diagnostics.Count; d++)
            {
                allDiagnostics.Add(rowResult.Diagnostics[d]);
            }
        }

        UpdateRuleDiagnostics(allDiagnostics);

        if (pruneStaleErrors && prevHeader is not null && prevRows is not null)
        {
            PruneStaleErrorsFromTransitions(prevHeader, prevRows, extraClearFocusKeys: null);
        }
    }

    private void EvaluateAfterHeaderMutation(RecordDocument doc, string changedKey, IReadOnlyList<string>? calcUpdated)
    {
        EnsurePlansCompiled();
        var prevHeader = new Dictionary<string, EffectiveFieldState>(_headerStates, StringComparer.Ordinal);
        var prevRows = CopyDetailStates(_detailRowStates);

        var extraClearKeys = new HashSet<string>(StringComparer.Ordinal) { "header:" + changedKey };
        var headerKeysToPropagate = new List<string> { changedKey };
        if (calcUpdated is { Count: > 0 })
        {
            for (int i = 0; i < calcUpdated.Count; i++) headerKeysToPropagate.Add(calcUpdated[i]);
        }

        var runtimeDiagnostics = new List<FieldRuleDiagnostic>();
        var clearedHeaderKeys = new HashSet<string>(StringComparer.Ordinal);

        for (int i = 0; i < headerKeysToPropagate.Count; i++)
        {
            string k = headerKeysToPropagate[i];
            _headerRulePlan!.EvaluateIncremental(
                changedFieldKey: k,
                isHeaderFieldChangeInRowScope: false,
                states: _headerStates,
                currentScopeValueReader: key => doc.Header.GetValue(key),
                headerValueReader: key => doc.Header.GetValue(key),
                lineIndex: null,
                header: doc.Header,
                row: null,
                document: doc,
                onClearHiddenField: clearKey =>
                {
                    doc.Header.SetValue(clearKey, null);
                    clearedHeaderKeys.Add(clearKey);
                },
                out var hdrDiags,
                out _);

            for (int d = _headerRulePlan.StaticDiagnostics.Count; d < hdrDiags.Count; d++)
            {
                runtimeDiagnostics.Add(hdrDiags[d]);
            }
        }

        foreach (string cleared in clearedHeaderKeys) headerKeysToPropagate.Add(cleared);

        // Incrementally update detail rows ONLY if detail rules depend on any changed header key
        if (_detailRulePlan!.HasAnyRules)
        {
            while (_detailRowStates.Count < doc.Lines.Count)
            {
                _detailRowStates.Add(new Dictionary<string, EffectiveFieldState>(StringComparer.Ordinal));
            }

            for (int i = 0; i < headerKeysToPropagate.Count; i++)
            {
                string hk = headerKeysToPropagate[i];
                if (!_detailRulePlan.IsAffectedByHeaderField(hk)) continue;

                for (int r = 0; r < doc.Lines.Count; r++)
                {
                    var line = doc.Lines[r];
                    _detailRulePlan.EvaluateIncremental(
                        changedFieldKey: hk,
                        isHeaderFieldChangeInRowScope: true,
                        states: _detailRowStates[r],
                        currentScopeValueReader: key => line.GetValue(key),
                        headerValueReader: key => doc.Header.GetValue(key),
                        lineIndex: r,
                        header: doc.Header,
                        row: line,
                        document: doc,
                        onClearHiddenField: clearKey => line.SetValue(clearKey, null),
                        out var rowDiags,
                        out _);

                    for (int d = _detailRulePlan.StaticDiagnostics.Count; d < rowDiags.Count; d++)
                    {
                        runtimeDiagnostics.Add(rowDiags[d]);
                    }
                }
            }
        }

        var combined = CombinePlanDiagnostics(_headerRulePlan!.StaticDiagnostics, _detailRulePlan.StaticDiagnostics, runtimeDiagnostics);
        UpdateRuleDiagnostics(combined);
        PruneStaleErrorsFromTransitions(prevHeader, prevRows, extraClearKeys);
    }

    private void EvaluateAfterLineMutation(
        RecordDocument doc,
        int lineIndex,
        string columnKey,
        IReadOnlyList<string>? lineCalcUpdated,
        IReadOnlyList<string>? hdrCalcUpdated)
    {
        EnsurePlansCompiled();
        var prevHeader = new Dictionary<string, EffectiveFieldState>(_headerStates, StringComparer.Ordinal);
        var prevRows = CopyDetailStates(_detailRowStates);

        string editedFocusKey = $"line:{lineIndex.ToString(CultureInfo.InvariantCulture)}:{columnKey}";
        var extraClearKeys = new HashSet<string>(StringComparer.Ordinal) { editedFocusKey };
        var runtimeDiagnostics = new List<FieldRuleDiagnostic>();

        if (_detailRulePlan!.HasAnyRules && (uint)lineIndex < (uint)doc.Lines.Count)
        {
            while (_detailRowStates.Count < doc.Lines.Count)
            {
                _detailRowStates.Add(new Dictionary<string, EffectiveFieldState>(StringComparer.Ordinal));
            }

            var line = doc.Lines[lineIndex];
            var changedCols = new List<string> { columnKey };
            if (lineCalcUpdated is { Count: > 0 })
            {
                for (int i = 0; i < lineCalcUpdated.Count; i++) changedCols.Add(lineCalcUpdated[i]);
            }

            for (int i = 0; i < changedCols.Count; i++)
            {
                _detailRulePlan.EvaluateIncremental(
                    changedFieldKey: changedCols[i],
                    isHeaderFieldChangeInRowScope: false,
                    states: _detailRowStates[lineIndex],
                    currentScopeValueReader: key => line.GetValue(key),
                    headerValueReader: key => doc.Header.GetValue(key),
                    lineIndex: lineIndex,
                    header: doc.Header,
                    row: line,
                    document: doc,
                    onClearHiddenField: clearKey => line.SetValue(clearKey, null),
                    out var rowDiags,
                    out _);

                for (int d = _detailRulePlan.StaticDiagnostics.Count; d < rowDiags.Count; d++)
                {
                    runtimeDiagnostics.Add(rowDiags[d]);
                }
            }
        }

        if (_headerRulePlan!.HasAnyRules && (hdrCalcUpdated is { Count: > 0 } || OnRecalculate is not null))
        {
            var hdrRes = _headerRulePlan.EvaluateAll(
                currentScopeValueReader: key => doc.Header.GetValue(key),
                headerValueReader: key => doc.Header.GetValue(key),
                lineIndex: null,
                header: doc.Header,
                row: null,
                document: doc,
                onClearHiddenField: clearKey => doc.Header.SetValue(clearKey, null));

            _headerStates.Clear();
            foreach (var kv in hdrRes.States) _headerStates[kv.Key] = kv.Value;
            for (int d = _headerRulePlan.StaticDiagnostics.Count; d < hdrRes.Diagnostics.Count; d++)
            {
                runtimeDiagnostics.Add(hdrRes.Diagnostics[d]);
            }
        }

        var combined = CombinePlanDiagnostics(_headerRulePlan.StaticDiagnostics, _detailRulePlan.StaticDiagnostics, runtimeDiagnostics);
        UpdateRuleDiagnostics(combined);
        PruneStaleErrorsFromTransitions(prevHeader, prevRows, extraClearKeys);
    }

    private void PruneStaleErrorsFromTransitions(
        Dictionary<string, EffectiveFieldState> prevHeader,
        List<Dictionary<string, EffectiveFieldState>> prevRows,
        HashSet<string>? extraClearFocusKeys)
    {
        var currentErrors = _errors.Peek();
        if (currentErrors.Count == 0) return;

        var keysToRemove = extraClearFocusKeys is not null
            ? new HashSet<string>(extraClearFocusKeys, StringComparer.Ordinal)
            : new HashSet<string>(StringComparer.Ordinal);

        foreach (var kv in _headerStates)
        {
            bool hadPrev = prevHeader.TryGetValue(kv.Key, out var prev);
            if (!kv.Value.Visible || (hadPrev && ShouldClearStaleError(prev, kv.Value)))
            {
                keysToRemove.Add("header:" + kv.Key);
            }
        }

        for (int r = 0; r < _detailRowStates.Count; r++)
        {
            var rowStates = _detailRowStates[r];
            var prevRow = r < prevRows.Count ? prevRows[r] : null;
            foreach (var kv in rowStates)
            {
                if (!kv.Value.Visible
                    || (prevRow is not null && prevRow.TryGetValue(kv.Key, out var prev) && ShouldClearStaleError(prev, kv.Value)))
                {
                    keysToRemove.Add($"line:{r.ToString(CultureInfo.InvariantCulture)}:{kv.Key}");
                }
            }
        }

        if (keysToRemove.Count == 0) return;

        List<RecordValidationError>? remaining = null;
        for (int i = 0; i < currentErrors.Count; i++)
        {
            if (keysToRemove.Contains(currentErrors[i].FocusKey))
            {
                if (remaining is null)
                {
                    remaining = new List<RecordValidationError>(currentErrors.Count);
                    for (int k = 0; k < i; k++) remaining.Add(currentErrors[k]);
                }
            }
            else if (remaining is not null)
            {
                remaining.Add(currentErrors[i]);
            }
        }

        if (remaining is not null)
        {
            _errors.Value = remaining.Count == 0 ? Array.Empty<RecordValidationError>() : remaining;
            if (remaining.Count == 0 && _saveState.Peek() == RecordSaveState.Error)
            {
                _saveState.Value = RecordSaveState.Idle;
                _saveMessage.Value = null;
            }
        }
    }

    private void PruneErrorsForRemovedLine(int removedIndex)
    {
        var currentErrors = _errors.Peek();
        if (currentErrors.Count == 0) return;

        var remaining = new List<RecordValidationError>(currentErrors.Count);
        bool changed = false;
        for (int i = 0; i < currentErrors.Count; i++)
        {
            var err = currentErrors[i];
            if (!err.LineIndex.HasValue)
            {
                remaining.Add(err);
                continue;
            }
            if (err.LineIndex.Value == removedIndex)
            {
                changed = true;
                continue;
            }
            if (err.LineIndex.Value > removedIndex)
            {
                changed = true;
                int shifted = err.LineIndex.Value - 1;
                remaining.Add(err with
                {
                    LineIndex = shifted,
                    Label = err.ColumnKey is not null
                        ? $"Row {(shifted + 1).ToString(CultureInfo.InvariantCulture)} · {err.ColumnKey}"
                        : err.Label,
                });
            }
            else
            {
                remaining.Add(err);
            }
        }

        if (changed)
        {
            _errors.Value = remaining.Count == 0 ? Array.Empty<RecordValidationError>() : remaining;
        }
    }

    private static bool ShouldClearStaleError(EffectiveFieldState prev, EffectiveFieldState next)
        => !next.Visible
            || (prev.Required && !next.Required)
            || prev.Enabled != next.Enabled
            || prev.ReadOnly != next.ReadOnly;

    private void UpdateRuleDiagnostics(IReadOnlyList<FieldRuleDiagnostic> diagnostics)
    {
        _ruleDiagnostics = diagnostics;
        if (!DiagnosticsEqual(_lastNotifiedDiagnostics, diagnostics))
        {
            _lastNotifiedDiagnostics = diagnostics;
            OnRuleDiagnosticsChanged?.Invoke(diagnostics);
        }
    }

    private static bool DiagnosticsEqual(IReadOnlyList<FieldRuleDiagnostic> a, IReadOnlyList<FieldRuleDiagnostic> b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (a[i] != b[i]) return false;
        }
        return true;
    }

    private static IReadOnlyList<FieldRuleDiagnostic> CombinePlanDiagnostics(
        IReadOnlyList<FieldRuleDiagnostic> headerStatic,
        IReadOnlyList<FieldRuleDiagnostic> detailStatic,
        List<FieldRuleDiagnostic>? runtime = null)
    {
        int total = headerStatic.Count + detailStatic.Count + (runtime?.Count ?? 0);
        if (total == 0) return Array.Empty<FieldRuleDiagnostic>();
        var list = new List<FieldRuleDiagnostic>(total);
        for (int i = 0; i < headerStatic.Count; i++) list.Add(headerStatic[i]);
        for (int i = 0; i < detailStatic.Count; i++) list.Add(detailStatic[i]);
        if (runtime is not null) list.AddRange(runtime);
        return list;
    }

    private static List<Dictionary<string, EffectiveFieldState>> CopyDetailStates(List<Dictionary<string, EffectiveFieldState>> source)
    {
        var copy = new List<Dictionary<string, EffectiveFieldState>>(source.Count);
        for (int i = 0; i < source.Count; i++)
        {
            copy.Add(new Dictionary<string, EffectiveFieldState>(source[i], StringComparer.Ordinal));
        }
        return copy;
    }

    private static int ComputeHeaderRuleHash(IReadOnlyList<RecordFieldDefinition> fields)
    {
        var h = new HashCode();
        h.Add(fields.Count);
        for (int i = 0; i < fields.Count; i++)
        {
            var f = fields[i];
            h.Add(f.Key, StringComparer.Ordinal);
            h.Add(f.Visible);
            h.Add(f.Enabled);
            h.Add(f.Required);
            h.Add(f.ReadOnly);
            h.Add(f.ClearWhenHidden);
            h.Add(f.Rules?.Count ?? 0);
        }
        return h.ToHashCode();
    }

    private static int ComputeDetailRuleHash(IReadOnlyList<RecordDetailColumnDefinition> cols)
    {
        var h = new HashCode();
        h.Add(cols.Count);
        for (int i = 0; i < cols.Count; i++)
        {
            var c = cols[i];
            h.Add(c.Key, StringComparer.Ordinal);
            h.Add(c.Visible);
            h.Add(c.Enabled);
            h.Add(c.Required);
            h.Add(c.ReadOnly);
            h.Add(c.ClearWhenHidden);
            h.Add(c.Rules?.Count ?? 0);
        }
        return h.ToHashCode();
    }

    private static Element? FindFocusableElement(Element root)
    {
        if (IsDirectlyFocusable(root)) return root;
        foreach (var child in root.Children)
        {
            var found = FindFocusableElement(child);
            if (found is not null) return found;
        }
        return null;
    }

    private static bool IsDirectlyFocusable(Element el)
        => el is InputElement
            || string.Equals(el.Tag, "input", StringComparison.OrdinalIgnoreCase)
            || string.Equals(el.Tag, "textarea", StringComparison.OrdinalIgnoreCase)
            || string.Equals(el.Tag, "select", StringComparison.OrdinalIgnoreCase)
            || string.Equals(el.Tag, "button", StringComparison.OrdinalIgnoreCase)
            || string.Equals(el.GetAttribute("role"), "combobox", StringComparison.OrdinalIgnoreCase)
            || string.Equals(el.GetAttribute("role"), "checkbox", StringComparison.OrdinalIgnoreCase)
            || string.Equals(el.GetAttribute("role"), "switch", StringComparison.OrdinalIgnoreCase);

    private static UIButton SmallButton(
        string label,
        bool primary,
        bool disabled,
        string slot,
        Action<PointerEvent> onClick)
    {
        var btn = new UIButton
        {
            Disabled = disabled,
            Class = primary
                ? "inline-flex h-8 items-center justify-center rounded-control bg-foreground px-3 text-xs font-medium text-background transition-opacity hover:opacity-90 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-45 cursor-pointer"
                : "inline-flex h-8 items-center justify-center rounded-control border border-border bg-surface px-3 text-xs font-medium text-foreground transition-colors hover:bg-surface-muted outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-45 cursor-pointer",
            OnClick = onClick,
            Children = [new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }
}

/// <summary>Keyed memoized header field host avoiding rebuilds of unaffected fields when another field changes.</summary>
internal sealed partial class RecordHeaderFieldHost : Component
{
    public RecordEditor Owner { get; set; } = null!;
    public RecordFieldDefinition Field { get; set; } = null!;
    public string FocusKey { get; set; } = string.Empty;
    public Ref<Element> FocusRef { get; set; } = null!;
    public object? Value { get; set; }
    public RecordDocument Document { get; set; } = null!;
    public RecordEditorMode Mode { get; set; }
    public bool EditorReadOnly { get; set; }
    public EffectiveFieldState FieldState { get; set; }
    public string? Error { get; set; }
    public int Cols { get; set; } = 2;
    public object? ThemeTokens { get; set; }
    public IReadOnlyList<FieldRuleDiagnostic> RuleDiagnostics { get; set; } = Array.Empty<FieldRuleDiagnostic>();

    protected override bool PropsEqual(Component other)
    {
        if (other is not RecordHeaderFieldHost o) return false;
        if (Field.CustomTemplate is not null || o.Field.CustomTemplate is not null) return false;
        return ReferenceEquals(Owner, o.Owner)
            && ReferenceEquals(Field, o.Field)
            && string.Equals(FocusKey, o.FocusKey, StringComparison.Ordinal)
            && ReferenceEquals(FocusRef, o.FocusRef)
            && RecordValueConvert.ValuesEqual(Value, o.Value)
            && ReferenceEquals(Document, o.Document)
            && Mode == o.Mode
            && EditorReadOnly == o.EditorReadOnly
            && FieldState == o.FieldState
            && string.Equals(Error, o.Error, StringComparison.Ordinal)
            && Cols == o.Cols
            && ReferenceEquals(ThemeTokens, o.ThemeTokens);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (RecordHeaderFieldHost)other;
        Owner = o.Owner;
        Field = o.Field;
        FocusKey = o.FocusKey;
        FocusRef = o.FocusRef;
        Value = o.Value;
        Document = o.Document;
        Mode = o.Mode;
        EditorReadOnly = o.EditorReadOnly;
        FieldState = o.FieldState;
        Error = o.Error;
        Cols = o.Cols;
        ThemeTokens = o.ThemeTokens;
        RuleDiagnostics = o.RuleDiagnostics;
    }

    protected override Node Build()
    {
        var f = Field;
        bool fieldRo = EditorReadOnly || FieldState.ReadOnly;
        bool fieldDisabled = !FieldState.Enabled;

        Node editor;
        if (f.CustomTemplate is not null)
        {
            var customNode = f.CustomTemplate(new RecordFieldContext(f, Document.Header, Document, Mode, fieldRo, Error, next => Owner.SetHeaderValue(f.Key, next))
            {
                FieldState = FieldState,
                RuleDiagnostics = RuleDiagnostics,
            });
            editor = new Div
            {
                Ref = FocusRef,
                Class = "w-full min-w-0",
                Children = [customNode],
            };
            ((ElementNode)editor).Attributes["data-focus-key"] = FocusKey;
        }
        else
        {
            editor = RecordEditor.BuildEditorControl(
                FocusKey,
                FocusRef,
                f.Type,
                Value,
                fieldRo,
                fieldDisabled,
                FieldState.Required,
                Error,
                f.Placeholder,
                f.Options,
                f.LookupItems,
                f.LookupColumns,
                f.LookupLoader,
                f.Currency,
                f.DisplayDigits,
                f.StorageDigits,
                f.Precision,
                f.Min,
                f.Max,
                f.Step,
                f.AllowNegative,
                f.Unit,
                onValueChanged: next => Owner.SetHeaderValue(f.Key, next),
                onLookupPicked: item => Owner.HandleHeaderLookupPicked(f, Document, item));
        }

        var wrapper = new Div
        {
            Class = "flex min-w-0 flex-col gap-1.5",
            Style = f.Span > 1 ? "grid-column: span " + Math.Min(Cols, f.Span).ToString(CultureInfo.InvariantCulture) + " / span " + Math.Min(Cols, f.Span).ToString(CultureInfo.InvariantCulture) + ";" : null,
            Children =
            [
                new Div
                {
                    Class = ArcParts.Cn(
                        "inline-flex items-center gap-1 text-xs font-medium",
                        fieldDisabled ? "text-muted" : "text-secondary"),
                    Children = FieldState.Required
                        ? [new UIText(f.Label), new Span("*") { Class = "text-danger" }]
                        : [new UIText(f.Label)],
                },
                editor,
            ],
        };
        wrapper.Attributes["data-slot"] = "arc-record-editor-header-field";
        wrapper.Attributes["data-field-key"] = f.Key;
        if (FieldState.Required) wrapper.Attributes["data-field-required"] = "true";
        if (fieldDisabled) wrapper.Attributes["data-field-disabled"] = "true";
        if (fieldRo) wrapper.Attributes["data-field-readonly"] = "true";

        if (!string.IsNullOrEmpty(Error))
        {
            var errNode = new UIText(Error) { Class = "text-[11px] font-medium text-danger" };
            errNode.Attributes["data-slot"] = "arc-record-editor-field-error";
            wrapper.Children.Add(errNode);
        }
        else if (!string.IsNullOrEmpty(f.Description))
        {
            wrapper.Children.Add(new UIText(f.Description) { Class = "text-[11px] text-muted" });
        }

        return wrapper;
    }
}

/// <summary>Keyed memoized detail cell host avoiding rebuilds of unaffected cells and rows.</summary>
internal sealed partial class RecordDetailCellHost : Component
{
    public RecordEditor Owner { get; set; } = null!;
    public RecordDetailColumnDefinition Column { get; set; } = null!;
    public IRecordData Line { get; set; } = null!;
    public int LineIndex { get; set; }
    public string FocusKey { get; set; } = string.Empty;
    public Ref<Element> FocusRef { get; set; } = null!;
    public object? Value { get; set; }
    public RecordDocument Document { get; set; } = null!;
    public RecordEditorMode Mode { get; set; }
    public bool EditorReadOnly { get; set; }
    public EffectiveFieldState FieldState { get; set; }
    public string? Error { get; set; }
    public object? ThemeTokens { get; set; }
    public IReadOnlyList<FieldRuleDiagnostic> RuleDiagnostics { get; set; } = Array.Empty<FieldRuleDiagnostic>();

    protected override bool PropsEqual(Component other)
    {
        if (other is not RecordDetailCellHost o) return false;
        if (Column.CustomTemplate is not null || o.Column.CustomTemplate is not null) return false;
        return ReferenceEquals(Owner, o.Owner)
            && ReferenceEquals(Column, o.Column)
            && ReferenceEquals(Line, o.Line)
            && LineIndex == o.LineIndex
            && string.Equals(FocusKey, o.FocusKey, StringComparison.Ordinal)
            && ReferenceEquals(FocusRef, o.FocusRef)
            && RecordValueConvert.ValuesEqual(Value, o.Value)
            && ReferenceEquals(Document, o.Document)
            && Mode == o.Mode
            && EditorReadOnly == o.EditorReadOnly
            && FieldState == o.FieldState
            && string.Equals(Error, o.Error, StringComparison.Ordinal)
            && ReferenceEquals(ThemeTokens, o.ThemeTokens);
    }

    protected override void AdoptProps(Component other)
    {
        var o = (RecordDetailCellHost)other;
        Owner = o.Owner;
        Column = o.Column;
        Line = o.Line;
        LineIndex = o.LineIndex;
        FocusKey = o.FocusKey;
        FocusRef = o.FocusRef;
        Value = o.Value;
        Document = o.Document;
        Mode = o.Mode;
        EditorReadOnly = o.EditorReadOnly;
        FieldState = o.FieldState;
        Error = o.Error;
        ThemeTokens = o.ThemeTokens;
        RuleDiagnostics = o.RuleDiagnostics;
    }

    protected override Node Build()
    {
        var col = Column;
        int rowIdx = LineIndex;
        bool cellRo = EditorReadOnly || FieldState.ReadOnly;
        bool cellDisabled = !FieldState.Enabled;

        Node editor;
        if (col.CustomTemplate is not null)
        {
            var customNode = col.CustomTemplate(new RecordDetailCellContext(col, Line, rowIdx, Document, Mode, cellRo, Error, next => Owner.SetLineValue(rowIdx, col.Key, next))
            {
                FieldState = FieldState,
                RuleDiagnostics = RuleDiagnostics,
            });
            editor = new Div
            {
                Ref = FocusRef,
                Class = "w-full min-w-0",
                Children = [customNode],
            };
            ((ElementNode)editor).Attributes["data-focus-key"] = FocusKey;
        }
        else
        {
            editor = RecordEditor.BuildEditorControl(
                FocusKey,
                FocusRef,
                col.Type,
                Value,
                cellRo,
                cellDisabled,
                FieldState.Required,
                Error,
                null,
                col.Options,
                col.LookupItems,
                col.LookupColumns,
                col.LookupLoader,
                col.Currency,
                col.DisplayDigits,
                col.StorageDigits,
                col.Precision,
                col.Min,
                col.Max,
                col.Step,
                col.AllowNegative,
                col.Unit,
                onValueChanged: next => Owner.SetLineValue(rowIdx, col.Key, next),
                onLookupPicked: item => Owner.HandleDetailLookupPicked(col, Line, rowIdx, Document, item));
        }

        var cellWrap = new Div
        {
            Class = ArcParts.Cn(
                "flex min-w-0 flex-col gap-0.5",
                col.Width is null ? "flex-1" : "shrink-0"),
            Style = col.Width is not null ? "width: " + col.Width + ";" : null,
            Children = [editor],
        };
        cellWrap.Attributes["role"] = "gridcell";
        cellWrap.Attributes["data-slot"] = "arc-record-editor-detail-cell";
        cellWrap.Attributes["data-field-key"] = col.Key;
        cellWrap.Attributes["data-line-index"] = rowIdx.ToString(CultureInfo.InvariantCulture);
        if (FieldState.Required) cellWrap.Attributes["data-field-required"] = "true";
        if (cellDisabled) cellWrap.Attributes["data-field-disabled"] = "true";
        if (cellRo) cellWrap.Attributes["data-field-readonly"] = "true";

        if (!string.IsNullOrEmpty(Error))
        {
            var errSpan = new Span(Error) { Class = "text-[10px] font-medium text-danger" };
            errSpan.Attributes["data-slot"] = "arc-record-editor-cell-error";
            cellWrap.Children.Add(errSpan);
        }

        return cellWrap;
    }
}
