using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AwA.Arc.Spreadsheet;

/// <summary>
/// Pure, NativeAOT-safe evaluator for <see cref="SpreadsheetDataValidation"/> rules.
/// Evaluates candidate literal and formula inputs without mutating the workbook.
/// </summary>
internal static class SpreadsheetDataValidationEvaluator
{
    private const int MaxListRangeItems = 4096;

    public static SpreadsheetDataValidationResult ValidateSingle(
        SpreadsheetWorkbook workbook,
        SpreadsheetSheet sheet,
        SpreadsheetAddress address,
        string? candidateRawInput)
    {
        SpreadsheetAddress anchor = sheet.ResolveAnchor(address.Row, address.Column);
        IReadOnlyList<SpreadsheetDataValidationEntry> entries = sheet.GetDataValidations(anchor);
        if (entries.Count == 0)
        {
            return SpreadsheetDataValidationResult.Valid;
        }

        string raw = candidateRawInput ?? string.Empty;
        SpreadsheetValue candidateValue = EvaluateCandidateValue(workbook, sheet, raw, overrides: null);
        var overrides = new Dictionary<SpreadsheetSheetCellRef, SpreadsheetValue>(1)
        {
            [new SpreadsheetSheetCellRef(sheet.Name, anchor.Row, anchor.Column)] = candidateValue,
        };

        List<SpreadsheetDataValidationViolation>? violations = null;
        for (int i = 0; i < entries.Count; i++)
        {
            SpreadsheetDataValidationEntry entry = entries[i];
            if (!EvaluateEntry(workbook, sheet, anchor, entry, raw, candidateValue, overrides, out string? defaultReason))
            {
                violations ??= new List<SpreadsheetDataValidationViolation>();
                violations.Add(CreateViolation(sheet.Id, anchor, entry, raw, defaultReason));
            }
        }

        return violations is null
            ? SpreadsheetDataValidationResult.Valid
            : new SpreadsheetDataValidationResult(violations);
    }

    public static SpreadsheetDataValidationResult ValidateBatch(
        SpreadsheetWorkbook workbook,
        IReadOnlyList<SpreadsheetCellDelta> deltas)
    {
        if (deltas.Count == 0)
        {
            return SpreadsheetDataValidationResult.Valid;
        }

        // Quick exit when no affected sheet has any validation rules.
        bool anyRules = false;
        for (int i = 0; i < deltas.Count; i++)
        {
            SpreadsheetSheet? s = workbook.GetSheetById(deltas[i].SheetId);
            if (s is not null && s.DataValidations.Count > 0)
            {
                anyRules = true;
                break;
            }
        }
        if (!anyRules)
        {
            return SpreadsheetDataValidationResult.Valid;
        }

        // Phase 1: Seed overrides with non-formula candidate values so formulas in the same batch see sibling values.
        var overrides = new Dictionary<SpreadsheetSheetCellRef, SpreadsheetValue>(deltas.Count);
        var formulaIndices = new List<int>();
        var resolvedDeltas = new List<(SpreadsheetSheet Sheet, SpreadsheetAddress Anchor, string RawInput)>(deltas.Count);

        for (int i = 0; i < deltas.Count; i++)
        {
            SpreadsheetCellDelta d = deltas[i];
            SpreadsheetSheet? sheet = workbook.GetSheetById(d.SheetId);
            if (sheet is null) continue;
            SpreadsheetAddress anchor = sheet.ResolveAnchor(d.Address.Row, d.Address.Column);
            string raw = d.After.RawInput ?? string.Empty;
            int idx = resolvedDeltas.Count;
            resolvedDeltas.Add((sheet, anchor, raw));

            var key = new SpreadsheetSheetCellRef(sheet.Name, anchor.Row, anchor.Column);
            if (raw.Length > 1 && raw[0] == '=')
            {
                formulaIndices.Add(idx);
            }
            else
            {
                overrides[key] = SpreadsheetValue.ParseLiteral(raw);
            }
        }

        // Phase 2: Evaluate candidate formulas in the batch (up to 3 passes for intra-batch dependencies).
        int passes = formulaIndices.Count > 1 ? 3 : 1;
        for (int pass = 0; pass < passes; pass++)
        {
            bool changed = false;
            for (int f = 0; f < formulaIndices.Count; f++)
            {
                (SpreadsheetSheet sheet, SpreadsheetAddress anchor, string raw) = resolvedDeltas[formulaIndices[f]];
                var key = new SpreadsheetSheetCellRef(sheet.Name, anchor.Row, anchor.Column);
                SpreadsheetValue val = EvaluateCandidateValue(workbook, sheet, raw, overrides);
                if (!overrides.TryGetValue(key, out SpreadsheetValue prev) || !prev.Equals(val))
                {
                    overrides[key] = val;
                    changed = true;
                }
            }
            if (!changed) break;
        }

        // Phase 3: Validate every candidate cell against its attached rules in deterministic order.
        List<SpreadsheetDataValidationViolation>? violations = null;
        for (int i = 0; i < resolvedDeltas.Count; i++)
        {
            (SpreadsheetSheet sheet, SpreadsheetAddress anchor, string raw) = resolvedDeltas[i];
            IReadOnlyList<SpreadsheetDataValidationEntry> entries = sheet.GetDataValidations(anchor);
            if (entries.Count == 0) continue;

            var key = new SpreadsheetSheetCellRef(sheet.Name, anchor.Row, anchor.Column);
            SpreadsheetValue candidateValue = overrides.TryGetValue(key, out SpreadsheetValue v)
                ? v
                : SpreadsheetValue.Empty;

            for (int e = 0; e < entries.Count; e++)
            {
                SpreadsheetDataValidationEntry entry = entries[e];
                if (!EvaluateEntry(workbook, sheet, anchor, entry, raw, candidateValue, overrides, out string? defaultReason))
                {
                    violations ??= new List<SpreadsheetDataValidationViolation>();
                    violations.Add(CreateViolation(sheet.Id, anchor, entry, raw, defaultReason));
                }
            }
        }

        return violations is null
            ? SpreadsheetDataValidationResult.Valid
            : new SpreadsheetDataValidationResult(violations);
    }

    public static IReadOnlyList<string> ResolveListOptions(
        SpreadsheetWorkbook workbook,
        SpreadsheetSheet sheet,
        SpreadsheetDataValidation rule,
        IReadOnlyDictionary<SpreadsheetSheetCellRef, SpreadsheetValue>? overrides = null)
    {
        if (rule.ListOptions is { Count: > 0 })
        {
            return rule.ListOptions;
        }

        if (string.IsNullOrWhiteSpace(rule.Formula1))
        {
            return Array.Empty<string>();
        }

        string raw = rule.Formula1.Trim();
        string body = raw.StartsWith('=') ? raw[1..].Trim() : raw;
        if (body.Length == 0) return Array.Empty<string>();

        // Quoted inline list: "Open,In Progress,Done"
        if (body.Length >= 2 && body[0] == '"' && body[^1] == '"')
        {
            return ParseQuotedInlineList(body);
        }

        // Try parsing as a cell or range reference (e.g. A1:A5, $A$1:$A$5, Sheet2!A1:A5, 'My Sheet'!B2:B10)
        FormulaExpr expr = SpreadsheetFormulaParser.Parse("=" + body);
        if (expr is FormulaRangeRefExpr rr)
        {
            SpreadsheetSheet? targetSheet = workbook.GetSheetByName(rr.SheetName ?? sheet.Name);
            if (targetSheet is null) return Array.Empty<string>();
            SpreadsheetRange norm = rr.ToNormalizedRange();
            var list = new List<string>();
            int count = 0;
            for (int r = norm.MinRow; r <= norm.MaxRow && count < MaxListRangeItems; r++)
            {
                for (int c = norm.MinColumn; c <= norm.MaxColumn && count < MaxListRangeItems; c++)
                {
                    count++;
                    SpreadsheetValue v = GetValueWithOverrides(targetSheet, r, c, overrides);
                    if (v.IsEmpty || v.IsError) continue;
                    string text = v.AsRawText();
                    if (text.Length > 0)
                    {
                        list.Add(text);
                    }
                }
            }
            return list;
        }
        if (expr is FormulaCellRefExpr cr)
        {
            SpreadsheetSheet? targetSheet = workbook.GetSheetByName(cr.SheetName ?? sheet.Name);
            if (targetSheet is null) return Array.Empty<string>();
            SpreadsheetValue v = GetValueWithOverrides(targetSheet, cr.Row, cr.Column, overrides);
            if (v.IsEmpty || v.IsError) return Array.Empty<string>();
            string text = v.AsRawText();
            return text.Length > 0 ? [text] : Array.Empty<string>();
        }

        // Fallback: plain unquoted comma-separated values (only if not starting with '=')
        if (!raw.StartsWith('='))
        {
            return SplitInlineCsv(body);
        }

        return Array.Empty<string>();
    }

    internal static List<string> ParseQuotedInlineList(string quoted)
    {
        if (quoted.Length < 2 || quoted[0] != '"' || quoted[^1] != '"')
        {
            return SplitInlineCsv(quoted);
        }
        string inner = quoted[1..^1].Replace("\"\"", "\"", StringComparison.Ordinal);
        return SplitInlineCsv(inner);
    }

    internal static string FormatQuotedInlineList(IReadOnlyList<string> options)
    {
        var sb = new StringBuilder();
        sb.Append('"');
        for (int i = 0; i < options.Count; i++)
        {
            if (i > 0) sb.Append(',');
            string item = options[i] ?? string.Empty;
            for (int c = 0; c < item.Length; c++)
            {
                char ch = item[c];
                if (ch == '"') sb.Append("\"\"");
                else sb.Append(ch);
            }
        }
        sb.Append('"');
        return sb.ToString();
    }

    private static List<string> SplitInlineCsv(string text)
    {
        var items = new List<string>();
        if (text.Length == 0) return items;
        int start = 0;
        for (int i = 0; i <= text.Length; i++)
        {
            if (i == text.Length || text[i] == ',')
            {
                items.Add(text[start..i].Trim());
                start = i + 1;
            }
        }
        return items;
    }

    private static SpreadsheetValue GetValueWithOverrides(
        SpreadsheetSheet sheet,
        int row,
        int column,
        IReadOnlyDictionary<SpreadsheetSheetCellRef, SpreadsheetValue>? overrides)
    {
        SpreadsheetAddress anchor = sheet.ResolveAnchor(row, column);
        if (overrides is not null &&
            overrides.TryGetValue(new SpreadsheetSheetCellRef(sheet.Name, anchor.Row, anchor.Column), out SpreadsheetValue ov))
        {
            return ov;
        }
        return sheet.GetValue(anchor);
    }

    private static SpreadsheetValue EvaluateCandidateValue(
        SpreadsheetWorkbook workbook,
        SpreadsheetSheet sheet,
        string rawInput,
        IReadOnlyDictionary<SpreadsheetSheetCellRef, SpreadsheetValue>? overrides)
    {
        if (string.IsNullOrEmpty(rawInput))
        {
            return SpreadsheetValue.Empty;
        }
        if (rawInput.Length > 1 && rawInput[0] == '=')
        {
            FormulaExpr ast = SpreadsheetFormulaParser.Parse(rawInput);
            var ctx = new FormulaEvalContext(workbook, sheet.Name, workbook.TodayProvider, overrides);
            return ctx.Evaluate(ast);
        }
        return SpreadsheetValue.ParseLiteral(rawInput);
    }

    private static bool EvaluateEntry(
        SpreadsheetWorkbook workbook,
        SpreadsheetSheet sheet,
        SpreadsheetAddress anchor,
        SpreadsheetDataValidationEntry entry,
        string rawInput,
        SpreadsheetValue candidateValue,
        IReadOnlyDictionary<SpreadsheetSheetCellRef, SpreadsheetValue> overrides,
        out string? defaultReason)
    {
        SpreadsheetDataValidation rule = entry.Rule;
        defaultReason = null;

        bool isBlank = string.IsNullOrEmpty(rawInput);
        if (isBlank)
        {
            if (rule.AllowBlank) return true;
            defaultReason = "Blank values are not allowed.";
            return false;
        }

        int dRow = anchor.Row - entry.Range.MinRow;
        int dCol = anchor.Column - entry.Range.MinColumn;

        return rule.Type switch
        {
            SpreadsheetDataValidationType.List =>
                EvaluateList(workbook, sheet, rule, candidateValue, overrides, out defaultReason),

            SpreadsheetDataValidationType.WholeNumber =>
                EvaluateWholeNumber(workbook, sheet, rule, candidateValue, dRow, dCol, overrides, out defaultReason),

            SpreadsheetDataValidationType.Decimal =>
                EvaluateDecimal(workbook, sheet, rule, candidateValue, dRow, dCol, overrides, out defaultReason),

            SpreadsheetDataValidationType.Date =>
                EvaluateDate(workbook, sheet, rule, candidateValue, dRow, dCol, overrides, out defaultReason),

            SpreadsheetDataValidationType.TextLength =>
                EvaluateTextLength(workbook, sheet, rule, candidateValue, dRow, dCol, overrides, out defaultReason),

            SpreadsheetDataValidationType.CustomFormula =>
                EvaluateCustomFormula(workbook, sheet, rule, dRow, dCol, overrides, out defaultReason),

            _ => true,
        };
    }

    private static bool EvaluateList(
        SpreadsheetWorkbook workbook,
        SpreadsheetSheet sheet,
        SpreadsheetDataValidation rule,
        SpreadsheetValue candidateValue,
        IReadOnlyDictionary<SpreadsheetSheetCellRef, SpreadsheetValue> overrides,
        out string? reason)
    {
        reason = null;
        if (candidateValue.IsError)
        {
            reason = "Value must match one of the allowed list items.";
            return false;
        }

        IReadOnlyList<string> options = ResolveListOptions(workbook, sheet, rule, overrides);
        string candidateText = candidateValue.AsRawText();
        for (int i = 0; i < options.Count; i++)
        {
            if (string.Equals(candidateText, options[i], StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        reason = options.Count > 0 && options.Count <= 6
            ? $"Value must be one of: {string.Join(", ", options)}."
            : "Value must match one of the allowed list items.";
        return false;
    }

    private static bool EvaluateWholeNumber(
        SpreadsheetWorkbook workbook,
        SpreadsheetSheet sheet,
        SpreadsheetDataValidation rule,
        SpreadsheetValue candidateValue,
        int dRow,
        int dCol,
        IReadOnlyDictionary<SpreadsheetSheetCellRef, SpreadsheetValue> overrides,
        out string? reason)
    {
        reason = null;
        if (candidateValue.Kind != SpreadsheetValueKind.Number ||
            !double.IsFinite(candidateValue.Number) ||
            candidateValue.Number % 1.0 != 0.0)
        {
            reason = "Value must be a whole number.";
            return false;
        }

        if (!TryResolveNumericBounds(workbook, sheet, rule, dRow, dCol, overrides, out double b1, out double b2))
        {
            reason = "Validation rule bounds could not be evaluated.";
            return false;
        }

        if (CompareOperator(candidateValue.Number, rule.Operator, b1, b2))
        {
            return true;
        }

        reason = FormatOperatorReason("Value must be a whole number", rule.Operator,
            b1.ToString("G15", CultureInfo.InvariantCulture),
            b2.ToString("G15", CultureInfo.InvariantCulture));
        return false;
    }

    private static bool EvaluateDecimal(
        SpreadsheetWorkbook workbook,
        SpreadsheetSheet sheet,
        SpreadsheetDataValidation rule,
        SpreadsheetValue candidateValue,
        int dRow,
        int dCol,
        IReadOnlyDictionary<SpreadsheetSheetCellRef, SpreadsheetValue> overrides,
        out string? reason)
    {
        reason = null;
        if (candidateValue.Kind != SpreadsheetValueKind.Number || !double.IsFinite(candidateValue.Number))
        {
            reason = "Value must be a decimal number.";
            return false;
        }

        if (!TryResolveNumericBounds(workbook, sheet, rule, dRow, dCol, overrides, out double b1, out double b2))
        {
            reason = "Validation rule bounds could not be evaluated.";
            return false;
        }

        if (CompareOperator(candidateValue.Number, rule.Operator, b1, b2))
        {
            return true;
        }

        reason = FormatOperatorReason("Value must be a number", rule.Operator,
            b1.ToString("G15", CultureInfo.InvariantCulture),
            b2.ToString("G15", CultureInfo.InvariantCulture));
        return false;
    }

    private static bool EvaluateDate(
        SpreadsheetWorkbook workbook,
        SpreadsheetSheet sheet,
        SpreadsheetDataValidation rule,
        SpreadsheetValue candidateValue,
        int dRow,
        int dCol,
        IReadOnlyDictionary<SpreadsheetSheetCellRef, SpreadsheetValue> overrides,
        out string? reason)
    {
        reason = null;
        if (candidateValue.Kind != SpreadsheetValueKind.Date || !double.IsFinite(candidateValue.Number))
        {
            reason = "Value must be a valid date.";
            return false;
        }

        if (!TryResolveDateBound(workbook, sheet, rule.Formula1, dRow, dCol, overrides, out double b1))
        {
            reason = "Validation date bound could not be evaluated.";
            return false;
        }

        double b2 = 0.0;
        if (rule.RequiresSecondFormula && !TryResolveDateBound(workbook, sheet, rule.Formula2, dRow, dCol, overrides, out b2))
        {
            reason = "Validation date upper bound could not be evaluated.";
            return false;
        }

        if (CompareOperator(candidateValue.Number, rule.Operator, b1, b2))
        {
            return true;
        }

        string d1Text = SpreadsheetDataValidation.FormatDateBound(SpreadsheetValue.ExcelEpoch.AddDays(b1));
        string d2Text = SpreadsheetDataValidation.FormatDateBound(SpreadsheetValue.ExcelEpoch.AddDays(b2));
        reason = FormatOperatorReason("Value must be a date", rule.Operator, d1Text, d2Text);
        return false;
    }

    private static bool EvaluateTextLength(
        SpreadsheetWorkbook workbook,
        SpreadsheetSheet sheet,
        SpreadsheetDataValidation rule,
        SpreadsheetValue candidateValue,
        int dRow,
        int dCol,
        IReadOnlyDictionary<SpreadsheetSheetCellRef, SpreadsheetValue> overrides,
        out string? reason)
    {
        reason = null;
        if (candidateValue.IsError)
        {
            reason = "Text length validation failed for error value.";
            return false;
        }

        int length = candidateValue.Kind == SpreadsheetValueKind.Text
            ? (candidateValue.Text?.Length ?? 0)
            : candidateValue.AsRawText().Length;

        if (!TryResolveNumericBounds(workbook, sheet, rule, dRow, dCol, overrides, out double b1, out double b2))
        {
            reason = "Validation text length bounds could not be evaluated.";
            return false;
        }

        if (CompareOperator(length, rule.Operator, b1, b2))
        {
            return true;
        }

        reason = FormatOperatorReason("Text length must be", rule.Operator,
            b1.ToString("G15", CultureInfo.InvariantCulture) + " characters",
            b2.ToString("G15", CultureInfo.InvariantCulture) + " characters");
        return false;
    }

    private static bool EvaluateCustomFormula(
        SpreadsheetWorkbook workbook,
        SpreadsheetSheet sheet,
        SpreadsheetDataValidation rule,
        int dRow,
        int dCol,
        IReadOnlyDictionary<SpreadsheetSheetCellRef, SpreadsheetValue> overrides,
        out string? reason)
    {
        reason = null;
        if (string.IsNullOrWhiteSpace(rule.Formula1))
        {
            reason = "Custom validation formula is empty.";
            return false;
        }

        string normalized = rule.Formula1.Trim();
        if (!normalized.StartsWith('=')) normalized = "=" + normalized;
        string shifted = (dRow != 0 || dCol != 0)
            ? SpreadsheetFormulaParser.ShiftFormula(normalized, dRow, dCol)
            : normalized;

        FormulaExpr ast = SpreadsheetFormulaParser.Parse(shifted);
        var ctx = new FormulaEvalContext(workbook, sheet.Name, workbook.TodayProvider, overrides);
        SpreadsheetValue res = ctx.Evaluate(ast);

        bool passed = res.Kind switch
        {
            SpreadsheetValueKind.Boolean => res.Bool,
            SpreadsheetValueKind.Number or SpreadsheetValueKind.Date => res.Number != 0.0,
            _ => false,
        };

        if (!passed)
        {
            reason = $"Value does not satisfy custom rule {shifted}.";
        }
        return passed;
    }

    private static bool TryResolveNumericBounds(
        SpreadsheetWorkbook workbook,
        SpreadsheetSheet sheet,
        SpreadsheetDataValidation rule,
        int dRow,
        int dCol,
        IReadOnlyDictionary<SpreadsheetSheetCellRef, SpreadsheetValue> overrides,
        out double b1,
        out double b2)
    {
        b2 = 0.0;
        if (!TryResolveNumericBound(workbook, sheet, rule.Formula1, dRow, dCol, overrides, out b1))
        {
            return false;
        }
        if (rule.RequiresSecondFormula &&
            !TryResolveNumericBound(workbook, sheet, rule.Formula2, dRow, dCol, overrides, out b2))
        {
            return false;
        }
        return true;
    }

    private static bool TryResolveNumericBound(
        SpreadsheetWorkbook workbook,
        SpreadsheetSheet sheet,
        string? rawFormula,
        int dRow,
        int dCol,
        IReadOnlyDictionary<SpreadsheetSheetCellRef, SpreadsheetValue> overrides,
        out double result)
    {
        result = 0.0;
        if (string.IsNullOrWhiteSpace(rawFormula)) return false;
        string trimmed = rawFormula.Trim();

        if (!trimmed.StartsWith('=') &&
            double.TryParse(trimmed, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out double literal) &&
            double.IsFinite(literal))
        {
            result = literal;
            return true;
        }

        string formula = trimmed.StartsWith('=') ? trimmed : "=" + trimmed;
        if (dRow != 0 || dCol != 0)
        {
            formula = SpreadsheetFormulaParser.ShiftFormula(formula, dRow, dCol);
        }

        FormulaExpr ast = SpreadsheetFormulaParser.Parse(formula);
        var ctx = new FormulaEvalContext(workbook, sheet.Name, workbook.TodayProvider, overrides);
        SpreadsheetValue val = ctx.Evaluate(ast);
        if (val.IsError || !val.TryAsStrictNumber(out double num) || !double.IsFinite(num))
        {
            return false;
        }
        result = num;
        return true;
    }

    private static bool TryResolveDateBound(
        SpreadsheetWorkbook workbook,
        SpreadsheetSheet sheet,
        string? rawFormula,
        int dRow,
        int dCol,
        IReadOnlyDictionary<SpreadsheetSheetCellRef, SpreadsheetValue> overrides,
        out double serialDate)
    {
        serialDate = 0.0;
        if (string.IsNullOrWhiteSpace(rawFormula)) return false;
        string trimmed = rawFormula.Trim();

        if (!trimmed.StartsWith('='))
        {
            if (TryParseDateLiteral(trimmed, out DateTime dt))
            {
                serialDate = (dt - SpreadsheetValue.ExcelEpoch).TotalDays;
                return true;
            }
            if (double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out double serial) &&
                double.IsFinite(serial))
            {
                serialDate = serial;
                return true;
            }
        }

        string formula = trimmed.StartsWith('=') ? trimmed : "=" + trimmed;
        if (dRow != 0 || dCol != 0)
        {
            formula = SpreadsheetFormulaParser.ShiftFormula(formula, dRow, dCol);
        }

        FormulaExpr ast = SpreadsheetFormulaParser.Parse(formula);
        var ctx = new FormulaEvalContext(workbook, sheet.Name, workbook.TodayProvider, overrides);
        SpreadsheetValue val = ctx.Evaluate(ast);
        if (val.Kind is SpreadsheetValueKind.Date or SpreadsheetValueKind.Number && double.IsFinite(val.Number))
        {
            serialDate = val.Number;
            return true;
        }
        if (val.Kind == SpreadsheetValueKind.Text && val.Text is not null && TryParseDateLiteral(val.Text.Trim(), out DateTime parsed))
        {
            serialDate = (parsed - SpreadsheetValue.ExcelEpoch).TotalDays;
            return true;
        }
        return false;
    }

    internal static bool TryParseDateLiteral(string text, out DateTime dt)
    {
        if (DateTime.TryParseExact(
                text,
                ["yyyy-MM-dd", "yyyy/MM/dd", "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss"],
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out dt))
        {
            return true;
        }
        dt = default;
        return false;
    }

    private static bool CompareOperator(double value, SpreadsheetDataValidationOperator op, double b1, double b2)
        => op switch
        {
            SpreadsheetDataValidationOperator.Between => value >= b1 && value <= b2,
            SpreadsheetDataValidationOperator.NotBetween => value < b1 || value > b2,
            SpreadsheetDataValidationOperator.Equal => value == b1,
            SpreadsheetDataValidationOperator.NotEqual => value != b1,
            SpreadsheetDataValidationOperator.GreaterThan => value > b1,
            SpreadsheetDataValidationOperator.LessThan => value < b1,
            SpreadsheetDataValidationOperator.GreaterThanOrEqual => value >= b1,
            SpreadsheetDataValidationOperator.LessThanOrEqual => value <= b1,
            _ => false,
        };

    private static string FormatOperatorReason(string prefix, SpreadsheetDataValidationOperator op, string b1, string b2)
        => op switch
        {
            SpreadsheetDataValidationOperator.Between => $"{prefix} between {b1} and {b2}.",
            SpreadsheetDataValidationOperator.NotBetween => $"{prefix} not between {b1} and {b2}.",
            SpreadsheetDataValidationOperator.Equal => $"{prefix} equal to {b1}.",
            SpreadsheetDataValidationOperator.NotEqual => $"{prefix} not equal to {b1}.",
            SpreadsheetDataValidationOperator.GreaterThan => $"{prefix} greater than {b1}.",
            SpreadsheetDataValidationOperator.LessThan => $"{prefix} less than {b1}.",
            SpreadsheetDataValidationOperator.GreaterThanOrEqual => $"{prefix} greater than or equal to {b1}.",
            SpreadsheetDataValidationOperator.LessThanOrEqual => $"{prefix} less than or equal to {b1}.",
            _ => $"{prefix}.",
        };

    private static SpreadsheetDataValidationViolation CreateViolation(
        string sheetId,
        SpreadsheetAddress address,
        SpreadsheetDataValidationEntry entry,
        string candidateInput,
        string? defaultReason)
    {
        SpreadsheetDataValidation rule = entry.Rule;
        string title = !string.IsNullOrWhiteSpace(rule.ErrorTitle)
            ? rule.ErrorTitle
            : rule.ErrorStyle switch
            {
                SpreadsheetDataValidationErrorStyle.Warning => "Validation warning",
                SpreadsheetDataValidationErrorStyle.Info => "Validation notice",
                _ => "Invalid value",
            };
        string message = !string.IsNullOrWhiteSpace(rule.ErrorMessage)
            ? rule.ErrorMessage
            : (defaultReason ?? "The entered value does not satisfy the cell's data validation rule.");

        return new SpreadsheetDataValidationViolation(
            sheetId,
            address,
            entry.Id,
            rule,
            rule.ErrorStyle,
            title,
            message,
            candidateInput,
            rule.ShowErrorAlert);
    }
}
