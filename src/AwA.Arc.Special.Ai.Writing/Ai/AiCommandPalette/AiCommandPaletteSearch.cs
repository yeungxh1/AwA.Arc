using System;
using System.Collections.Generic;
using System.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Character range inside a command label that matched the active search query.</summary>
internal readonly record struct AiCommandPaletteMatchSpan(int Start, int Length);

/// <summary>
/// Ranked search over <see cref="AiCommandPaletteItem"/> entries, matching official
/// <c>TKCode.Arc.AiCommandPaletteSearch</c> semantics with fuzzy fallback and match-span extraction:
/// <list type="bullet">
///   <item>Empty query lists suggested items (or all items if none have <see cref="AiCommandPaletteItem.IsSuggested"/>).</item>
///   <item>Every query word must start a word of label, group, meta, or keywords (or match as a fuzzy subsequence of the label).</item>
///   <item>Groups appear in first-match order; within a group, exact/prefix label matches rank ahead of word/fuzzy matches while preserving stability.</item>
/// </list>
/// </summary>
internal static class AiCommandPaletteSearch
{
    private static readonly char[] s_separators =
        [' ', '\t', ',', '·', '/', '-', '_', '.', ':', '(', ')', '#', '“', '”', '"', '\''];

    /// <summary>Returns grouped, ranked matches for <paramref name="query"/>.</summary>
    public static List<(string? Group, List<AiCommandPaletteItem> Items)> Filter(
        IReadOnlyList<AiCommandPaletteItem> items,
        string? query)
    {
        var words = Words(query);
        var scored = new List<(AiCommandPaletteItem Item, int Rank)>(items.Count);

        if (words.Length == 0)
        {
            bool anySuggested = false;
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i].IsSuggested)
                {
                    anySuggested = true;
                    break;
                }
            }
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (!anySuggested || item.IsSuggested)
                {
                    scored.Add((item, 0));
                }
            }
        }
        else
        {
            string whole = (query ?? string.Empty).Trim();
            for (int i = 0; i < items.Count; i++)
            {
                var item = items[i];
                int rank = Score(item, whole, words);
                if (rank >= 0)
                {
                    scored.Add((item, rank));
                }
            }
        }

        var groups = new List<(string? Group, List<(AiCommandPaletteItem Item, int Rank)> Entries)>();
        for (int i = 0; i < scored.Count; i++)
        {
            var entry = scored[i];
            string? group = string.IsNullOrWhiteSpace(entry.Item.Group) ? null : entry.Item.Group;
            int idx = -1;
            for (int g = 0; g < groups.Count; g++)
            {
                if (string.Equals(groups[g].Group, group, StringComparison.Ordinal))
                {
                    idx = g;
                    break;
                }
            }
            if (idx < 0)
            {
                groups.Add((group, []));
                idx = groups.Count - 1;
            }
            groups[idx].Entries.Add(entry);
        }

        var result = new List<(string? Group, List<AiCommandPaletteItem> Items)>(groups.Count);
        for (int g = 0; g < groups.Count; g++)
        {
            var entries = groups[g].Entries;
            // Stable rank order within group: leading prefix (rank 0) < word-prefix (rank 1) < fuzzy (rank 2).
            var list = new List<AiCommandPaletteItem>(entries.Count);
            for (int tier = 0; tier <= 2; tier++)
            {
                for (int i = 0; i < entries.Count; i++)
                {
                    if (entries[i].Rank == tier)
                    {
                        list.Add(entries[i].Item);
                    }
                }
            }
            result.Add((groups[g].Group, list));
        }

        return result;
    }

    /// <summary>
    /// Returns 0 for leading label prefix match, 1 for word-start match across label/group/meta/keywords,
    /// 2 for fuzzy subsequence match on label, or -1 if no match.
    /// </summary>
    public static int Score(AiCommandPaletteItem item, string wholeQuery, string[] queryWords)
    {
        if (Matches(item, queryWords))
        {
            return item.Label.StartsWith(wholeQuery, StringComparison.OrdinalIgnoreCase) ? 0 : 1;
        }
        if (wholeQuery.Length >= 2 && IsFuzzySubsequence(item.Label, wholeQuery))
        {
            return 2;
        }
        return -1;
    }

    /// <summary>True when every query word starts a word of the item's label, group, meta, or keywords.</summary>
    public static bool Matches(AiCommandPaletteItem item, string[] queryWords)
    {
        var haystack = Words(item.Label + " " + item.Group + " " + item.Meta + " " + item.Keywords);
        for (int w = 0; w < queryWords.Length; w++)
        {
            string word = queryWords[w];
            bool found = false;
            for (int c = 0; c < haystack.Length; c++)
            {
                if (haystack[c].StartsWith(word, StringComparison.Ordinal))
                {
                    found = true;
                    break;
                }
            }
            if (!found)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Returns lower-case words split on separators.</summary>
    public static string[] Words(string? text)
        => string.IsNullOrWhiteSpace(text)
            ? []
            : text.ToLowerInvariant().Split(s_separators, StringSplitOptions.RemoveEmptyEntries);

    /// <summary>
    /// Computes character highlight spans in <paramref name="label"/> for <paramref name="query"/>.
    /// Prefers contiguous word-prefix matches, falling back to fuzzy subsequence indices.
    /// </summary>
    public static List<AiCommandPaletteMatchSpan> HighlightSpans(string label, string? query)
    {
        var spans = new List<AiCommandPaletteMatchSpan>();
        if (string.IsNullOrEmpty(label) || string.IsNullOrWhiteSpace(query))
        {
            return spans;
        }

        string trimmed = query.Trim();
        int wholeIdx = label.IndexOf(trimmed, StringComparison.OrdinalIgnoreCase);
        if (wholeIdx >= 0)
        {
            spans.Add(new AiCommandPaletteMatchSpan(wholeIdx, trimmed.Length));
            return spans;
        }

        var words = Words(trimmed);
        bool anyWordHit = false;
        for (int w = 0; w < words.Length; w++)
        {
            string word = words[w];
            int idx = FindWordStart(label, word);
            if (idx >= 0)
            {
                spans.Add(new AiCommandPaletteMatchSpan(idx, word.Length));
                anyWordHit = true;
            }
        }
        if (anyWordHit)
        {
            NormalizeSpans(spans);
            return spans;
        }

        // Fuzzy subsequence highlight
        int li = 0;
        int spanStart = -1;
        int spanLen = 0;
        for (int qi = 0; qi < trimmed.Length; qi++)
        {
            char qc = char.ToLowerInvariant(trimmed[qi]);
            if (char.IsWhiteSpace(qc)) continue;
            bool matched = false;
            while (li < label.Length)
            {
                if (char.ToLowerInvariant(label[li]) == qc)
                {
                    if (spanStart >= 0 && spanStart + spanLen == li)
                    {
                        spanLen++;
                    }
                    else
                    {
                        if (spanStart >= 0) spans.Add(new AiCommandPaletteMatchSpan(spanStart, spanLen));
                        spanStart = li;
                        spanLen = 1;
                    }
                    li++;
                    matched = true;
                    break;
                }
                li++;
            }
            if (!matched)
            {
                spans.Clear();
                return spans;
            }
        }
        if (spanStart >= 0) spans.Add(new AiCommandPaletteMatchSpan(spanStart, spanLen));
        return spans;
    }

    private static bool IsFuzzySubsequence(string label, string query)
    {
        int li = 0;
        for (int qi = 0; qi < query.Length; qi++)
        {
            char qc = char.ToLowerInvariant(query[qi]);
            if (char.IsWhiteSpace(qc)) continue;
            bool found = false;
            while (li < label.Length)
            {
                if (char.ToLowerInvariant(label[li++]) == qc)
                {
                    found = true;
                    break;
                }
            }
            if (!found) return false;
        }
        return true;
    }

    private static int FindWordStart(string label, string lowerWord)
    {
        for (int i = 0; i <= label.Length - lowerWord.Length; i++)
        {
            bool boundary = i == 0 || Array.IndexOf(s_separators, label[i - 1]) >= 0;
            if (boundary && label.AsSpan(i, lowerWord.Length).Equals(lowerWord.AsSpan(), StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }
        return -1;
    }

    private static void NormalizeSpans(List<AiCommandPaletteMatchSpan> spans)
    {
        if (spans.Count <= 1) return;
        spans.Sort(static (a, b) => a.Start.CompareTo(b.Start));
        int write = 0;
        for (int i = 1; i < spans.Count; i++)
        {
            var cur = spans[write];
            var next = spans[i];
            if (next.Start <= cur.Start + cur.Length)
            {
                int end = Math.Max(cur.Start + cur.Length, next.Start + next.Length);
                spans[write] = new AiCommandPaletteMatchSpan(cur.Start, end - cur.Start);
            }
            else
            {
                spans[++write] = next;
            }
        }
        if (write + 1 < spans.Count)
        {
            spans.RemoveRange(write + 1, spans.Count - write - 1);
        }
    }
}

/// <summary>One piece of streamed answer text: a word (with any attached [n] citations) or a paragraph break.</summary>
internal readonly record struct AiCommandPaletteWord(string Text, bool IsBreak);

/// <summary>
/// Splits streamed text into whole words (1:1 with official <c>TKCode.Arc.AiCommandPaletteWordQueue</c>).
/// A word is only released once whitespace follows it (or <see cref="Complete"/> is called), so a half-streamed word never shows.
/// </summary>
internal sealed class AiCommandPaletteWordQueue
{
    private readonly StringBuilder _pending = new();
    private readonly Queue<AiCommandPaletteWord> _words = new();
    private bool _complete;
    private bool _emitted;

    public int Count => _words.Count;
    public bool IsDrained => _complete && _words.Count == 0;
    public bool IsComplete => _complete;

    public void Push(string text)
    {
        if (_complete || string.IsNullOrEmpty(text))
        {
            return;
        }
        _pending.Append(text);
        Scan(final: false);
    }

    public void Complete()
    {
        if (_complete)
        {
            return;
        }
        Scan(final: true);
        _complete = true;
    }

    public List<AiCommandPaletteWord> Take(int count)
    {
        var taken = new List<AiCommandPaletteWord>(Math.Min(count, _words.Count));
        int words = 0;
        while (words < count && _words.Count > 0)
        {
            var next = _words.Dequeue();
            taken.Add(next);
            if (!next.IsBreak)
            {
                words++;
            }
        }
        return taken;
    }

    private void Scan(bool final)
    {
        string text = _pending.ToString();
        int i = 0;
        int consumed = 0;
        while (true)
        {
            int spaceStart = i;
            bool newline = false;
            while (i < text.Length && char.IsWhiteSpace(text[i]))
            {
                newline |= text[i] == '\n';
                i++;
            }
            if (i == text.Length)
            {
                consumed = final ? text.Length : spaceStart;
                break;
            }
            if (newline && _emitted)
            {
                _words.Enqueue(new AiCommandPaletteWord(string.Empty, true));
            }
            int start = i;
            while (i < text.Length && !char.IsWhiteSpace(text[i]))
            {
                i++;
            }
            if (i == text.Length && !final)
            {
                consumed = start;
                break;
            }
            _words.Enqueue(new AiCommandPaletteWord(text[start..i], false));
            _emitted = true;
            consumed = i;
        }
        if (consumed > 0)
        {
            _pending.Remove(0, consumed);
        }
    }
}

/// <summary>Parses inline <c>[n]</c> citations from answer words (1:1 with official <c>TKCode.Arc.AiCommandPaletteCitations</c>).</summary>
internal static class AiCommandPaletteCitations
{
    /// <summary>Splits a word into text pieces (<c>Number == 0</c>) and 1-based citations (<c>Number &gt;= 1</c>).</summary>
    public static List<(string Text, int Number)> Split(string word, int sourceCount)
    {
        var parts = new List<(string, int)>();
        int i = 0;
        int textStart = 0;
        while (i < word.Length)
        {
            if (word[i] == '[')
            {
                int close = word.IndexOf(']', i + 1);
                if (close > i + 1
                    && int.TryParse(word.AsSpan(i + 1, close - i - 1), out int number)
                    && number >= 1
                    && number <= sourceCount)
                {
                    if (i > textStart)
                    {
                        parts.Add((word[textStart..i], 0));
                    }
                    parts.Add((word[i..(close + 1)], number));
                    i = close + 1;
                    textStart = i;
                    continue;
                }
            }
            i++;
        }
        if (textStart < word.Length)
        {
            parts.Add((word[textStart..], 0));
        }
        return parts;
    }

    /// <summary>Strips <c>[n]</c> citations for plain-text copy and screen-reader announcements.</summary>
    public static string Plain(string text)
    {
        var sb = new StringBuilder(text.Length);
        int i = 0;
        while (i < text.Length)
        {
            if (text[i] == '[')
            {
                int close = text.IndexOf(']', i + 1);
                if (close > i + 1 && int.TryParse(text.AsSpan(i + 1, close - i - 1), out _))
                {
                    while (sb.Length > 0 && sb[^1] == ' ')
                    {
                        sb.Length--;
                    }
                    i = close + 1;
                    continue;
                }
            }
            sb.Append(text[i]);
            i++;
        }
        return sb.ToString();
    }
}
