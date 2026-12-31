using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AwA.Arc.Primitives;

namespace AwA.Arc.Special.Ai;

/// <summary>A piece of a <see cref="ToneTunerParagraph"/>: a sentence, or the whitespace (a space, a line break) between two.</summary>
internal readonly record struct ToneTunerPiece(int Start, int Length, bool IsSentence);

/// <summary>A paragraph of a message: its text, where it starts in the whole message, and its pieces in order.</summary>
internal sealed record ToneTunerParagraph(string Text, int Offset, IReadOnlyList<ToneTunerPiece> Pieces)
{
    /// <summary>The sentences' text in order.</summary>
    public IReadOnlyList<string> Sentences
    {
        get
        {
            var list = new List<string>(Pieces.Count);
            for (int i = 0; i < Pieces.Count; i++)
            {
                if (Pieces[i].IsSentence)
                {
                    list.Add(Text.Substring(Pieces[i].Start, Pieces[i].Length));
                }
            }
            return list;
        }
    }
}

/// <summary>
/// The text model of <see cref="ToneTuner"/> (1:1 port of official <c>TKCode.Arc.ToneTunerText</c>):
/// blank lines split paragraphs, single line breaks keep lines (a sign-off), and a paragraph splits into sentences
/// at a full stop, question or exclamation mark (common abbreviations such as "Ms." excepted) and at each line break.
/// Also provides paragraph/sentence LCS alignment, word-level inserted ranges via <see cref="WordDiff"/>,
/// and the model instruction prompt string.
/// </summary>
internal static class ToneTunerText
{
    private static readonly HashSet<string> s_abbreviations = new(StringComparer.OrdinalIgnoreCase)
    {
        "mr", "ms", "mrs", "dr", "st", "e.g", "i.e", "etc", "vs", "no", "inc", "ltd", "jr", "sr", "approx", "dept",
    };

    /// <summary>Line breaks as <c>\n</c>, outer blank space trimmed.</summary>
    public static string Normalize(string? text) =>
        (text ?? string.Empty).Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Trim();

    /// <summary>The paragraphs of a normalized message.</summary>
    public static List<ToneTunerParagraph> Paragraphs(string text)
    {
        var result = new List<ToneTunerParagraph>();
        int start = -1;
        int end = 0;
        int lineStart = 0;
        while (lineStart <= text.Length)
        {
            int newline = text.IndexOf('\n', lineStart);
            int lineEnd = newline < 0 ? text.Length : newline;
            bool blank = text.AsSpan(lineStart, lineEnd - lineStart).IsWhiteSpace();
            if (blank)
            {
                if (start >= 0)
                {
                    Add(result, text, start, end);
                    start = -1;
                }
            }
            else
            {
                if (start < 0)
                {
                    start = lineStart;
                }
                end = lineEnd;
            }
            if (newline < 0)
            {
                break;
            }
            lineStart = newline + 1;
        }
        if (start >= 0)
        {
            Add(result, text, start, end);
        }
        return result;
    }

    private static void Add(List<ToneTunerParagraph> result, string text, int start, int end)
    {
        string paragraph = text.Substring(start, end - start);
        result.Add(new ToneTunerParagraph(paragraph, start, Pieces(paragraph)));
    }

    /// <summary>The sentences and separators of one paragraph; joined they give the paragraph back exactly.</summary>
    public static List<ToneTunerPiece> Pieces(string paragraph)
    {
        var pieces = new List<ToneTunerPiece>();
        int i = 0;
        int n = paragraph.Length;
        while (i < n)
        {
            if (char.IsWhiteSpace(paragraph[i]))
            {
                int s = i;
                while (i < n && char.IsWhiteSpace(paragraph[i]))
                {
                    i++;
                }
                pieces.Add(new ToneTunerPiece(s, i - s, false));
                continue;
            }
            int start = i;
            while (i < n)
            {
                char c = paragraph[i];
                if (c == '\n')
                {
                    break;
                }
                i++;
                if (c is '.' or '!' or '?' or '…')
                {
                    while (i < n && paragraph[i] is '.' or '!' or '?' or '"' or '\'' or ')' or ']' or '”' or '’')
                    {
                        i++;
                    }
                    if ((i == n || char.IsWhiteSpace(paragraph[i])) && !(c == '.' && EndsWithAbbreviation(paragraph, start, i)))
                    {
                        break;
                    }
                }
            }
            int stop = i;
            while (stop > start && char.IsWhiteSpace(paragraph[stop - 1]))
            {
                stop--;
            }
            pieces.Add(new ToneTunerPiece(start, stop - start, true));
            if (stop < i)
            {
                pieces.Add(new ToneTunerPiece(stop, i - stop, false));
            }
        }
        return Merge(pieces);
    }

    private static List<ToneTunerPiece> Merge(List<ToneTunerPiece> pieces)
    {
        var merged = new List<ToneTunerPiece>(pieces.Count);
        for (int i = 0; i < pieces.Count; i++)
        {
            var piece = pieces[i];
            if (merged.Count > 0 && !piece.IsSentence && !merged[^1].IsSentence)
            {
                var last = merged[^1];
                merged[^1] = last with { Length = last.Length + piece.Length };
            }
            else
            {
                merged.Add(piece);
            }
        }
        return merged;
    }

    private static bool EndsWithAbbreviation(string text, int sentenceStart, int end)
    {
        int dot = text.LastIndexOf('.', end - 1, end - sentenceStart);
        int wordStart = dot;
        while (wordStart > sentenceStart && !char.IsWhiteSpace(text[wordStart - 1]))
        {
            wordStart--;
        }
        if (dot <= wordStart)
        {
            return false;
        }
        string word = text.Substring(wordStart, dot - wordStart).TrimStart('(', '"', '\'');
        return s_abbreviations.Contains(word) || (word.Length == 1 && char.IsUpper(word[0]));
    }

    /// <summary>
    /// How two versions of one paragraph list line up: the number of equal items at the start and at the end.
    /// </summary>
    public static (int Prefix, int Suffix) Align(IReadOnlyList<string> before, IReadOnlyList<string> after)
    {
        int prefix = 0;
        while (prefix < before.Count && prefix < after.Count && before[prefix] == after[prefix])
        {
            prefix++;
        }
        int suffix = 0;
        while (suffix < before.Count - prefix && suffix < after.Count - prefix &&
               before[before.Count - 1 - suffix] == after[after.Count - 1 - suffix])
        {
            suffix++;
        }
        return (prefix, suffix);
    }

    /// <summary>
    /// Which sentence of <paramref name="before"/> each sentence of <paramref name="after"/> keeps (its index), or -1 for a
    /// changed or new one: the longest common subsequence of equal sentences.
    /// </summary>
    public static int[] Match(IReadOnlyList<string> before, IReadOnlyList<string> after)
    {
        int n = before.Count;
        int m = after.Count;
        var table = new int[n + 1, m + 1];
        for (int i = n - 1; i >= 0; i--)
        {
            for (int j = m - 1; j >= 0; j--)
            {
                table[i, j] = before[i] == after[j]
                    ? table[i + 1, j + 1] + 1
                    : Math.Max(table[i + 1, j], table[i, j + 1]);
            }
        }
        var match = new int[m];
        Array.Fill(match, -1);
        int a = 0;
        int b = 0;
        while (a < n && b < m)
        {
            if (before[a] == after[b])
            {
                match[b] = a;
                a++;
                b++;
            }
            else if (table[a + 1, b] >= table[a, b + 1])
            {
                a++;
            }
            else
            {
                b++;
            }
        }
        return match;
    }

    // The mail view compares words independently of whitespace, capitalization
    // and final punctuation. Keep offsets into the original string for painting.
    public static (List<(int Start, int Length)> Ranges, int Words) MailChanges(string original, string text)
    {
        var before = MailWords(original, null);
        var offsets = new List<(int Start, int Length)>();
        var after = MailWords(text, offsets);
        if ((long)before.Count * after.Count > 500_000)
            return Inserted(original, text);

        var matches = Match(before, after);
        var ranges = new List<(int Start, int Length)>();
        int changed = 0;
        for (int i = 0; i < matches.Length; i++)
        {
            if (matches[i] >= 0) continue;
            changed++;
            var (start, length) = offsets[i];
            if (i > 0 && matches[i - 1] < 0 && ranges[^1].Start + ranges[^1].Length == start - 1 && text[start - 1] == ' ')
                ranges[^1] = (ranges[^1].Start, start + length - ranges[^1].Start);
            else
                ranges.Add((start, length));
        }
        return (ranges, changed);
    }

    internal static List<string> MailWords(string text, List<(int Start, int Length)>? positions)
    {
        var result = new List<string>();
        for (int i = 0; i < text.Length;)
        {
            if (char.IsWhiteSpace(text[i]))
            {
                i++;
                continue;
            }
            int start = i;
            while (i < text.Length && !char.IsWhiteSpace(text[i])) i++;
            result.Add(text[start..i].TrimEnd('.', ',', '!', '?', ':', ';').ToLowerInvariant());
            positions?.Add((start, i - start));
        }
        return result;
    }

    /// <summary>
    /// The ranges of <paramref name="text"/> that are new against <paramref name="original"/> (word level, whitespace at
    /// either end left out) and the number of new words.
    /// </summary>
    public static (List<(int Start, int Length)> Ranges, int Words) Inserted(string original, string text)
    {
        var ranges = new List<(int, int)>();
        if (string.Equals(original, text, StringComparison.Ordinal))
        {
            return (ranges, 0);
        }
        var diff = WordDiff.Compute(original, text);
        int position = 0;
        for (int i = 0; i < diff.Segments.Count; i++)
        {
            var segment = diff.Segments[i];
            if (segment.Kind == WordDiffKind.Delete)
            {
                continue;
            }
            if (segment.Kind == WordDiffKind.Insert)
            {
                int lead = 0;
                while (lead < segment.Text.Length && char.IsWhiteSpace(segment.Text[lead]))
                {
                    lead++;
                }
                int trail = 0;
                while (trail < segment.Text.Length - lead && char.IsWhiteSpace(segment.Text[segment.Text.Length - 1 - trail]))
                {
                    trail++;
                }
                int length = segment.Text.Length - lead - trail;
                if (length > 0)
                {
                    ranges.Add((position + lead, length));
                }
            }
            position += segment.Text.Length;
        }
        return (ranges, diff.InsertedWords);
    }

    /// <summary>The instruction a model gets with the draft.</summary>
    public static string Instructions(ToneSettings value)
    {
        var builder = new StringBuilder("Rewrite the customer message below. ");
        builder.Append(value.F switch
        {
            0 => "Formality: casual (plain, relaxed words; contractions are fine). ",
            2 => "Formality: formal (polished and professional; no contractions or slang). ",
            _ => "Formality: balanced (professional but natural). ",
        });
        builder.Append(value.D switch
        {
            0 => "Detail: brief (only what the reader needs; drop background). ",
            2 => "Detail: detailed (explain the cause, the timing and what happens next). ",
            _ => "Detail: standard (about as long as the draft). ",
        });
        builder.Append(value.Voice switch
        {
            ToneVoice.Friendly => "Voice: friendly (warm and approachable). ",
            ToneVoice.Confident => "Voice: confident (direct and sure; no hedging or apologizing twice). ",
            ToneVoice.Empathetic => "Voice: empathetic (acknowledge how the reader feels before the facts). ",
            _ => "Voice: neutral (keep the draft's own voice). ",
        });
        builder.Append("Keep every fact, number, date, amount and name exactly as written. Keep the paragraph breaks, the greeting and the sign off lines. ");
        builder.Append("Return only the rewritten message as plain text, with no preamble or quotes.");
        return builder.ToString();
    }
}
