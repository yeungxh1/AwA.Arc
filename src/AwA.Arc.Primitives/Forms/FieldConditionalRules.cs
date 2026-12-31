using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Serialization;

namespace AwA.Arc;

/// <summary>Declarative comparison operator evaluated against a referenced field value.</summary>
public enum FieldConditionOperator
{
    Equals = 0,
    NotEquals = 1,
    IsEmpty = 2,
    IsNotEmpty = 3,
    Contains = 4,
    In = 5,
    GreaterThan = 6,
    GreaterThanOrEqual = 7,
    LessThan = 8,
    LessThanOrEqual = 9,
    IsTrue = 10,
    IsFalse = 11,
}

/// <summary>Boolean combinator for a <see cref="FieldConditionGroup"/>.</summary>
public enum FieldConditionLogic
{
    And = 0,
    Or = 1,
}

/// <summary>Evaluation scope for a compiled <see cref="FieldRulePlan"/>.</summary>
public enum FieldRuleScope
{
    /// <summary>Flat form schema scope (e.g. <c>FormSchema</c> / <c>FormSchemaRenderer</c>).</summary>
    Form = 0,

    /// <summary>Master / header record scope in <see cref="RecordEditor"/>.</summary>
    Header = 1,

    /// <summary>Detail row scope in <see cref="RecordEditor"/> with access to current row, header, and line index.</summary>
    DetailRow = 2,
}

/// <summary>Severity level of a <see cref="FieldRuleDiagnostic"/>.</summary>
public enum FieldRuleDiagnosticSeverity
{
    Warning = 0,
    Error = 1,
}

/// <summary>Structured diagnostic code reported by <see cref="FieldRuleEngine"/>.</summary>
public enum FieldRuleDiagnosticCode
{
    /// <summary>A condition or dependency references a field key that does not exist in the target schema/scope.</summary>
    InvalidFieldReference = 1,

    /// <summary>A circular dependency exists across two or more fields.</summary>
    CyclicDependency = 2,

    /// <summary>A field rule references the same field it targets.</summary>
    SelfDependency = 3,

    /// <summary>A condition has a null or whitespace field reference.</summary>
    EmptyFieldReference = 4,

    /// <summary>A row-scoped reference (<c>row.</c>, <c>line.</c>, <c>$lineIndex</c>) was used outside a detail row context.</summary>
    InvalidScopeReference = 5,

    /// <summary>A host <see cref="FieldConditionalRule.Predicate"/> callback threw an exception during evaluation.</summary>
    PredicateEvaluationError = 6,
}

/// <summary>Structured diagnostic emitted when compiling or evaluating conditional field rules.</summary>
public sealed record FieldRuleDiagnostic(
    FieldRuleDiagnosticCode Code,
    FieldRuleDiagnosticSeverity Severity,
    string FieldKey,
    string Message,
    string? RuleId = null,
    string? ReferencedField = null,
    IReadOnlyList<string>? CyclePath = null);

/// <summary>Resolved effective state of a single field or detail column after evaluating conditional rules.</summary>
public readonly record struct EffectiveFieldState(
    bool Visible,
    bool Enabled,
    bool Required,
    bool ReadOnly,
    bool ClearWhenHidden = false)
{
    /// <summary>Default visible, enabled, optional, editable state.</summary>
    public static EffectiveFieldState Default => new(Visible: true, Enabled: true, Required: false, ReadOnly: false, ClearWhenHidden: false);

    /// <summary>True when the field is visible, enabled, and not read-only.</summary>
    public bool IsEditable => Visible && Enabled && !ReadOnly;
}

/// <summary>
/// Single declarative condition comparing a referenced field value against <see cref="Value"/> or <see cref="Values"/>.
/// In <see cref="FieldRuleScope.DetailRow"/> scope, <see cref="Field"/> supports:
/// <list type="bullet">
///   <item><description><c>row.&lt;key&gt;</c> or <c>line.&lt;key&gt;</c> — explicitly reads the current detail row.</description></item>
///   <item><description><c>header.&lt;key&gt;</c> — explicitly reads the master/header record.</description></item>
///   <item><description><c>$lineIndex</c> / <c>$rowIndex</c> (0-based), <c>$lineNumber</c> / <c>$rowNumber</c> (1-based), <c>$lineCount</c>.</description></item>
///   <item><description>Unqualified <c>&lt;key&gt;</c> — resolves against the current detail row first, falling back to header fields when not declared on the row.</description></item>
/// </list>
/// </summary>
public sealed class FieldCondition
{
    public FieldCondition() { }

    public FieldCondition(string field, FieldConditionOperator @operator, string? value = null, bool caseSensitive = false)
    {
        Field = field;
        Operator = @operator;
        Value = value;
        CaseSensitive = caseSensitive;
    }

    public FieldCondition(string field, FieldConditionOperator @operator, IEnumerable<string> values, bool caseSensitive = false)
    {
        Field = field;
        Operator = @operator;
        Values = values is null ? null : new List<string>(values);
        CaseSensitive = caseSensitive;
    }

    /// <summary>Referenced field key or scoped expression (e.g. <c>status</c>, <c>header.orderType</c>, <c>row.qty</c>, <c>$lineIndex</c>).</summary>
    public string Field { get; set; } = string.Empty;

    /// <summary>Comparison operator applied to the referenced field value.</summary>
    public FieldConditionOperator Operator { get; set; } = FieldConditionOperator.Equals;

    /// <summary>Scalar comparison value serialized as text (parsed as number, date, or boolean when appropriate).</summary>
    public string? Value { get; set; }

    /// <summary>Set of comparison values used by <see cref="FieldConditionOperator.In"/>.</summary>
    public List<string>? Values { get; set; }

    /// <summary>When true, string comparisons use case-sensitive ordinal matching (default false).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool CaseSensitive { get; set; }

    /// <summary>Creates a deep copy of this condition.</summary>
    public FieldCondition Clone() => new()
    {
        Field = Field,
        Operator = Operator,
        Value = Value,
        Values = Values is null ? null : new List<string>(Values),
        CaseSensitive = CaseSensitive,
    };

    /// <summary>Creates an equality condition.</summary>
    public static FieldCondition EqualTo(string field, string? value, bool caseSensitive = false)
        => new(field, FieldConditionOperator.Equals, value, caseSensitive);

    /// <summary>Creates an inequality condition.</summary>
    public static FieldCondition NotEqualTo(string field, string? value, bool caseSensitive = false)
        => new(field, FieldConditionOperator.NotEquals, value, caseSensitive);

    /// <summary>Creates an <see cref="FieldConditionOperator.IsEmpty"/> condition.</summary>
    public static FieldCondition Empty(string field)
        => new(field, FieldConditionOperator.IsEmpty);

    /// <summary>Creates an <see cref="FieldConditionOperator.IsNotEmpty"/> condition.</summary>
    public static FieldCondition NotEmpty(string field)
        => new(field, FieldConditionOperator.IsNotEmpty);

    /// <summary>Creates a <see cref="FieldConditionOperator.Contains"/> condition.</summary>
    public static FieldCondition Containing(string field, string value, bool caseSensitive = false)
        => new(field, FieldConditionOperator.Contains, value, caseSensitive);

    /// <summary>Creates an <see cref="FieldConditionOperator.In"/> membership condition.</summary>
    public static FieldCondition InSet(string field, params string[] values)
        => new(field, FieldConditionOperator.In, values);

    /// <summary>Creates an <see cref="FieldConditionOperator.In"/> membership condition with case sensitivity control.</summary>
    public static FieldCondition InSet(string field, IEnumerable<string> values, bool caseSensitive = false)
        => new(field, FieldConditionOperator.In, values, caseSensitive);

    /// <summary>Creates a <see cref="FieldConditionOperator.GreaterThan"/> condition.</summary>
    public static FieldCondition GreaterThan(string field, string value)
        => new(field, FieldConditionOperator.GreaterThan, value);

    /// <summary>Creates a <see cref="FieldConditionOperator.GreaterThanOrEqual"/> condition.</summary>
    public static FieldCondition GreaterThanOrEqual(string field, string value)
        => new(field, FieldConditionOperator.GreaterThanOrEqual, value);

    /// <summary>Creates a <see cref="FieldConditionOperator.LessThan"/> condition.</summary>
    public static FieldCondition LessThan(string field, string value)
        => new(field, FieldConditionOperator.LessThan, value);

    /// <summary>Creates a <see cref="FieldConditionOperator.LessThanOrEqual"/> condition.</summary>
    public static FieldCondition LessThanOrEqual(string field, string value)
        => new(field, FieldConditionOperator.LessThanOrEqual, value);

    /// <summary>Creates an <see cref="FieldConditionOperator.IsTrue"/> condition.</summary>
    public static FieldCondition True(string field)
        => new(field, FieldConditionOperator.IsTrue);

    /// <summary>Creates an <see cref="FieldConditionOperator.IsFalse"/> condition.</summary>
    public static FieldCondition False(string field)
        => new(field, FieldConditionOperator.IsFalse);
}

/// <summary>Declarative boolean group combining leaf <see cref="Conditions"/> and nested <see cref="Groups"/> via AND/OR.</summary>
public sealed class FieldConditionGroup
{
    public FieldConditionLogic Logic { get; set; } = FieldConditionLogic.And;

    public List<FieldCondition>? Conditions { get; set; }

    public List<FieldConditionGroup>? Groups { get; set; }

    /// <summary>Creates a deep copy of this condition group.</summary>
    public FieldConditionGroup Clone() => new()
    {
        Logic = Logic,
        Conditions = Conditions?.Select(static c => c.Clone()).ToList(),
        Groups = Groups?.Select(static g => g.Clone()).ToList(),
    };

    /// <summary>Creates an AND group from leaf conditions.</summary>
    public static FieldConditionGroup All(params FieldCondition[] conditions) => new()
    {
        Logic = FieldConditionLogic.And,
        Conditions = new List<FieldCondition>(conditions),
    };

    /// <summary>Creates an AND group from nested groups.</summary>
    public static FieldConditionGroup All(params FieldConditionGroup[] groups) => new()
    {
        Logic = FieldConditionLogic.And,
        Groups = new List<FieldConditionGroup>(groups),
    };

    /// <summary>Creates an OR group from leaf conditions.</summary>
    public static FieldConditionGroup Any(params FieldCondition[] conditions) => new()
    {
        Logic = FieldConditionLogic.Or,
        Conditions = new List<FieldCondition>(conditions),
    };

    /// <summary>Creates an OR group from nested groups.</summary>
    public static FieldConditionGroup Any(params FieldConditionGroup[] groups) => new()
    {
        Logic = FieldConditionLogic.Or,
        Groups = new List<FieldConditionGroup>(groups),
    };

    /// <summary>Creates a single-condition group.</summary>
    public static FieldConditionGroup Single(FieldCondition condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        return new FieldConditionGroup
        {
            Logic = FieldConditionLogic.And,
            Conditions = [condition],
        };
    }
}

/// <summary>Declarative state overrides applied to a target field when a rule matches (or does not match via <see cref="FieldConditionalRule.Else"/>).</summary>
public sealed class FieldRuleEffect
{
    public bool? Visible { get; set; }
    public bool? Enabled { get; set; }
    public bool? Required { get; set; }
    public bool? ReadOnly { get; set; }

    /// <summary>True when at least one state override is specified.</summary>
    [JsonIgnore]
    public bool HasAnyEffect => Visible.HasValue || Enabled.HasValue || Required.HasValue || ReadOnly.HasValue;

    /// <summary>Creates a deep copy of this effect.</summary>
    public FieldRuleEffect Clone() => new()
    {
        Visible = Visible,
        Enabled = Enabled,
        Required = Required,
        ReadOnly = ReadOnly,
    };
}

/// <summary>
/// Declarative, NativeAOT-serializable conditional field rule shared by both <c>FormSchema</c>/<c>FormSchemaRenderer</c>
/// and <see cref="RecordEditor"/> (header fields and detail columns).
/// </summary>
public sealed class FieldConditionalRule
{
    /// <summary>Optional stable rule identifier included in diagnostics.</summary>
    public string? Id { get; set; }

    /// <summary>Declarative AND/OR condition group evaluated against current field values.</summary>
    public FieldConditionGroup? When { get; set; }

    /// <summary>State overrides applied when the rule condition evaluates to true.</summary>
    public FieldRuleEffect Then { get; set; } = new();

    /// <summary>Optional state overrides applied when the rule condition evaluates to false.</summary>
    public FieldRuleEffect? Else { get; set; }

    /// <summary>
    /// Opt-in flag: when true and this rule causes the target field to become hidden, the field's stored value is cleared.
    /// Defaults to false (hidden fields preserve their stored value).
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ClearWhenHidden { get; set; }

    /// <summary>
    /// Optional explicit dependency field keys (useful with non-serializable <see cref="Predicate"/> callbacks
    /// so the engine can compute topological order, detect cycles, and perform incremental re-evaluation).
    /// </summary>
    public List<string>? Dependencies { get; set; }

    /// <summary>
    /// Optional non-serializable host predicate evaluated at runtime for rules that cannot be expressed declaratively.
    /// This delegate is marked <see cref="JsonIgnoreAttribute"/> and is never written to or restored from JSON.
    /// When both <see cref="When"/> and <see cref="Predicate"/> are set, both must return true for the rule to match.
    /// </summary>
    [JsonIgnore]
    public Func<FieldRuleEvaluationContext, bool>? Predicate { get; set; }

    /// <summary>Creates a deep copy of this rule (preserving the in-memory <see cref="Predicate"/> reference).</summary>
    public FieldConditionalRule Clone() => new()
    {
        Id = Id,
        When = When?.Clone(),
        Then = Then.Clone(),
        Else = Else?.Clone(),
        ClearWhenHidden = ClearWhenHidden,
        Dependencies = Dependencies is null ? null : new List<string>(Dependencies),
        Predicate = Predicate,
    };

    /// <summary>Creates a rule that shows the target field when <paramref name="when"/> matches and hides it otherwise.</summary>
    public static FieldConditionalRule VisibleWhen(FieldConditionGroup when, bool clearWhenHidden = false, string? id = null) => new()
    {
        Id = id,
        When = when,
        Then = new FieldRuleEffect { Visible = true },
        Else = new FieldRuleEffect { Visible = false },
        ClearWhenHidden = clearWhenHidden,
    };

    /// <summary>Creates a rule that shows the target field when <paramref name="condition"/> matches and hides it otherwise.</summary>
    public static FieldConditionalRule VisibleWhen(FieldCondition condition, bool clearWhenHidden = false, string? id = null)
        => VisibleWhen(FieldConditionGroup.Single(condition), clearWhenHidden, id);

    /// <summary>Creates a rule that hides the target field when <paramref name="when"/> matches.</summary>
    public static FieldConditionalRule HiddenWhen(FieldConditionGroup when, bool clearWhenHidden = false, string? id = null) => new()
    {
        Id = id,
        When = when,
        Then = new FieldRuleEffect { Visible = false },
        ClearWhenHidden = clearWhenHidden,
    };

    /// <summary>Creates a rule that hides the target field when <paramref name="condition"/> matches.</summary>
    public static FieldConditionalRule HiddenWhen(FieldCondition condition, bool clearWhenHidden = false, string? id = null)
        => HiddenWhen(FieldConditionGroup.Single(condition), clearWhenHidden, id);

    /// <summary>Creates a rule that enables the target field when <paramref name="when"/> matches and disables it otherwise.</summary>
    public static FieldConditionalRule EnabledWhen(FieldConditionGroup when, string? id = null) => new()
    {
        Id = id,
        When = when,
        Then = new FieldRuleEffect { Enabled = true },
        Else = new FieldRuleEffect { Enabled = false },
    };

    /// <summary>Creates a rule that enables the target field when <paramref name="condition"/> matches and disables it otherwise.</summary>
    public static FieldConditionalRule EnabledWhen(FieldCondition condition, string? id = null)
        => EnabledWhen(FieldConditionGroup.Single(condition), id);

    /// <summary>Creates a rule that disables the target field when <paramref name="when"/> matches.</summary>
    public static FieldConditionalRule DisabledWhen(FieldConditionGroup when, string? id = null) => new()
    {
        Id = id,
        When = when,
        Then = new FieldRuleEffect { Enabled = false },
    };

    /// <summary>Creates a rule that disables the target field when <paramref name="condition"/> matches.</summary>
    public static FieldConditionalRule DisabledWhen(FieldCondition condition, string? id = null)
        => DisabledWhen(FieldConditionGroup.Single(condition), id);

    /// <summary>Creates a rule that marks the target field required when <paramref name="when"/> matches.</summary>
    public static FieldConditionalRule RequiredWhen(FieldConditionGroup when, string? id = null) => new()
    {
        Id = id,
        When = when,
        Then = new FieldRuleEffect { Required = true },
    };

    /// <summary>Creates a rule that marks the target field required when <paramref name="condition"/> matches.</summary>
    public static FieldConditionalRule RequiredWhen(FieldCondition condition, string? id = null)
        => RequiredWhen(FieldConditionGroup.Single(condition), id);

    /// <summary>Creates a rule that marks the target field read-only when <paramref name="when"/> matches.</summary>
    public static FieldConditionalRule ReadOnlyWhen(FieldConditionGroup when, string? id = null) => new()
    {
        Id = id,
        When = when,
        Then = new FieldRuleEffect { ReadOnly = true },
    };

    /// <summary>Creates a rule that marks the target field read-only when <paramref name="condition"/> matches.</summary>
    public static FieldConditionalRule ReadOnlyWhen(FieldCondition condition, string? id = null)
        => ReadOnlyWhen(FieldConditionGroup.Single(condition), id);

    /// <summary>Creates a host-predicate rule (non-serializable) with optional explicit <paramref name="dependencies"/>.</summary>
    public static FieldConditionalRule FromPredicate(
        Func<FieldRuleEvaluationContext, bool> predicate,
        FieldRuleEffect then,
        FieldRuleEffect? @else = null,
        IEnumerable<string>? dependencies = null,
        bool clearWhenHidden = false,
        string? id = null)
    {
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(then);
        return new FieldConditionalRule
        {
            Id = id,
            Predicate = predicate,
            Then = then,
            Else = @else,
            Dependencies = dependencies is null ? null : new List<string>(dependencies),
            ClearWhenHidden = clearWhenHidden,
        };
    }
}

/// <summary>
/// Runtime evaluation context supplied to conditional rules and non-serializable <see cref="FieldConditionalRule.Predicate"/> callbacks.
/// Provides unified access to form/header values, current detail row values, line index, and already-evaluated upstream field states.
/// </summary>
public sealed class FieldRuleEvaluationContext
{
    private readonly Func<string, object?> _valueResolver;
    private readonly Func<string, object?>? _headerResolver;
    private readonly Func<string, object?>? _rowResolver;
    private readonly IReadOnlyDictionary<string, EffectiveFieldState> _evaluatedStates;

    public FieldRuleEvaluationContext(
        string targetFieldKey,
        FieldRuleScope scope,
        Func<string, object?> valueResolver,
        IReadOnlyDictionary<string, EffectiveFieldState> evaluatedStates,
        int? lineIndex = null,
        IRecordData? header = null,
        IRecordData? row = null,
        RecordDocument? document = null,
        Func<string, object?>? headerResolver = null,
        Func<string, object?>? rowResolver = null)
    {
        TargetFieldKey = targetFieldKey;
        Scope = scope;
        _valueResolver = valueResolver;
        _evaluatedStates = evaluatedStates;
        LineIndex = lineIndex;
        Header = header;
        Row = row;
        Document = document;
        _headerResolver = headerResolver;
        _rowResolver = rowResolver;
    }

    /// <summary>Key of the field currently being evaluated.</summary>
    public string TargetFieldKey { get; }

    /// <summary>Current evaluation scope (Form, Header, or DetailRow).</summary>
    public FieldRuleScope Scope { get; }

    /// <summary>Zero-based detail line index when evaluating a detail column rule; null for form/header rules.</summary>
    public int? LineIndex { get; }

    /// <summary>Header record data when available (RecordEditor).</summary>
    public IRecordData? Header { get; }

    /// <summary>Current detail line record data when evaluating a detail row rule.</summary>
    public IRecordData? Row { get; }

    /// <summary>Full master-detail document when available (RecordEditor).</summary>
    public RecordDocument? Document { get; }

    /// <summary>Effective field states already evaluated upstream in the current pass.</summary>
    public IReadOnlyDictionary<string, EffectiveFieldState> EvaluatedStates => _evaluatedStates;

    /// <summary>Resolves a field reference (<c>field</c>, <c>header.field</c>, <c>row.field</c>, <c>line.field</c>, <c>$lineIndex</c>, <c>$lineNumber</c>, <c>$lineCount</c>).</summary>
    public object? GetValue(string fieldReference)
    {
        if (string.IsNullOrWhiteSpace(fieldReference)) return null;
        return _valueResolver(fieldReference);
    }

    /// <summary>Reads a value directly from the header/form record.</summary>
    public object? GetHeaderValue(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        if (_headerResolver is not null) return _headerResolver(key);
        if (Header is not null) return Header.GetValue(key);
        return _valueResolver(key);
    }

    /// <summary>Reads a value directly from the current detail row (or null outside detail row scope).</summary>
    public object? GetRowValue(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        if (_rowResolver is not null) return _rowResolver(key);
        return Row?.GetValue(key);
    }

    /// <summary>Tries to read the effective state of another field in the current scope.</summary>
    public bool TryGetFieldState(string fieldKey, out EffectiveFieldState state)
        => _evaluatedStates.TryGetValue(fieldKey, out state);
}

/// <summary>Lightweight schema descriptor for a field participating in conditional rule evaluation.</summary>
public readonly record struct FieldRuleDescriptor(
    string Key,
    EffectiveFieldState BaseState,
    IReadOnlyList<FieldConditionalRule>? Rules);

/// <summary>Result returned by <see cref="FieldRulePlan"/> evaluation.</summary>
public sealed class FieldRuleEvaluationResult
{
    public FieldRuleEvaluationResult(
        IReadOnlyDictionary<string, EffectiveFieldState> states,
        IReadOnlyList<string> evaluationOrder,
        IReadOnlyList<FieldRuleDiagnostic> diagnostics,
        IReadOnlyList<string> fieldsToClear)
    {
        States = states;
        EvaluationOrder = evaluationOrder;
        Diagnostics = diagnostics;
        FieldsToClear = fieldsToClear;
    }

    /// <summary>Resolved effective state for every field in the plan.</summary>
    public IReadOnlyDictionary<string, EffectiveFieldState> States { get; }

    /// <summary>Deterministic topological evaluation order of field keys.</summary>
    public IReadOnlyList<string> EvaluationOrder { get; }

    /// <summary>Combined static (plan) and runtime (predicate) diagnostics.</summary>
    public IReadOnlyList<FieldRuleDiagnostic> Diagnostics { get; }

    /// <summary>Field keys that evaluated to hidden with <see cref="EffectiveFieldState.ClearWhenHidden"/> enabled.</summary>
    public IReadOnlyList<string> FieldsToClear { get; }

    /// <summary>Returns the effective state for <paramref name="fieldKey"/> or <see cref="EffectiveFieldState.Default"/> when unknown.</summary>
    public EffectiveFieldState GetState(string fieldKey)
        => States.TryGetValue(fieldKey, out var state) ? state : EffectiveFieldState.Default;
}

/// <summary>
/// Compiled, deterministic conditional rule dependency graph and incremental evaluator.
/// Zero runtime reflection, NativeAOT-safe, never throws or loops infinitely on cycles or invalid field references.
/// </summary>
public sealed class FieldRulePlan
{
    private const string HeaderPrefix = "header.";
    private const string RowPrefix = "row.";
    private const string LinePrefix = "line.";

    private readonly StringComparer _comparer;
    private readonly FieldRuleScope _scope;
    private readonly Dictionary<string, FieldRuleDescriptor> _descriptors;
    private readonly HashSet<string> _knownKeys;
    private readonly HashSet<string> _knownHeaderKeys;
    private readonly List<string> _evaluationOrder;
    private readonly Dictionary<string, int> _orderIndex;
    private readonly Dictionary<string, HashSet<string>> _directDependents;
    private readonly Dictionary<string, HashSet<string>> _headerDependents;
    private readonly HashSet<string> _alwaysEvaluateFields;
    private readonly List<FieldRuleDiagnostic> _staticDiagnostics;

    internal FieldRulePlan(
        FieldRuleScope scope,
        StringComparer comparer,
        IReadOnlyList<FieldRuleDescriptor> descriptors,
        IReadOnlyCollection<string>? outerHeaderKeys)
    {
        _scope = scope;
        _comparer = comparer;
        _descriptors = new Dictionary<string, FieldRuleDescriptor>(descriptors.Count, comparer);
        _knownKeys = new HashSet<string>(comparer);
        _knownHeaderKeys = outerHeaderKeys is null
            ? new HashSet<string>(comparer)
            : new HashSet<string>(outerHeaderKeys, comparer);
        _directDependents = new Dictionary<string, HashSet<string>>(comparer);
        _headerDependents = new Dictionary<string, HashSet<string>>(comparer);
        _alwaysEvaluateFields = new HashSet<string>(comparer);
        _staticDiagnostics = new List<FieldRuleDiagnostic>();

        var declarationOrder = new List<string>(descriptors.Count);
        var declarationIndex = new Dictionary<string, int>(descriptors.Count, comparer);
        bool hasRules = false;

        for (int i = 0; i < descriptors.Count; i++)
        {
            var desc = descriptors[i];
            if (string.IsNullOrWhiteSpace(desc.Key)) continue;
            if (_descriptors.ContainsKey(desc.Key)) continue;
            _descriptors[desc.Key] = desc;
            _knownKeys.Add(desc.Key);
            declarationIndex[desc.Key] = declarationOrder.Count;
            declarationOrder.Add(desc.Key);
            if (desc.Rules is { Count: > 0 }) hasRules = true;
        }

        HasAnyRules = hasRules;

        // Build adjacency graph and validate field references
        var inDegree = new Dictionary<string, int>(declarationOrder.Count, comparer);
        var graphDeps = new Dictionary<string, List<string>>(declarationOrder.Count, comparer);
        for (int i = 0; i < declarationOrder.Count; i++)
        {
            inDegree[declarationOrder[i]] = 0;
        }

        var tempRefs = new List<string>();
        for (int i = 0; i < declarationOrder.Count; i++)
        {
            string target = declarationOrder[i];
            var desc = _descriptors[target];
            if (desc.Rules is not { Count: > 0 }) continue;

            var seenLocalDeps = new HashSet<string>(comparer);
            var seenSelfReported = false;

            for (int r = 0; r < desc.Rules.Count; r++)
            {
                var rule = desc.Rules[r];
                if (rule is null) continue;

                tempRefs.Clear();
                CollectConditionReferences(rule.When, tempRefs);
                bool hasExplicitDeps = rule.Dependencies is { Count: > 0 };
                if (hasExplicitDeps)
                {
                    for (int d = 0; d < rule.Dependencies!.Count; d++)
                    {
                        tempRefs.Add(rule.Dependencies[d]);
                    }
                }
                if (rule.Predicate is not null && !hasExplicitDeps)
                {
                    _alwaysEvaluateFields.Add(target);
                }

                for (int k = 0; k < tempRefs.Count; k++)
                {
                    string rawRef = tempRefs[k];
                    ProcessReference(
                        target,
                        rule.Id,
                        rawRef,
                        seenLocalDeps,
                        ref seenSelfReported,
                        inDegree,
                        graphDeps);
                }
            }
        }

        // Deterministic Kahn's topological sort ordered by declaration index
        _evaluationOrder = new List<string>(declarationOrder.Count);
        var ready = new List<string>();
        for (int i = 0; i < declarationOrder.Count; i++)
        {
            string key = declarationOrder[i];
            if (inDegree[key] == 0) ready.Add(key);
        }

        while (ready.Count > 0)
        {
            int bestIdx = 0;
            int bestDecl = declarationIndex[ready[0]];
            for (int i = 1; i < ready.Count; i++)
            {
                int decl = declarationIndex[ready[i]];
                if (decl < bestDecl)
                {
                    bestDecl = decl;
                    bestIdx = i;
                }
            }

            string current = ready[bestIdx];
            ready.RemoveAt(bestIdx);
            _evaluationOrder.Add(current);

            if (_directDependents.TryGetValue(current, out var nextTargets))
            {
                foreach (string depTarget in nextTargets)
                {
                    if (!inDegree.TryGetValue(depTarget, out int deg)) continue;
                    deg--;
                    inDegree[depTarget] = deg;
                    if (deg == 0) ready.Add(depTarget);
                }
            }
        }

        // Cycle detection for any nodes still with inDegree > 0; never throw or infinite-loop
        if (_evaluationOrder.Count < declarationOrder.Count)
        {
            DetectAndReportCycles(declarationOrder, inDegree, graphDeps);
            for (int i = 0; i < declarationOrder.Count; i++)
            {
                string key = declarationOrder[i];
                if (inDegree[key] > 0)
                {
                    _evaluationOrder.Add(key);
                }
            }
        }

        _orderIndex = new Dictionary<string, int>(_evaluationOrder.Count, comparer);
        for (int i = 0; i < _evaluationOrder.Count; i++)
        {
            _orderIndex[_evaluationOrder[i]] = i;
        }
    }

    /// <summary>True when at least one field in this plan defines conditional rules.</summary>
    public bool HasAnyRules { get; }

    /// <summary>Scope this plan was compiled for.</summary>
    public FieldRuleScope Scope => _scope;

    /// <summary>Deterministic dependency evaluation order.</summary>
    public IReadOnlyList<string> EvaluationOrder => _evaluationOrder;

    /// <summary>Structural diagnostics discovered when compiling this plan (invalid references, cycles, self-dependencies).</summary>
    public IReadOnlyList<FieldRuleDiagnostic> StaticDiagnostics => _staticDiagnostics;

    /// <summary>Returns true when changing <paramref name="headerKey"/> can affect any detail column in this plan.</summary>
    public bool IsAffectedByHeaderField(string headerKey)
        => _alwaysEvaluateFields.Count > 0 || _headerDependents.ContainsKey(headerKey);

    /// <summary>Returns the ordered set of fields affected when <paramref name="changedFieldKey"/> changes in this scope.</summary>
    public IReadOnlyList<string> GetAffectedFields(string changedFieldKey, bool includeHeaderDependency = false)
    {
        var affected = new HashSet<string>(_comparer);
        var queue = new Queue<string>();

        if (includeHeaderDependency)
        {
            if (_headerDependents.TryGetValue(changedFieldKey, out var hdrTargets))
            {
                foreach (string target in hdrTargets)
                {
                    if (affected.Add(target)) queue.Enqueue(target);
                }
            }
        }
        else if (_directDependents.TryGetValue(changedFieldKey, out var direct))
        {
            foreach (string target in direct)
            {
                if (affected.Add(target)) queue.Enqueue(target);
            }
        }

        foreach (string always in _alwaysEvaluateFields)
        {
            if (affected.Add(always)) queue.Enqueue(always);
        }

        while (queue.Count > 0)
        {
            string current = queue.Dequeue();
            if (_directDependents.TryGetValue(current, out var downstream))
            {
                foreach (string next in downstream)
                {
                    if (affected.Add(next)) queue.Enqueue(next);
                }
            }
        }

        if (affected.Count == 0) return Array.Empty<string>();
        var ordered = new List<string>(affected.Count);
        foreach (string key in affected) ordered.Add(key);
        ordered.Sort((a, b) => _orderIndex[a].CompareTo(_orderIndex[b]));
        return ordered;
    }

    /// <summary>Evaluates all fields in deterministic dependency order.</summary>
    public FieldRuleEvaluationResult EvaluateAll(
        Func<string, object?> currentScopeValueReader,
        Func<string, object?>? headerValueReader = null,
        int? lineIndex = null,
        IRecordData? header = null,
        IRecordData? row = null,
        RecordDocument? document = null,
        Action<string>? onClearHiddenField = null)
    {
        var states = new Dictionary<string, EffectiveFieldState>(_descriptors.Count, _comparer);
        var runtimeDiagnostics = new List<FieldRuleDiagnostic>();
        var fieldsToClear = new List<string>();
        var clearedGuard = new HashSet<string>(_comparer);

        if (!HasAnyRules)
        {
            for (int i = 0; i < _evaluationOrder.Count; i++)
            {
                string key = _evaluationOrder[i];
                states[key] = _descriptors[key].BaseState;
            }
            return new FieldRuleEvaluationResult(states, _evaluationOrder, _staticDiagnostics, Array.Empty<string>());
        }

        Func<string, object?> resolver = BuildValueResolver(currentScopeValueReader, headerValueReader, lineIndex, document);

        for (int i = 0; i < _evaluationOrder.Count; i++)
        {
            string key = _evaluationOrder[i];
            EvaluateSingleField(
                key,
                states,
                resolver,
                headerValueReader,
                currentScopeValueReader,
                lineIndex,
                header,
                row,
                document,
                runtimeDiagnostics,
                fieldsToClear,
                clearedGuard,
                onClearHiddenField);
        }

        var combinedDiagnostics = CombineDiagnostics(_staticDiagnostics, runtimeDiagnostics);
        return new FieldRuleEvaluationResult(states, _evaluationOrder, combinedDiagnostics, fieldsToClear);
    }

    /// <summary>
    /// Incrementally re-evaluates only fields affected by <paramref name="changedFieldKey"/> (plus fields with opaque predicates),
    /// propagating any <see cref="FieldConditionalRule.ClearWhenHidden"/> updates with cycle protection.
    /// Returns the list of field keys whose effective state changed.
    /// </summary>
    public IReadOnlyList<string> EvaluateIncremental(
        string changedFieldKey,
        bool isHeaderFieldChangeInRowScope,
        Dictionary<string, EffectiveFieldState> states,
        Func<string, object?> currentScopeValueReader,
        Func<string, object?>? headerValueReader,
        int? lineIndex,
        IRecordData? header,
        IRecordData? row,
        RecordDocument? document,
        Action<string>? onClearHiddenField,
        out IReadOnlyList<FieldRuleDiagnostic> diagnostics,
        out IReadOnlyList<string> clearedFields)
    {
        if (!HasAnyRules || states.Count < _descriptors.Count)
        {
            var full = EvaluateAll(currentScopeValueReader, headerValueReader, lineIndex, header, row, document, onClearHiddenField);
            var changedAll = new List<string>();
            foreach (var kv in full.States)
            {
                if (!states.TryGetValue(kv.Key, out var prev) || prev != kv.Value)
                {
                    changedAll.Add(kv.Key);
                }
                states[kv.Key] = kv.Value;
            }
            diagnostics = full.Diagnostics;
            clearedFields = full.FieldsToClear;
            return changedAll;
        }

        var runtimeDiagnostics = new List<FieldRuleDiagnostic>();
        var fieldsToClear = new List<string>();
        var clearedGuard = new HashSet<string>(_comparer);
        var stateChangedFields = new HashSet<string>(_comparer);
        var resolver = BuildValueResolver(currentScopeValueReader, headerValueReader, lineIndex, document);

        var pending = new HashSet<string>(_comparer);
        var initialAffected = GetAffectedFields(changedFieldKey, includeHeaderDependency: isHeaderFieldChangeInRowScope);
        for (int i = 0; i < initialAffected.Count; i++) pending.Add(initialAffected[i]);

        // Safety cap prevents any pathological loop when ClearWhenHidden cascades across a cycle
        int maxPasses = Math.Max(1, _evaluationOrder.Count + 1);
        for (int pass = 0; pass < maxPasses && pending.Count > 0; pass++)
        {
            var batch = new List<string>(pending.Count);
            foreach (string key in pending) batch.Add(key);
            batch.Sort((a, b) => _orderIndex[a].CompareTo(_orderIndex[b]));
            pending.Clear();

            for (int i = 0; i < batch.Count; i++)
            {
                string key = batch[i];
                bool hadPrev = states.TryGetValue(key, out var prevState);
                bool cleared = EvaluateSingleField(
                    key,
                    states,
                    resolver,
                    headerValueReader,
                    currentScopeValueReader,
                    lineIndex,
                    header,
                    row,
                    document,
                    runtimeDiagnostics,
                    fieldsToClear,
                    clearedGuard,
                    onClearHiddenField);

                var nextState = states[key];
                if (!hadPrev || prevState != nextState)
                {
                    stateChangedFields.Add(key);
                }
                if (cleared)
                {
                    var cascade = GetAffectedFields(key, includeHeaderDependency: false);
                    for (int c = 0; c < cascade.Count; c++)
                    {
                        if (!clearedGuard.Contains(cascade[c]))
                        {
                            pending.Add(cascade[c]);
                        }
                    }
                }
            }
        }

        diagnostics = CombineDiagnostics(_staticDiagnostics, runtimeDiagnostics);
        clearedFields = fieldsToClear;
        if (stateChangedFields.Count == 0) return Array.Empty<string>();
        var list = new List<string>(stateChangedFields.Count);
        foreach (string k in stateChangedFields) list.Add(k);
        return list;
    }

    private bool EvaluateSingleField(
        string key,
        Dictionary<string, EffectiveFieldState> states,
        Func<string, object?> resolver,
        Func<string, object?>? headerValueReader,
        Func<string, object?> currentScopeValueReader,
        int? lineIndex,
        IRecordData? header,
        IRecordData? row,
        RecordDocument? document,
        List<FieldRuleDiagnostic> runtimeDiagnostics,
        List<string> fieldsToClear,
        HashSet<string> clearedGuard,
        Action<string>? onClearHiddenField)
    {
        var desc = _descriptors[key];
        bool visible = desc.BaseState.Visible;
        bool enabled = desc.BaseState.Enabled;
        bool required = desc.BaseState.Required;
        bool readOnly = desc.BaseState.ReadOnly;
        bool clearWhenHidden = desc.BaseState.ClearWhenHidden;

        if (desc.Rules is { Count: > 0 })
        {
            var ctx = new FieldRuleEvaluationContext(
                targetFieldKey: key,
                scope: _scope,
                valueResolver: resolver,
                evaluatedStates: states,
                lineIndex: lineIndex,
                header: header,
                row: row,
                document: document,
                headerResolver: _scope == FieldRuleScope.DetailRow ? headerValueReader : currentScopeValueReader,
                rowResolver: _scope == FieldRuleScope.DetailRow ? currentScopeValueReader : null);

            for (int r = 0; r < desc.Rules.Count; r++)
            {
                var rule = desc.Rules[r];
                if (rule is null) continue;

                bool matched = EvaluateRuleCondition(rule, ctx, key, runtimeDiagnostics);
                FieldRuleEffect? effect = matched ? rule.Then : rule.Else;
                if (effect is null) continue;

                if (effect.Visible.HasValue)
                {
                    visible = effect.Visible.Value;
                    if (!visible && rule.ClearWhenHidden)
                    {
                        clearWhenHidden = true;
                    }
                }
                if (effect.Enabled.HasValue) enabled = effect.Enabled.Value;
                if (effect.Required.HasValue) required = effect.Required.Value;
                if (effect.ReadOnly.HasValue) readOnly = effect.ReadOnly.Value;
            }
        }

        var nextState = new EffectiveFieldState(visible, enabled, required, readOnly, clearWhenHidden);
        states[key] = nextState;

        bool didClear = false;
        if (!visible && clearWhenHidden)
        {
            fieldsToClear.Add(key);
            if (onClearHiddenField is not null && clearedGuard.Add(key))
            {
                object? currentVal = currentScopeValueReader(key);
                if (!FieldRuleEngine.IsValueEmpty(currentVal))
                {
                    onClearHiddenField(key);
                    didClear = true;
                }
            }
        }

        return didClear;
    }

    private static bool EvaluateRuleCondition(
        FieldConditionalRule rule,
        FieldRuleEvaluationContext ctx,
        string targetKey,
        List<FieldRuleDiagnostic> runtimeDiagnostics)
    {
        if (rule.When is null && rule.Predicate is null)
        {
            return false;
        }

        bool matched = true;
        if (rule.When is not null)
        {
            matched = FieldRuleEngine.EvaluateGroup(rule.When, ctx);
        }

        if (matched && rule.Predicate is not null)
        {
            try
            {
                matched = rule.Predicate(ctx);
            }
            catch (Exception ex)
            {
                matched = false;
                runtimeDiagnostics.Add(new FieldRuleDiagnostic(
                    FieldRuleDiagnosticCode.PredicateEvaluationError,
                    FieldRuleDiagnosticSeverity.Error,
                    targetKey,
                    $"Host predicate on field '{targetKey}' threw {ex.GetType().Name}: {ex.Message}",
                    RuleId: rule.Id));
            }
        }

        return matched;
    }

    private Func<string, object?> BuildValueResolver(
        Func<string, object?> currentScopeValueReader,
        Func<string, object?>? headerValueReader,
        int? lineIndex,
        RecordDocument? document)
    {
        return reference =>
        {
            if (string.IsNullOrWhiteSpace(reference)) return null;

            if (reference.Equals("$lineIndex", StringComparison.OrdinalIgnoreCase)
                || reference.Equals("$rowIndex", StringComparison.OrdinalIgnoreCase))
            {
                return lineIndex;
            }
            if (reference.Equals("$lineNumber", StringComparison.OrdinalIgnoreCase)
                || reference.Equals("$rowNumber", StringComparison.OrdinalIgnoreCase))
            {
                return lineIndex.HasValue ? lineIndex.Value + 1 : null;
            }
            if (reference.Equals("$lineCount", StringComparison.OrdinalIgnoreCase))
            {
                return document?.Lines.Count;
            }

            if (reference.StartsWith(HeaderPrefix, StringComparison.OrdinalIgnoreCase))
            {
                string inner = reference[HeaderPrefix.Length..];
                if (_scope == FieldRuleScope.DetailRow)
                {
                    return headerValueReader?.Invoke(inner);
                }
                return currentScopeValueReader(inner);
            }

            if (reference.StartsWith(RowPrefix, StringComparison.OrdinalIgnoreCase))
            {
                string inner = reference[RowPrefix.Length..];
                return _scope == FieldRuleScope.DetailRow ? currentScopeValueReader(inner) : null;
            }

            if (reference.StartsWith(LinePrefix, StringComparison.OrdinalIgnoreCase))
            {
                string inner = reference[LinePrefix.Length..];
                return _scope == FieldRuleScope.DetailRow ? currentScopeValueReader(inner) : null;
            }

            if (_scope == FieldRuleScope.DetailRow)
            {
                if (_knownKeys.Contains(reference))
                {
                    return currentScopeValueReader(reference);
                }
                if (_knownHeaderKeys.Contains(reference) && headerValueReader is not null)
                {
                    return headerValueReader(reference);
                }
                return currentScopeValueReader(reference);
            }

            return currentScopeValueReader(reference);
        };
    }

    private void ProcessReference(
        string target,
        string? ruleId,
        string? rawRef,
        HashSet<string> seenLocalDeps,
        ref bool seenSelfReported,
        Dictionary<string, int> inDegree,
        Dictionary<string, List<string>> graphDeps)
    {
        if (string.IsNullOrWhiteSpace(rawRef))
        {
            _staticDiagnostics.Add(new FieldRuleDiagnostic(
                FieldRuleDiagnosticCode.EmptyFieldReference,
                FieldRuleDiagnosticSeverity.Error,
                target,
                $"Rule on field '{target}' contains an empty field reference.",
                RuleId: ruleId));
            return;
        }

        string reference = rawRef.Trim();

        // Built-in metadata tokens
        if (reference.Equals("$lineIndex", StringComparison.OrdinalIgnoreCase)
            || reference.Equals("$rowIndex", StringComparison.OrdinalIgnoreCase)
            || reference.Equals("$lineNumber", StringComparison.OrdinalIgnoreCase)
            || reference.Equals("$rowNumber", StringComparison.OrdinalIgnoreCase))
        {
            if (_scope != FieldRuleScope.DetailRow)
            {
                _staticDiagnostics.Add(new FieldRuleDiagnostic(
                    FieldRuleDiagnosticCode.InvalidScopeReference,
                    FieldRuleDiagnosticSeverity.Warning,
                    target,
                    $"Row metadata reference '{reference}' on field '{target}' is only valid in a detail row scope.",
                    RuleId: ruleId,
                    ReferencedField: reference));
            }
            return;
        }

        if (reference.Equals("$lineCount", StringComparison.OrdinalIgnoreCase))
        {
            if (_scope == FieldRuleScope.Form)
            {
                _staticDiagnostics.Add(new FieldRuleDiagnostic(
                    FieldRuleDiagnosticCode.InvalidScopeReference,
                    FieldRuleDiagnosticSeverity.Warning,
                    target,
                    $"Document metadata reference '{reference}' on field '{target}' is only valid in RecordEditor.",
                    RuleId: ruleId,
                    ReferencedField: reference));
            }
            else
            {
                _alwaysEvaluateFields.Add(target);
            }
            return;
        }

        // Explicit row. / line. prefix
        if (reference.StartsWith(RowPrefix, StringComparison.OrdinalIgnoreCase)
            || reference.StartsWith(LinePrefix, StringComparison.OrdinalIgnoreCase))
        {
            if (_scope != FieldRuleScope.DetailRow)
            {
                _staticDiagnostics.Add(new FieldRuleDiagnostic(
                    FieldRuleDiagnosticCode.InvalidScopeReference,
                    FieldRuleDiagnosticSeverity.Error,
                    target,
                    $"Row-scoped reference '{reference}' on field '{target}' cannot be used outside detail row scope.",
                    RuleId: ruleId,
                    ReferencedField: reference));
                return;
            }

            string inner = reference.StartsWith(RowPrefix, StringComparison.OrdinalIgnoreCase)
                ? reference[RowPrefix.Length..]
                : reference[LinePrefix.Length..];

            if (!_knownKeys.Contains(inner))
            {
                _staticDiagnostics.Add(new FieldRuleDiagnostic(
                    FieldRuleDiagnosticCode.InvalidFieldReference,
                    FieldRuleDiagnosticSeverity.Error,
                    target,
                    $"Rule on detail column '{target}' references unknown detail column '{inner}'.",
                    RuleId: ruleId,
                    ReferencedField: reference));
                return;
            }

            AddLocalEdge(target, inner, ruleId, seenLocalDeps, ref seenSelfReported, inDegree, graphDeps);
            return;
        }

        // Explicit header. prefix
        if (reference.StartsWith(HeaderPrefix, StringComparison.OrdinalIgnoreCase))
        {
            string inner = reference[HeaderPrefix.Length..];
            if (_scope == FieldRuleScope.DetailRow)
            {
                if (!_knownHeaderKeys.Contains(inner))
                {
                    _staticDiagnostics.Add(new FieldRuleDiagnostic(
                        FieldRuleDiagnosticCode.InvalidFieldReference,
                        FieldRuleDiagnosticSeverity.Error,
                        target,
                        $"Rule on detail column '{target}' references unknown header field '{inner}'.",
                        RuleId: ruleId,
                        ReferencedField: reference));
                    return;
                }
                AddHeaderDependency(inner, target);
                return;
            }

            if (!_knownKeys.Contains(inner))
            {
                _staticDiagnostics.Add(new FieldRuleDiagnostic(
                    FieldRuleDiagnosticCode.InvalidFieldReference,
                    FieldRuleDiagnosticSeverity.Error,
                    target,
                    $"Rule on field '{target}' references unknown field '{inner}'.",
                    RuleId: ruleId,
                    ReferencedField: reference));
                return;
            }

            AddLocalEdge(target, inner, ruleId, seenLocalDeps, ref seenSelfReported, inDegree, graphDeps);
            return;
        }

        // Unqualified field reference
        if (_knownKeys.Contains(reference))
        {
            AddLocalEdge(target, reference, ruleId, seenLocalDeps, ref seenSelfReported, inDegree, graphDeps);
            return;
        }

        if (_scope == FieldRuleScope.DetailRow && _knownHeaderKeys.Contains(reference))
        {
            AddHeaderDependency(reference, target);
            return;
        }

        _staticDiagnostics.Add(new FieldRuleDiagnostic(
            FieldRuleDiagnosticCode.InvalidFieldReference,
            FieldRuleDiagnosticSeverity.Error,
            target,
            $"Rule on field '{target}' references unknown field '{reference}'.",
            RuleId: ruleId,
            ReferencedField: reference));
    }

    private void AddLocalEdge(
        string target,
        string dependency,
        string? ruleId,
        HashSet<string> seenLocalDeps,
        ref bool seenSelfReported,
        Dictionary<string, int> inDegree,
        Dictionary<string, List<string>> graphDeps)
    {
        string canonicalDep = _descriptors[dependency].Key;
        if (_comparer.Equals(canonicalDep, target))
        {
            if (!seenSelfReported)
            {
                seenSelfReported = true;
                _staticDiagnostics.Add(new FieldRuleDiagnostic(
                    FieldRuleDiagnosticCode.SelfDependency,
                    FieldRuleDiagnosticSeverity.Error,
                    target,
                    $"Field '{target}' has a conditional rule that references itself.",
                    RuleId: ruleId,
                    ReferencedField: canonicalDep,
                    CyclePath: [target, target]));
            }
            return;
        }

        if (!seenLocalDeps.Add(canonicalDep)) return;
        inDegree[target]++;

        if (!_directDependents.TryGetValue(canonicalDep, out var list))
        {
            list = new HashSet<string>(_comparer);
            _directDependents[canonicalDep] = list;
        }
        list.Add(target);

        if (!graphDeps.TryGetValue(target, out var deps))
        {
            deps = new List<string>();
            graphDeps[target] = deps;
        }
        deps.Add(canonicalDep);
    }

    private void AddHeaderDependency(string headerKey, string detailTarget)
    {
        if (!_headerDependents.TryGetValue(headerKey, out var set))
        {
            set = new HashSet<string>(_comparer);
            _headerDependents[headerKey] = set;
        }
        set.Add(detailTarget);
    }

    private void DetectAndReportCycles(
        List<string> declarationOrder,
        Dictionary<string, int> inDegree,
        Dictionary<string, List<string>> graphDeps)
    {
        // state: 0 = unvisited, 1 = visiting, 2 = done
        var visitState = new Dictionary<string, int>(_comparer);
        var stack = new List<string>();
        var reportedCycles = new HashSet<string>(_comparer);

        for (int i = 0; i < declarationOrder.Count; i++)
        {
            string node = declarationOrder[i];
            if (inDegree[node] <= 0) continue;
            if (visitState.GetValueOrDefault(node) != 0) continue;
            FindCyclesDfs(node, inDegree, graphDeps, visitState, stack, reportedCycles);
        }
    }

    private void FindCyclesDfs(
        string node,
        Dictionary<string, int> inDegree,
        Dictionary<string, List<string>> graphDeps,
        Dictionary<string, int> visitState,
        List<string> stack,
        HashSet<string> reportedCycles)
    {
        visitState[node] = 1;
        stack.Add(node);

        if (graphDeps.TryGetValue(node, out var deps))
        {
            for (int i = 0; i < deps.Count; i++)
            {
                string dep = deps[i];
                if (inDegree.GetValueOrDefault(dep) <= 0) continue;

                int st = visitState.GetValueOrDefault(dep);
                if (st == 1)
                {
                    int start = stack.FindIndex(x => _comparer.Equals(x, dep));
                    if (start >= 0)
                    {
                        var path = new List<string>(stack.Count - start + 1);
                        for (int k = start; k < stack.Count; k++) path.Add(stack[k]);
                        path.Add(dep);
                        string sig = string.Join("->", path);
                        if (reportedCycles.Add(sig))
                        {
                            _staticDiagnostics.Add(new FieldRuleDiagnostic(
                                FieldRuleDiagnosticCode.CyclicDependency,
                                FieldRuleDiagnosticSeverity.Error,
                                path[0],
                                "Circular dependency detected in conditional field rules: " + string.Join(" -> ", path),
                                CyclePath: path));
                        }
                    }
                }
                else if (st == 0)
                {
                    FindCyclesDfs(dep, inDegree, graphDeps, visitState, stack, reportedCycles);
                }
            }
        }

        stack.RemoveAt(stack.Count - 1);
        visitState[node] = 2;
    }

    private static void CollectConditionReferences(FieldConditionGroup? group, List<string> target)
    {
        if (group is null) return;
        if (group.Conditions is not null)
        {
            for (int i = 0; i < group.Conditions.Count; i++)
            {
                target.Add(group.Conditions[i].Field);
            }
        }
        if (group.Groups is not null)
        {
            for (int i = 0; i < group.Groups.Count; i++)
            {
                CollectConditionReferences(group.Groups[i], target);
            }
        }
    }

    private static IReadOnlyList<FieldRuleDiagnostic> CombineDiagnostics(
        List<FieldRuleDiagnostic> staticDiagnostics,
        List<FieldRuleDiagnostic> runtimeDiagnostics)
    {
        if (runtimeDiagnostics.Count == 0) return staticDiagnostics;
        if (staticDiagnostics.Count == 0) return runtimeDiagnostics;
        var all = new List<FieldRuleDiagnostic>(staticDiagnostics.Count + runtimeDiagnostics.Count);
        all.AddRange(staticDiagnostics);
        all.AddRange(runtimeDiagnostics);
        return all;
    }
}

/// <summary>Factory and condition evaluator for declarative conditional field rules.</summary>
public static class FieldRuleEngine
{
    /// <summary>Compiles a reusable <see cref="FieldRulePlan"/> for the given descriptors and scope.</summary>
    public static FieldRulePlan Compile(
        IReadOnlyList<FieldRuleDescriptor> descriptors,
        FieldRuleScope scope = FieldRuleScope.Form,
        IReadOnlyCollection<string>? outerHeaderKeys = null,
        StringComparer? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(descriptors);
        return new FieldRulePlan(
            scope,
            comparer ?? (scope == FieldRuleScope.Form ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal),
            descriptors,
            outerHeaderKeys);
    }

    /// <summary>Evaluates a <see cref="FieldConditionGroup"/> recursively against <paramref name="context"/>.</summary>
    public static bool EvaluateGroup(FieldConditionGroup group, FieldRuleEvaluationContext context)
    {
        ArgumentNullException.ThrowIfNull(group);
        ArgumentNullException.ThrowIfNull(context);

        int condCount = group.Conditions?.Count ?? 0;
        int groupCount = group.Groups?.Count ?? 0;
        if (condCount == 0 && groupCount == 0)
        {
            return group.Logic == FieldConditionLogic.And;
        }

        if (group.Logic == FieldConditionLogic.And)
        {
            if (group.Conditions is not null)
            {
                for (int i = 0; i < group.Conditions.Count; i++)
                {
                    if (!EvaluateCondition(group.Conditions[i], context)) return false;
                }
            }
            if (group.Groups is not null)
            {
                for (int i = 0; i < group.Groups.Count; i++)
                {
                    if (!EvaluateGroup(group.Groups[i], context)) return false;
                }
            }
            return true;
        }

        // OR logic
        if (group.Conditions is not null)
        {
            for (int i = 0; i < group.Conditions.Count; i++)
            {
                if (EvaluateCondition(group.Conditions[i], context)) return true;
            }
        }
        if (group.Groups is not null)
        {
            for (int i = 0; i < group.Groups.Count; i++)
            {
                if (EvaluateGroup(group.Groups[i], context)) return true;
            }
        }
        return false;
    }

    /// <summary>Evaluates a single <see cref="FieldCondition"/> against <paramref name="context"/>.</summary>
    public static bool EvaluateCondition(FieldCondition condition, FieldRuleEvaluationContext context)
    {
        ArgumentNullException.ThrowIfNull(condition);
        ArgumentNullException.ThrowIfNull(context);

        if (string.IsNullOrWhiteSpace(condition.Field)) return false;
        object? raw = context.GetValue(condition.Field.Trim());

        return condition.Operator switch
        {
            FieldConditionOperator.Equals => ValuesMatch(raw, condition.Value, condition.CaseSensitive),
            FieldConditionOperator.NotEquals => !ValuesMatch(raw, condition.Value, condition.CaseSensitive),
            FieldConditionOperator.IsEmpty => IsValueEmpty(raw),
            FieldConditionOperator.IsNotEmpty => !IsValueEmpty(raw),
            FieldConditionOperator.Contains => EvaluateContains(raw, condition.Value, condition.CaseSensitive),
            FieldConditionOperator.In => EvaluateIn(raw, condition.Values, condition.Value, condition.CaseSensitive),
            FieldConditionOperator.GreaterThan => CompareOrdered(raw, condition.Value, condition.CaseSensitive, out int cmpGt) && cmpGt > 0,
            FieldConditionOperator.GreaterThanOrEqual => CompareOrdered(raw, condition.Value, condition.CaseSensitive, out int cmpGte) && cmpGte >= 0,
            FieldConditionOperator.LessThan => CompareOrdered(raw, condition.Value, condition.CaseSensitive, out int cmpLt) && cmpLt < 0,
            FieldConditionOperator.LessThanOrEqual => CompareOrdered(raw, condition.Value, condition.CaseSensitive, out int cmpLte) && cmpLte <= 0,
            FieldConditionOperator.IsTrue => RecordValueConvert.ToBoolean(raw),
            FieldConditionOperator.IsFalse => !RecordValueConvert.ToBoolean(raw),
            _ => false,
        };
    }

    /// <summary>Returns true when <paramref name="value"/> is null, empty/whitespace string, or empty string collection.</summary>
    public static bool IsValueEmpty(object? value) => value switch
    {
        null => true,
        string s => string.IsNullOrWhiteSpace(s),
        ICollection<string> c => c.Count == 0,
        _ => false,
    };

    private static bool ValuesMatch(object? raw, string? expected, bool caseSensitive)
    {
        if (raw is null)
        {
            return string.IsNullOrEmpty(expected);
        }

        if (raw is bool b)
        {
            if (expected is not null && bool.TryParse(expected.Trim(), out bool parsedBool))
            {
                return b == parsedBool;
            }
            return false;
        }

        if (raw is decimal or int or long or short or byte or double or float)
        {
            if (RecordValueConvert.ToDecimal(raw) is { } decA && RecordValueConvert.ToDecimal(expected) is { } decB)
            {
                return decA == decB;
            }
            if (RecordValueConvert.ToDouble(raw) is { } dblA && RecordValueConvert.ToDouble(expected) is { } dblB)
            {
                return dblA.Equals(dblB);
            }
        }

        if (raw is DateOnly or DateTime or DateTimeOffset)
        {
            if (RecordValueConvert.ToDateOnly(raw) is { } dA && RecordValueConvert.ToDateOnly(expected) is { } dB)
            {
                return dA == dB;
            }
        }

        string actualText = RecordValueConvert.ToDisplayString(raw);
        string expectedText = expected ?? string.Empty;
        StringComparison cmp = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        return string.Equals(actualText, expectedText, cmp);
    }

    private static bool EvaluateContains(object? raw, string? needle, bool caseSensitive)
    {
        if (needle is null) return false;
        string haystack = RecordValueConvert.ToDisplayString(raw);
        StringComparison cmp = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        return haystack.Contains(needle, cmp);
    }

    private static bool EvaluateIn(object? raw, List<string>? values, string? fallbackSingle, bool caseSensitive)
    {
        if (values is { Count: > 0 })
        {
            for (int i = 0; i < values.Count; i++)
            {
                if (ValuesMatch(raw, values[i], caseSensitive)) return true;
            }
            return false;
        }

        if (fallbackSingle is not null)
        {
            return ValuesMatch(raw, fallbackSingle, caseSensitive);
        }

        return false;
    }

    private static bool CompareOrdered(object? raw, string? target, bool caseSensitive, out int comparison)
    {
        comparison = 0;
        if (IsValueEmpty(raw) || string.IsNullOrWhiteSpace(target)) return false;

        if (RecordValueConvert.ToDecimal(raw) is { } decA && RecordValueConvert.ToDecimal(target) is { } decB)
        {
            comparison = decA.CompareTo(decB);
            return true;
        }

        if (RecordValueConvert.ToDouble(raw) is { } dblA && RecordValueConvert.ToDouble(target) is { } dblB)
        {
            comparison = dblA.CompareTo(dblB);
            return true;
        }

        if (RecordValueConvert.ToDateOnly(raw) is { } dA && RecordValueConvert.ToDateOnly(target) is { } dB)
        {
            comparison = dA.CompareTo(dB);
            return true;
        }

        string strA = RecordValueConvert.ToDisplayString(raw);
        StringComparison cmp = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        comparison = string.Compare(strA, target, cmp);
        return true;
    }
}
