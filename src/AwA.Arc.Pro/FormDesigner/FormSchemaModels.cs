using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace AwA.Arc.Pro;

/// <summary>Supported field kinds in <see cref="FormDesigner"/> and <see cref="FormSchemaRenderer"/>.</summary>
public enum FormDesignerFieldKind
{
    Text = 0,
    Number = 1,
    Date = 2,
    Select = 3,
    Checkbox = 4,
    Switch = 5,
    TextArea = 6,
    Lookup = 7,
    SectionHeader = 8,
}

/// <summary>Selectable option for <see cref="FormDesignerFieldKind.Select"/> or <see cref="FormDesignerFieldKind.Lookup"/>.</summary>
public sealed class FormFieldOption
{
    public string Value { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;

    public FormFieldOption() { }

    public FormFieldOption(string value, string label)
    {
        Value = value;
        Label = label;
    }

    public FormFieldOption Clone() => new(Value, Label);
}

/// <summary>Declarative validation rules attached to a <see cref="FormFieldSchema"/>.</summary>
public sealed class FormFieldValidation
{
    public bool Required { get; set; }
    public double? Min { get; set; }
    public double? Max { get; set; }
    public int? MinLength { get; set; }
    public int? MaxLength { get; set; }
    public string? Pattern { get; set; }
    public string? ErrorMessage { get; set; }

    public FormFieldValidation Clone() => new()
    {
        Required = Required,
        Min = Min,
        Max = Max,
        MinLength = MinLength,
        MaxLength = MaxLength,
        Pattern = Pattern,
        ErrorMessage = ErrorMessage,
    };
}

/// <summary>Declarative schema of one field placed on the <see cref="FormDesigner"/> grid.</summary>
public sealed class FormFieldSchema
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..10];
    public string Key { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public FormDesignerFieldKind Kind { get; set; } = FormDesignerFieldKind.Text;

    /// <summary>Zero-based grid row index.</summary>
    public int Row { get; set; }

    /// <summary>Zero-based starting column index inside <see cref="FormSchema.Columns"/>.</summary>
    public int Column { get; set; }

    /// <summary>Number of grid columns occupied by this field (1..Columns).</summary>
    public int ColumnSpan { get; set; } = 6;

    public string? Placeholder { get; set; }
    public string? Description { get; set; }
    public string? DefaultValue { get; set; }
    public bool ReadOnly { get; set; }

    /// <summary>Opt-in flag: when true and conditional rules hide this field, its stored value is cleared.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ClearWhenHidden { get; set; }

    public List<FormFieldOption> Options { get; set; } = new();
    public FormFieldValidation Validation { get; set; } = new();

    /// <summary>Optional declarative conditional rules controlling Visible, Enabled, Required, and ReadOnly states.</summary>
    public List<FieldConditionalRule>? Rules { get; set; }

    public FormFieldSchema Clone() => new()
    {
        Id = Id,
        Key = Key,
        Label = Label,
        Kind = Kind,
        Row = Row,
        Column = Column,
        ColumnSpan = ColumnSpan,
        Placeholder = Placeholder,
        Description = Description,
        DefaultValue = DefaultValue,
        ReadOnly = ReadOnly,
        ClearWhenHidden = ClearWhenHidden,
        Options = Options.Select(static o => o.Clone()).ToList(),
        Validation = Validation.Clone(),
        Rules = Rules?.Select(static r => r.Clone()).ToList(),
    };
}

/// <summary>
/// Declarative, NativeAOT-serializable form schema edited by <see cref="FormDesigner"/>
/// and rendered live by <see cref="FormSchemaRenderer"/> (or converted to <see cref="RecordFieldDefinition"/>
/// for <see cref="RecordEditor"/>).
/// </summary>
public sealed class FormSchema
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..10];
    public string Title { get; set; } = "Untitled Form";
    public string? Description { get; set; }

    /// <summary>Grid column count (default 12).</summary>
    public int Columns { get; set; } = 12;

    public List<FormFieldSchema> Fields { get; set; } = new();

    public FormSchema Clone() => new()
    {
        Id = Id,
        Title = Title,
        Description = Description,
        Columns = Columns,
        Fields = Fields.Select(static f => f.Clone()).ToList(),
    };

    /// <summary>Creates a starter ERP-style form schema with common fields.</summary>
    public static FormSchema CreateDefault(string title = "Order Form") => new()
    {
        Title = title,
        Columns = 12,
        Fields =
        [
            new FormFieldSchema
            {
                Key = "section_general",
                Label = "General Information",
                Kind = FormDesignerFieldKind.SectionHeader,
                Row = 0,
                Column = 0,
                ColumnSpan = 12,
            },
            new FormFieldSchema
            {
                Key = "customerName",
                Label = "Customer Name",
                Kind = FormDesignerFieldKind.Text,
                Row = 1,
                Column = 0,
                ColumnSpan = 6,
                Placeholder = "Acme Corp",
                Validation = new FormFieldValidation { Required = true },
            },
            new FormFieldSchema
            {
                Key = "orderAmount",
                Label = "Order Amount",
                Kind = FormDesignerFieldKind.Number,
                Row = 1,
                Column = 6,
                ColumnSpan = 6,
                Placeholder = "0.00",
                Validation = new FormFieldValidation { Required = true, Min = 0 },
            },
        ],
    };

    /// <summary>Serializes this schema to JSON using the NativeAOT source-generated context.</summary>
    public string ToJson(bool indented = false) => indented
        ? JsonSerializer.Serialize(this, FormSchemaIndentedJsonContext.Default.FormSchema)
        : JsonSerializer.Serialize(this, FormSchemaJsonContext.Default.FormSchema);

    /// <summary>Deserializes a <see cref="FormSchema"/> from JSON without reflection.</summary>
    public static FormSchema? FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        return JsonSerializer.Deserialize(json, FormSchemaJsonContext.Default.FormSchema);
    }

    /// <summary>
    /// Converts interactive input fields in this schema into <see cref="RecordFieldDefinition"/> items
    /// usable directly with <see cref="RecordEditor"/>.
    /// </summary>
    public IReadOnlyList<RecordFieldDefinition> ToRecordFieldDefinitions()
    {
        var result = new List<RecordFieldDefinition>(Fields.Count);
        foreach (FormFieldSchema f in Fields
            .Where(static x => x.Kind != FormDesignerFieldKind.SectionHeader)
            .OrderBy(static x => x.Row)
            .ThenBy(static x => x.Column))
        {
            string key = string.IsNullOrWhiteSpace(f.Key) ? f.Id : f.Key;
            RecordFieldType rType = f.Kind switch
            {
                FormDesignerFieldKind.Number => RecordFieldType.Number,
                FormDesignerFieldKind.Date => RecordFieldType.Date,
                FormDesignerFieldKind.Select => RecordFieldType.Select,
                FormDesignerFieldKind.Checkbox or FormDesignerFieldKind.Switch => RecordFieldType.Boolean,
                FormDesignerFieldKind.TextArea => RecordFieldType.Multiline,
                FormDesignerFieldKind.Lookup => RecordFieldType.Lookup,
                _ => RecordFieldType.Text,
            };

            var def = new RecordFieldDefinition(key, string.IsNullOrWhiteSpace(f.Label) ? key : f.Label, rType)
            {
                Placeholder = f.Placeholder,
                Description = f.Description,
                Required = f.Validation.Required,
                ReadOnly = f.ReadOnly,
                ClearWhenHidden = f.ClearWhenHidden,
                Rules = f.Rules?.Select(static r => r.Clone()).ToList(),
                Span = Math.Max(1, (int)Math.Ceiling(f.ColumnSpan / 6.0)),
                Min = f.Validation.Min,
                Max = f.Validation.Max,
                Options = f.Kind == FormDesignerFieldKind.Select
                    ? f.Options.Select(static o => new SelectOption(o.Value, o.Label)).ToList()
                    : null,
                LookupItems = f.Kind == FormDesignerFieldKind.Lookup
                    ? f.Options.Select(static o => new LookupItem(o.Value, o.Value, string.IsNullOrWhiteSpace(o.Label) ? o.Value : o.Label)).ToList()
                    : null,
            };
            result.Add(def);
        }
        return result;
    }

    /// <summary>Compiles a deterministic dependency-ordered conditional rule plan for this schema.</summary>
    public FieldRulePlan CompileRulePlan()
    {
        var descriptors = new FieldRuleDescriptor[Fields.Count];
        for (int i = 0; i < Fields.Count; i++)
        {
            FormFieldSchema f = Fields[i];
            string key = string.IsNullOrWhiteSpace(f.Key) ? f.Id : f.Key;
            var baseState = new EffectiveFieldState(
                Visible: true,
                Enabled: true,
                Required: f.Kind != FormDesignerFieldKind.SectionHeader && f.Validation.Required,
                ReadOnly: f.ReadOnly,
                ClearWhenHidden: f.ClearWhenHidden);
            descriptors[i] = new FieldRuleDescriptor(key, baseState, f.Rules);
        }
        return FieldRuleEngine.Compile(descriptors, FieldRuleScope.Form, comparer: StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Validates conditional rules for cycles, self-dependencies, and invalid field references.</summary>
    public IReadOnlyList<FieldRuleDiagnostic> ValidateRules()
        => CompileRulePlan().StaticDiagnostics;

    /// <summary>Evaluates effective field states for all fields in deterministic dependency order.</summary>
    public FieldRuleEvaluationResult EvaluateFieldStates(IReadOnlyDictionary<string, string?> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        var plan = CompileRulePlan();
        return plan.EvaluateAll(key => values.TryGetValue(key, out string? v) ? v : null);
    }

    /// <summary>
    /// Validates a dictionary of string values against every visible interactive field's effective state and
    /// <see cref="FormFieldValidation"/> rules. Hidden fields are excluded from validation.
    /// Returns a map from field key to validation error message (empty when valid).
    /// </summary>
    public Dictionary<string, string> Validate(IReadOnlyDictionary<string, string?> values)
        => Validate(values, out _);

    /// <summary>
    /// Validates <paramref name="values"/> while also returning the full conditional rule evaluation result
    /// (effective field states, evaluation order, and structured rule diagnostics).
    /// </summary>
    public Dictionary<string, string> Validate(
        IReadOnlyDictionary<string, string?> values,
        out FieldRuleEvaluationResult evaluation)
    {
        ArgumentNullException.ThrowIfNull(values);
        evaluation = EvaluateFieldStates(values);
        var errors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (FormFieldSchema field in Fields)
        {
            if (field.Kind == FormDesignerFieldKind.SectionHeader) continue;
            string key = string.IsNullOrWhiteSpace(field.Key) ? field.Id : field.Key;
            EffectiveFieldState state = evaluation.GetState(key);
            if (!state.Visible) continue;

            values.TryGetValue(key, out string? raw);
            string text = raw?.Trim() ?? string.Empty;
            FormFieldValidation rules = field.Validation;
            string label = string.IsNullOrWhiteSpace(field.Label) ? key : field.Label;

            if (state.Required)
            {
                bool missing = field.Kind is FormDesignerFieldKind.Checkbox or FormDesignerFieldKind.Switch
                    ? !string.Equals(text, "true", StringComparison.OrdinalIgnoreCase)
                    : string.IsNullOrEmpty(text);
                if (missing)
                {
                    errors[key] = rules.ErrorMessage ?? $"{label} is required.";
                    continue;
                }
            }

            if (string.IsNullOrEmpty(text)) continue;

            if (rules.MinLength.HasValue && text.Length < rules.MinLength.Value)
            {
                errors[key] = rules.ErrorMessage ?? $"{label} must be at least {rules.MinLength.Value} characters.";
                continue;
            }
            if (rules.MaxLength.HasValue && text.Length > rules.MaxLength.Value)
            {
                errors[key] = rules.ErrorMessage ?? $"{label} must be at most {rules.MaxLength.Value} characters.";
                continue;
            }

            if (field.Kind == FormDesignerFieldKind.Number)
            {
                if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double num) || !double.IsFinite(num))
                {
                    errors[key] = rules.ErrorMessage ?? $"{label} must be a valid number.";
                    continue;
                }
                if (rules.Min.HasValue && num < rules.Min.Value)
                {
                    errors[key] = rules.ErrorMessage ?? $"{label} must be >= {rules.Min.Value.ToString("0.##", CultureInfo.InvariantCulture)}.";
                    continue;
                }
                if (rules.Max.HasValue && num > rules.Max.Value)
                {
                    errors[key] = rules.ErrorMessage ?? $"{label} must be <= {rules.Max.Value.ToString("0.##", CultureInfo.InvariantCulture)}.";
                    continue;
                }
            }

            if (!string.IsNullOrWhiteSpace(rules.Pattern))
            {
                try
                {
                    if (!Regex.IsMatch(text, rules.Pattern, RegexOptions.None, TimeSpan.FromMilliseconds(200)))
                    {
                        errors[key] = rules.ErrorMessage ?? $"{label} format is invalid.";
                    }
                }
                catch (ArgumentException)
                {
                    errors[key] = $"{label} has an invalid validation pattern.";
                }
            }
        }

        return errors;
    }
}

/// <summary>NativeAOT source-generated JSON context for <see cref="FormSchema"/>.</summary>
[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Default,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    PropertyNameCaseInsensitive = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = false)]
[JsonSerializable(typeof(FormSchema))]
[JsonSerializable(typeof(FormFieldSchema))]
[JsonSerializable(typeof(List<FormFieldSchema>))]
[JsonSerializable(typeof(FormFieldOption))]
[JsonSerializable(typeof(List<FormFieldOption>))]
[JsonSerializable(typeof(FormFieldValidation))]
[JsonSerializable(typeof(FormDesignerFieldKind))]
[JsonSerializable(typeof(FieldConditionalRule))]
[JsonSerializable(typeof(List<FieldConditionalRule>))]
[JsonSerializable(typeof(FieldConditionGroup))]
[JsonSerializable(typeof(List<FieldConditionGroup>))]
[JsonSerializable(typeof(FieldCondition))]
[JsonSerializable(typeof(List<FieldCondition>))]
[JsonSerializable(typeof(FieldConditionOperator))]
[JsonSerializable(typeof(FieldConditionLogic))]
[JsonSerializable(typeof(FieldRuleEffect))]
[JsonSerializable(typeof(List<string>))]
public sealed partial class FormSchemaJsonContext : JsonSerializerContext;

[JsonSourceGenerationOptions(
    GenerationMode = JsonSourceGenerationMode.Default,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    UseStringEnumConverter = true,
    PropertyNameCaseInsensitive = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    WriteIndented = true)]
[JsonSerializable(typeof(FormSchema))]
[JsonSerializable(typeof(FieldConditionalRule))]
[JsonSerializable(typeof(List<FieldConditionalRule>))]
[JsonSerializable(typeof(FieldConditionGroup))]
[JsonSerializable(typeof(List<FieldConditionGroup>))]
[JsonSerializable(typeof(FieldCondition))]
[JsonSerializable(typeof(List<FieldCondition>))]
[JsonSerializable(typeof(FieldConditionOperator))]
[JsonSerializable(typeof(FieldConditionLogic))]
[JsonSerializable(typeof(FieldRuleEffect))]
[JsonSerializable(typeof(List<string>))]
internal sealed partial class FormSchemaIndentedJsonContext : JsonSerializerContext;
