using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc.Spreadsheet;

/// <summary>Supported cell data validation rule categories.</summary>
public enum SpreadsheetDataValidationType
{
    List = 0,
    WholeNumber = 1,
    Decimal = 2,
    Date = 3,
    TextLength = 4,
    CustomFormula = 5,
}

/// <summary>Comparison operator applied to numeric, date, and text-length validation rules.</summary>
public enum SpreadsheetDataValidationOperator
{
    Between = 0,
    NotBetween = 1,
    Equal = 2,
    NotEqual = 3,
    GreaterThan = 4,
    LessThan = 5,
    GreaterThanOrEqual = 6,
    LessThanOrEqual = 7,
}

/// <summary>Severity of the alert surfaced when a data validation rule fails.</summary>
public enum SpreadsheetDataValidationErrorStyle
{
    Stop = 0,
    Warning = 1,
    Info = 2,
}

/// <summary>
/// Immutable, NativeAOT-safe specification for a cell or range data validation rule.
/// </summary>
public sealed record class SpreadsheetDataValidation
{
    public SpreadsheetDataValidationType Type { get; init; }

    public SpreadsheetDataValidationOperator Operator { get; init; } = SpreadsheetDataValidationOperator.Between;

    /// <summary>
    /// Primary bound, list range reference (e.g. <c>=A1:A5</c> or <c>=Sheet2!A1:A5</c>),
    /// inline CSV list, or custom predicate formula (e.g. <c>=A1&gt;0</c>).
    /// </summary>
    public string? Formula1 { get; init; }

    /// <summary>Secondary upper bound used when <see cref="Operator"/> is <see cref="SpreadsheetDataValidationOperator.Between"/> or <see cref="SpreadsheetDataValidationOperator.NotBetween"/>.</summary>
    public string? Formula2 { get; init; }

    /// <summary>Explicit inline allowed options for <see cref="SpreadsheetDataValidationType.List"/> rules.</summary>
    public IReadOnlyList<string>? ListOptions { get; init; }

    /// <summary>When <c>true</c> (default), blank/empty values bypass this validation rule.</summary>
    public bool AllowBlank { get; init; } = true;

    /// <summary>When <c>true</c> (default), <see cref="SpreadsheetDataValidationType.List"/> rules display an in-cell dropdown picker.</summary>
    public bool ShowDropDown { get; init; } = true;

    /// <summary>When <c>true</c>, displays <see cref="InputTitle"/> and <see cref="InputMessage"/> when a covered cell is selected.</summary>
    public bool ShowInputMessage { get; init; }

    public string? InputTitle { get; init; }

    public string? InputMessage { get; init; }

    /// <summary>When <c>true</c> (default), surfaces an error alert when validation fails.</summary>
    public bool ShowErrorAlert { get; init; } = true;

    /// <summary>Severity of the validation failure (<see cref="SpreadsheetDataValidationErrorStyle.Stop"/> blocks invalid writes).</summary>
    public SpreadsheetDataValidationErrorStyle ErrorStyle { get; init; } = SpreadsheetDataValidationErrorStyle.Stop;

    public string? ErrorTitle { get; init; }

    public string? ErrorMessage { get; init; }

    public bool HasInputPrompt =>
        ShowInputMessage &&
        (!string.IsNullOrWhiteSpace(InputTitle) || !string.IsNullOrWhiteSpace(InputMessage));

    public bool RequiresSecondFormula =>
        Type is SpreadsheetDataValidationType.WholeNumber
            or SpreadsheetDataValidationType.Decimal
            or SpreadsheetDataValidationType.Date
            or SpreadsheetDataValidationType.TextLength &&
        Operator is SpreadsheetDataValidationOperator.Between or SpreadsheetDataValidationOperator.NotBetween;

    public bool Equals(SpreadsheetDataValidation? other)
    {
        if (ReferenceEquals(this, other)) return true;
        if (other is null) return false;
        return Type == other.Type &&
               Operator == other.Operator &&
               string.Equals(Formula1, other.Formula1, StringComparison.Ordinal) &&
               string.Equals(Formula2, other.Formula2, StringComparison.Ordinal) &&
               SequenceEqual(ListOptions, other.ListOptions) &&
               AllowBlank == other.AllowBlank &&
               ShowDropDown == other.ShowDropDown &&
               ShowInputMessage == other.ShowInputMessage &&
               string.Equals(InputTitle, other.InputTitle, StringComparison.Ordinal) &&
               string.Equals(InputMessage, other.InputMessage, StringComparison.Ordinal) &&
               ShowErrorAlert == other.ShowErrorAlert &&
               ErrorStyle == other.ErrorStyle &&
               string.Equals(ErrorTitle, other.ErrorTitle, StringComparison.Ordinal) &&
               string.Equals(ErrorMessage, other.ErrorMessage, StringComparison.Ordinal);
    }

    public override int GetHashCode()
    {
        var hc = new HashCode();
        hc.Add(Type);
        hc.Add(Operator);
        hc.Add(Formula1, StringComparer.Ordinal);
        hc.Add(Formula2, StringComparer.Ordinal);
        if (ListOptions is not null)
        {
            hc.Add(ListOptions.Count);
            for (int i = 0; i < ListOptions.Count; i++)
            {
                hc.Add(ListOptions[i], StringComparer.Ordinal);
            }
        }
        hc.Add(AllowBlank);
        hc.Add(ShowDropDown);
        hc.Add(ShowInputMessage);
        hc.Add(InputTitle, StringComparer.Ordinal);
        hc.Add(InputMessage, StringComparer.Ordinal);
        hc.Add(ShowErrorAlert);
        hc.Add(ErrorStyle);
        hc.Add(ErrorTitle, StringComparer.Ordinal);
        hc.Add(ErrorMessage, StringComparer.Ordinal);
        return hc.ToHashCode();
    }

    private static bool SequenceEqual(IReadOnlyList<string>? a, IReadOnlyList<string>? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (!string.Equals(a[i], b[i], StringComparison.Ordinal)) return false;
        }
        return true;
    }

    // ---- Factory helpers ----

    public static SpreadsheetDataValidation List(
        IReadOnlyList<string> options,
        bool allowBlank = true,
        bool showDropDown = true)
    {
        ArgumentNullException.ThrowIfNull(options);
        var copy = new string[options.Count];
        for (int i = 0; i < options.Count; i++)
        {
            copy[i] = options[i] ?? string.Empty;
        }
        return new SpreadsheetDataValidation
        {
            Type = SpreadsheetDataValidationType.List,
            ListOptions = copy,
            AllowBlank = allowBlank,
            ShowDropDown = showDropDown,
        };
    }

    public static SpreadsheetDataValidation ListFromRange(
        string rangeFormula,
        bool allowBlank = true,
        bool showDropDown = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rangeFormula);
        string trimmed = rangeFormula.Trim();
        string normalized = trimmed.StartsWith('=') ? trimmed : "=" + trimmed;
        return new SpreadsheetDataValidation
        {
            Type = SpreadsheetDataValidationType.List,
            Formula1 = normalized,
            AllowBlank = allowBlank,
            ShowDropDown = showDropDown,
        };
    }

    public static SpreadsheetDataValidation WholeNumber(
        SpreadsheetDataValidationOperator op,
        long value1,
        long? value2 = null,
        bool allowBlank = true) => new()
    {
        Type = SpreadsheetDataValidationType.WholeNumber,
        Operator = op,
        Formula1 = value1.ToString(CultureInfo.InvariantCulture),
        Formula2 = value2?.ToString(CultureInfo.InvariantCulture),
        AllowBlank = allowBlank,
    };

    public static SpreadsheetDataValidation WholeNumber(
        SpreadsheetDataValidationOperator op,
        string formula1,
        string? formula2 = null,
        bool allowBlank = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(formula1);
        return new SpreadsheetDataValidation
        {
            Type = SpreadsheetDataValidationType.WholeNumber,
            Operator = op,
            Formula1 = formula1.Trim(),
            Formula2 = string.IsNullOrWhiteSpace(formula2) ? null : formula2.Trim(),
            AllowBlank = allowBlank,
        };
    }

    public static SpreadsheetDataValidation Decimal(
        SpreadsheetDataValidationOperator op,
        double value1,
        double? value2 = null,
        bool allowBlank = true) => new()
    {
        Type = SpreadsheetDataValidationType.Decimal,
        Operator = op,
        Formula1 = value1.ToString("G15", CultureInfo.InvariantCulture),
        Formula2 = value2?.ToString("G15", CultureInfo.InvariantCulture),
        AllowBlank = allowBlank,
    };

    public static SpreadsheetDataValidation Decimal(
        SpreadsheetDataValidationOperator op,
        string formula1,
        string? formula2 = null,
        bool allowBlank = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(formula1);
        return new SpreadsheetDataValidation
        {
            Type = SpreadsheetDataValidationType.Decimal,
            Operator = op,
            Formula1 = formula1.Trim(),
            Formula2 = string.IsNullOrWhiteSpace(formula2) ? null : formula2.Trim(),
            AllowBlank = allowBlank,
        };
    }

    public static SpreadsheetDataValidation Date(
        SpreadsheetDataValidationOperator op,
        DateTime value1,
        DateTime? value2 = null,
        bool allowBlank = true) => new()
    {
        Type = SpreadsheetDataValidationType.Date,
        Operator = op,
        Formula1 = FormatDateBound(value1),
        Formula2 = value2.HasValue ? FormatDateBound(value2.Value) : null,
        AllowBlank = allowBlank,
    };

    public static SpreadsheetDataValidation Date(
        SpreadsheetDataValidationOperator op,
        string formula1,
        string? formula2 = null,
        bool allowBlank = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(formula1);
        return new SpreadsheetDataValidation
        {
            Type = SpreadsheetDataValidationType.Date,
            Operator = op,
            Formula1 = formula1.Trim(),
            Formula2 = string.IsNullOrWhiteSpace(formula2) ? null : formula2.Trim(),
            AllowBlank = allowBlank,
        };
    }

    public static SpreadsheetDataValidation TextLength(
        SpreadsheetDataValidationOperator op,
        int value1,
        int? value2 = null,
        bool allowBlank = true) => new()
    {
        Type = SpreadsheetDataValidationType.TextLength,
        Operator = op,
        Formula1 = value1.ToString(CultureInfo.InvariantCulture),
        Formula2 = value2?.ToString(CultureInfo.InvariantCulture),
        AllowBlank = allowBlank,
    };

    public static SpreadsheetDataValidation TextLength(
        SpreadsheetDataValidationOperator op,
        string formula1,
        string? formula2 = null,
        bool allowBlank = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(formula1);
        return new SpreadsheetDataValidation
        {
            Type = SpreadsheetDataValidationType.TextLength,
            Operator = op,
            Formula1 = formula1.Trim(),
            Formula2 = string.IsNullOrWhiteSpace(formula2) ? null : formula2.Trim(),
            AllowBlank = allowBlank,
        };
    }

    public static SpreadsheetDataValidation CustomFormula(
        string formula,
        bool allowBlank = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(formula);
        string trimmed = formula.Trim();
        return new SpreadsheetDataValidation
        {
            Type = SpreadsheetDataValidationType.CustomFormula,
            Formula1 = trimmed.StartsWith('=') ? trimmed : "=" + trimmed,
            AllowBlank = allowBlank,
        };
    }

    internal static string FormatDateBound(DateTime dt)
        => dt.TimeOfDay == TimeSpan.Zero
            ? dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : dt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
}

/// <summary>Attached data validation rule bound to a normalized cell range on a <see cref="SpreadsheetSheet"/>.</summary>
public sealed record class SpreadsheetDataValidationEntry
{
    public string Id { get; }
    public SpreadsheetRange Range { get; }
    public SpreadsheetDataValidation Rule { get; }
    public int Order { get; }

    public SpreadsheetDataValidationEntry(string id, SpreadsheetRange range, SpreadsheetDataValidation rule, int order)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(rule);
        Id = id;
        Range = range.Normalize();
        Rule = rule;
        Order = order;
    }

    public bool Contains(SpreadsheetAddress address) => Range.Contains(address);

    public bool Contains(int row, int column) => Range.Contains(row, column);

    internal static int CompareDeterministic(SpreadsheetDataValidationEntry a, SpreadsheetDataValidationEntry b)
    {
        int cmp = a.Order.CompareTo(b.Order);
        return cmp != 0 ? cmp : string.CompareOrdinal(a.Id, b.Id);
    }
}

/// <summary>Resolved input prompt displayed when a validated cell is active.</summary>
public readonly record struct SpreadsheetDataValidationPrompt(
    string RuleId,
    string Title,
    string Message);

/// <summary>Single failed data validation rule check for a candidate cell write.</summary>
public sealed record class SpreadsheetDataValidationViolation(
    string SheetId,
    SpreadsheetAddress Address,
    string RuleId,
    SpreadsheetDataValidation Rule,
    SpreadsheetDataValidationErrorStyle Severity,
    string Title,
    string Message,
    string CandidateInput,
    bool ShowAlert);

/// <summary>Aggregated result of validating one or more candidate cell writes.</summary>
public sealed class SpreadsheetDataValidationResult
{
    public static readonly SpreadsheetDataValidationResult Valid = new(Array.Empty<SpreadsheetDataValidationViolation>());

    public IReadOnlyList<SpreadsheetDataValidationViolation> Violations { get; }

    public bool IsValid => Violations.Count == 0;

    public bool IsBlocked { get; }

    public SpreadsheetDataValidationViolation? PrimaryViolation { get; }

    public SpreadsheetDataValidationResult(IReadOnlyList<SpreadsheetDataValidationViolation> violations)
    {
        Violations = violations ?? Array.Empty<SpreadsheetDataValidationViolation>();
        SpreadsheetDataValidationViolation? firstStop = null;
        for (int i = 0; i < Violations.Count; i++)
        {
            if (Violations[i].Severity == SpreadsheetDataValidationErrorStyle.Stop)
            {
                firstStop = Violations[i];
                break;
            }
        }
        IsBlocked = firstStop is not null;
        PrimaryViolation = firstStop ?? (Violations.Count > 0 ? Violations[0] : null);
    }
}

/// <summary>Severity of an OOXML (.xlsx) import/export diagnostic.</summary>
public enum SpreadsheetXlsxDiagnosticSeverity
{
    Warning = 0,
    Error = 1,
}

/// <summary>Explicit diagnostic emitted when importing or exporting OOXML (.xlsx) features such as unsupported data validation rules.</summary>
public sealed record class SpreadsheetXlsxDiagnostic(
    SpreadsheetXlsxDiagnosticSeverity Severity,
    string Code,
    string Message,
    string? SheetName = null,
    string? Reference = null);

/// <summary>Result of importing an OOXML (.xlsx) workbook along with any emitted diagnostics.</summary>
public sealed class SpreadsheetXlsxImportResult
{
    public SpreadsheetWorkbook Workbook { get; }
    public IReadOnlyList<SpreadsheetXlsxDiagnostic> Diagnostics { get; }

    public SpreadsheetXlsxImportResult(SpreadsheetWorkbook workbook, IReadOnlyList<SpreadsheetXlsxDiagnostic> diagnostics)
    {
        Workbook = workbook;
        Diagnostics = diagnostics;
    }
}

/// <summary>Result of exporting an OOXML (.xlsx) workbook along with any emitted diagnostics.</summary>
public sealed class SpreadsheetXlsxExportResult
{
    public byte[] Bytes { get; }
    public IReadOnlyList<SpreadsheetXlsxDiagnostic> Diagnostics { get; }

    public SpreadsheetXlsxExportResult(byte[] bytes, IReadOnlyList<SpreadsheetXlsxDiagnostic> diagnostics)
    {
        Bytes = bytes;
        Diagnostics = diagnostics;
    }
}
