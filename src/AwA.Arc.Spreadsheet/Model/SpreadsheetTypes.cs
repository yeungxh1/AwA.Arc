using System;
using System.Globalization;
using System.Text;

namespace AwA.Arc.Spreadsheet;

/// <summary>Excel OOXML grid coordinate limits (1,048,576 rows x 16,384 columns).</summary>
public static class SpreadsheetLimits
{
    public const int MaxRows = 1_048_576;
    public const int MaxColumns = 16_384;
    public const int MaxSheetNameLength = 31;
    public const int DefaultSheetRows = 100;
    public const int DefaultSheetColumns = 26;
    public const double DefaultColumnWidth = 104.0;
    public const double DefaultRowHeight = 26.0;
    public const double MinColumnWidth = 36.0;
    public const double MaxColumnWidth = 800.0;
    public const double MinRowHeight = 18.0;
    public const double MaxRowHeight = 400.0;
}

/// <summary>Zero-based cell coordinate inside a <see cref="SpreadsheetSheet"/>.</summary>
public readonly record struct SpreadsheetAddress(int Row, int Column) : IComparable<SpreadsheetAddress>
{
    public bool IsValid => Row >= 0 && Row < SpreadsheetLimits.MaxRows && Column >= 0 && Column < SpreadsheetLimits.MaxColumns;

    public int CompareTo(SpreadsheetAddress other)
    {
        int r = Row.CompareTo(other.Row);
        return r != 0 ? r : Column.CompareTo(other.Column);
    }

    public string ToA1(bool absoluteRow = false, bool absoluteColumn = false)
    {
        string col = ColumnToLetters(Column);
        string row = (Row + 1).ToString(CultureInfo.InvariantCulture);
        if (!absoluteRow && !absoluteColumn) return col + row;
        return (absoluteColumn ? "$" : string.Empty) + col + (absoluteRow ? "$" : string.Empty) + row;
    }

    public override string ToString() => IsValid ? ToA1() : "#REF!";

    /// <summary>Converts a 0-based column index into Excel column letters (0 -> A, 25 -> Z, 26 -> AA).</summary>
    public static string ColumnToLetters(int column)
    {
        if (column < 0) return string.Empty;
        Span<char> buf = stackalloc char[8];
        int pos = buf.Length;
        int n = column + 1;
        while (n > 0)
        {
            n--;
            buf[--pos] = (char)('A' + (n % 26));
            n /= 26;
        }
        return new string(buf[pos..]);
    }

    /// <summary>Parses Excel column letters (case-insensitive) into a 0-based column index.</summary>
    public static bool TryLettersToColumn(ReadOnlySpan<char> letters, out int column)
    {
        column = 0;
        if (letters.IsEmpty || letters.Length > 4) return false;
        long acc = 0;
        for (int i = 0; i < letters.Length; i++)
        {
            char c = char.ToUpperInvariant(letters[i]);
            if (c is < 'A' or > 'Z') return false;
            acc = acc * 26 + (c - 'A' + 1);
            if (acc > SpreadsheetLimits.MaxColumns) return false;
        }
        column = (int)(acc - 1);
        return column >= 0;
    }

    /// <summary>Parses an A1-style reference such as <c>A1</c>, <c>$B$12</c>, <c>$A3</c>, or <c>C$5</c>.</summary>
    public static bool TryParseA1(ReadOnlySpan<char> text, out SpreadsheetAddress address)
        => TryParseA1(text, out address, out _, out _);

    /// <summary>Parses an A1-style reference and reports whether row and column are anchored with <c>$</c>.</summary>
    public static bool TryParseA1(ReadOnlySpan<char> text, out SpreadsheetAddress address, out bool absoluteRow, out bool absoluteColumn)
    {
        address = default;
        absoluteRow = false;
        absoluteColumn = false;

        text = text.Trim();
        if (text.IsEmpty) return false;

        int i = 0;
        if (text[i] == '$')
        {
            absoluteColumn = true;
            i++;
        }

        int colStart = i;
        while (i < text.Length && char.IsAsciiLetter(text[i])) i++;
        if (i == colStart) return false;
        if (!TryLettersToColumn(text[colStart..i], out int col)) return false;

        if (i < text.Length && text[i] == '$')
        {
            absoluteRow = true;
            i++;
        }

        int rowStart = i;
        while (i < text.Length && char.IsAsciiDigit(text[i])) i++;
        if (i == rowStart || i != text.Length) return false;

        if (!int.TryParse(text[rowStart..i], NumberStyles.None, CultureInfo.InvariantCulture, out int row1) ||
            row1 < 1 || row1 > SpreadsheetLimits.MaxRows)
        {
            return false;
        }

        address = new SpreadsheetAddress(row1 - 1, col);
        return true;
    }

    /// <summary>Formats a sheet name for use inside formulas, quoting with single quotes when needed.</summary>
    public static string FormatSheetPrefix(string sheetName)
    {
        bool needsQuotes = sheetName.Length == 0 || char.IsAsciiDigit(sheetName[0]);
        if (!needsQuotes)
        {
            for (int i = 0; i < sheetName.Length; i++)
            {
                char ch = sheetName[i];
                if (!(char.IsLetterOrDigit(ch) || ch == '_' || ch == '.'))
                {
                    needsQuotes = true;
                    break;
                }
            }
        }
        if (!needsQuotes && TryParseA1(sheetName.AsSpan(), out _))
        {
            needsQuotes = true;
        }
        if (!needsQuotes)
        {
            return sheetName + "!";
        }
        var sb = new StringBuilder(sheetName.Length + 4);
        sb.Append('\'');
        for (int i = 0; i < sheetName.Length; i++)
        {
            char ch = sheetName[i];
            if (ch == '\'') sb.Append("''");
            else sb.Append(ch);
        }
        sb.Append("'!");
        return sb.ToString();
    }

    /// <summary>Parses a possibly sheet-qualified reference like <c>Sheet2!B3</c> or <c>'Sales 2026'!$A$1</c>.</summary>
    public static bool TryParseQualified(ReadOnlySpan<char> text, out string? sheetName, out SpreadsheetAddress address)
        => TryParseQualified(text, out sheetName, out address, out _, out _);

    public static bool TryParseQualified(
        ReadOnlySpan<char> text,
        out string? sheetName,
        out SpreadsheetAddress address,
        out bool absoluteRow,
        out bool absoluteColumn)
    {
        sheetName = null;
        address = default;
        absoluteRow = false;
        absoluteColumn = false;

        text = text.Trim();
        int bang = FindLastUnquotedBang(text);
        if (bang >= 0)
        {
            ReadOnlySpan<char> rawSheet = text[..bang].Trim();
            if (rawSheet.Length >= 2 && rawSheet[0] == '\'' && rawSheet[^1] == '\'')
            {
                sheetName = rawSheet[1..^1].ToString().Replace("''", "'", StringComparison.Ordinal);
            }
            else if (rawSheet.Length > 0)
            {
                sheetName = rawSheet.ToString();
            }
            else
            {
                return false;
            }
            text = text[(bang + 1)..];
        }
        return TryParseA1(text, out address, out absoluteRow, out absoluteColumn);
    }

    private static int FindLastUnquotedBang(ReadOnlySpan<char> text)
    {
        bool inQuote = false;
        int last = -1;
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (ch == '\'')
            {
                if (inQuote && i + 1 < text.Length && text[i + 1] == '\'')
                {
                    i++;
                }
                else
                {
                    inQuote = !inQuote;
                }
            }
            else if (ch == '!' && !inQuote)
            {
                last = i;
            }
        }
        return last;
    }
}

/// <summary>Rectangular cell range defined by two corner addresses (0-based, inclusive).</summary>
public readonly record struct SpreadsheetRange(SpreadsheetAddress Start, SpreadsheetAddress End)
{
    public int MinRow => Math.Min(Start.Row, End.Row);
    public int MaxRow => Math.Max(Start.Row, End.Row);
    public int MinColumn => Math.Min(Start.Column, End.Column);
    public int MaxColumn => Math.Max(Start.Column, End.Column);
    public int RowCount => MaxRow - MinRow + 1;
    public int ColumnCount => MaxColumn - MinColumn + 1;
    public long CellCount => (long)RowCount * ColumnCount;
    public bool IsSingleCell => Start.Row == End.Row && Start.Column == End.Column;

    public SpreadsheetRange Normalize()
        => new(new SpreadsheetAddress(MinRow, MinColumn), new SpreadsheetAddress(MaxRow, MaxColumn));

    public bool Contains(int row, int column)
        => row >= MinRow && row <= MaxRow && column >= MinColumn && column <= MaxColumn;

    public bool Contains(SpreadsheetAddress address)
        => Contains(address.Row, address.Column);

    public bool Intersects(SpreadsheetRange other)
        => MinRow <= other.MaxRow && MaxRow >= other.MinRow &&
           MinColumn <= other.MaxColumn && MaxColumn >= other.MinColumn;

    public string ToA1()
    {
        SpreadsheetRange n = Normalize();
        return n.IsSingleCell ? n.Start.ToA1() : n.Start.ToA1() + ":" + n.End.ToA1();
    }

    public override string ToString() => ToA1();

    public static bool TryParse(ReadOnlySpan<char> text, out SpreadsheetRange range)
    {
        range = default;
        text = text.Trim();
        int colon = text.IndexOf(':');
        if (colon < 0)
        {
            if (SpreadsheetAddress.TryParseA1(text, out SpreadsheetAddress single))
            {
                range = new SpreadsheetRange(single, single);
                return true;
            }
            return false;
        }
        if (SpreadsheetAddress.TryParseA1(text[..colon], out SpreadsheetAddress a) &&
            SpreadsheetAddress.TryParseA1(text[(colon + 1)..], out SpreadsheetAddress b))
        {
            range = new SpreadsheetRange(a, b).Normalize();
            return true;
        }
        return false;
    }
}

/// <summary>Merged cell block defined by anchor coordinate and positive row/column spans.</summary>
public readonly record struct SpreadsheetMergeRange(int StartRow, int StartColumn, int RowSpan, int ColSpan)
{
    public SpreadsheetAddress Anchor => new(StartRow, StartColumn);
    public int EndRow => StartRow + RowSpan - 1;
    public int EndColumn => StartColumn + ColSpan - 1;
    public bool IsValid => StartRow >= 0 && StartColumn >= 0 && RowSpan >= 1 && ColSpan >= 1 && (RowSpan > 1 || ColSpan > 1);

    public SpreadsheetRange ToRange() => new(new SpreadsheetAddress(StartRow, StartColumn), new SpreadsheetAddress(EndRow, EndColumn));

    public bool IsAnchor(int row, int column) => row == StartRow && column == StartColumn;

    public bool Contains(int row, int column)
        => row >= StartRow && row <= EndRow && column >= StartColumn && column <= EndColumn;

    public bool Intersects(SpreadsheetRange range) => ToRange().Intersects(range);

    public bool Intersects(SpreadsheetMergeRange other) => ToRange().Intersects(other.ToRange());

    public string ToA1() => ToRange().ToA1();

    public override string ToString() => ToA1();

    public static SpreadsheetMergeRange FromRange(SpreadsheetRange range)
    {
        SpreadsheetRange n = range.Normalize();
        return new SpreadsheetMergeRange(n.MinRow, n.MinColumn, n.RowCount, n.ColumnCount);
    }
}

/// <summary>Standard Excel-compatible formula evaluation errors.</summary>
public enum SpreadsheetErrorKind
{
    None = 0,
    Ref = 1,
    Div0 = 2,
    Value = 3,
    Name = 4,
    NA = 5,
    Circular = 6,
    Num = 7,
    Error = 8,
}

/// <summary>Formula error value carrying an Excel error literal and optional message.</summary>
public readonly record struct SpreadsheetError(SpreadsheetErrorKind Kind, string? Message = null)
{
    public string Code => Kind switch
    {
        SpreadsheetErrorKind.Ref => "#REF!",
        SpreadsheetErrorKind.Div0 => "#DIV/0!",
        SpreadsheetErrorKind.Value => "#VALUE!",
        SpreadsheetErrorKind.Name => "#NAME?",
        SpreadsheetErrorKind.NA => "#N/A",
        SpreadsheetErrorKind.Circular => "#CIRCULAR!",
        SpreadsheetErrorKind.Num => "#NUM!",
        SpreadsheetErrorKind.Error => "#ERROR!",
        _ => string.Empty,
    };

    public override string ToString() => Code;

    public static bool TryParseCode(ReadOnlySpan<char> text, out SpreadsheetErrorKind kind)
    {
        if (text.Equals("#REF!", StringComparison.OrdinalIgnoreCase)) { kind = SpreadsheetErrorKind.Ref; return true; }
        if (text.Equals("#DIV/0!", StringComparison.OrdinalIgnoreCase)) { kind = SpreadsheetErrorKind.Div0; return true; }
        if (text.Equals("#VALUE!", StringComparison.OrdinalIgnoreCase)) { kind = SpreadsheetErrorKind.Value; return true; }
        if (text.Equals("#NAME?", StringComparison.OrdinalIgnoreCase)) { kind = SpreadsheetErrorKind.Name; return true; }
        if (text.Equals("#N/A", StringComparison.OrdinalIgnoreCase)) { kind = SpreadsheetErrorKind.NA; return true; }
        if (text.Equals("#CIRCULAR!", StringComparison.OrdinalIgnoreCase)) { kind = SpreadsheetErrorKind.Circular; return true; }
        if (text.Equals("#NUM!", StringComparison.OrdinalIgnoreCase)) { kind = SpreadsheetErrorKind.Num; return true; }
        if (text.Equals("#ERROR!", StringComparison.OrdinalIgnoreCase)) { kind = SpreadsheetErrorKind.Error; return true; }
        kind = SpreadsheetErrorKind.None;
        return false;
    }
}

/// <summary>Value discriminator for <see cref="SpreadsheetValue"/>.</summary>
public enum SpreadsheetValueKind
{
    Empty = 0,
    Number = 1,
    Text = 2,
    Boolean = 3,
    Date = 4,
    Error = 5,
}

/// <summary>Strongly typed computed cell value with zero boxing on numeric/boolean/date paths.</summary>
public readonly struct SpreadsheetValue : IEquatable<SpreadsheetValue>
{
    public static readonly DateTime ExcelEpoch = new(1899, 12, 30, 0, 0, 0, DateTimeKind.Unspecified);

    public static SpreadsheetValue Empty => default;

    public SpreadsheetValueKind Kind { get; }
    public double Number { get; }
    public bool Bool { get; }
    public string? Text { get; }
    public SpreadsheetError Error { get; }

    private SpreadsheetValue(SpreadsheetValueKind kind, double number, bool flag, string? text, SpreadsheetError error)
    {
        Kind = kind;
        Number = number;
        Bool = flag;
        Text = text;
        Error = error;
    }

    public static SpreadsheetValue FromNumber(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return FromError(double.IsInfinity(value) ? SpreadsheetErrorKind.Div0 : SpreadsheetErrorKind.Num);
        }
        return new SpreadsheetValue(SpreadsheetValueKind.Number, value == 0.0 ? 0.0 : value, false, null, default);
    }

    public static SpreadsheetValue FromText(string? value)
        => value is null ? Empty : new SpreadsheetValue(SpreadsheetValueKind.Text, 0.0, false, value, default);

    public static SpreadsheetValue FromBool(bool value)
        => new(SpreadsheetValueKind.Boolean, value ? 1.0 : 0.0, value, null, default);

    public static SpreadsheetValue FromDate(DateTime date)
        => new(SpreadsheetValueKind.Date, (date - ExcelEpoch).TotalDays, false, null, default);

    public static SpreadsheetValue FromSerialDate(double serial)
        => new(SpreadsheetValueKind.Date, serial, false, null, default);

    public static SpreadsheetValue FromError(SpreadsheetErrorKind kind, string? message = null)
        => new(SpreadsheetValueKind.Error, 0.0, false, null, new SpreadsheetError(kind, message));

    public bool IsEmpty => Kind == SpreadsheetValueKind.Empty;
    public bool IsError => Kind == SpreadsheetValueKind.Error;
    public bool IsNumeric => Kind is SpreadsheetValueKind.Number or SpreadsheetValueKind.Date;

    public DateTime ToDateTime() => ExcelEpoch.AddDays(Number);

    public bool TryAsNumber(out double number, bool coerceBool = false, bool coerceText = true)
    {
        switch (Kind)
        {
            case SpreadsheetValueKind.Number:
            case SpreadsheetValueKind.Date:
                number = Number;
                return true;
            case SpreadsheetValueKind.Empty:
                number = 0.0;
                return true;
            case SpreadsheetValueKind.Boolean when coerceBool:
                number = Bool ? 1.0 : 0.0;
                return true;
            case SpreadsheetValueKind.Text when coerceText && Text is { Length: > 0 }:
                if (double.TryParse(Text.Trim(), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out double parsed) &&
                    double.IsFinite(parsed))
                {
                    number = parsed;
                    return true;
                }
                break;
        }
        number = 0.0;
        return false;
    }

    public bool TryAsStrictNumber(out double number)
    {
        if (Kind is SpreadsheetValueKind.Number or SpreadsheetValueKind.Date)
        {
            number = Number;
            return true;
        }
        number = 0.0;
        return false;
    }

    public bool TryAsBool(out bool flag)
    {
        switch (Kind)
        {
            case SpreadsheetValueKind.Boolean:
                flag = Bool;
                return true;
            case SpreadsheetValueKind.Number:
            case SpreadsheetValueKind.Date:
                flag = Number != 0.0;
                return true;
            case SpreadsheetValueKind.Empty:
                flag = false;
                return true;
            case SpreadsheetValueKind.Text:
                if (string.Equals(Text?.Trim(), "TRUE", StringComparison.OrdinalIgnoreCase)) { flag = true; return true; }
                if (string.Equals(Text?.Trim(), "FALSE", StringComparison.OrdinalIgnoreCase)) { flag = false; return true; }
                break;
        }
        flag = false;
        return false;
    }

    public string AsRawText(CultureInfo? culture = null)
    {
        CultureInfo ci = culture ?? CultureInfo.InvariantCulture;
        return Kind switch
        {
            SpreadsheetValueKind.Empty => string.Empty,
            SpreadsheetValueKind.Number => Number.ToString("G15", ci),
            SpreadsheetValueKind.Text => Text ?? string.Empty,
            SpreadsheetValueKind.Boolean => Bool ? "TRUE" : "FALSE",
            SpreadsheetValueKind.Date => ToDateTime().ToString("yyyy-MM-dd", ci),
            SpreadsheetValueKind.Error => Error.Code,
            _ => string.Empty,
        };
    }

    public string ToDisplayString(string? format = null, CultureInfo? culture = null)
    {
        CultureInfo ci = culture ?? CultureInfo.InvariantCulture;
        return Kind switch
        {
            SpreadsheetValueKind.Empty => string.Empty,
            SpreadsheetValueKind.Text => Text ?? string.Empty,
            SpreadsheetValueKind.Boolean => Bool ? "TRUE" : "FALSE",
            SpreadsheetValueKind.Error => Error.Code,
            SpreadsheetValueKind.Date => FormatDate(ToDateTime(), format, ci),
            SpreadsheetValueKind.Number => FormatNumber(Number, format, ci),
            _ => string.Empty,
        };
    }

    private static string FormatDate(DateTime dt, string? format, CultureInfo ci)
    {
        if (string.IsNullOrWhiteSpace(format) || string.Equals(format, "General", StringComparison.OrdinalIgnoreCase))
        {
            return dt.ToString("yyyy-MM-dd", ci);
        }
        try
        {
            return dt.ToString(format, ci);
        }
        catch (FormatException)
        {
            return dt.ToString("yyyy-MM-dd", ci);
        }
    }

    // Invariant globalization has no en-US and its default currency symbol is ¤.
    // A dollar cell format explicitly requests USD even on those runtimes.
    private static readonly NumberFormatInfo s_dollarFormat = ArcCulture.EnUs == CultureInfo.InvariantCulture
        ? new NumberFormatInfo { CurrencySymbol = "$", CurrencyNegativePattern = 1 }
        : ArcCulture.EnUs.NumberFormat;

    private static string FormatNumber(double value, string? format, CultureInfo ci)
    {
        if (string.IsNullOrWhiteSpace(format) || string.Equals(format, "General", StringComparison.OrdinalIgnoreCase))
        {
            return value.ToString("G15", ci);
        }
        string trimmed = format.Trim();
        if (trimmed.Contains('%', StringComparison.Ordinal))
        {
            int dec = CountDecimals(trimmed);
            return value.ToString("P" + dec.ToString(CultureInfo.InvariantCulture), ci);
        }
        if (trimmed.StartsWith('$') || trimmed.StartsWith("\"$", StringComparison.Ordinal))
        {
            int dec = CountDecimals(trimmed);
            return value.ToString("C" + dec.ToString(CultureInfo.InvariantCulture), s_dollarFormat);
        }
        try
        {
            return value.ToString(trimmed, ci);
        }
        catch (FormatException)
        {
            return value.ToString("G15", ci);
        }
    }

    private static int CountDecimals(string format)
    {
        int dot = format.IndexOf('.');
        if (dot < 0) return 0;
        int count = 0;
        for (int i = dot + 1; i < format.Length; i++)
        {
            if (format[i] is '0' or '#') count++;
            else break;
        }
        return Math.Clamp(count, 0, 10);
    }

    public bool Equals(SpreadsheetValue other)
    {
        if (Kind != other.Kind) return false;
        return Kind switch
        {
            SpreadsheetValueKind.Empty => true,
            SpreadsheetValueKind.Number or SpreadsheetValueKind.Date => BitConverter.DoubleToInt64Bits(Number) == BitConverter.DoubleToInt64Bits(other.Number),
            SpreadsheetValueKind.Boolean => Bool == other.Bool,
            SpreadsheetValueKind.Text => string.Equals(Text, other.Text, StringComparison.Ordinal),
            SpreadsheetValueKind.Error => Error.Kind == other.Error.Kind,
            _ => false,
        };
    }

    public override bool Equals(object? obj) => obj is SpreadsheetValue other && Equals(other);

    public override int GetHashCode() => Kind switch
    {
        SpreadsheetValueKind.Empty => 0,
        SpreadsheetValueKind.Number or SpreadsheetValueKind.Date => HashCode.Combine(Kind, Number),
        SpreadsheetValueKind.Boolean => HashCode.Combine(Kind, Bool),
        SpreadsheetValueKind.Text => HashCode.Combine(Kind, Text),
        SpreadsheetValueKind.Error => HashCode.Combine(Kind, Error.Kind),
        _ => 0,
    };

    public static bool operator ==(SpreadsheetValue left, SpreadsheetValue right) => left.Equals(right);
    public static bool operator !=(SpreadsheetValue left, SpreadsheetValue right) => !left.Equals(right);

    public override string ToString() => ToDisplayString();

    /// <summary>Parses raw non-formula user input into a typed <see cref="SpreadsheetValue"/>.</summary>
    public static SpreadsheetValue ParseLiteral(string? rawInput)
    {
        if (string.IsNullOrEmpty(rawInput)) return Empty;
        if (rawInput[0] == '\'') return FromText(rawInput[1..]);

        ReadOnlySpan<char> trimmed = rawInput.AsSpan().Trim();
        if (trimmed.IsEmpty) return FromText(rawInput);

        if (SpreadsheetError.TryParseCode(trimmed, out SpreadsheetErrorKind err))
        {
            return FromError(err);
        }
        if (trimmed.Equals("TRUE", StringComparison.OrdinalIgnoreCase)) return FromBool(true);
        if (trimmed.Equals("FALSE", StringComparison.OrdinalIgnoreCase)) return FromBool(false);

        if (trimmed.EndsWith("%") &&
            double.TryParse(trimmed[..^1], NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out double pct) &&
            double.IsFinite(pct))
        {
            return FromNumber(pct / 100.0);
        }

        if (double.TryParse(trimmed, NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out double num) &&
            double.IsFinite(num))
        {
            return FromNumber(num);
        }

        if (DateTime.TryParseExact(
                trimmed,
                ["yyyy-MM-dd", "yyyy/MM/dd", "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss"],
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime dt))
        {
            return FromDate(dt);
        }

        return FromText(rawInput);
    }

    /// <summary>Compares two spreadsheet values using Excel ordering semantics (case-insensitive text).</summary>
    public static int Compare(SpreadsheetValue left, SpreadsheetValue right)
    {
        if (left.Kind == right.Kind)
        {
            return left.Kind switch
            {
                SpreadsheetValueKind.Empty => 0,
                SpreadsheetValueKind.Number or SpreadsheetValueKind.Date => left.Number.CompareTo(right.Number),
                SpreadsheetValueKind.Boolean => left.Bool.CompareTo(right.Bool),
                SpreadsheetValueKind.Text => string.Compare(left.Text ?? string.Empty, right.Text ?? string.Empty, StringComparison.OrdinalIgnoreCase),
                SpreadsheetValueKind.Error => left.Error.Kind.CompareTo(right.Error.Kind),
                _ => 0,
            };
        }

        // Empty compares as 0 against number, "" against text, false against bool
        if (left.IsEmpty)
        {
            return right.Kind switch
            {
                SpreadsheetValueKind.Number or SpreadsheetValueKind.Date => 0.0.CompareTo(right.Number),
                SpreadsheetValueKind.Text => string.Compare(string.Empty, right.Text ?? string.Empty, StringComparison.OrdinalIgnoreCase),
                SpreadsheetValueKind.Boolean => false.CompareTo(right.Bool),
                _ => -1,
            };
        }
        if (right.IsEmpty)
        {
            return -Compare(right, left);
        }

        return TypeRank(left.Kind).CompareTo(TypeRank(right.Kind));
    }

    private static int TypeRank(SpreadsheetValueKind kind) => kind switch
    {
        SpreadsheetValueKind.Number or SpreadsheetValueKind.Date => 1,
        SpreadsheetValueKind.Text => 2,
        SpreadsheetValueKind.Boolean => 3,
        SpreadsheetValueKind.Error => 4,
        _ => 0,
    };
}

/// <summary>Horizontal alignment inside a spreadsheet cell.</summary>
public enum SpreadsheetHorizontalAlign
{
    General = 0,
    Left = 1,
    Center = 2,
    Right = 3,
}

/// <summary>Vertical alignment inside a spreadsheet cell.</summary>
public enum SpreadsheetVerticalAlign
{
    Top = 0,
    Middle = 1,
    Bottom = 2,
}

/// <summary>Immutable visual style descriptor for a <see cref="SpreadsheetCell"/>.</summary>
public sealed record class SpreadsheetCellStyle
{
    public static readonly SpreadsheetCellStyle Default = new();

    public bool Bold { get; init; }
    public bool Italic { get; init; }
    public bool Underline { get; init; }
    public bool Strikethrough { get; init; }
    public double? FontSize { get; init; }
    public string? TextColor { get; init; }
    public string? BackgroundColor { get; init; }
    public SpreadsheetHorizontalAlign HorizontalAlign { get; init; } = SpreadsheetHorizontalAlign.General;
    public SpreadsheetVerticalAlign VerticalAlign { get; init; } = SpreadsheetVerticalAlign.Middle;
    public bool WrapText { get; init; }
    public string? NumberFormat { get; init; }
    public bool Border { get; init; }

    public bool IsDefault =>
        !Bold && !Italic && !Underline && !Strikethrough &&
        FontSize is null && TextColor is null && BackgroundColor is null &&
        HorizontalAlign == SpreadsheetHorizontalAlign.General &&
        VerticalAlign == SpreadsheetVerticalAlign.Middle &&
        !WrapText && NumberFormat is null && !Border;
}

/// <summary>Immutable snapshot of a cell's editable/serializable state (used by undo/redo &amp; clipboard).</summary>
public readonly record struct SpreadsheetCellSnapshot(
    string? RawInput,
    SpreadsheetCellStyle? Style,
    bool ReadOnly,
    SpreadsheetValue? CachedValue = null)
{
    public bool IsEmpty => string.IsNullOrEmpty(RawInput) && (Style is null || Style.IsDefault) && !ReadOnly;

    public static SpreadsheetCellSnapshot Empty => default;

    public static SpreadsheetCellSnapshot FromCell(SpreadsheetCell? cell)
        => cell is null
            ? Empty
            : new SpreadsheetCellSnapshot(cell.RawInput, cell.Style, cell.ReadOnly, cell.Value);
}

/// <summary>Sparse cell record holding raw input, formula text, cached computed value, style, and read-only state.</summary>
public sealed class SpreadsheetCell
{
    public string RawInput { get; set; } = string.Empty;

    public string? Formula => RawInput.Length > 1 && RawInput[0] == '=' ? RawInput : null;

    public bool HasFormula => RawInput.Length > 1 && RawInput[0] == '=';

    public SpreadsheetValue Value { get; set; }

    public SpreadsheetCellStyle? Style { get; set; }

    public string? Format
    {
        get => Style?.NumberFormat;
        set
        {
            if (value is null && Style is null) return;
            Style = (Style ?? SpreadsheetCellStyle.Default) with { NumberFormat = value };
            if (Style.IsDefault) Style = null;
        }
    }

    public bool ReadOnly { get; set; }

    public bool IsEmpty =>
        RawInput.Length == 0 &&
        (Style is null || Style.IsDefault) &&
        !ReadOnly &&
        Value.IsEmpty;

    public SpreadsheetCell Clone() => new()
    {
        RawInput = RawInput,
        Value = Value,
        Style = Style,
        ReadOnly = ReadOnly,
    };

    public string ToDisplayString(CultureInfo? culture = null)
    {
        if (Value.Kind == SpreadsheetValueKind.Empty && !HasFormula && RawInput.Length > 0 && RawInput[0] == '\'')
        {
            return string.Empty;
        }
        return Value.ToDisplayString(Style?.NumberFormat, culture);
    }
}

/// <summary>Fully qualified cell coordinate across sheets (case-insensitive sheet name comparison).</summary>
public readonly record struct SpreadsheetSheetCellRef(string SheetName, int Row, int Column)
{
    public SpreadsheetAddress Address => new(Row, Column);

    public bool Equals(SpreadsheetSheetCellRef other)
        => Row == other.Row && Column == other.Column &&
           string.Equals(SheetName, other.SheetName, StringComparison.OrdinalIgnoreCase);

    public override int GetHashCode()
        => HashCode.Combine(StringComparer.OrdinalIgnoreCase.GetHashCode(SheetName ?? string.Empty), Row, Column);
}

/// <summary>Category of workbook change notification.</summary>
public enum SpreadsheetChangeReason
{
    Edit = 0,
    Paste = 1,
    Cut = 2,
    Clear = 3,
    Fill = 4,
    Style = 5,
    Merge = 6,
    Unmerge = 7,
    Resize = 8,
    Freeze = 9,
    Sheet = 10,
    Recalculate = 11,
    Undo = 12,
    Redo = 13,
    Import = 14,
    DataValidation = 15,
}

/// <summary>Workbook mutation notification payload.</summary>
public sealed record SpreadsheetChangeEvent(
    SpreadsheetChangeReason Reason,
    string? SheetId = null,
    int AffectedCells = 0);
