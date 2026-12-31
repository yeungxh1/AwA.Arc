using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AwA.Arc.DataGrid;

/// <summary>Structured filter rule targeting a single column with a type-aware operator.</summary>
public sealed record DataGridFilterRule
{
    public string ColumnKey { get; init; } = string.Empty;

    public DataGridFilterOperator Operator { get; init; } = DataGridFilterOperator.Contains;

    public string? Value { get; init; }

    public string? ValueTo { get; init; }

    public bool Enabled { get; init; } = true;

    public bool IsEffective =>
        Enabled &&
        !string.IsNullOrEmpty(ColumnKey) &&
        (Operator is DataGridFilterOperator.IsEmpty or DataGridFilterOperator.IsNotEmpty ||
         (Operator == DataGridFilterOperator.Between
             ? (!string.IsNullOrWhiteSpace(Value) && !string.IsNullOrWhiteSpace(ValueTo))
             : !string.IsNullOrWhiteSpace(Value)));

    /// <summary>Converts this rule into a human-readable chip summary.</summary>
    public string Describe(string? columnHeader = null)
    {
        string name = string.IsNullOrEmpty(columnHeader) ? ColumnKey : columnHeader;
        return Operator switch
        {
            DataGridFilterOperator.IsEmpty => $"{name} is empty",
            DataGridFilterOperator.IsNotEmpty => $"{name} is not empty",
            DataGridFilterOperator.Between => $"{name} between {Value} and {ValueTo}",
            DataGridFilterOperator.Equals => $"{name} = {Value}",
            DataGridFilterOperator.NotEquals => $"{name} ≠ {Value}",
            DataGridFilterOperator.Contains => $"{name} contains {Value}",
            DataGridFilterOperator.NotContains => $"{name} !contains {Value}",
            DataGridFilterOperator.StartsWith => $"{name} starts with {Value}",
            DataGridFilterOperator.EndsWith => $"{name} ends with {Value}",
            DataGridFilterOperator.GreaterThan => $"{name} > {Value}",
            DataGridFilterOperator.GreaterThanOrEqual => $"{name} ≥ {Value}",
            DataGridFilterOperator.LessThan => $"{name} < {Value}",
            DataGridFilterOperator.LessThanOrEqual => $"{name} ≤ {Value}",
            _ => $"{name} {Operator} {Value}",
        };
    }

    /// <summary>Converts this rule into an equivalent expression string understood by <see cref="DataGridFilterExpression"/>.</summary>
    public string ToExpression() => DataGridFilterExpression.FromOperator(Operator, Value, ValueTo);

    /// <summary>Returns the recommended list of operators for a column type.</summary>
    public static IReadOnlyList<DataGridFilterOperator> OperatorsFor(DataGridColumnType columnType) => columnType switch
    {
        DataGridColumnType.Number or DataGridColumnType.Currency or DataGridColumnType.Percent =>
        [
            DataGridFilterOperator.Equals,
            DataGridFilterOperator.NotEquals,
            DataGridFilterOperator.GreaterThan,
            DataGridFilterOperator.GreaterThanOrEqual,
            DataGridFilterOperator.LessThan,
            DataGridFilterOperator.LessThanOrEqual,
            DataGridFilterOperator.Between,
            DataGridFilterOperator.IsEmpty,
            DataGridFilterOperator.IsNotEmpty,
        ],
        DataGridColumnType.Date or DataGridColumnType.DateTime =>
        [
            DataGridFilterOperator.Equals,
            DataGridFilterOperator.NotEquals,
            DataGridFilterOperator.GreaterThan,
            DataGridFilterOperator.GreaterThanOrEqual,
            DataGridFilterOperator.LessThan,
            DataGridFilterOperator.LessThanOrEqual,
            DataGridFilterOperator.Between,
            DataGridFilterOperator.IsEmpty,
            DataGridFilterOperator.IsNotEmpty,
        ],
        DataGridColumnType.Boolean =>
        [
            DataGridFilterOperator.Equals,
            DataGridFilterOperator.NotEquals,
            DataGridFilterOperator.IsEmpty,
            DataGridFilterOperator.IsNotEmpty,
        ],
        DataGridColumnType.Select or DataGridColumnType.Badge =>
        [
            DataGridFilterOperator.Equals,
            DataGridFilterOperator.NotEquals,
            DataGridFilterOperator.Contains,
            DataGridFilterOperator.NotContains,
            DataGridFilterOperator.StartsWith,
            DataGridFilterOperator.EndsWith,
            DataGridFilterOperator.IsEmpty,
            DataGridFilterOperator.IsNotEmpty,
        ],
        _ =>
        [
            DataGridFilterOperator.Contains,
            DataGridFilterOperator.NotContains,
            DataGridFilterOperator.Equals,
            DataGridFilterOperator.NotEquals,
            DataGridFilterOperator.StartsWith,
            DataGridFilterOperator.EndsWith,
            DataGridFilterOperator.GreaterThan,
            DataGridFilterOperator.GreaterThanOrEqual,
            DataGridFilterOperator.LessThan,
            DataGridFilterOperator.LessThanOrEqual,
            DataGridFilterOperator.Between,
            DataGridFilterOperator.IsEmpty,
            DataGridFilterOperator.IsNotEmpty,
        ],
    };

    /// <summary>Human-readable label for a filter operator.</summary>
    public static string OperatorLabel(DataGridFilterOperator op) => op switch
    {
        DataGridFilterOperator.Equals => "Equals",
        DataGridFilterOperator.NotEquals => "Not equals",
        DataGridFilterOperator.Contains => "Contains",
        DataGridFilterOperator.NotContains => "Does not contain",
        DataGridFilterOperator.StartsWith => "Starts with",
        DataGridFilterOperator.EndsWith => "Ends with",
        DataGridFilterOperator.GreaterThan => "Greater than",
        DataGridFilterOperator.GreaterThanOrEqual => "Greater or equal",
        DataGridFilterOperator.LessThan => "Less than",
        DataGridFilterOperator.LessThanOrEqual => "Less or equal",
        DataGridFilterOperator.Between => "Between",
        DataGridFilterOperator.IsEmpty => "Is empty",
        DataGridFilterOperator.IsNotEmpty => "Is not empty",
        _ => op.ToString(),
    };
}

/// <summary>Composable logical group of <see cref="DataGridFilterRule"/> entries and nested subgroups.</summary>
public sealed class DataGridFilterGroup
{
    public DataGridFilterCombinator Combinator { get; set; } = DataGridFilterCombinator.And;

    public List<DataGridFilterRule> Rules { get; set; } = [];

    public List<DataGridFilterGroup> Groups { get; set; } = [];

    public bool IsActive
    {
        get
        {
            for (int i = 0; i < Rules.Count; i++)
            {
                if (Rules[i].IsEffective) return true;
            }
            for (int i = 0; i < Groups.Count; i++)
            {
                if (Groups[i].IsActive) return true;
            }
            return false;
        }
    }

    public int ActiveRuleCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < Rules.Count; i++)
            {
                if (Rules[i].IsEffective) count++;
            }
            for (int i = 0; i < Groups.Count; i++)
            {
                count += Groups[i].ActiveRuleCount;
            }
            return count;
        }
    }

    public DataGridFilterGroup Clone()
    {
        var copy = new DataGridFilterGroup
        {
            Combinator = Combinator,
            Rules = new List<DataGridFilterRule>(Rules),
            Groups = new List<DataGridFilterGroup>(Groups.Count),
        };
        for (int i = 0; i < Groups.Count; i++)
        {
            copy.Groups.Add(Groups[i].Clone());
        }
        return copy;
    }

    /// <summary>Compiles this group into a fast row-index predicate over <paramref name="store"/>.</summary>
    public Func<int, bool>? Compile(DataGridStore store, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.InvariantCulture;
        var predicates = new List<Func<int, bool>>(Rules.Count + Groups.Count);

        for (int i = 0; i < Rules.Count; i++)
        {
            DataGridFilterRule rule = Rules[i];
            if (!rule.IsEffective) continue;
            int colIdx = store.IndexOfColumn(rule.ColumnKey);
            if (colIdx < 0) continue;
            DataGridColumn col = store.Columns[colIdx];
            object?[] colVals = store.GetNormalizedColumn(colIdx);
            Func<object?, bool>? cellPred = DataGridFilterExpression.CompileOperator(
                col.ColumnType, rule.Operator, rule.Value, rule.ValueTo, culture);
            if (cellPred is not null)
            {
                DataGridFilterOperator op = rule.Operator;
                predicates.Add(rowIdx => MatchesLookupAwareOperator(col, store.Rows[rowIdx], colVals[rowIdx], cellPred, op, culture));
            }
        }

        for (int i = 0; i < Groups.Count; i++)
        {
            Func<int, bool>? sub = Groups[i].Compile(store, culture);
            if (sub is not null)
            {
                predicates.Add(sub);
            }
        }

        if (predicates.Count == 0)
        {
            return null;
        }

        Func<int, bool>[] all = predicates.ToArray();
        if (Combinator == DataGridFilterCombinator.Or)
        {
            return rowIdx =>
            {
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i](rowIdx)) return true;
                }
                return false;
            };
        }

        return rowIdx =>
        {
            for (int i = 0; i < all.Length; i++)
            {
                if (!all[i](rowIdx)) return false;
            }
            return true;
        };
    }

    /// <summary>Evaluates this group directly against a single <see cref="DataGridRow"/>.</summary>
    public bool Evaluate(DataGridRow row, DataGridStore store, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.InvariantCulture;
        int evaluated = 0;

        for (int i = 0; i < Rules.Count; i++)
        {
            DataGridFilterRule rule = Rules[i];
            if (!rule.IsEffective) continue;
            DataGridColumn? col = store.GetColumn(rule.ColumnKey);
            if (col is null) continue;
            evaluated++;
            bool match;
            if (col.LookupEditor is not null)
            {
                Func<object?, bool>? pred = DataGridFilterExpression.CompileOperator(
                    col.ColumnType, rule.Operator, rule.Value, rule.ValueTo, culture);
                object? normalized = DataGridValueParser.Normalize(row[rule.ColumnKey], col.ColumnType);
                match = pred is null || MatchesLookupAwareOperator(col, row, normalized, pred, rule.Operator, culture);
            }
            else
            {
                match = DataGridFilterExpression.EvaluateOperator(
                    row[rule.ColumnKey], col, rule.Operator, rule.Value, rule.ValueTo, culture);
            }
            if (Combinator == DataGridFilterCombinator.And && !match) return false;
            if (Combinator == DataGridFilterCombinator.Or && match) return true;
        }

        for (int i = 0; i < Groups.Count; i++)
        {
            DataGridFilterGroup sub = Groups[i];
            if (!sub.IsActive) continue;
            evaluated++;
            bool match = sub.Evaluate(row, store, culture);
            if (Combinator == DataGridFilterCombinator.And && !match) return false;
            if (Combinator == DataGridFilterCombinator.Or && match) return true;
        }

        return evaluated == 0 || Combinator == DataGridFilterCombinator.And;
    }

    internal static bool MatchesLookupAwareOperator(
        DataGridColumn col,
        DataGridRow row,
        object? rawVal,
        Func<object?, bool> predicate,
        DataGridFilterOperator op,
        CultureInfo culture)
    {
        if (col.LookupEditor is null || op is DataGridFilterOperator.IsEmpty or DataGridFilterOperator.IsNotEmpty)
        {
            return predicate(rawVal);
        }
        string displayText = DataGridValueFormat.Format(rawVal, col, row, culture);
        if (op is DataGridFilterOperator.NotContains or DataGridFilterOperator.NotEquals)
        {
            return predicate(rawVal) && predicate(displayText);
        }
        return predicate(rawVal) || predicate(displayText);
    }

    internal static bool MatchesLookupAwareExpression(
        DataGridColumn col,
        DataGridRow row,
        object? rawVal,
        Func<object?, bool> predicate,
        string expression,
        CultureInfo culture)
    {
        if (col.LookupEditor is null)
        {
            return predicate(rawVal);
        }
        string trimmed = expression.Trim();
        if (trimmed.Equals("=empty", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("!empty", StringComparison.OrdinalIgnoreCase))
        {
            return predicate(rawVal);
        }
        string displayText = DataGridValueFormat.Format(rawVal, col, row, culture);
        bool negated = trimmed.StartsWith("!=", StringComparison.Ordinal) ||
                       trimmed.StartsWith("<>", StringComparison.Ordinal) ||
                       trimmed.StartsWith('!');
        return negated
            ? predicate(rawVal) && predicate(displayText)
            : predicate(rawVal) || predicate(displayText);
    }
}

/// <summary>Saved or recent filter configuration entry for filter history.</summary>
public sealed class DataGridFilterPreset
{
    public required string Id { get; init; }

    public required string Name { get; init; }

    public string SearchQuery { get; init; } = string.Empty;

    public bool SearchRegex { get; init; }

    public Dictionary<string, DataGridFilter> Filters { get; init; } = new(StringComparer.Ordinal);

    public DataGridFilterGroup? FilterGroup { get; init; }

    public bool IsSaved { get; init; }

    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;

    public string Summary
    {
        get
        {
            var parts = new List<string>();
            if (!string.IsNullOrWhiteSpace(SearchQuery))
            {
                parts.Add($"Search: \"{SearchQuery}\"");
            }
            if (Filters.Count > 0)
            {
                parts.Add($"{Filters.Count} column filter(s)");
            }
            if (FilterGroup is { IsActive: true } g)
            {
                parts.Add($"{g.ActiveRuleCount} rule(s) ({g.Combinator.ToString().ToUpperInvariant()})");
            }
            return parts.Count > 0 ? string.Join(" · ", parts) : "Empty filter";
        }
    }
}

/// <summary>
/// Pure input mask formatter supporting <c>#</c>/<c>9</c> (digit), <c>A</c> (letter),
/// <c>*</c> (alphanumeric), and literal separator characters.
/// </summary>
public static class DataGridInputMask
{
    public static string Apply(string? mask, string? raw)
    {
        if (string.IsNullOrEmpty(mask) || string.IsNullOrEmpty(raw))
        {
            return raw ?? string.Empty;
        }

        var sb = new StringBuilder(mask.Length);
        int rawIdx = 0;

        for (int m = 0; m < mask.Length && rawIdx < raw.Length; m++)
        {
            char token = mask[m];
            if (IsPlaceholder(token))
            {
                while (rawIdx < raw.Length && !MatchesToken(token, raw[rawIdx]))
                {
                    rawIdx++;
                }
                if (rawIdx < raw.Length)
                {
                    sb.Append(raw[rawIdx++]);
                }
            }
            else
            {
                sb.Append(token);
                if (raw[rawIdx] == token)
                {
                    rawIdx++;
                }
            }
        }
        return sb.ToString();
    }

    public static bool IsComplete(string? mask, string? value)
    {
        if (string.IsNullOrEmpty(mask)) return true;
        if (string.IsNullOrEmpty(value) || value.Length != mask.Length) return false;
        for (int i = 0; i < mask.Length; i++)
        {
            char token = mask[i];
            if (IsPlaceholder(token))
            {
                if (!MatchesToken(token, value[i])) return false;
            }
            else if (value[i] != token)
            {
                return false;
            }
        }
        return true;
    }

    private static bool IsPlaceholder(char token) => token is '#' or '9' or 'A' or '*';

    private static bool MatchesToken(char token, char ch) => token switch
    {
        '#' or '9' => char.IsAsciiDigit(ch),
        'A' => char.IsLetter(ch),
        '*' => char.IsLetterOrDigit(ch),
        _ => ch == token,
    };
}

/// <summary>AOT-safe substring match span finder for highlighting search and find matches inside cells.</summary>
public static class DataGridSearchHighlighter
{
    public readonly record struct HighlightSpan(int Start, int Length);

    private static readonly TimeSpan s_regexTimeout = TimeSpan.FromMilliseconds(150);

    /// <summary>Finds non-overlapping highlight spans inside <paramref name="text"/> for the given query.</summary>
    public static List<HighlightSpan> FindSpans(
        string text,
        string? query,
        bool matchCase = false,
        bool useRegex = false)
    {
        var spans = new List<HighlightSpan>();
        if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(query))
        {
            return spans;
        }

        if (useRegex)
        {
            try
            {
                RegexOptions opts = RegexOptions.CultureInvariant;
                if (!matchCase) opts |= RegexOptions.IgnoreCase;
                var regex = new Regex(query, opts, s_regexTimeout);
                foreach (Match m in regex.Matches(text))
                {
                    if (m.Success && m.Length > 0)
                    {
                        spans.Add(new HighlightSpan(m.Index, m.Length));
                    }
                    if (spans.Count >= 64) break;
                }
            }
            catch (ArgumentException)
            {
            }
            catch (RegexMatchTimeoutException)
            {
            }
            return spans;
        }

        StringComparison cmp = matchCase ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        int pos = 0;
        while (pos < text.Length && spans.Count < 64)
        {
            int at = text.IndexOf(query, pos, cmp);
            if (at < 0) break;
            spans.Add(new HighlightSpan(at, query.Length));
            pos = at + query.Length;
        }
        return spans;
    }

    /// <summary>Splits <paramref name="text"/> into alternating plain and highlighted segments.</summary>
    public static List<(string Text, bool Highlighted)> SplitSegments(
        string text,
        string? query,
        bool matchCase = false,
        bool useRegex = false)
    {
        List<HighlightSpan> spans = FindSpans(text, query, matchCase, useRegex);
        if (spans.Count == 0)
        {
            return [(text, false)];
        }

        var segments = new List<(string, bool)>(spans.Count * 2 + 1);
        int cursor = 0;
        for (int i = 0; i < spans.Count; i++)
        {
            HighlightSpan sp = spans[i];
            if (sp.Start > cursor)
            {
                segments.Add((text[cursor..sp.Start], false));
            }
            if (sp.Length > 0 && sp.Start + sp.Length <= text.Length)
            {
                segments.Add((text.Substring(sp.Start, sp.Length), true));
            }
            cursor = sp.Start + sp.Length;
        }
        if (cursor < text.Length)
        {
            segments.Add((text[cursor..], false));
        }
        return segments;
    }
}
