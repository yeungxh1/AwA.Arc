using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc.Spreadsheet;

/// <summary>Evaluation context passed into AST evaluator and built-in Excel-compatible functions.</summary>
internal sealed class FormulaEvalContext
{
    public const int MaxSteps = 50_000;
    public const long MaxDenseRangeScan = 16_384;

    private readonly SpreadsheetWorkbook _workbook;
    private readonly string _currentSheetName;
    private readonly Func<DateTime> _todayProvider;
    private readonly IReadOnlyDictionary<SpreadsheetSheetCellRef, SpreadsheetValue>? _overrides;
    private int _steps;

    public FormulaEvalContext(
        SpreadsheetWorkbook workbook,
        string currentSheetName,
        Func<DateTime> todayProvider,
        IReadOnlyDictionary<SpreadsheetSheetCellRef, SpreadsheetValue>? overrides = null)
    {
        _workbook = workbook;
        _currentSheetName = currentSheetName;
        _todayProvider = todayProvider;
        _overrides = overrides;
    }

    public SpreadsheetValue GetCellValue(SpreadsheetSheet sheet, int row, int column)
    {
        SpreadsheetAddress anchor = sheet.ResolveAnchor(row, column);
        if (_overrides is not null &&
            _overrides.TryGetValue(new SpreadsheetSheetCellRef(sheet.Name, anchor.Row, anchor.Column), out SpreadsheetValue ov))
        {
            return ov;
        }
        return sheet.GetValue(anchor);
    }

    public SpreadsheetSheet? ResolveSheet(string? sheetName)
        => _workbook.GetSheetByName(sheetName ?? _currentSheetName);

    public DateTime Today() => _todayProvider().Date;

    public bool TickStep() => ++_steps <= MaxSteps;

    public SpreadsheetValue Evaluate(FormulaExpr expr)
    {
        if (!TickStep())
        {
            return SpreadsheetValue.FromError(SpreadsheetErrorKind.Error, "Formula execution limit exceeded.");
        }

        switch (expr)
        {
            case FormulaNumberExpr num:
                return SpreadsheetValue.FromNumber(num.Value);

            case FormulaStringExpr str:
                return SpreadsheetValue.FromText(str.Value);

            case FormulaBoolExpr b:
                return SpreadsheetValue.FromBool(b.Value);

            case FormulaErrorExpr err:
                return SpreadsheetValue.FromError(err.Kind);

            case FormulaEmptyArgExpr:
                return SpreadsheetValue.Empty;

            case FormulaCellRefExpr cell:
            {
                SpreadsheetSheet? sheet = ResolveSheet(cell.SheetName);
                if (sheet is null) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Ref);
                return GetCellValue(sheet, cell.Row, cell.Column);
            }

            case FormulaRangeRefExpr:
                // Standalone range outside an aggregate/lookup function yields #VALUE!
                return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);

            case FormulaUnaryExpr unary:
            {
                SpreadsheetValue operand = Evaluate(unary.Operand);
                if (operand.IsError) return operand;
                if (!operand.TryAsNumber(out double val, coerceBool: true, coerceText: true))
                {
                    return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
                }
                return unary.Op switch
                {
                    FormulaUnaryOp.Plus => SpreadsheetValue.FromNumber(val),
                    FormulaUnaryOp.Negate => SpreadsheetValue.FromNumber(-val),
                    FormulaUnaryOp.Percent => SpreadsheetValue.FromNumber(val / 100.0),
                    _ => SpreadsheetValue.FromError(SpreadsheetErrorKind.Error),
                };
            }

            case FormulaBinaryExpr bin:
                return EvaluateBinary(bin);

            case FormulaFunctionCallExpr call:
                return SpreadsheetFormulaFunctions.Invoke(call.Name, call.Arguments, this);

            default:
                return SpreadsheetValue.FromError(SpreadsheetErrorKind.Error);
        }
    }

    private SpreadsheetValue EvaluateBinary(FormulaBinaryExpr bin)
    {
        SpreadsheetValue left = Evaluate(bin.Left);
        if (left.IsError) return left;
        SpreadsheetValue right = Evaluate(bin.Right);
        if (right.IsError) return right;

        switch (bin.Op)
        {
            case FormulaBinaryOp.Concat:
                return SpreadsheetValue.FromText(left.AsRawText() + right.AsRawText());

            case FormulaBinaryOp.Equal:
                return SpreadsheetValue.FromBool(SpreadsheetValue.Compare(left, right) == 0);
            case FormulaBinaryOp.NotEqual:
                return SpreadsheetValue.FromBool(SpreadsheetValue.Compare(left, right) != 0);
            case FormulaBinaryOp.Less:
                return SpreadsheetValue.FromBool(SpreadsheetValue.Compare(left, right) < 0);
            case FormulaBinaryOp.LessOrEqual:
                return SpreadsheetValue.FromBool(SpreadsheetValue.Compare(left, right) <= 0);
            case FormulaBinaryOp.Greater:
                return SpreadsheetValue.FromBool(SpreadsheetValue.Compare(left, right) > 0);
            case FormulaBinaryOp.GreaterOrEqual:
                return SpreadsheetValue.FromBool(SpreadsheetValue.Compare(left, right) >= 0);

            case FormulaBinaryOp.Add:
            case FormulaBinaryOp.Subtract:
            case FormulaBinaryOp.Multiply:
            case FormulaBinaryOp.Divide:
            case FormulaBinaryOp.Power:
            {
                if (!left.TryAsNumber(out double a, coerceBool: true, coerceText: true) ||
                    !right.TryAsNumber(out double b, coerceBool: true, coerceText: true))
                {
                    return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
                }
                return bin.Op switch
                {
                    FormulaBinaryOp.Add => SpreadsheetValue.FromNumber(a + b),
                    FormulaBinaryOp.Subtract => SpreadsheetValue.FromNumber(a - b),
                    FormulaBinaryOp.Multiply => SpreadsheetValue.FromNumber(a * b),
                    FormulaBinaryOp.Divide => b == 0.0
                        ? SpreadsheetValue.FromError(SpreadsheetErrorKind.Div0)
                        : SpreadsheetValue.FromNumber(a / b),
                    FormulaBinaryOp.Power => SpreadsheetValue.FromNumber(Math.Pow(a, b)),
                    _ => SpreadsheetValue.FromError(SpreadsheetErrorKind.Error),
                };
            }

            default:
                return SpreadsheetValue.FromError(SpreadsheetErrorKind.Error);
        }
    }

    public bool TryResolveRange(FormulaExpr expr, out SpreadsheetSheet sheet, out SpreadsheetRange range, out SpreadsheetErrorKind error)
    {
        range = default;
        error = SpreadsheetErrorKind.None;
        if (expr is FormulaRangeRefExpr rr)
        {
            SpreadsheetSheet? s = ResolveSheet(rr.SheetName);
            if (s is null)
            {
                sheet = null!;
                error = SpreadsheetErrorKind.Ref;
                return false;
            }
            sheet = s;
            range = rr.ToNormalizedRange();
            return true;
        }
        if (expr is FormulaCellRefExpr cr)
        {
            SpreadsheetSheet? s = ResolveSheet(cr.SheetName);
            if (s is null)
            {
                sheet = null!;
                error = SpreadsheetErrorKind.Ref;
                return false;
            }
            sheet = s;
            var addr = new SpreadsheetAddress(cr.Row, cr.Column);
            range = new SpreadsheetRange(addr, addr);
            return true;
        }
        sheet = null!;
        error = SpreadsheetErrorKind.Value;
        return false;
    }

    /// <summary>Iterates values across a range (using sparse enumeration automatically for very large ranges).</summary>
    public bool ForEachInRange(FormulaRangeRefExpr rr, Action<SpreadsheetValue> visitor, out SpreadsheetErrorKind error)
    {
        SpreadsheetSheet? sheet = ResolveSheet(rr.SheetName);
        if (sheet is null)
        {
            error = SpreadsheetErrorKind.Ref;
            return false;
        }
        SpreadsheetRange norm = rr.ToNormalizedRange();
        error = SpreadsheetErrorKind.None;
        if (norm.CellCount <= MaxDenseRangeScan)
        {
            for (int r = norm.MinRow; r <= norm.MaxRow; r++)
            {
                for (int c = norm.MinColumn; c <= norm.MaxColumn; c++)
                {
                    if (!TickStep())
                    {
                        error = SpreadsheetErrorKind.Error;
                        return false;
                    }
                    visitor(GetCellValue(sheet, r, c));
                }
            }
        }
        else
        {
            HashSet<SpreadsheetAddress>? visitedOverrides = null;
            foreach (KeyValuePair<SpreadsheetAddress, SpreadsheetCell> pair in sheet.EnumerateCellsInRange(norm))
            {
                if (!TickStep())
                {
                    error = SpreadsheetErrorKind.Error;
                    return false;
                }
                if (_overrides is not null &&
                    _overrides.TryGetValue(new SpreadsheetSheetCellRef(sheet.Name, pair.Key.Row, pair.Key.Column), out SpreadsheetValue ov))
                {
                    visitedOverrides ??= new HashSet<SpreadsheetAddress>();
                    visitedOverrides.Add(pair.Key);
                    visitor(ov);
                }
                else
                {
                    visitor(pair.Value.Value);
                }
            }
            if (_overrides is not null)
            {
                foreach (KeyValuePair<SpreadsheetSheetCellRef, SpreadsheetValue> kv in _overrides)
                {
                    if (!string.Equals(kv.Key.SheetName, sheet.Name, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!norm.Contains(kv.Key.Address)) continue;
                    if (visitedOverrides is not null && visitedOverrides.Contains(kv.Key.Address)) continue;
                    if (!TickStep())
                    {
                        error = SpreadsheetErrorKind.Error;
                        return false;
                    }
                    visitor(kv.Value);
                }
            }
        }
        return true;
    }
}

/// <summary>Zero-reflection built-in Excel-compatible formula function library.</summary>
internal static class SpreadsheetFormulaFunctions
{
    public static SpreadsheetValue Invoke(string rawName, IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        string name = rawName.ToUpperInvariant();
        return name switch
        {
            "SUM" => Sum(args, ctx),
            "AVERAGE" or "AVG" => Average(args, ctx),
            "MIN" => MinMax(args, ctx, isMax: false),
            "MAX" => MinMax(args, ctx, isMax: true),
            "COUNT" => Count(args, ctx),
            "COUNTA" => CountA(args, ctx),
            "COUNTIF" => CountIf(args, ctx),
            "SUMIF" => SumIf(args, ctx),

            "IF" => If(args, ctx),
            "IFERROR" => IfError(args, ctx),
            "AND" => AndOr(args, ctx, isAnd: true),
            "OR" => AndOr(args, ctx, isAnd: false),
            "NOT" => Not(args, ctx),
            "COALESCE" => Coalesce(args, ctx),

            "ABS" => MathUnary(args, ctx, Math.Abs),
            "ROUND" => Round(args, ctx),
            "FLOOR" => FloorCeil(args, ctx, isCeil: false),
            "CEIL" or "CEILING" => FloorCeil(args, ctx, isCeil: true),
            "MOD" => Mod(args, ctx),
            "SQRT" => Sqrt(args, ctx),
            "POW" or "POWER" => Pow(args, ctx),

            "CONCAT" or "CONCATENATE" => Concat(args, ctx),
            "LEN" => Len(args, ctx),
            "UPPER" => TextTransform(args, ctx, static s => s.ToUpperInvariant()),
            "LOWER" => TextTransform(args, ctx, static s => s.ToLowerInvariant()),
            "TRIM" => TextTransform(args, ctx, TrimExcel),
            "LEFT" => LeftRight(args, ctx, isRight: false),
            "RIGHT" => LeftRight(args, ctx, isRight: true),
            "MID" => Mid(args, ctx),

            "VLOOKUP" => VHLookup(args, ctx, vertical: true),
            "HLOOKUP" => VHLookup(args, ctx, vertical: false),
            "INDEX" => Index(args, ctx),
            "MATCH" => Match(args, ctx),

            "TODAY" => Today(args, ctx),

            _ => SpreadsheetValue.FromError(SpreadsheetErrorKind.Name, $"Unknown function: {rawName}"),
        };
    }

    private static SpreadsheetValue Sum(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        double sum = 0.0;
        SpreadsheetErrorKind firstErr = SpreadsheetErrorKind.None;

        void Accum(SpreadsheetValue v, bool fromArg)
        {
            if (firstErr != SpreadsheetErrorKind.None) return;
            if (v.IsError) { firstErr = v.Error.Kind; return; }
            if (v.TryAsStrictNumber(out double n)) sum += n;
            else if (fromArg && v.Kind is SpreadsheetValueKind.Boolean or SpreadsheetValueKind.Text)
            {
                if (v.TryAsNumber(out double coerced, coerceBool: true, coerceText: true)) sum += coerced;
                else firstErr = SpreadsheetErrorKind.Value;
            }
        }

        for (int i = 0; i < args.Count; i++)
        {
            if (args[i] is FormulaRangeRefExpr rr)
            {
                if (!ctx.ForEachInRange(rr, v => Accum(v, false), out SpreadsheetErrorKind err))
                {
                    return SpreadsheetValue.FromError(err);
                }
            }
            else if (args[i] is FormulaCellRefExpr)
            {
                Accum(ctx.Evaluate(args[i]), false);
            }
            else if (args[i] is not FormulaEmptyArgExpr)
            {
                Accum(ctx.Evaluate(args[i]), true);
            }
            if (firstErr != SpreadsheetErrorKind.None) return SpreadsheetValue.FromError(firstErr);
        }
        return SpreadsheetValue.FromNumber(sum);
    }

    private static SpreadsheetValue Average(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        double sum = 0.0;
        long count = 0;
        SpreadsheetErrorKind firstErr = SpreadsheetErrorKind.None;

        void Accum(SpreadsheetValue v, bool fromArg)
        {
            if (firstErr != SpreadsheetErrorKind.None) return;
            if (v.IsError) { firstErr = v.Error.Kind; return; }
            if (v.TryAsStrictNumber(out double n)) { sum += n; count++; }
            else if (fromArg && v.Kind is SpreadsheetValueKind.Boolean or SpreadsheetValueKind.Text)
            {
                if (v.TryAsNumber(out double coerced, coerceBool: true, coerceText: true)) { sum += coerced; count++; }
                else firstErr = SpreadsheetErrorKind.Value;
            }
        }

        for (int i = 0; i < args.Count; i++)
        {
            if (args[i] is FormulaRangeRefExpr rr)
            {
                if (!ctx.ForEachInRange(rr, v => Accum(v, false), out SpreadsheetErrorKind err))
                {
                    return SpreadsheetValue.FromError(err);
                }
            }
            else if (args[i] is FormulaCellRefExpr)
            {
                Accum(ctx.Evaluate(args[i]), false);
            }
            else if (args[i] is not FormulaEmptyArgExpr)
            {
                Accum(ctx.Evaluate(args[i]), true);
            }
            if (firstErr != SpreadsheetErrorKind.None) return SpreadsheetValue.FromError(firstErr);
        }
        return count == 0
            ? SpreadsheetValue.FromError(SpreadsheetErrorKind.Div0)
            : SpreadsheetValue.FromNumber(sum / count);
    }

    private static SpreadsheetValue MinMax(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx, bool isMax)
    {
        bool hasVal = false;
        double best = 0.0;
        SpreadsheetErrorKind firstErr = SpreadsheetErrorKind.None;

        void Accum(SpreadsheetValue v, bool fromArg)
        {
            if (firstErr != SpreadsheetErrorKind.None) return;
            if (v.IsError) { firstErr = v.Error.Kind; return; }
            double n;
            if (v.TryAsStrictNumber(out n))
            {
            }
            else if (fromArg && v.Kind is SpreadsheetValueKind.Boolean or SpreadsheetValueKind.Text)
            {
                if (!v.TryAsNumber(out n, coerceBool: true, coerceText: true))
                {
                    firstErr = SpreadsheetErrorKind.Value;
                    return;
                }
            }
            else
            {
                return;
            }
            if (!hasVal || (isMax ? n > best : n < best))
            {
                best = n;
                hasVal = true;
            }
        }

        for (int i = 0; i < args.Count; i++)
        {
            if (args[i] is FormulaRangeRefExpr rr)
            {
                if (!ctx.ForEachInRange(rr, v => Accum(v, false), out SpreadsheetErrorKind err))
                {
                    return SpreadsheetValue.FromError(err);
                }
            }
            else if (args[i] is FormulaCellRefExpr)
            {
                Accum(ctx.Evaluate(args[i]), false);
            }
            else if (args[i] is not FormulaEmptyArgExpr)
            {
                Accum(ctx.Evaluate(args[i]), true);
            }
            if (firstErr != SpreadsheetErrorKind.None) return SpreadsheetValue.FromError(firstErr);
        }
        return hasVal ? SpreadsheetValue.FromNumber(best) : SpreadsheetValue.FromNumber(0.0);
    }

    private static SpreadsheetValue Count(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        long count = 0;
        for (int i = 0; i < args.Count; i++)
        {
            if (args[i] is FormulaRangeRefExpr rr)
            {
                if (!ctx.ForEachInRange(rr, v =>
                {
                    if (v.IsNumeric) count++;
                }, out SpreadsheetErrorKind err))
                {
                    return SpreadsheetValue.FromError(err);
                }
            }
            else if (args[i] is FormulaCellRefExpr)
            {
                if (ctx.Evaluate(args[i]).IsNumeric) count++;
            }
            else if (args[i] is not FormulaEmptyArgExpr)
            {
                SpreadsheetValue v = ctx.Evaluate(args[i]);
                if (v.IsNumeric || (v.Kind == SpreadsheetValueKind.Text && v.TryAsNumber(out _, coerceBool: false, coerceText: true)) || v.Kind == SpreadsheetValueKind.Boolean)
                {
                    count++;
                }
            }
        }
        return SpreadsheetValue.FromNumber(count);
    }

    private static SpreadsheetValue CountA(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        long count = 0;
        for (int i = 0; i < args.Count; i++)
        {
            if (args[i] is FormulaRangeRefExpr rr)
            {
                if (!ctx.ForEachInRange(rr, v =>
                {
                    if (!v.IsEmpty) count++;
                }, out SpreadsheetErrorKind err))
                {
                    return SpreadsheetValue.FromError(err);
                }
            }
            else if (args[i] is not FormulaEmptyArgExpr)
            {
                if (!ctx.Evaluate(args[i]).IsEmpty) count++;
            }
        }
        return SpreadsheetValue.FromNumber(count);
    }

    private static SpreadsheetValue CountIf(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        if (args.Count < 2) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        if (!ctx.TryResolveRange(args[0], out SpreadsheetSheet sheet, out SpreadsheetRange range, out SpreadsheetErrorKind err))
        {
            return SpreadsheetValue.FromError(err);
        }
        SpreadsheetValue criteriaVal = ctx.Evaluate(args[1]);
        if (criteriaVal.IsError) return criteriaVal;
        var matcher = CriteriaMatcher.Create(criteriaVal);

        long count = 0;
        if (range.CellCount <= FormulaEvalContext.MaxDenseRangeScan)
        {
            for (int r = range.MinRow; r <= range.MaxRow; r++)
            {
                for (int c = range.MinColumn; c <= range.MaxColumn; c++)
                {
                    if (!ctx.TickStep()) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Error);
                    if (matcher.Matches(ctx.GetCellValue(sheet, r, c))) count++;
                }
            }
        }
        else
        {
            long visited = 0;
            foreach (KeyValuePair<SpreadsheetAddress, SpreadsheetCell> pair in sheet.EnumerateCellsInRange(range))
            {
                if (!ctx.TickStep()) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Error);
                visited++;
                if (matcher.Matches(pair.Value.Value)) count++;
            }
            if (matcher.Matches(SpreadsheetValue.Empty))
            {
                count += range.CellCount - visited;
            }
        }
        return SpreadsheetValue.FromNumber(count);
    }

    private static SpreadsheetValue SumIf(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        if (args.Count < 2) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        if (!ctx.TryResolveRange(args[0], out SpreadsheetSheet critSheet, out SpreadsheetRange critRange, out SpreadsheetErrorKind err))
        {
            return SpreadsheetValue.FromError(err);
        }
        SpreadsheetValue criteriaVal = ctx.Evaluate(args[1]);
        if (criteriaVal.IsError) return criteriaVal;
        var matcher = CriteriaMatcher.Create(criteriaVal);

        SpreadsheetSheet sumSheet = critSheet;
        int sumMinRow = critRange.MinRow;
        int sumMinCol = critRange.MinColumn;
        if (args.Count >= 3)
        {
            if (!ctx.TryResolveRange(args[2], out sumSheet, out SpreadsheetRange sumRange, out err))
            {
                return SpreadsheetValue.FromError(err);
            }
            sumMinRow = sumRange.MinRow;
            sumMinCol = sumRange.MinColumn;
        }

        double total = 0.0;
        if (critRange.CellCount <= FormulaEvalContext.MaxDenseRangeScan)
        {
            for (int dr = 0; dr < critRange.RowCount; dr++)
            {
                for (int dc = 0; dc < critRange.ColumnCount; dc++)
                {
                    if (!ctx.TickStep()) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Error);
                    if (matcher.Matches(ctx.GetCellValue(critSheet, critRange.MinRow + dr, critRange.MinColumn + dc)))
                    {
                        SpreadsheetValue sv = ctx.GetCellValue(sumSheet, sumMinRow + dr, sumMinCol + dc);
                        if (sv.TryAsStrictNumber(out double n)) total += n;
                    }
                }
            }
        }
        else
        {
            foreach (KeyValuePair<SpreadsheetAddress, SpreadsheetCell> pair in critSheet.EnumerateCellsInRange(critRange))
            {
                if (!ctx.TickStep()) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Error);
                if (matcher.Matches(ctx.GetCellValue(critSheet, pair.Key.Row, pair.Key.Column)))
                {
                    int dr = pair.Key.Row - critRange.MinRow;
                    int dc = pair.Key.Column - critRange.MinColumn;
                    SpreadsheetValue sv = ctx.GetCellValue(sumSheet, sumMinRow + dr, sumMinCol + dc);
                    if (sv.TryAsStrictNumber(out double n)) total += n;
                }
            }
        }
        return SpreadsheetValue.FromNumber(total);
    }

    private static SpreadsheetValue If(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        if (args.Count < 2) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        SpreadsheetValue cond = ctx.Evaluate(args[0]);
        if (cond.IsError) return cond;
        if (!cond.TryAsBool(out bool result)) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        if (result)
        {
            return args[1] is FormulaEmptyArgExpr ? SpreadsheetValue.FromNumber(0.0) : ctx.Evaluate(args[1]);
        }
        return args.Count >= 3 && args[2] is not FormulaEmptyArgExpr
            ? ctx.Evaluate(args[2])
            : SpreadsheetValue.FromBool(false);
    }

    private static SpreadsheetValue IfError(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        if (args.Count < 2) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        SpreadsheetValue val = ctx.Evaluate(args[0]);
        return val.IsError ? ctx.Evaluate(args[1]) : val;
    }

    private static SpreadsheetValue AndOr(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx, bool isAnd)
    {
        bool hasAny = false;
        bool acc = isAnd;
        SpreadsheetErrorKind firstErr = SpreadsheetErrorKind.None;

        void Check(SpreadsheetValue v, bool strictScalar)
        {
            if (firstErr != SpreadsheetErrorKind.None) return;
            if (v.IsError) { firstErr = v.Error.Kind; return; }
            if (v.IsEmpty && !strictScalar) return;
            if (v.Kind == SpreadsheetValueKind.Text && !strictScalar) return;
            if (!v.TryAsBool(out bool b))
            {
                firstErr = SpreadsheetErrorKind.Value;
                return;
            }
            hasAny = true;
            acc = isAnd ? (acc && b) : (acc || b);
        }

        for (int i = 0; i < args.Count; i++)
        {
            if (args[i] is FormulaRangeRefExpr rr)
            {
                if (!ctx.ForEachInRange(rr, v => Check(v, false), out SpreadsheetErrorKind err))
                {
                    return SpreadsheetValue.FromError(err);
                }
            }
            else
            {
                Check(ctx.Evaluate(args[i]), strictScalar: args[i] is not FormulaCellRefExpr);
            }
            if (firstErr != SpreadsheetErrorKind.None) return SpreadsheetValue.FromError(firstErr);
        }
        return hasAny ? SpreadsheetValue.FromBool(acc) : SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
    }

    private static SpreadsheetValue Not(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        if (args.Count != 1) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        SpreadsheetValue v = ctx.Evaluate(args[0]);
        if (v.IsError) return v;
        if (!v.TryAsBool(out bool b)) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        return SpreadsheetValue.FromBool(!b);
    }

    private static SpreadsheetValue Coalesce(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        for (int i = 0; i < args.Count; i++)
        {
            if (args[i] is FormulaEmptyArgExpr) continue;
            SpreadsheetValue v = ctx.Evaluate(args[i]);
            if (v.IsError) return v;
            if (!v.IsEmpty) return v;
        }
        return SpreadsheetValue.Empty;
    }

    private static SpreadsheetValue MathUnary(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx, Func<double, double> op)
    {
        if (args.Count != 1) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        if (!TryEvalNumber(args[0], ctx, out double x, out SpreadsheetValue err)) return err;
        return SpreadsheetValue.FromNumber(op(x));
    }

    private static SpreadsheetValue Round(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        if (args.Count is < 1 or > 2) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        if (!TryEvalNumber(args[0], ctx, out double x, out SpreadsheetValue err)) return err;
        double digitsD = 0.0;
        if (args.Count == 2 && args[1] is not FormulaEmptyArgExpr && !TryEvalNumber(args[1], ctx, out digitsD, out err))
        {
            return err;
        }
        int digits = (int)Math.Truncate(digitsD);
        if (digits >= 0)
        {
            return SpreadsheetValue.FromNumber(Math.Round(x, Math.Clamp(digits, 0, 15), MidpointRounding.AwayFromZero));
        }
        double scale = Math.Pow(10.0, -digits);
        return SpreadsheetValue.FromNumber(Math.Round(x / scale, 0, MidpointRounding.AwayFromZero) * scale);
    }

    private static SpreadsheetValue FloorCeil(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx, bool isCeil)
    {
        if (args.Count is < 1 or > 2) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        if (!TryEvalNumber(args[0], ctx, out double x, out SpreadsheetValue err)) return err;
        double sig = 1.0;
        if (args.Count == 2 && args[1] is not FormulaEmptyArgExpr && !TryEvalNumber(args[1], ctx, out sig, out err))
        {
            return err;
        }
        if (sig == 0.0) return isCeil ? SpreadsheetValue.FromNumber(0.0) : SpreadsheetValue.FromError(SpreadsheetErrorKind.Div0);
        double scaled = x / sig;
        double rounded = isCeil ? Math.Ceiling(scaled) : Math.Floor(scaled);
        return SpreadsheetValue.FromNumber(rounded * sig);
    }

    private static SpreadsheetValue Mod(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        if (args.Count != 2) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        if (!TryEvalNumber(args[0], ctx, out double n, out SpreadsheetValue err)) return err;
        if (!TryEvalNumber(args[1], ctx, out double d, out err)) return err;
        if (d == 0.0) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Div0);
        // Excel MOD(n, d) = n - d * FLOOR(n / d)
        return SpreadsheetValue.FromNumber(n - d * Math.Floor(n / d));
    }

    private static SpreadsheetValue Sqrt(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        if (args.Count != 1) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        if (!TryEvalNumber(args[0], ctx, out double x, out SpreadsheetValue err)) return err;
        return x < 0.0
            ? SpreadsheetValue.FromError(SpreadsheetErrorKind.Num)
            : SpreadsheetValue.FromNumber(Math.Sqrt(x));
    }

    private static SpreadsheetValue Pow(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        if (args.Count != 2) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        if (!TryEvalNumber(args[0], ctx, out double b, out SpreadsheetValue err)) return err;
        if (!TryEvalNumber(args[1], ctx, out double e, out err)) return err;
        return SpreadsheetValue.FromNumber(Math.Pow(b, e));
    }

    private static SpreadsheetValue Concat(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        var sb = new System.Text.StringBuilder();
        SpreadsheetErrorKind firstErr = SpreadsheetErrorKind.None;

        void AppendVal(SpreadsheetValue v)
        {
            if (firstErr != SpreadsheetErrorKind.None) return;
            if (v.IsError) { firstErr = v.Error.Kind; return; }
            sb.Append(v.AsRawText());
        }

        for (int i = 0; i < args.Count; i++)
        {
            if (args[i] is FormulaRangeRefExpr rr)
            {
                if (!ctx.ForEachInRange(rr, AppendVal, out SpreadsheetErrorKind err))
                {
                    return SpreadsheetValue.FromError(err);
                }
            }
            else if (args[i] is not FormulaEmptyArgExpr)
            {
                AppendVal(ctx.Evaluate(args[i]));
            }
            if (firstErr != SpreadsheetErrorKind.None) return SpreadsheetValue.FromError(firstErr);
        }
        return SpreadsheetValue.FromText(sb.ToString());
    }

    private static SpreadsheetValue Len(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        if (args.Count != 1) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        SpreadsheetValue v = ctx.Evaluate(args[0]);
        if (v.IsError) return v;
        return SpreadsheetValue.FromNumber(v.AsRawText().Length);
    }

    private static SpreadsheetValue TextTransform(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx, Func<string, string> transform)
    {
        if (args.Count != 1) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        SpreadsheetValue v = ctx.Evaluate(args[0]);
        if (v.IsError) return v;
        return SpreadsheetValue.FromText(transform(v.AsRawText()));
    }

    private static string TrimExcel(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        var sb = new System.Text.StringBuilder(text.Length);
        bool inWord = false;
        bool pendingSpace = false;
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (ch == ' ')
            {
                if (inWord) pendingSpace = true;
            }
            else
            {
                if (pendingSpace)
                {
                    sb.Append(' ');
                    pendingSpace = false;
                }
                sb.Append(ch);
                inWord = true;
            }
        }
        return sb.ToString();
    }

    private static SpreadsheetValue LeftRight(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx, bool isRight)
    {
        if (args.Count is < 1 or > 2) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        SpreadsheetValue tv = ctx.Evaluate(args[0]);
        if (tv.IsError) return tv;
        string text = tv.AsRawText();
        int count = 1;
        if (args.Count == 2 && args[1] is not FormulaEmptyArgExpr)
        {
            if (!TryEvalNumber(args[1], ctx, out double cd, out SpreadsheetValue err)) return err;
            if (cd < 0.0) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
            count = (int)Math.Floor(cd);
        }
        if (count <= 0) return SpreadsheetValue.FromText(string.Empty);
        if (count >= text.Length) return SpreadsheetValue.FromText(text);
        return SpreadsheetValue.FromText(isRight ? text[^count..] : text[..count]);
    }

    private static SpreadsheetValue Mid(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        if (args.Count != 3) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        SpreadsheetValue tv = ctx.Evaluate(args[0]);
        if (tv.IsError) return tv;
        string text = tv.AsRawText();
        if (!TryEvalNumber(args[1], ctx, out double startD, out SpreadsheetValue err)) return err;
        if (!TryEvalNumber(args[2], ctx, out double lenD, out err)) return err;
        int start = (int)Math.Floor(startD);
        int len = (int)Math.Floor(lenD);
        if (start < 1 || len < 0) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        int startIdx = start - 1;
        if (startIdx >= text.Length || len == 0) return SpreadsheetValue.FromText(string.Empty);
        int take = Math.Min(len, text.Length - startIdx);
        return SpreadsheetValue.FromText(text.Substring(startIdx, take));
    }

    private static SpreadsheetValue VHLookup(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx, bool vertical)
    {
        if (args.Count is < 3 or > 4) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        SpreadsheetValue lookupVal = ctx.Evaluate(args[0]);
        if (lookupVal.IsError) return lookupVal;

        if (!ctx.TryResolveRange(args[1], out SpreadsheetSheet sheet, out SpreadsheetRange table, out SpreadsheetErrorKind err))
        {
            return SpreadsheetValue.FromError(err);
        }
        if (!TryEvalNumber(args[2], ctx, out double indexD, out SpreadsheetValue errVal)) return errVal;
        int index1 = (int)Math.Floor(indexD);
        if (index1 < 1) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        int maxIdx = vertical ? table.ColumnCount : table.RowCount;
        if (index1 > maxIdx) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Ref);

        bool approx = true;
        if (args.Count == 4 && args[3] is not FormulaEmptyArgExpr)
        {
            SpreadsheetValue rangeLookup = ctx.Evaluate(args[3]);
            if (rangeLookup.IsError) return rangeLookup;
            if (!rangeLookup.TryAsBool(out approx)) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        }

        int lineCount = vertical ? table.RowCount : table.ColumnCount;
        int matchedOffset = -1;
        if (!approx)
        {
            for (int i = 0; i < lineCount; i++)
            {
                if (!ctx.TickStep()) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Error);
                SpreadsheetValue key = vertical
                    ? ctx.GetCellValue(sheet, table.MinRow + i, table.MinColumn)
                    : ctx.GetCellValue(sheet, table.MinRow, table.MinColumn + i);
                if (ExactOrWildcardEquals(key, lookupVal))
                {
                    matchedOffset = i;
                    break;
                }
            }
        }
        else
        {
            // Sorted ascending approximate lookup (matches largest key <= lookupVal)
            for (int i = 0; i < lineCount; i++)
            {
                if (!ctx.TickStep()) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Error);
                SpreadsheetValue key = vertical
                    ? ctx.GetCellValue(sheet, table.MinRow + i, table.MinColumn)
                    : ctx.GetCellValue(sheet, table.MinRow, table.MinColumn + i);
                if (key.IsEmpty || key.Kind != lookupVal.Kind) continue;
                int cmp = SpreadsheetValue.Compare(key, lookupVal);
                if (cmp <= 0) matchedOffset = i;
                else break;
            }
        }

        if (matchedOffset < 0) return SpreadsheetValue.FromError(SpreadsheetErrorKind.NA);
        return vertical
            ? ctx.GetCellValue(sheet, table.MinRow + matchedOffset, table.MinColumn + index1 - 1)
            : ctx.GetCellValue(sheet, table.MinRow + index1 - 1, table.MinColumn + matchedOffset);
    }

    private static SpreadsheetValue Index(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        if (args.Count is < 2 or > 3) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        if (!ctx.TryResolveRange(args[0], out SpreadsheetSheet sheet, out SpreadsheetRange range, out SpreadsheetErrorKind err))
        {
            return SpreadsheetValue.FromError(err);
        }
        if (!TryEvalNumber(args[1], ctx, out double r1D, out SpreadsheetValue errVal)) return errVal;
        int r1 = (int)Math.Floor(r1D);
        int c1 = 1;
        if (args.Count == 3 && args[2] is not FormulaEmptyArgExpr)
        {
            if (!TryEvalNumber(args[2], ctx, out double c1D, out errVal)) return errVal;
            c1 = (int)Math.Floor(c1D);
        }
        else if (range.RowCount == 1 && range.ColumnCount > 1)
        {
            // Single-row array: INDEX(A1:E1, 3) returns 3rd column
            c1 = r1;
            r1 = 1;
        }

        if (r1 < 1 || r1 > range.RowCount || c1 < 1 || c1 > range.ColumnCount)
        {
            return SpreadsheetValue.FromError(SpreadsheetErrorKind.Ref);
        }
        return ctx.GetCellValue(sheet, range.MinRow + r1 - 1, range.MinColumn + c1 - 1);
    }

    private static SpreadsheetValue Match(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        if (args.Count is < 2 or > 3) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        SpreadsheetValue lookupVal = ctx.Evaluate(args[0]);
        if (lookupVal.IsError) return lookupVal;

        if (!ctx.TryResolveRange(args[1], out SpreadsheetSheet sheet, out SpreadsheetRange range, out SpreadsheetErrorKind err))
        {
            return SpreadsheetValue.FromError(err);
        }
        if (range.RowCount > 1 && range.ColumnCount > 1)
        {
            return SpreadsheetValue.FromError(SpreadsheetErrorKind.NA);
        }

        int matchType = 1;
        if (args.Count == 3 && args[2] is not FormulaEmptyArgExpr)
        {
            if (!TryEvalNumber(args[2], ctx, out double mtD, out SpreadsheetValue errVal)) return errVal;
            matchType = mtD < 0 ? -1 : (mtD == 0 ? 0 : 1);
        }

        bool horizontal = range.RowCount == 1;
        int len = horizontal ? range.ColumnCount : range.RowCount;
        int best = -1;

        for (int i = 0; i < len; i++)
        {
            if (!ctx.TickStep()) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Error);
            SpreadsheetValue candidate = horizontal
                ? ctx.GetCellValue(sheet, range.MinRow, range.MinColumn + i)
                : ctx.GetCellValue(sheet, range.MinRow + i, range.MinColumn);

            if (matchType == 0)
            {
                if (ExactOrWildcardEquals(candidate, lookupVal))
                {
                    best = i;
                    break;
                }
            }
            else if (matchType == 1)
            {
                if (candidate.IsEmpty || candidate.Kind != lookupVal.Kind) continue;
                int cmp = SpreadsheetValue.Compare(candidate, lookupVal);
                if (cmp <= 0) best = i;
                else break;
            }
            else
            {
                if (candidate.IsEmpty || candidate.Kind != lookupVal.Kind) continue;
                int cmp = SpreadsheetValue.Compare(candidate, lookupVal);
                if (cmp >= 0) best = i;
                else break;
            }
        }

        return best >= 0
            ? SpreadsheetValue.FromNumber(best + 1)
            : SpreadsheetValue.FromError(SpreadsheetErrorKind.NA);
    }

    private static SpreadsheetValue Today(IReadOnlyList<FormulaExpr> args, FormulaEvalContext ctx)
    {
        if (args.Count != 0) return SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
        return SpreadsheetValue.FromDate(ctx.Today());
    }

    private static bool TryEvalNumber(FormulaExpr expr, FormulaEvalContext ctx, out double value, out SpreadsheetValue error)
    {
        SpreadsheetValue v = ctx.Evaluate(expr);
        if (v.IsError)
        {
            value = 0.0;
            error = v;
            return false;
        }
        if (!v.TryAsNumber(out value, coerceBool: true, coerceText: true))
        {
            error = SpreadsheetValue.FromError(SpreadsheetErrorKind.Value);
            return false;
        }
        error = default;
        return true;
    }

    private static bool ExactOrWildcardEquals(SpreadsheetValue candidate, SpreadsheetValue lookup)
    {
        if (lookup.Kind == SpreadsheetValueKind.Text && candidate.Kind == SpreadsheetValueKind.Text)
        {
            string pattern = lookup.Text ?? string.Empty;
            if (pattern.IndexOfAny(['*', '?']) >= 0)
            {
                return WildcardMatch(candidate.Text ?? string.Empty, pattern);
            }
        }
        return SpreadsheetValue.Compare(candidate, lookup) == 0;
    }

    private static bool WildcardMatch(string text, string pattern)
    {
        int ti = 0, pi = 0, starIdx = -1, matchIdx = 0;
        while (ti < text.Length)
        {
            if (pi < pattern.Length && (pattern[pi] == '?' || char.ToUpperInvariant(pattern[pi]) == char.ToUpperInvariant(text[ti])))
            {
                ti++;
                pi++;
            }
            else if (pi < pattern.Length && pattern[pi] == '*')
            {
                starIdx = pi++;
                matchIdx = ti;
            }
            else if (starIdx != -1)
            {
                pi = starIdx + 1;
                ti = ++matchIdx;
            }
            else
            {
                return false;
            }
        }
        while (pi < pattern.Length && pattern[pi] == '*') pi++;
        return pi == pattern.Length;
    }

    private enum CriteriaOp { Equal, NotEqual, Less, LessOrEqual, Greater, GreaterOrEqual }

    private readonly struct CriteriaMatcher
    {
        private readonly CriteriaOp _op;
        private readonly SpreadsheetValue _target;
        private readonly bool _isWildcard;
        private readonly string? _pattern;

        private CriteriaMatcher(CriteriaOp op, SpreadsheetValue target, bool isWildcard, string? pattern)
        {
            _op = op;
            _target = target;
            _isWildcard = isWildcard;
            _pattern = pattern;
        }

        public static CriteriaMatcher Create(SpreadsheetValue criteria)
        {
            if (criteria.Kind != SpreadsheetValueKind.Text)
            {
                return new CriteriaMatcher(CriteriaOp.Equal, criteria, false, null);
            }
            string raw = criteria.Text ?? string.Empty;
            CriteriaOp op = CriteriaOp.Equal;
            string rhs = raw;
            if (raw.StartsWith(">=", StringComparison.Ordinal)) { op = CriteriaOp.GreaterOrEqual; rhs = raw[2..]; }
            else if (raw.StartsWith("<=", StringComparison.Ordinal)) { op = CriteriaOp.LessOrEqual; rhs = raw[2..]; }
            else if (raw.StartsWith("<>", StringComparison.Ordinal)) { op = CriteriaOp.NotEqual; rhs = raw[2..]; }
            else if (raw.StartsWith(">", StringComparison.Ordinal)) { op = CriteriaOp.Greater; rhs = raw[1..]; }
            else if (raw.StartsWith("<", StringComparison.Ordinal)) { op = CriteriaOp.Less; rhs = raw[1..]; }
            else if (raw.StartsWith("=", StringComparison.Ordinal)) { op = CriteriaOp.Equal; rhs = raw[1..]; }

            if (rhs.Length == 0)
            {
                return new CriteriaMatcher(op, SpreadsheetValue.Empty, false, null);
            }
            if (op is CriteriaOp.Equal or CriteriaOp.NotEqual && rhs.IndexOfAny(['*', '?']) >= 0)
            {
                return new CriteriaMatcher(op, SpreadsheetValue.FromText(rhs), true, rhs);
            }
            if (double.TryParse(rhs.Trim(), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out double num) &&
                double.IsFinite(num))
            {
                return new CriteriaMatcher(op, SpreadsheetValue.FromNumber(num), false, null);
            }
            if (string.Equals(rhs.Trim(), "TRUE", StringComparison.OrdinalIgnoreCase))
            {
                return new CriteriaMatcher(op, SpreadsheetValue.FromBool(true), false, null);
            }
            if (string.Equals(rhs.Trim(), "FALSE", StringComparison.OrdinalIgnoreCase))
            {
                return new CriteriaMatcher(op, SpreadsheetValue.FromBool(false), false, null);
            }
            return new CriteriaMatcher(op, SpreadsheetValue.FromText(rhs), false, null);
        }

        public bool Matches(SpreadsheetValue candidate)
        {
            if (_isWildcard)
            {
                bool hit = candidate.Kind == SpreadsheetValueKind.Text && WildcardMatch(candidate.Text ?? string.Empty, _pattern!);
                return _op == CriteriaOp.NotEqual ? !hit : hit;
            }
            if (_target.IsEmpty)
            {
                bool isEmptyLike = candidate.IsEmpty || (candidate.Kind == SpreadsheetValueKind.Text && string.IsNullOrEmpty(candidate.Text));
                return _op switch
                {
                    CriteriaOp.Equal => isEmptyLike,
                    CriteriaOp.NotEqual => !isEmptyLike,
                    _ => false,
                };
            }
            if (_op is CriteriaOp.Less or CriteriaOp.LessOrEqual or CriteriaOp.Greater or CriteriaOp.GreaterOrEqual)
            {
                if (_target.Kind == SpreadsheetValueKind.Number && candidate.Kind != SpreadsheetValueKind.Number && candidate.Kind != SpreadsheetValueKind.Date)
                {
                    return false;
                }
            }
            int cmp = SpreadsheetValue.Compare(candidate, _target);
            return _op switch
            {
                CriteriaOp.Equal => cmp == 0,
                CriteriaOp.NotEqual => cmp != 0,
                CriteriaOp.Less => cmp < 0,
                CriteriaOp.LessOrEqual => cmp <= 0,
                CriteriaOp.Greater => cmp > 0,
                CriteriaOp.GreaterOrEqual => cmp >= 0,
                _ => false,
            };
        }
    }
}
