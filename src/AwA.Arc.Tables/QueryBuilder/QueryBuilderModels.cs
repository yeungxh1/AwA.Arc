using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Logical combinator joining conditions and child groups inside a <see cref="QueryGroup"/>.</summary>
public enum QueryCombinator
{
    And,
    Or,
}

/// <summary>Semantic data type of a queryable field in <see cref="QueryBuilder"/>.</summary>
public enum QueryFieldType
{
    Text,
    Number,
    Date,
    Boolean,
    Enum,
    Lookup,
}

/// <summary>Comparison operator applied to a <see cref="QueryCondition"/>.</summary>
public enum QueryOperator
{
    Equals,
    NotEquals,
    Contains,
    NotContains,
    StartsWith,
    EndsWith,
    GreaterThan,
    GreaterThanOrEqual,
    LessThan,
    LessThanOrEqual,
    Between,
    IsEmpty,
    IsNotEmpty,
    In,
}

/// <summary>Selectable option for <see cref="QueryFieldType.Enum"/> or <see cref="QueryFieldType.Lookup"/> fields.</summary>
public sealed record QueryOption(string Value, string Label);

/// <summary>Context passed to <see cref="QueryFieldSchema.ValueEditor"/> for custom value input controls.</summary>
public sealed record QueryValueEditorContext(
    QueryCondition Condition,
    QueryFieldSchema Field,
    Action<string?> SetValue,
    Action<string?> SetValueTo);

/// <summary>Schema descriptor for one field in <see cref="QueryBuilder"/>.</summary>
public sealed record QueryFieldSchema(
    string Key,
    string Label,
    QueryFieldType FieldType = QueryFieldType.Text,
    IReadOnlyList<QueryOperator>? AllowedOperators = null,
    IReadOnlyList<QueryOption>? Options = null,
    string? Placeholder = null,
    Func<QueryValueEditorContext, Node>? ValueEditor = null)
{
    /// <summary>Returns the operators valid for this field.</summary>
    public IReadOnlyList<QueryOperator> GetOperators()
        => AllowedOperators is { Count: > 0 } ? AllowedOperators : QueryModelHelpers.DefaultOperatorsFor(FieldType);
}

/// <summary>Single filter condition row inside a <see cref="QueryGroup"/>.</summary>
public sealed class QueryCondition
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string FieldKey { get; set; } = string.Empty;
    public QueryOperator Operator { get; set; } = QueryOperator.Contains;
    public string? Value { get; set; }
    public string? ValueTo { get; set; }
    public bool Enabled { get; set; } = true;

    [JsonIgnore]
    public bool IsEffective =>
        Enabled &&
        !string.IsNullOrEmpty(FieldKey) &&
        (Operator is QueryOperator.IsEmpty or QueryOperator.IsNotEmpty ||
         (Operator == QueryOperator.Between
             ? (!string.IsNullOrWhiteSpace(Value) && !string.IsNullOrWhiteSpace(ValueTo))
             : !string.IsNullOrWhiteSpace(Value)));

    public QueryCondition Clone(bool newId = false) => new()
    {
        Id = newId ? Guid.NewGuid().ToString("N")[..8] : Id,
        FieldKey = FieldKey,
        Operator = Operator,
        Value = Value,
        ValueTo = ValueTo,
        Enabled = Enabled,
    };

    /// <summary>Evaluates this condition against a field value returned by <paramref name="fieldReader"/>.</summary>
    public bool Evaluate(Func<string, object?> fieldReader, QueryFieldType fieldType = QueryFieldType.Text)
    {
        ArgumentNullException.ThrowIfNull(fieldReader);
        if (!Enabled || string.IsNullOrEmpty(FieldKey)) return true;

        object? raw = fieldReader(FieldKey);
        string text = raw switch
        {
            null => string.Empty,
            string s => s,
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => raw.ToString() ?? string.Empty,
        };

        switch (Operator)
        {
            case QueryOperator.IsEmpty:
                return string.IsNullOrWhiteSpace(text);
            case QueryOperator.IsNotEmpty:
                return !string.IsNullOrWhiteSpace(text);
            case QueryOperator.In:
            {
                if (string.IsNullOrWhiteSpace(Value)) return true;
                string[] parts = Value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < parts.Length; i++)
                {
                    if (string.Equals(text, parts[i], StringComparison.OrdinalIgnoreCase)) return true;
                }
                return false;
            }
        }

        if (fieldType == QueryFieldType.Number)
        {
            if (!TryToDouble(raw, out double lhs)) return false;
            if (!TryParseDouble(Value, out double rhs)) return true;
            return Operator switch
            {
                QueryOperator.Equals => Math.Abs(lhs - rhs) <= 1e-9,
                QueryOperator.NotEquals => Math.Abs(lhs - rhs) > 1e-9,
                QueryOperator.GreaterThan => lhs > rhs,
                QueryOperator.GreaterThanOrEqual => lhs >= rhs,
                QueryOperator.LessThan => lhs < rhs,
                QueryOperator.LessThanOrEqual => lhs <= rhs,
                QueryOperator.Between => TryParseDouble(ValueTo, out double hi) && lhs >= Math.Min(rhs, hi) && lhs <= Math.Max(rhs, hi),
                _ => string.Equals(text, Value ?? "", StringComparison.OrdinalIgnoreCase),
            };
        }

        if (fieldType == QueryFieldType.Date)
        {
            if (!TryToDate(raw, out var lhs)) return false;
            if (!TryParseDate(Value, out var rhs)) return true;
            return Operator switch
            {
                QueryOperator.Equals => lhs.Date == rhs.Date,
                QueryOperator.NotEquals => lhs.Date != rhs.Date,
                QueryOperator.GreaterThan => lhs > rhs,
                QueryOperator.GreaterThanOrEqual => lhs >= rhs,
                QueryOperator.LessThan => lhs < rhs,
                QueryOperator.LessThanOrEqual => lhs <= rhs,
                QueryOperator.Between => TryParseDate(ValueTo, out var hi) && lhs >= (rhs <= hi ? rhs : hi) && lhs <= (rhs <= hi ? hi : rhs),
                _ => string.Equals(text, Value ?? "", StringComparison.OrdinalIgnoreCase),
            };
        }

        if (fieldType == QueryFieldType.Boolean)
        {
            if (!TryToBool(raw, out bool lhs) || !TryToBool(Value, out bool rhs)) return false;
            return Operator == QueryOperator.NotEquals ? lhs != rhs : lhs == rhs;
        }

        string target = Value ?? string.Empty;
        return Operator switch
        {
            QueryOperator.Equals => string.Equals(text, target, StringComparison.OrdinalIgnoreCase),
            QueryOperator.NotEquals => !string.Equals(text, target, StringComparison.OrdinalIgnoreCase),
            QueryOperator.Contains => text.Contains(target, StringComparison.OrdinalIgnoreCase),
            QueryOperator.NotContains => !text.Contains(target, StringComparison.OrdinalIgnoreCase),
            QueryOperator.StartsWith => text.StartsWith(target, StringComparison.OrdinalIgnoreCase),
            QueryOperator.EndsWith => text.EndsWith(target, StringComparison.OrdinalIgnoreCase),
            QueryOperator.GreaterThan => string.Compare(text, target, StringComparison.OrdinalIgnoreCase) > 0,
            QueryOperator.GreaterThanOrEqual => string.Compare(text, target, StringComparison.OrdinalIgnoreCase) >= 0,
            QueryOperator.LessThan => string.Compare(text, target, StringComparison.OrdinalIgnoreCase) < 0,
            QueryOperator.LessThanOrEqual => string.Compare(text, target, StringComparison.OrdinalIgnoreCase) <= 0,
            QueryOperator.Between => string.Compare(text, target, StringComparison.OrdinalIgnoreCase) >= 0
                                     && string.Compare(text, ValueTo ?? string.Empty, StringComparison.OrdinalIgnoreCase) <= 0,
            _ => true,
        };
    }

    private static bool TryToDouble(object? raw, out double value)
    {
        switch (raw)
        {
            case double d when double.IsFinite(d): value = d; return true;
            case float f when float.IsFinite(f): value = f; return true;
            case decimal dec: value = (double)dec; return true;
            case int i: value = i; return true;
            case long l: value = l; return true;
            case string s: return TryParseDouble(s, out value);
            default: value = 0; return false;
        }
    }

    private static bool TryParseDouble(string? text, out double value)
        => double.TryParse(text, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out value);

    private static bool TryToDate(object? raw, out DateTime value)
    {
        switch (raw)
        {
            case DateTime dt: value = dt; return true;
            case DateTimeOffset dto: value = dto.DateTime; return true;
            case DateOnly d: value = d.ToDateTime(TimeOnly.MinValue); return true;
            case string s: return TryParseDate(s, out value);
            default: value = default; return false;
        }
    }

    private static bool TryParseDate(string? text, out DateTime value)
        => DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out value);

    private static bool TryToBool(object? raw, out bool value)
    {
        if (raw is bool b) { value = b; return true; }
        if (raw is string s && bool.TryParse(s, out bool parsed)) { value = parsed; return true; }
        value = false;
        return false;
    }
}

/// <summary>
/// Recursive AND/OR filter group model that can be edited by <see cref="QueryBuilder"/>,
/// serialized cleanly under NativeAOT (<see cref="QueryBuilderJsonContext"/>), and evaluated against
/// any list, table, DataGrid, or report data source.
/// </summary>
public sealed class QueryGroup
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public QueryCombinator Combinator { get; set; } = QueryCombinator.And;
    public bool Not { get; set; }
    public List<QueryCondition> Conditions { get; set; } = new();
    public List<QueryGroup> Groups { get; set; } = new();

    public QueryGroup Clone(bool newIds = false)
    {
        var copy = new QueryGroup
        {
            Id = newIds ? Guid.NewGuid().ToString("N")[..8] : Id,
            Combinator = Combinator,
            Not = Not,
            Conditions = new List<QueryCondition>(Conditions.Count),
            Groups = new List<QueryGroup>(Groups.Count),
        };
        for (int i = 0; i < Conditions.Count; i++) copy.Conditions.Add(Conditions[i].Clone(newIds));
        for (int i = 0; i < Groups.Count; i++) copy.Groups.Add(Groups[i].Clone(newIds));
        return copy;
    }

    /// <summary>Evaluates this recursive AND/OR group against a single record via <paramref name="fieldReader"/>.</summary>
    public bool Evaluate(Func<string, object?> fieldReader, IReadOnlyDictionary<string, QueryFieldType>? fieldTypes = null)
    {
        ArgumentNullException.ThrowIfNull(fieldReader);
        bool hasAny = false;
        bool result = Combinator == QueryCombinator.And;

        for (int i = 0; i < Conditions.Count; i++)
        {
            var cond = Conditions[i];
            if (!cond.IsEffective) continue;
            hasAny = true;
            var type = fieldTypes is not null && fieldTypes.TryGetValue(cond.FieldKey, out var t) ? t : QueryFieldType.Text;
            bool match = cond.Evaluate(fieldReader, type);
            if (Combinator == QueryCombinator.And)
            {
                if (!match) { result = false; break; }
            }
            else if (match)
            {
                result = true;
                break;
            }
        }

        if ((Combinator == QueryCombinator.And && result) || (Combinator == QueryCombinator.Or && !result))
        {
            for (int i = 0; i < Groups.Count; i++)
            {
                var child = Groups[i];
                if (!child.HasEffectiveConditions()) continue;
                hasAny = true;
                bool match = child.Evaluate(fieldReader, fieldTypes);
                if (Combinator == QueryCombinator.And)
                {
                    if (!match) { result = false; break; }
                }
                else if (match)
                {
                    result = true;
                    break;
                }
            }
        }

        if (!hasAny) return true;
        return Not ? !result : result;
    }

    /// <summary>Returns true if this group or any descendant contains at least one enabled effective condition.</summary>
    public bool HasEffectiveConditions()
    {
        for (int i = 0; i < Conditions.Count; i++)
        {
            if (Conditions[i].IsEffective) return true;
        }
        for (int i = 0; i < Groups.Count; i++)
        {
            if (Groups[i].HasEffectiveConditions()) return true;
        }
        return false;
    }

    /// <summary>Returns a compact human-readable summary expression of this group.</summary>
    public string Describe(IReadOnlyList<QueryFieldSchema>? fields = null)
    {
        var parts = new List<string>();
        for (int i = 0; i < Conditions.Count; i++)
        {
            var c = Conditions[i];
            if (!c.Enabled) continue;
            string fieldLabel = c.FieldKey;
            if (fields is not null)
            {
                for (int f = 0; f < fields.Count; f++)
                {
                    if (string.Equals(fields[f].Key, c.FieldKey, StringComparison.Ordinal))
                    {
                        fieldLabel = fields[f].Label;
                        break;
                    }
                }
            }
            string opLabel = QueryModelHelpers.OperatorLabel(c.Operator);
            string part = c.Operator switch
            {
                QueryOperator.IsEmpty or QueryOperator.IsNotEmpty => $"{fieldLabel} {opLabel}",
                QueryOperator.Between => $"{fieldLabel} {opLabel} {c.Value}..{c.ValueTo}",
                _ => $"{fieldLabel} {opLabel} {c.Value}",
            };
            parts.Add(part);
        }
        for (int i = 0; i < Groups.Count; i++)
        {
            string sub = Groups[i].Describe(fields);
            if (!string.IsNullOrEmpty(sub)) parts.Add("(" + sub + ")");
        }
        if (parts.Count == 0) return string.Empty;
        string joined = string.Join(Combinator == QueryCombinator.And ? " AND " : " OR ", parts);
        return Not ? $"NOT ({joined})" : joined;
    }

    /// <summary>Serializes this query tree to AOT-safe JSON.</summary>
    public string ToJson(bool indented = false)
        => indented
            ? JsonSerializer.Serialize(this, QueryBuilderIndentedJsonContext.Default.QueryGroup)
            : JsonSerializer.Serialize(this, QueryBuilderJsonContext.Default.QueryGroup);

    /// <summary>Deserializes a <see cref="QueryGroup"/> from JSON produced by <see cref="ToJson"/>.</summary>
    public static QueryGroup FromJson(string json)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        return JsonSerializer.Deserialize(json, QueryBuilderJsonContext.Default.QueryGroup)
            ?? throw new JsonException("Invalid QueryGroup JSON.");
    }
}

public static class QueryModelHelpers
{
    public static IReadOnlyList<QueryOperator> DefaultOperatorsFor(QueryFieldType fieldType) => fieldType switch
    {
        QueryFieldType.Number or QueryFieldType.Date =>
        [
            QueryOperator.Equals,
            QueryOperator.NotEquals,
            QueryOperator.GreaterThan,
            QueryOperator.GreaterThanOrEqual,
            QueryOperator.LessThan,
            QueryOperator.LessThanOrEqual,
            QueryOperator.Between,
            QueryOperator.IsEmpty,
            QueryOperator.IsNotEmpty,
        ],
        QueryFieldType.Boolean =>
        [
            QueryOperator.Equals,
            QueryOperator.NotEquals,
            QueryOperator.IsEmpty,
            QueryOperator.IsNotEmpty,
        ],
        QueryFieldType.Enum or QueryFieldType.Lookup =>
        [
            QueryOperator.Equals,
            QueryOperator.NotEquals,
            QueryOperator.In,
            QueryOperator.IsEmpty,
            QueryOperator.IsNotEmpty,
        ],
        _ =>
        [
            QueryOperator.Contains,
            QueryOperator.NotContains,
            QueryOperator.Equals,
            QueryOperator.NotEquals,
            QueryOperator.StartsWith,
            QueryOperator.EndsWith,
            QueryOperator.IsEmpty,
            QueryOperator.IsNotEmpty,
        ],
    };

    public static string OperatorLabel(QueryOperator op) => op switch
    {
        QueryOperator.Equals => "=",
        QueryOperator.NotEquals => "≠",
        QueryOperator.Contains => "contains",
        QueryOperator.NotContains => "not contains",
        QueryOperator.StartsWith => "starts with",
        QueryOperator.EndsWith => "ends with",
        QueryOperator.GreaterThan => ">",
        QueryOperator.GreaterThanOrEqual => "≥",
        QueryOperator.LessThan => "<",
        QueryOperator.LessThanOrEqual => "≤",
        QueryOperator.Between => "between",
        QueryOperator.IsEmpty => "is empty",
        QueryOperator.IsNotEmpty => "is not empty",
        QueryOperator.In => "in",
        _ => op.ToString(),
    };
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(QueryGroup))]
[JsonSerializable(typeof(QueryCondition))]
public sealed partial class QueryBuilderJsonContext : JsonSerializerContext;

[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(QueryGroup))]
[JsonSerializable(typeof(QueryCondition))]
public sealed partial class QueryBuilderIndentedJsonContext : JsonSerializerContext;
