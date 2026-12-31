using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Zero-reflection, NativeAOT-safe deterministic PII scanner, redactor, and local reply restorer
/// (1:1 port of official <c>TKCode.Arc.PiiRedactor</c> extended with SSN, API key, and IPv4 detection).
/// </summary>
public static partial class PiiRedactor
{
    internal const int TypeCount = 7;

    /// <summary>
    /// Finds personal and sensitive data in <paramref name="text"/>, sorted by position, without overlaps
    /// (earlier span wins; for equal start, longer span wins).
    /// </summary>
    public static IReadOnlyList<PiiMatch> Detect(string? text, IEnumerable<string>? names = null)
        => Detect(text, names, enabledTypes: null);

    /// <summary>
    /// Finds personal and sensitive data in <paramref name="text"/>, optionally filtered to
    /// <paramref name="enabledTypes"/>.
    /// </summary>
    public static IReadOnlyList<PiiMatch> Detect(
        string? text,
        IEnumerable<string>? names,
        IReadOnlySet<PiiType>? enabledTypes)
    {
        if (string.IsNullOrEmpty(text)) return [];

        bool wantEmail = enabledTypes is null || enabledTypes.Contains(PiiType.Email);
        bool wantApiKey = enabledTypes is null || enabledTypes.Contains(PiiType.ApiKey);
        bool wantSsn = enabledTypes is null || enabledTypes.Contains(PiiType.Ssn);
        bool wantIp = enabledTypes is null || enabledTypes.Contains(PiiType.IpAddress);
        bool wantCard = enabledTypes is null || enabledTypes.Contains(PiiType.Card);
        bool wantPhone = enabledTypes is null || enabledTypes.Contains(PiiType.Phone);
        bool wantName = enabledTypes is null || enabledTypes.Contains(PiiType.Name);

        var found = new List<PiiMatch>(8);

        if (wantEmail)
        {
            foreach (Match m in EmailPattern().Matches(text))
            {
                found.Add(new PiiMatch(PiiType.Email, m.Index, m.Index + m.Length));
            }
        }

        if (wantApiKey)
        {
            foreach (Match m in ApiKeyPattern().Matches(text))
            {
                found.Add(new PiiMatch(PiiType.ApiKey, m.Index, m.Index + m.Length));
            }
        }

        if (wantSsn)
        {
            foreach (Match m in SsnPattern().Matches(text))
            {
                found.Add(new PiiMatch(PiiType.Ssn, m.Index, m.Index + m.Length));
            }
        }

        if (wantIp)
        {
            foreach (Match m in IpAddressPattern().Matches(text))
            {
                found.Add(new PiiMatch(PiiType.IpAddress, m.Index, m.Index + m.Length));
            }
        }

        if (wantCard || wantPhone)
        {
            foreach (Match m in DigitsPattern().Matches(text))
            {
                string value = m.Value;
                int digits = CountDigits(value);
                if (wantCard && digits is >= 13 and <= 19 && PassesLuhn(value))
                {
                    found.Add(new PiiMatch(PiiType.Card, m.Index, m.Index + m.Length));
                }
                else if (wantPhone && digits is >= 7 and <= 15 && !IsoDatePattern().IsMatch(value)
                         && !SsnPattern().IsMatch(value) && !IpAddressPattern().IsMatch(value))
                {
                    found.Add(new PiiMatch(PiiType.Phone, m.Index, m.Index + m.Length));
                }
            }
        }

        if (wantName)
        {
            if (names is not null)
            {
                foreach (var raw in names)
                {
                    var trimmed = raw?.Trim();
                    if (string.IsNullOrEmpty(trimmed)) continue;

                    int from = 0;
                    while (from < text.Length)
                    {
                        int at = text.IndexOf(trimmed, from, StringComparison.OrdinalIgnoreCase);
                        if (at < 0) break;
                        int end = at + trimmed.Length;
                        if (IsWordBoundary(text, at - 1) && IsWordBoundary(text, end))
                        {
                            found.Add(new PiiMatch(PiiType.Name, at, end));
                        }
                        from = end;
                    }
                }
            }

            foreach (Match m in IntroductionPattern().Matches(text))
            {
                var group = m.Groups["name"];
                if (group.Success && group.Length > 0)
                {
                    found.Add(new PiiMatch(PiiType.Name, group.Index, group.Index + group.Length));
                }
            }
        }

        if (found.Count == 0) return [];

        found.Sort(static (a, b) =>
        {
            int cmp = a.Start.CompareTo(b.Start);
            if (cmp != 0) return cmp;
            cmp = b.Length.CompareTo(a.Length);
            if (cmp != 0) return cmp;
            return Priority(a.Type).CompareTo(Priority(b.Type));
        });

        var result = new List<PiiMatch>(found.Count);
        int reached = 0;
        for (int i = 0; i < found.Count; i++)
        {
            var match = found[i];
            if (match.Start >= reached && match.Length > 0)
            {
                result.Add(match);
                reached = match.End;
            }
        }
        return result;
    }

    /// <summary>
    /// Swaps every span in <paramref name="matches"/> for a numbered placeholder (<c>[NAME_1]</c>, <c>[EMAIL_2]</c>, etc.)
    /// and returns the safe prompt with every entity. Identical normalized values share the same token.
    /// </summary>
    public static PiiRedactionResult Redact(string? text, IEnumerable<PiiMatch>? matches)
    {
        text ??= string.Empty;
        var ordered = new List<(PiiMatch Match, int Index)>();
        if (matches is not null)
        {
            int idx = 0;
            foreach (var m in matches)
            {
                ordered.Add((m, idx++));
            }
            ordered.Sort(static (a, b) =>
            {
                int cmp = a.Match.Start.CompareTo(b.Match.Start);
                return cmp != 0 ? cmp : a.Index.CompareTo(b.Index);
            });
        }

        var entities = new List<PiiEntity>(ordered.Count);
        var tokens = new Dictionary<(PiiType, string), string>();
        HashSet<string>? reserved = null;
        if (text.Contains('['))
        {
            foreach (Match match in PlaceholderPattern().Matches(text))
                (reserved ??= new(StringComparer.OrdinalIgnoreCase)).Add(match.Groups["token"].Value);
        }

        var counters = new int[TypeCount];
        var prompt = new StringBuilder(text.Length + ordered.Count * 8);
        int copied = 0;

        for (int i = 0; i < ordered.Count; i++)
        {
            var match = ordered[i].Match;
            if (match.Start < copied || match.Start < 0 || match.End > text.Length || match.Length <= 0)
            {
                continue;
            }

            string value = text.Substring(match.Start, match.Length);
            var key = (match.Type, Normalize(match.Type, value));
            if (!tokens.TryGetValue(key, out string? token))
            {
                int slot = Math.Clamp((int)match.Type, 0, TypeCount - 1);
                do
                {
                    token = FormattableString.Invariant($"{TokenName(match.Type)}_{++counters[slot]}");
                }
                while (reserved?.Contains(token) == true);
                tokens[key] = token;
            }

            prompt.Append(text, copied, match.Start - copied);
            int promptStart = prompt.Length;
            prompt.Append('[').Append(token).Append(']');
            entities.Add(new PiiEntity(match.Type, match.Start, match.End, value, token, promptStart));
            copied = match.End;
        }

        prompt.Append(text, copied, text.Length - copied);
        return new PiiRedactionResult(prompt.ToString(), entities);
    }

    /// <summary>
    /// Restores original values into a model reply: every placeholder of a known entity (<c>[EMAIL_1]</c>)
    /// becomes its original value. Unknown tokens remain untouched.
    /// </summary>
    public static string Restore(string? reply, IEnumerable<PiiEntity>? entities)
        => RestoreWithRanges(reply, entities, out _);

    /// <summary>The restored reply and where each restored value sits inside it.</summary>
    internal static string RestoreWithRanges(
        string? reply,
        IEnumerable<PiiEntity>? entities,
        out List<PiiRestoredRange> ranges)
    {
        ranges = [];
        if (string.IsNullOrEmpty(reply))
        {
            return reply ?? string.Empty;
        }

        var values = new Dictionary<string, PiiEntity>(StringComparer.Ordinal);
        if (entities is not null)
        {
            foreach (var entity in entities)
            {
                values.TryAdd(entity.Token, entity);
            }
        }

        if (values.Count == 0)
        {
            return reply;
        }

        var builder = new StringBuilder(reply.Length);
        int copied = 0;
        foreach (Match m in PlaceholderPattern().Matches(reply))
        {
            string token = m.Groups["token"].Value;
            if (!values.TryGetValue(token, out var entity))
            {
                continue;
            }

            builder.Append(reply, copied, m.Index - copied);
            ranges.Add(new PiiRestoredRange(entity.Type, token, builder.Length, entity.Value.Length));
            builder.Append(entity.Value);
            copied = m.Index + m.Length;
        }

        builder.Append(reply, copied, reply.Length - copied);
        return builder.ToString();
    }

    /// <summary>Finds all placeholder tokens in <paramref name="text"/>.</summary>
    internal static List<PiiRestoredRange> FindPlaceholders(string? text)
    {
        var ranges = new List<PiiRestoredRange>();
        if (string.IsNullOrEmpty(text))
        {
            return ranges;
        }

        foreach (Match m in PlaceholderPattern().Matches(text))
        {
            var type = m.Groups["type"].Value switch
            {
                "NAME" => PiiType.Name,
                "EMAIL" => PiiType.Email,
                "PHONE" => PiiType.Phone,
                "CARD" => PiiType.Card,
                "SSN" => PiiType.Ssn,
                "APIKEY" => PiiType.ApiKey,
                _ => PiiType.IpAddress,
            };
            ranges.Add(new PiiRestoredRange(type, m.Groups["token"].Value, m.Index, m.Length));
        }

        return ranges;
    }

    /// <summary>The token prefix of a PII category.</summary>
    public static string TokenName(PiiType type) => type switch
    {
        PiiType.Name => "NAME",
        PiiType.Email => "EMAIL",
        PiiType.Phone => "PHONE",
        PiiType.Card => "CARD",
        PiiType.Ssn => "SSN",
        PiiType.ApiKey => "APIKEY",
        _ => "IP",
    };

    /// <summary>Whether the digits of <paramref name="value"/> pass the Luhn check (non-digits are ignored).</summary>
    public static bool PassesLuhn(string? value)
    {
        if (string.IsNullOrEmpty(value)) return false;

        int sum = 0;
        bool doubled = false;
        int count = 0;
        for (int i = value.Length - 1; i >= 0; i--)
        {
            char c = value[i];
            if (c is < '0' or > '9') continue;

            int digit = c - '0';
            if (doubled)
            {
                digit *= 2;
                if (digit > 9) digit -= 9;
            }
            sum += digit;
            doubled = !doubled;
            count++;
        }

        return count > 0 && sum % 10 == 0;
    }

    /// <summary>
    /// Splits a reply into deterministic 3–6 word streaming chunk end-indices
    /// (1:1 port of <c>PiiRedactionStreamText.Chunks</c>).
    /// </summary>
    internal static List<int> StreamChunks(string text)
    {
        var ends = new List<int>();
        if (string.IsNullOrEmpty(text)) return ends;

        int words = 0;
        int target = 3;
        int pattern = 0;
        for (int i = 0; i < text.Length; i++)
        {
            bool endsWord = !char.IsWhiteSpace(text[i]) && (i + 1 == text.Length || char.IsWhiteSpace(text[i + 1]));
            if (!endsWord) continue;

            words++;
            if (words == target || i + 1 == text.Length)
            {
                int end = i + 1;
                while (end < text.Length && char.IsWhiteSpace(text[end]))
                {
                    end++;
                }
                ends.Add(end);
                words = 0;
                pattern++;
                target = 3 + (pattern * 5 % 4);
            }
        }

        if (ends.Count == 0 && text.Length > 0)
        {
            ends.Add(text.Length);
        }
        return ends;
    }

    private static int Priority(PiiType type) => type switch
    {
        PiiType.ApiKey => 0,
        PiiType.Email => 1,
        PiiType.Ssn => 2,
        PiiType.IpAddress => 3,
        PiiType.Card => 4,
        PiiType.Phone => 5,
        _ => 6,
    };

    private static int CountDigits(string value)
    {
        int count = 0;
        for (int i = 0; i < value.Length; i++)
        {
            if (value[i] is >= '0' and <= '9') count++;
        }
        return count;
    }

    private static bool IsWordBoundary(string text, int index)
        => index < 0 || index >= text.Length || !char.IsLetterOrDigit(text[index]);

    private static string Normalize(PiiType type, string value)
    {
        if (type is PiiType.Phone or PiiType.Card or PiiType.Ssn)
        {
            var digits = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (c is >= '0' and <= '9') digits.Append(c);
            }
            return digits.ToString();
        }
        return value.Trim().ToUpperInvariant();
    }

    [GeneratedRegex(@"[A-Za-z0-9._%+-]+@[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}")]
    private static partial Regex EmailPattern();

    [GeneratedRegex(@"(?<![\w-])(?:sk-(?:proj-|live-|test-)?[A-Za-z0-9_-]{16,}|pk_(?:live|test)_[A-Za-z0-9]{12,}|ghp_[A-Za-z0-9]{20,}|AKIA[0-9A-Z]{16}|xox[baprs]-[A-Za-z0-9-]{10,})(?![\w-])")]
    private static partial Regex ApiKeyPattern();

    [GeneratedRegex(@"(?<![\w\d])\d{3}-\d{2}-\d{4}(?![\w\d])")]
    private static partial Regex SsnPattern();

    [GeneratedRegex(@"(?<![\w.])(?:(?:25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)\.){3}(?:25[0-5]|2[0-4]\d|1\d\d|[1-9]?\d)(?![\w.])")]
    private static partial Regex IpAddressPattern();

    [GeneratedRegex(@"(?<![\w@.])\+?\(?\d(?:[ .\-]?\(?\)?[ .\-]?\d)+(?![\w@])")]
    private static partial Regex DigitsPattern();

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}$")]
    private static partial Regex IsoDatePattern();

    [GeneratedRegex(@"(?i:\b(?:I['’]m|I am|this is|my name is))\s+(?<name>\p{Lu}[\p{Ll}'’]+(?:[ \-]\p{Lu}[\p{Ll}'’]+){0,2})")]
    private static partial Regex IntroductionPattern();

    [GeneratedRegex(@"\[(?<token>(?<type>NAME|EMAIL|PHONE|CARD|SSN|APIKEY|IP)_\d+)\]")]
    private static partial Regex PlaceholderPattern();
}
