using System;
using System.Collections.Generic;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Edit mode of a <see cref="RecordEditor"/>.</summary>
public enum RecordEditorMode
{
    Create,
    Edit,
    View,
}

/// <summary>Async save feedback state of a <see cref="RecordEditor"/>.</summary>
public enum RecordSaveState
{
    Idle,
    Saving,
    Saved,
    Error,
}

/// <summary>Editor control type for header fields and detail columns in <see cref="RecordEditor"/>.</summary>
public enum RecordFieldType
{
    Text,
    Multiline,
    Number,
    Money,
    Date,
    Select,
    Boolean,
    Lookup,
    Custom,
}

/// <summary>Immutable snapshot of a <see cref="RecordDocument"/> used for dirty tracking and rollback.</summary>
public sealed class RecordDocumentSnapshot
{
    public RecordDocumentSnapshot(
        IReadOnlyDictionary<string, object?> header,
        IReadOnlyList<IReadOnlyDictionary<string, object?>> lines)
    {
        Header = header;
        Lines = lines;
    }

    public IReadOnlyDictionary<string, object?> Header { get; }
    public IReadOnlyList<IReadOnlyDictionary<string, object?>> Lines { get; }
}

/// <summary>Master-detail document container backed by reflection-free <see cref="IRecordData"/> instances.</summary>
public sealed class RecordDocument
{
    public RecordDocument(
        IRecordData header,
        IEnumerable<IRecordData>? lines = null,
        string? id = null)
    {
        ArgumentNullException.ThrowIfNull(header);
        Header = header;
        Lines = lines is null ? new List<IRecordData>() : new List<IRecordData>(lines);
        Id = id;
    }

    /// <summary>Optional logical record identifier.</summary>
    public string? Id { get; set; }

    /// <summary>Header / master record data.</summary>
    public IRecordData Header { get; set; }

    /// <summary>Ordered detail line records.</summary>
    public List<IRecordData> Lines { get; }

    /// <summary>Creates a dictionary-backed master-detail document without reflection or ORM coupling.</summary>
    public static RecordDocument ForDictionary(
        IDictionary<string, object?>? header = null,
        IEnumerable<IDictionary<string, object?>>? lines = null,
        string? id = null)
    {
        var headerData = new DictionaryRecordData(header);
        var lineData = new List<IRecordData>();
        if (lines is not null)
        {
            foreach (var row in lines)
            {
                lineData.Add(new DictionaryRecordData(row));
            }
        }
        return new RecordDocument(headerData, lineData, id);
    }

    /// <summary>Creates a typed object-backed master-detail document using explicit reflection-free accessors.</summary>
    public static RecordDocument ForObject<THeader, TLine>(
        THeader header,
        IReadOnlyList<RecordFieldAccessor<THeader>> headerAccessors,
        IEnumerable<TLine>? lines = null,
        IReadOnlyList<RecordFieldAccessor<TLine>>? lineAccessors = null,
        string? id = null)
    {
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(headerAccessors);
        var headerData = new ObjectRecordData<THeader>(header, headerAccessors);
        var lineData = new List<IRecordData>();
        if (lines is not null && lineAccessors is not null)
        {
            foreach (var item in lines)
            {
                lineData.Add(new ObjectRecordData<TLine>(item, lineAccessors));
            }
        }
        return new RecordDocument(headerData, lineData, id);
    }

    /// <summary>Captures a snapshot of header and all detail lines.</summary>
    public RecordDocumentSnapshot CaptureSnapshot()
    {
        var headerSnap = Header.CreateSnapshot();
        var lineSnaps = new IReadOnlyDictionary<string, object?>[Lines.Count];
        for (int i = 0; i < Lines.Count; i++)
        {
            lineSnaps[i] = Lines[i].CreateSnapshot();
        }
        return new RecordDocumentSnapshot(headerSnap, lineSnaps);
    }

    /// <summary>Returns true when header or any detail line differs from <paramref name="baseline"/>.</summary>
    public bool DiffersFrom(RecordDocumentSnapshot baseline)
    {
        ArgumentNullException.ThrowIfNull(baseline);
        if (!MapsEqual(Header.CreateSnapshot(), baseline.Header))
        {
            return true;
        }
        if (Lines.Count != baseline.Lines.Count)
        {
            return true;
        }
        for (int i = 0; i < Lines.Count; i++)
        {
            if (!MapsEqual(Lines[i].CreateSnapshot(), baseline.Lines[i]))
            {
                return true;
            }
        }
        return false;
    }

    private static bool MapsEqual(
        IReadOnlyDictionary<string, object?> a,
        IReadOnlyDictionary<string, object?> b)
    {
        foreach (var kv in a)
        {
            b.TryGetValue(kv.Key, out var other);
            if (!RecordValueConvert.ValuesEqual(kv.Value, other)) return false;
        }
        foreach (var kv in b)
        {
            if (a.ContainsKey(kv.Key)) continue;
            if (!RecordValueConvert.ValuesEqual(kv.Value, null)) return false;
        }
        return true;
    }
}

/// <summary>Header/master field schema definition for <see cref="RecordEditor"/>.</summary>
public sealed class RecordFieldDefinition
{
    public RecordFieldDefinition(string key, string label, RecordFieldType type = RecordFieldType.Text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(label);
        Key = key;
        Label = label;
        Type = type;
    }

    public string Key { get; }
    public string Label { get; set; }
    public RecordFieldType Type { get; set; }
    public string? Placeholder { get; set; }
    public string? Description { get; set; }
    public bool Required { get; set; }
    public bool ReadOnly { get; set; }
    public bool Visible { get; set; } = true;
    public bool Enabled { get; set; } = true;
    public bool ClearWhenHidden { get; set; }
    public IReadOnlyList<FieldConditionalRule>? Rules { get; set; }
    public int Span { get; set; } = 1;
    public IReadOnlyList<SelectOption>? Options { get; set; }
    public IReadOnlyList<LookupItem>? LookupItems { get; set; }
    public IReadOnlyList<LookupColumn>? LookupColumns { get; set; }
    public LookupAsyncLoader? LookupLoader { get; set; }
    public Action<IRecordData, LookupItem>? OnLookupSelected { get; set; }
    public string Currency { get; set; } = "USD";
    public int? DisplayDigits { get; set; }
    public int? StorageDigits { get; set; }
    public int? Precision { get; set; }
    public double? Min { get; set; }
    public double? Max { get; set; }
    public double Step { get; set; } = 1;
    public bool AllowNegative { get; set; } = true;
    public string? Unit { get; set; }
    public Func<object?, RecordDocument, string?>? Validator { get; set; }
    public Func<RecordFieldContext, Node>? CustomTemplate { get; set; }
}

/// <summary>Detail line column definition for <see cref="RecordEditor"/>.</summary>
public sealed class RecordDetailColumnDefinition
{
    public RecordDetailColumnDefinition(string key, string header, RecordFieldType type = RecordFieldType.Text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(header);
        Key = key;
        Header = header;
        Type = type;
    }

    public string Key { get; }
    public string Header { get; set; }
    public RecordFieldType Type { get; set; }
    public string? Width { get; set; }
    public bool AlignEnd { get; set; }
    public bool Required { get; set; }
    public bool ReadOnly { get; set; }
    public bool Visible { get; set; } = true;
    public bool Enabled { get; set; } = true;
    public bool ClearWhenHidden { get; set; }
    public IReadOnlyList<FieldConditionalRule>? Rules { get; set; }
    public object? DefaultValue { get; set; }
    public IReadOnlyList<SelectOption>? Options { get; set; }
    public IReadOnlyList<LookupItem>? LookupItems { get; set; }
    public IReadOnlyList<LookupColumn>? LookupColumns { get; set; }
    public LookupAsyncLoader? LookupLoader { get; set; }
    public Action<IRecordData, LookupItem>? OnLookupSelected { get; set; }
    public string Currency { get; set; } = "USD";
    public int? DisplayDigits { get; set; }
    public int? StorageDigits { get; set; }
    public int? Precision { get; set; }
    public double? Min { get; set; }
    public double? Max { get; set; }
    public double Step { get; set; } = 1;
    public bool AllowNegative { get; set; } = true;
    public string? Unit { get; set; }
    public Func<object?, IRecordData, int, RecordDocument, string?>? Validator { get; set; }
    public Func<RecordDetailCellContext, Node>? CustomTemplate { get; set; }
}

/// <summary>Summary total line rendered in the totals section of <see cref="RecordEditor"/>.</summary>
public sealed record RecordTotalDefinition(
    string Key,
    string Label,
    Func<RecordDocument, decimal> Compute,
    string? Currency = null,
    string? Format = null,
    bool IsGrandTotal = false,
    bool ShowChineseUppercase = false);

/// <summary>Validation error produced by <see cref="RecordEditor"/>.</summary>
public sealed record RecordValidationError(
    string FieldKey,
    string Message,
    string? Label = null,
    int? LineIndex = null,
    string? ColumnKey = null)
{
    /// <summary>Stable focus key identifying the offending header field or detail cell.</summary>
    public string FocusKey => LineIndex.HasValue && ColumnKey is not null
        ? $"line:{LineIndex.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)}:{ColumnKey}"
        : "header:" + FieldKey;
}

/// <summary>Outcome payload returned from <see cref="RecordEditor.OnSaveAsync"/>.</summary>
public sealed record RecordSaveResult(bool Success, string? ErrorMessage = null, string? SavedTimestamp = null);

/// <summary>Context passed to custom header field templates.</summary>
public sealed record RecordFieldContext(
    RecordFieldDefinition Field,
    IRecordData Header,
    RecordDocument Document,
    RecordEditorMode Mode,
    bool IsReadOnly,
    string? Error,
    Action<object?> SetValue)
{
    /// <summary>Effective field state resolved after evaluating declarative conditional rules.</summary>
    public EffectiveFieldState FieldState { get; init; } = EffectiveFieldState.Default;

    /// <summary>Structured diagnostics reported by the conditional rule engine.</summary>
    public IReadOnlyList<FieldRuleDiagnostic> RuleDiagnostics { get; init; } = Array.Empty<FieldRuleDiagnostic>();

    /// <summary>True when the field is currently visible.</summary>
    public bool IsVisible => FieldState.Visible;

    /// <summary>True when the field is currently disabled by conditional rules or base configuration.</summary>
    public bool IsDisabled => !FieldState.Enabled;

    /// <summary>True when the field is currently required.</summary>
    public bool IsRequired => FieldState.Required;
}

/// <summary>Context passed to custom detail cell templates.</summary>
public sealed record RecordDetailCellContext(
    RecordDetailColumnDefinition Column,
    IRecordData Line,
    int LineIndex,
    RecordDocument Document,
    RecordEditorMode Mode,
    bool IsReadOnly,
    string? Error,
    Action<object?> SetValue)
{
    /// <summary>Effective cell state resolved for this row and column after evaluating conditional rules.</summary>
    public EffectiveFieldState FieldState { get; init; } = EffectiveFieldState.Default;

    /// <summary>Structured diagnostics reported by the conditional rule engine.</summary>
    public IReadOnlyList<FieldRuleDiagnostic> RuleDiagnostics { get; init; } = Array.Empty<FieldRuleDiagnostic>();

    /// <summary>True when this cell is currently visible.</summary>
    public bool IsVisible => FieldState.Visible;

    /// <summary>True when this cell is currently disabled.</summary>
    public bool IsDisabled => !FieldState.Enabled;

    /// <summary>True when this cell is currently required.</summary>
    public bool IsRequired => FieldState.Required;
}

/// <summary>Context passed to <see cref="RecordEditor.HeaderSectionTemplate"/>.</summary>
public sealed record RecordEditorHeaderContext(
    RecordDocument Document,
    RecordEditorMode Mode,
    bool IsReadOnly,
    IReadOnlyDictionary<string, EffectiveFieldState> FieldStates,
    IReadOnlyList<FieldRuleDiagnostic> RuleDiagnostics,
    Action<string, object?> SetHeaderValue);

/// <summary>Context passed to <see cref="RecordEditor.DetailTemplate"/>.</summary>
public sealed record RecordEditorDetailContext(
    RecordDocument Document,
    RecordEditorMode Mode,
    bool IsReadOnly,
    Action<int?> InsertLine,
    Action<int> DeleteLine,
    Action<int> DuplicateLine)
{
    private static readonly IReadOnlyDictionary<string, EffectiveFieldState> s_emptyStates =
        new Dictionary<string, EffectiveFieldState>(0, StringComparer.Ordinal);

    /// <summary>Effective states of header fields.</summary>
    public IReadOnlyDictionary<string, EffectiveFieldState> HeaderFieldStates { get; init; } = s_emptyStates;

    /// <summary>Effective states of detail columns for each line row.</summary>
    public IReadOnlyList<IReadOnlyDictionary<string, EffectiveFieldState>> DetailFieldStates { get; init; } = Array.Empty<IReadOnlyDictionary<string, EffectiveFieldState>>();

    /// <summary>Structured diagnostics reported by the conditional rule engine.</summary>
    public IReadOnlyList<FieldRuleDiagnostic> RuleDiagnostics { get; init; } = Array.Empty<FieldRuleDiagnostic>();
}

/// <summary>Context passed to <see cref="RecordEditor.TotalsTemplate"/>.</summary>
public sealed record RecordEditorTotalsContext(
    RecordDocument Document,
    IReadOnlyList<(RecordTotalDefinition Definition, decimal Value)> Values);

/// <summary>Context passed to <see cref="RecordEditor.StatusBarTemplate"/>.</summary>
public sealed record RecordEditorStatusContext(
    RecordEditorMode Mode,
    bool IsDirty,
    RecordSaveState SaveState,
    string? SaveMessage,
    int LineCount,
    int ErrorCount);

/// <summary>Context passed to <see cref="RecordEditor.ActionBarTemplate"/>.</summary>
public sealed record RecordEditorActionsContext(
    RecordEditorMode Mode,
    bool IsDirty,
    RecordSaveState SaveState,
    bool CanPrev,
    bool CanNext,
    Action Save,
    Action Revert,
    Action Cancel,
    Action Close,
    Action Prev,
    Action Next,
    Action<RecordEditorMode> SetMode);
