using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace AwA.Arc.DataGrid;

/// <summary>
/// Normalizes row values and parses user-entered or pasted cell text for typed columns.
/// Pure thread-safe functions.
/// </summary>
public static class DataGridValueParser
{
    private static readonly string[] s_englishMonths =
        ["january", "february", "march", "april", "may", "june", "july", "august", "september", "october", "november", "december"];

    private static readonly string[] s_trueWords =
        ["true", "yes", "y", "t", "1", "on", "checked", "是", "真", "对", "對", "开", "開", "√", "✓", "✔"];

    private static readonly string[] s_falseWords =
        ["false", "no", "n", "f", "0", "off", "unchecked", "否", "假", "错", "錯", "关", "關", "×", "✗", "✘"];

    /// <summary>
    /// Normalizes a raw row value into the grid's canonical value space (<c>string</c>, <c>decimal</c>,
    /// <c>DateOnly</c>, <c>bool</c>, or <c>null</c>).
    /// </summary>
    public static object? Normalize(object? raw, DataGridColumnType type)
    {
        switch (raw)
        {
            case null:
                return null;
            case string text:
                if (text.Length == 0)
                {
                    return null;
                }
                if (type is DataGridColumnType.Number or DataGridColumnType.Currency or DataGridColumnType.Percent)
                {
                    if (TryParseNumber(text, CultureInfo.InvariantCulture, null, out decimal parsedNum))
                    {
                        return parsedNum;
                    }
                }
                if (type == DataGridColumnType.Date && TryParseIsoDay(text, out DateOnly iso))
                {
                    return iso;
                }
                if (type == DataGridColumnType.DateTime && TryParseDateTime(text, CultureInfo.InvariantCulture, out DateTime parsedDt))
                {
                    return parsedDt;
                }
                if (type == DataGridColumnType.Boolean && TryParseBoolean(text, out bool flag))
                {
                    return flag;
                }
                return text;
        }

        if (type == DataGridColumnType.Boolean)
        {
            if (raw is bool boolean)
            {
                return boolean;
            }
            if (TryToDecimal(raw, out decimal zeroOrOne))
            {
                return zeroOrOne != 0m;
            }
        }

        if (type is DataGridColumnType.Number or DataGridColumnType.Currency or DataGridColumnType.Percent)
        {
            if (TryToDecimal(raw, out decimal number))
            {
                return number;
            }
        }

        if (type == DataGridColumnType.Date)
        {
            switch (raw)
            {
                case DateOnly day:
                    return day;
                case DateTime time:
                    return DateOnly.FromDateTime(time);
                case DateTimeOffset offset:
                    return DateOnly.FromDateTime(offset.DateTime);
            }
        }

        if (type == DataGridColumnType.DateTime)
        {
            switch (raw)
            {
                case DateTime dtVal:
                    return dtVal;
                case DateTimeOffset dtoVal:
                    return dtoVal.DateTime;
                case DateOnly dayVal:
                    return dayVal.ToDateTime(TimeOnly.MinValue);
            }
        }

        return raw switch
        {
            decimal or DateOnly or DateTime or bool => raw,
            DateTimeOffset dto => type == DataGridColumnType.DateTime ? dto.DateTime : DateOnly.FromDateTime(dto.DateTime),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => raw.ToString(),
        };
    }

    /// <summary>Converts any finite .NET numeric value to <see cref="decimal"/>.</summary>
    public static bool TryToDecimal(object? raw, out decimal value)
    {
        value = 0m;
        try
        {
            switch (raw)
            {
                case decimal d:
                    value = d;
                    return true;
                case int i:
                    value = i;
                    return true;
                case long l:
                    value = l;
                    return true;
                case short s:
                    value = s;
                    return true;
                case byte b:
                    value = b;
                    return true;
                case sbyte sb:
                    value = sb;
                    return true;
                case ushort us:
                    value = us;
                    return true;
                case uint ui:
                    value = ui;
                    return true;
                case ulong ul:
                    value = ul;
                    return true;
                case double dbl when double.IsFinite(dbl):
                    value = (decimal)dbl;
                    return true;
                case float f when float.IsFinite(f):
                    value = (decimal)f;
                    return true;
                case Half h when Half.IsFinite(h):
                    value = (decimal)(float)h;
                    return true;
            }
        }
        catch (OverflowException)
        {
        }
        return false;
    }

    /// <summary>Parses typed or pasted text according to <paramref name="column"/>.</summary>
    public static bool TryParse(string? text, DataGridColumn column, CultureInfo? culture, out object? value)
        => TryParse(text, column.CellFormat, culture, column.SelectOptions, out value);

    /// <summary>Parses typed or pasted text according to <paramref name="format"/>.</summary>
    public static bool TryParse(
        string? text,
        DataGridCellFormat format,
        CultureInfo? culture,
        IReadOnlyList<string>? options,
        out object? value)
    {
        culture ??= CultureInfo.InvariantCulture;
        value = null;
        string trimmed = (text ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            return true;
        }

        switch (format.Type)
        {
            case DataGridColumnType.Date:
                if (TryParseDate(trimmed, culture, out DateOnly day))
                {
                    value = day;
                    return true;
                }
                return false;

            case DataGridColumnType.DateTime:
                if (TryParseDateTime(trimmed, culture, out DateTime dateTime))
                {
                    value = dateTime;
                    return true;
                }
                return false;

            case DataGridColumnType.Boolean:
                if (TryParseBoolean(trimmed, out bool flag))
                {
                    value = flag;
                    return true;
                }
                return false;

            case DataGridColumnType.Select:
                if (options is { Count: > 0 })
                {
                    for (int i = 0; i < options.Count; i++)
                    {
                        if (string.Equals(options[i], trimmed, StringComparison.OrdinalIgnoreCase))
                        {
                            value = options[i];
                            return true;
                        }
                    }
                    return false;
                }
                value = trimmed;
                return true;

            case DataGridColumnType.Number:
            case DataGridColumnType.Currency:
            case DataGridColumnType.Percent:
                if (TryParseNumber(trimmed, culture, format.CurrencySymbol, out decimal number))
                {
                    value = number;
                    return true;
                }
                return false;

            default:
                value = trimmed;
                return true;
        }
    }

    public static bool TryParseBoolean(string? text, out bool value)
    {
        value = false;
        string trimmed = (text ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            return false;
        }
        for (int i = 0; i < s_trueWords.Length; i++)
        {
            if (string.Equals(s_trueWords[i], trimmed, StringComparison.OrdinalIgnoreCase))
            {
                value = true;
                return true;
            }
        }
        for (int i = 0; i < s_falseWords.Length; i++)
        {
            if (string.Equals(s_falseWords[i], trimmed, StringComparison.OrdinalIgnoreCase))
            {
                value = false;
                return true;
            }
        }
        return false;
    }

    public static bool TryParseNumber(string? text, CultureInfo? culture, string? currencySymbol, out decimal value)
    {
        culture ??= CultureInfo.InvariantCulture;
        value = 0m;
        string cleaned = CleanNumber(text, culture, currencySymbol);
        if (cleaned.Length == 0)
        {
            return false;
        }

        bool negative = false;
        if (cleaned.Length > 2 && cleaned[0] == '(' && cleaned[^1] == ')')
        {
            negative = true;
            cleaned = cleaned[1..^1].Trim();
        }

        const NumberStyles styles =
            NumberStyles.AllowLeadingSign |
            NumberStyles.AllowDecimalPoint |
            NumberStyles.AllowThousands |
            NumberStyles.AllowExponent |
            NumberStyles.AllowLeadingWhite |
            NumberStyles.AllowTrailingWhite;

        if (!decimal.TryParse(cleaned, styles, culture, out value) &&
            !decimal.TryParse(cleaned, styles, CultureInfo.InvariantCulture, out value))
        {
            return false;
        }

        if (negative)
        {
            value = -value;
        }
        return true;
    }

    internal static string CleanNumber(string? text, CultureInfo culture, string? currencySymbol)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        string s = text.Trim();
        if (!string.IsNullOrEmpty(currencySymbol))
        {
            s = s.Replace(currencySymbol, string.Empty, StringComparison.Ordinal);
        }
        string cultureCurrency = culture.NumberFormat.CurrencySymbol;
        if (!string.IsNullOrEmpty(cultureCurrency))
        {
            s = s.Replace(cultureCurrency, string.Empty, StringComparison.Ordinal);
        }

        var builder = new StringBuilder(s.Length);
        string negative = culture.NumberFormat.NegativeSign;
        for (int i = 0; i < s.Length; i++)
        {
            char ch = s[i];
            switch (ch)
            {
                case '$':
                case '%':
                case '‰':
                case '¥':
                case '€':
                case '£':
                    continue;
                case '−':
                case '–':
                    builder.Append(negative);
                    continue;
            }
            if (char.IsWhiteSpace(ch))
            {
                if (culture.NumberFormat.NumberGroupSeparator.Contains(ch, StringComparison.Ordinal))
                {
                    builder.Append(ch);
                }
                continue;
            }
            builder.Append(ch);
        }
        return builder.ToString().Trim();
    }

    public static bool TryParseDateTime(string? text, CultureInfo? culture, out DateTime value)
    {
        culture ??= CultureInfo.InvariantCulture;
        value = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }
        string s = text.Trim();
        if (DateTime.TryParse(s, culture, DateTimeStyles.AllowWhiteSpaces, out value) ||
            DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out value))
        {
            return true;
        }
        if (TryParseDate(s, culture, out DateOnly day))
        {
            value = day.ToDateTime(TimeOnly.MinValue);
            return true;
        }
        return false;
    }

    public static bool TryParseDate(string? text, CultureInfo? culture, out DateOnly date)
    {
        culture ??= CultureInfo.InvariantCulture;
        date = default;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        string s = text.Trim();
        if (TryParseIsoDay(s, out date))
        {
            return true;
        }
        if (TryParseCjk(s, out date))
        {
            return true;
        }

        string[] tokens = s.ToLowerInvariant()
            .Replace(",", " ", StringComparison.Ordinal)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.TrimEnd('.'))
            .Where(t => t.Length > 0)
            .ToArray();

        if (tokens.Length != 3)
        {
            return false;
        }

        int month;
        if ((month = MonthOf(tokens[0], culture)) > 0 &&
            int.TryParse(tokens[1], NumberStyles.None, CultureInfo.InvariantCulture, out int day) &&
            int.TryParse(tokens[2], NumberStyles.None, CultureInfo.InvariantCulture, out int year) &&
            tokens[2].Length == 4)
        {
            return TryMake(year, month, day, out date);
        }

        if (int.TryParse(tokens[0], NumberStyles.None, CultureInfo.InvariantCulture, out day) &&
            (month = MonthOf(tokens[1], culture)) > 0 &&
            int.TryParse(tokens[2], NumberStyles.None, CultureInfo.InvariantCulture, out year) &&
            tokens[2].Length == 4)
        {
            return TryMake(year, month, day, out date);
        }

        return false;
    }

    public static bool TryParseIsoDay(string? text, out DateOnly date)
    {
        date = default;
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        ReadOnlySpan<char> s = text.AsSpan().Trim();
        Span<int> parts = stackalloc int[3];
        int part = 0;
        int digits = 0;
        int value = 0;
        char separator = '\0';

        for (int i = 0; i < s.Length; i++)
        {
            char ch = s[i];
            if (ch is >= '0' and <= '9')
            {
                value = value * 10 + (ch - '0');
                digits++;
                if (digits > (part == 0 ? 4 : 2))
                {
                    return false;
                }
                continue;
            }
            if (ch is not ('-' or '/' or '.') || digits == 0 || part >= 2 || (separator != '\0' && ch != separator))
            {
                return false;
            }
            if (part == 0 && digits != 4)
            {
                return false;
            }
            separator = ch;
            parts[part++] = value;
            value = 0;
            digits = 0;
        }

        if (part != 2 || digits == 0)
        {
            return false;
        }
        parts[2] = value;
        return TryMake(parts[0], parts[1], parts[2], out date);
    }

    private static bool TryParseCjk(string s, out DateOnly date)
    {
        date = default;
        string normalized = s.Replace('년', '年').Replace('월', '月').Replace('일', '日').Replace(" ", string.Empty, StringComparison.Ordinal);
        int yearEnd = normalized.IndexOf('年');
        int monthEnd = normalized.IndexOf('月');
        if (yearEnd != 4 || monthEnd <= yearEnd + 1)
        {
            return false;
        }
        string dayText = normalized[(monthEnd + 1)..].TrimEnd('日');
        return int.TryParse(normalized.AsSpan(0, yearEnd), NumberStyles.None, CultureInfo.InvariantCulture, out int year) &&
               int.TryParse(normalized.AsSpan(yearEnd + 1, monthEnd - yearEnd - 1), NumberStyles.None, CultureInfo.InvariantCulture, out int month) &&
               int.TryParse(dayText, NumberStyles.None, CultureInfo.InvariantCulture, out int day) &&
               TryMake(year, month, day, out date);
    }

    private static int MonthOf(string token, CultureInfo culture)
    {
        if (token.Length < 3)
        {
            return 0;
        }
        for (int i = 0; i < 12; i++)
        {
            if (s_englishMonths[i].StartsWith(token, StringComparison.Ordinal))
            {
                return i + 1;
            }
        }
        DateTimeFormatInfo names = culture.DateTimeFormat;
        for (int i = 0; i < 12; i++)
        {
            if (Matches(names.MonthNames[i], token, culture) ||
                Matches(names.AbbreviatedMonthNames[i], token, culture) ||
                Matches(names.MonthGenitiveNames[i], token, culture) ||
                Matches(names.AbbreviatedMonthGenitiveNames[i], token, culture))
            {
                return i + 1;
            }
        }
        return 0;
    }

    private static bool Matches(string name, string token, CultureInfo culture)
        => name.Length > 0 && string.Compare(name.TrimEnd('.'), token, culture, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0;

    private static bool TryMake(int year, int month, int day, out DateOnly date)
    {
        date = default;
        if (year is < 1 or > 9999 || month is < 1 or > 12 || day < 1 || day > DateTime.DaysInMonth(year, month))
        {
            return false;
        }
        date = new DateOnly(year, month, day);
        return true;
    }
}

/// <summary>Compact representation of an aggregated numeric value.</summary>
public readonly record struct DataGridCompactNumber(decimal Value, int Decimals, string Unit);

/// <summary>Formats grid cell and aggregate values for display.</summary>
public static class DataGridValueFormat
{
    public const string MinusSign = "−";

    public static string Format(object? value, DataGridColumn column, CultureInfo? culture = null)
        => Format(value, column, row: null, culture);

    public static string Format(object? value, DataGridColumn column, DataGridRow? row, CultureInfo? culture = null)
    {
        if (column.LookupEditor is { } lookupOpts)
        {
            return lookupOpts.ResolveDisplayText(value, row);
        }
        return Format(value, column.CellFormat, culture);
    }

    public static string Format(object? value, DataGridCellFormat format, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.InvariantCulture;
        switch (value)
        {
            case null:
                return string.Empty;
            case string text:
                return text;
            case decimal number:
                return format.IsNumeric ? FormatNumber(number, format, culture) : number.ToString(culture);
            case DateOnly date:
                return format.Type == DataGridColumnType.Date
                    ? FormatDate(date, format.FormatString, culture)
                    : date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            case DateTime dt:
                if (format.Type == DataGridColumnType.Date)
                {
                    return FormatDate(DateOnly.FromDateTime(dt), format.FormatString, culture);
                }
                if (format.Type == DataGridColumnType.DateTime)
                {
                    string pat = string.IsNullOrEmpty(format.FormatString) ? "yyyy-MM-dd HH:mm" : format.FormatString;
                    try
                    {
                        return dt.ToString(pat, culture);
                    }
                    catch (FormatException)
                    {
                        return dt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                    }
                }
                return dt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            case bool flag:
                return format.Type == DataGridColumnType.Boolean ? FormatBoolean(flag, culture) : flag ? bool.TrueString : bool.FalseString;
            case IFormattable formattable:
                if (format.IsNumeric && DataGridValueParser.TryToDecimal(value, out decimal dec))
                {
                    return FormatNumber(dec, format, culture);
                }
                return formattable.ToString(format.FormatString, culture);
            default:
                return value.ToString() ?? string.Empty;
        }
    }

    public static string FormatBoolean(bool value, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.InvariantCulture;
        return culture.TwoLetterISOLanguageName == "zh" ? (value ? "是" : "否") : (value ? "Yes" : "No");
    }

    public static string FormatNumber(decimal value, DataGridCellFormat format, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.InvariantCulture;
        int decimals = Math.Clamp(format.Decimals, 0, 20);
        decimal rounded = Math.Round(value, decimals, MidpointRounding.AwayFromZero);
        string digits = Math.Abs(rounded).ToString("N" + decimals.ToString(CultureInfo.InvariantCulture), culture);
        string sign = rounded < 0 ? MinusSign : string.Empty;
        return format.Type switch
        {
            DataGridColumnType.Currency => sign + format.CurrencySymbol + digits,
            DataGridColumnType.Percent => sign + digits + "%",
            _ => sign + digits,
        };
    }

    public static string FormatDate(DateOnly date, string? pattern, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.InvariantCulture;
        try
        {
            return date.ToString(string.IsNullOrEmpty(pattern) ? DefaultDatePattern(culture) : pattern, culture);
        }
        catch (FormatException)
        {
            return date.ToString(DefaultDatePattern(culture), culture);
        }
    }

    public static string DefaultDatePattern(CultureInfo culture) => culture.TwoLetterISOLanguageName switch
    {
        "en" => "MMM d, yyyy",
        "zh" or "ja" => "yyyy年M月d日",
        "ko" => "yyyy. M. d.",
        "de" => "d. MMM yyyy",
        "iv" => "yyyy-MM-dd",
        _ => "yyyy-MM-dd",
    };

    public static DataGridCompactNumber FormatCompact(decimal value, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.InvariantCulture;
        decimal abs = Math.Abs(value);
        if (abs >= 1_000_000_000m)
        {
            return new DataGridCompactNumber(Math.Round(value / 1_000_000_000m, 1, MidpointRounding.AwayFromZero), 1, "B");
        }
        if (abs >= 1_000_000m)
        {
            return new DataGridCompactNumber(Math.Round(value / 1_000_000m, 1, MidpointRounding.AwayFromZero), 1, "M");
        }
        if (abs >= 100_000m)
        {
            return new DataGridCompactNumber(Math.Round(value / 1_000m, 0, MidpointRounding.AwayFromZero), 0, "K");
        }
        decimal small = Math.Round(value, 1, MidpointRounding.AwayFromZero);
        return new DataGridCompactNumber(small, small == decimal.Truncate(small) ? 0 : 1, string.Empty);
    }

    public static string FormatAggregate(decimal value, DataGridColumn column, DataGridAggregate aggregate, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.InvariantCulture;
        if (aggregate == DataGridAggregate.Count)
        {
            return Math.Round(value, 0, MidpointRounding.AwayFromZero).ToString("N0", culture);
        }
        if (column.ColumnType == DataGridColumnType.Percent)
        {
            var fmt = column.CellFormat with { Decimals = Math.Max(1, column.CellFormat.Decimals) };
            return FormatNumber(value, fmt, culture);
        }
        if (Math.Abs(value) >= 100_000m)
        {
            var compact = FormatCompact(value, culture);
            string digits = Math.Abs(compact.Value).ToString("N" + compact.Decimals.ToString(CultureInfo.InvariantCulture), culture);
            string sign = compact.Value < 0 ? MinusSign : string.Empty;
            string prefix = column.ColumnType == DataGridColumnType.Currency ? column.CurrencySymbol : string.Empty;
            return sign + prefix + digits + compact.Unit;
        }
        return FormatNumber(value, column.CellFormat, culture);
    }

    /// <summary>Converts a zero-based column index to spreadsheet column letters (0 -> A, 25 -> Z, 26 -> AA).</summary>
    public static string ColumnLetters(int index)
    {
        if (index < 0)
        {
            return string.Empty;
        }
        int n = index + 1;
        Span<char> buffer = stackalloc char[8];
        int pos = buffer.Length;
        while (n > 0)
        {
            buffer[--pos] = (char)('A' + (n - 1) % 26);
            n = (n - 1) / 26;
        }
        return new string(buffer[pos..]);
    }
}

/// <summary>Summary aggregate computations for totals rows and group headers.</summary>
public static class DataGridAggregates
{
    public static DataGridAggregate DefaultFor(DataGridColumnType type) => type switch
    {
        DataGridColumnType.Number or DataGridColumnType.Currency => DataGridAggregate.Sum,
        DataGridColumnType.Percent => DataGridAggregate.Avg,
        _ => DataGridAggregate.None,
    };

    public static decimal? Compute(IEnumerable<object?> values, DataGridAggregate kind)
    {
        if (kind == DataGridAggregate.None)
        {
            return null;
        }
        var acc = new Accumulator();
        foreach (object? value in values)
        {
            acc.Add(value);
        }
        return acc.Result(kind);
    }

    internal struct Accumulator
    {
        private decimal _sum;
        private decimal _min;
        private decimal _max;
        private int _numbers;
        private int _filled;
        private bool _overflow;

        public void Add(object? value)
        {
            if (DataGridSorting.IsEmpty(value))
            {
                return;
            }
            _filled++;
            if (value is not decimal d && !DataGridValueParser.TryToDecimal(value, out d))
            {
                return;
            }
            if (_numbers == 0)
            {
                _min = d;
                _max = d;
            }
            else
            {
                if (d < _min) _min = d;
                if (d > _max) _max = d;
            }
            _numbers++;
            if (!_overflow)
            {
                try
                {
                    _sum += d;
                }
                catch (OverflowException)
                {
                    _overflow = true;
                }
            }
        }

        public readonly decimal? Result(DataGridAggregate kind) => kind switch
        {
            DataGridAggregate.Count => _filled,
            DataGridAggregate.None => null,
            _ when _numbers == 0 || (_overflow && kind is DataGridAggregate.Sum or DataGridAggregate.Avg) => null,
            DataGridAggregate.Sum => _sum,
            DataGridAggregate.Avg => _sum / _numbers,
            DataGridAggregate.Min => _min,
            DataGridAggregate.Max => _max,
            _ => null,
        };
    }
}
