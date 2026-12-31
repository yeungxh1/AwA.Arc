using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AwA.Arc.RichTextEditor;

/// <summary>
/// Bidirectional Markdown converter for <see cref="RichTextDocument"/> supporting headings, inline formatting,
/// links, blockquotes, nested bullet/ordered/task lists, fenced code blocks with languages, horizontal rules,
/// images, and GFM pipe tables.
/// </summary>
public static partial class RichTextMarkdownConverter
{
    /// <summary>Converts a <see cref="RichTextDocument"/> to GitHub Flavored Markdown.</summary>
    public static string ToMarkdown(RichTextDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var blocks = document.Blocks;
        var sb = new StringBuilder();
        var orderedCounters = new Dictionary<int, int>();

        for (int i = 0; i < blocks.Length; i++)
        {
            var block = blocks[i];
            if (i > 0)
            {
                bool tightList = block.IsListItem && blocks[i - 1].IsListItem;
                sb.Append(tightList ? "\n" : "\n\n");
            }

            if (block.Kind != RichTextBlockKind.OrderedListItem)
            {
                orderedCounters.Clear();
            }

            switch (block.Kind)
            {
                case RichTextBlockKind.Heading1:
                    sb.Append("# ").Append(FormatInlineRuns(block.Runs));
                    break;

                case RichTextBlockKind.Heading2:
                    sb.Append("## ").Append(FormatInlineRuns(block.Runs));
                    break;

                case RichTextBlockKind.Heading3:
                    sb.Append("### ").Append(FormatInlineRuns(block.Runs));
                    break;

                case RichTextBlockKind.BlockQuote:
                {
                    string content = FormatInlineRuns(block.Runs);
                    string[] lines = content.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
                    for (int l = 0; l < lines.Length; l++)
                    {
                        if (l > 0) sb.Append('\n');
                        sb.Append("> ").Append(lines[l]);
                    }
                    break;
                }

                case RichTextBlockKind.BulletListItem:
                    AppendIndent(sb, block.IndentLevel);
                    sb.Append("- ").Append(FormatInlineRuns(block.Runs));
                    break;

                case RichTextBlockKind.OrderedListItem:
                {
                    int lvl = block.IndentLevel;
                    // Clear deeper levels when returning to shallower indent.
                    var toRemove = new List<int>();
                    foreach (int key in orderedCounters.Keys)
                    {
                        if (key > lvl) toRemove.Add(key);
                    }
                    for (int r = 0; r < toRemove.Count; r++) orderedCounters.Remove(toRemove[r]);

                    int num = orderedCounters.TryGetValue(lvl, out int prev) ? prev + 1 : 1;
                    orderedCounters[lvl] = num;
                    AppendIndent(sb, lvl);
                    sb.Append(num.ToString(CultureInfo.InvariantCulture)).Append(". ").Append(FormatInlineRuns(block.Runs));
                    break;
                }

                case RichTextBlockKind.TaskListItem:
                    AppendIndent(sb, block.IndentLevel);
                    sb.Append(block.IsChecked ? "- [x] " : "- [ ] ").Append(FormatInlineRuns(block.Runs));
                    break;

                case RichTextBlockKind.CodeBlock:
                {
                    string code = block.PlainText;
                    string fence = code.Contains("```", StringComparison.Ordinal) ? "````" : "```";
                    sb.Append(fence);
                    if (!string.IsNullOrWhiteSpace(block.Language))
                    {
                        sb.Append(block.Language);
                    }
                    sb.Append('\n').Append(code).Append('\n').Append(fence);
                    break;
                }

                case RichTextBlockKind.HorizontalRule:
                    sb.Append("---");
                    break;

                case RichTextBlockKind.Image:
                    sb.Append("![").Append(EscapeBracket(block.ImageAlt ?? string.Empty)).Append("](").Append(block.ImageSrc ?? string.Empty).Append(')');
                    break;

                case RichTextBlockKind.Table:
                    WriteMarkdownTable(block, sb);
                    break;

                default:
                    sb.Append(FormatInlineRuns(block.Runs));
                    break;
            }
        }

        return sb.ToString();
    }

    /// <summary>Parses GitHub Flavored Markdown into a <see cref="RichTextDocument"/>.</summary>
    public static RichTextDocument FromMarkdown(string? markdown)
    {
        if (string.IsNullOrEmpty(markdown))
        {
            return new RichTextDocument([RichTextBlock.EmptyParagraph()]);
        }

        string[] lines = markdown.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        var blocks = new List<RichTextBlock>();
        var paragraphLines = new List<string>();

        void FlushParagraph()
        {
            if (paragraphLines.Count > 0)
            {
                string joined = string.Join(" ", paragraphLines);
                blocks.Add(new RichTextBlock(RichTextBlockKind.Paragraph, ParseInline(joined)));
                paragraphLines.Clear();
            }
        }

        int i = 0;
        while (i < lines.Length)
        {
            string line = lines[i];

            // Fenced code block (``` or ~~~)
            var fenceMatch = FenceOpenRegex().Match(line);
            if (fenceMatch.Success)
            {
                FlushParagraph();
                string fenceChars = fenceMatch.Groups[1].Value;
                char fenceChar = fenceChars[0];
                int fenceLen = fenceChars.Length;
                string lang = fenceMatch.Groups[2].Value.Trim();
                int spaceIdx = lang.IndexOf(' ');
                if (spaceIdx > 0) lang = lang.Substring(0, spaceIdx);

                var codeLines = new List<string>();
                i++;
                while (i < lines.Length)
                {
                    string trimmed = lines[i].Trim();
                    if (trimmed.Length >= fenceLen && IsClosingFence(trimmed, fenceChar))
                    {
                        i++;
                        break;
                    }
                    codeLines.Add(lines[i]);
                    i++;
                }
                blocks.Add(RichTextBlock.CreateCodeBlock(string.IsNullOrEmpty(lang) ? null : lang, string.Join("\n", codeLines)));
                continue;
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                FlushParagraph();
                i++;
                continue;
            }

            // Standalone image line
            var imgMatch = ImageLineRegex().Match(line);
            if (imgMatch.Success)
            {
                FlushParagraph();
                string alt = imgMatch.Groups[1].Value;
                string src = imgMatch.Groups[2].Value.Trim();
                blocks.Add(RichTextBlock.CreateImage(src, alt));
                i++;
                continue;
            }

            // GFM Pipe Table
            if (i + 1 < lines.Length && line.Contains('|'))
            {
                var headerCells = SplitTableCells(line);
                var alignments = ParseTableAlignments(lines[i + 1], headerCells.Count);
                if (alignments is not null)
                {
                    FlushParagraph();
                    var tableRows = new List<RichTextTableRow>();
                    var headerBuilder = ImmutableArray.CreateBuilder<RichTextTableCell>(headerCells.Count);
                    for (int c = 0; c < headerCells.Count; c++)
                    {
                        headerBuilder.Add(new RichTextTableCell(ParseInline(headerCells[c]), isHeader: true, alignment: alignments[c]));
                    }
                    tableRows.Add(new RichTextTableRow(headerBuilder.MoveToImmutable(), isHeader: true));
                    i += 2;

                    while (i < lines.Length && !string.IsNullOrWhiteSpace(lines[i]) && lines[i].Contains('|'))
                    {
                        var rowCells = SplitTableCells(lines[i]);
                        var cellBuilder = ImmutableArray.CreateBuilder<RichTextTableCell>(alignments.Length);
                        for (int c = 0; c < alignments.Length; c++)
                        {
                            string cellText = c < rowCells.Count ? rowCells[c] : string.Empty;
                            cellBuilder.Add(new RichTextTableCell(ParseInline(cellText), isHeader: false, alignment: alignments[c]));
                        }
                        tableRows.Add(new RichTextTableRow(cellBuilder.MoveToImmutable(), isHeader: false));
                        i++;
                    }

                    blocks.Add(new RichTextBlock(RichTextBlockKind.Table, tableRows: tableRows));
                    continue;
                }
            }

            // Heading (# .. ######)
            var headingMatch = HeadingRegex().Match(line);
            if (headingMatch.Success)
            {
                FlushParagraph();
                int level = headingMatch.Groups[1].Value.Length;
                var kind = level switch
                {
                    1 => RichTextBlockKind.Heading1,
                    2 => RichTextBlockKind.Heading2,
                    _ => RichTextBlockKind.Heading3,
                };
                blocks.Add(new RichTextBlock(kind, ParseInline(headingMatch.Groups[2].Value.Trim())));
                i++;
                continue;
            }

            // Horizontal rule (---, ***, ___)
            if (RuleRegex().IsMatch(line))
            {
                FlushParagraph();
                blocks.Add(RichTextBlock.CreateHorizontalRule());
                i++;
                continue;
            }

            // Blockquote (> ...)
            if (QuoteRegex().IsMatch(line))
            {
                FlushParagraph();
                var quoteLines = new List<string>();
                while (i < lines.Length && QuoteRegex().IsMatch(lines[i]))
                {
                    quoteLines.Add(QuotePrefixRegex().Replace(lines[i], string.Empty, 1));
                    i++;
                }
                string quoteJoined = string.Join("\n", quoteLines);
                blocks.Add(new RichTextBlock(RichTextBlockKind.BlockQuote, ParseInline(quoteJoined)));
                continue;
            }

            // List items (Task, Bullet, Ordered)
            var listMatch = ListItemRegex().Match(line);
            if (listMatch.Success)
            {
                FlushParagraph();
                int spaces = listMatch.Groups[1].Value.Replace("\t", "  ", StringComparison.Ordinal).Length;
                int indent = Math.Clamp(spaces / 2, 0, RichTextBlock.MaxIndentLevel);
                string marker = listMatch.Groups[2].Value;
                string content = listMatch.Groups[3].Value;

                if (char.IsAsciiDigit(marker[0]))
                {
                    blocks.Add(new RichTextBlock(RichTextBlockKind.OrderedListItem, ParseInline(content), indentLevel: indent));
                }
                else
                {
                    var taskMatch = TaskPrefixRegex().Match(content);
                    if (taskMatch.Success)
                    {
                        bool isChecked = !string.Equals(taskMatch.Groups[1].Value, " ", StringComparison.Ordinal);
                        string taskText = content.Substring(taskMatch.Length);
                        blocks.Add(new RichTextBlock(RichTextBlockKind.TaskListItem, ParseInline(taskText), isChecked: isChecked, indentLevel: indent));
                    }
                    else
                    {
                        blocks.Add(new RichTextBlock(RichTextBlockKind.BulletListItem, ParseInline(content), indentLevel: indent));
                    }
                }
                i++;
                continue;
            }

            paragraphLines.Add(line.Trim());
            i++;
        }

        FlushParagraph();

        return blocks.Count == 0
            ? new RichTextDocument([RichTextBlock.EmptyParagraph()])
            : new RichTextDocument(blocks);
    }

    /// <summary>Returns true when plain text appears to contain Markdown structural or inline syntax.</summary>
    public static bool LooksLikeMarkdown(string? text) =>
        !string.IsNullOrWhiteSpace(text) && MarkdownHeuristicRegex().IsMatch(text);

    /// <summary>Normalizes user-entered URLs by adding https:// or mailto: when a scheme is omitted.</summary>
    public static string NormalizeUrl(string? input)
    {
        string url = (input ?? string.Empty).Trim();
        if (url.Length == 0)
        {
            return string.Empty;
        }
        if (SchemeRegex().IsMatch(url) || url.StartsWith('/') || url.StartsWith('#'))
        {
            return url;
        }
        if (EmailRegex().IsMatch(url))
        {
            return "mailto:" + url;
        }
        return "https://" + url;
    }

    /* ----------------------------------------------------------------------------------------------------------
     * Markdown Export Helpers
     * -------------------------------------------------------------------------------------------------------- */

    private static void AppendIndent(StringBuilder sb, int level)
    {
        for (int i = 0; i < level; i++)
        {
            sb.Append("  ");
        }
    }

    private static string FormatInlineRuns(ImmutableArray<RichTextRun> runs)
    {
        if (runs.IsDefaultOrEmpty)
        {
            return string.Empty;
        }

        var sb = new StringBuilder();
        for (int i = 0; i < runs.Length; i++)
        {
            var run = runs[i];
            string text = run.Text;

            if ((run.Marks & RichTextMarks.InlineCode) != 0)
            {
                int longest = 0, consecutive = 0;
                foreach (char ch in text)
                {
                    consecutive = ch == '`' ? consecutive + 1 : 0;
                    longest = Math.Max(longest, consecutive);
                }
                string delim = new('`', longest + 1);
                bool pad = text.StartsWith('`') || text.EndsWith('`') || (text.StartsWith(' ') && text.EndsWith(' ') && text.Trim(' ').Length > 0);
                string inner = pad ? $" {text} " : text;
                text = $"{delim}{inner}{delim}";
            }
            else
            {
                text = MarkdownLiteralRegex().Replace(text, @"\$0");
                if ((run.Marks & RichTextMarks.Bold) != 0) text = $"**{text}**";
                if ((run.Marks & RichTextMarks.Italic) != 0) text = $"*{text}*";
                if ((run.Marks & RichTextMarks.Strikethrough) != 0) text = $"~~{text}~~";
                if ((run.Marks & RichTextMarks.Underline) != 0) text = $"<u>{text}</u>";
                if ((run.Marks & RichTextMarks.Highlight) != 0) text = $"<mark>{text}</mark>";
                if ((run.Marks & RichTextMarks.Superscript) != 0) text = $"<sup>{text}</sup>";
                if ((run.Marks & RichTextMarks.Subscript) != 0) text = $"<sub>{text}</sub>";
            }

            if (!string.IsNullOrWhiteSpace(run.LinkUrl))
            {
                text = $"[{text}]({run.LinkUrl})";
            }

            sb.Append(text);
        }

        return sb.ToString();
    }

    private static void WriteMarkdownTable(RichTextBlock block, StringBuilder sb)
    {
        var rows = block.TableRows;
        if (rows.IsDefaultOrEmpty)
        {
            return;
        }

        int cols = rows[0].Cells.Length;
        for (int r = 0; r < rows.Length; r++)
        {
            if (r > 0) sb.Append('\n');
            var row = rows[r];
            sb.Append('|');
            for (int c = 0; c < cols; c++)
            {
                string cellMd = c < row.Cells.Length ? FormatInlineRuns(row.Cells[c].Runs) : string.Empty;
                cellMd = cellMd.Replace("|", "\\|", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);
                sb.Append(' ').Append(cellMd).Append(" |");
            }

            if (r == 0)
            {
                sb.Append("\n|");
                for (int c = 0; c < cols; c++)
                {
                    var align = c < row.Cells.Length ? row.Cells[c].Alignment : RichTextAlignment.Start;
                    string sep = align switch
                    {
                        RichTextAlignment.Center => ":---:",
                        RichTextAlignment.End => "---:",
                        _ => "---",
                    };
                    sb.Append(' ').Append(sep).Append(" |");
                }
            }
        }
    }

    private static string EscapeBracket(string s) => s.Replace("]", "\\]", StringComparison.Ordinal);

    /* ----------------------------------------------------------------------------------------------------------
     * Markdown Import Helpers
     * -------------------------------------------------------------------------------------------------------- */

    internal static ImmutableArray<RichTextRun> ParseInline(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return ImmutableArray<RichTextRun>.Empty;
        }

        // Convert Markdown inline syntax to clean HTML and parse via RichTextHtmlConverter so nested marks work reliably.
        // Protect escaped punctuation and code spans together, before applying inline marks.
        var codeSlots = new List<string>();
        string html = ProtectedInlineRegex().Replace(text, match =>
        {
            if (match.Groups[1].Success)
            {
                codeSlots.Add(RichTextHtmlConverter.Escape(match.Groups[1].Value));
            }
            else
            {
                string code = match.Groups[3].Value;
                if (code.StartsWith(' ') && code.EndsWith(' ') && code.Trim(' ').Length > 0) code = code[1..^1];
                codeSlots.Add("<code>" + RichTextHtmlConverter.Escape(code) + "</code>");
            }
            return "\u0000" + (codeSlots.Count - 1).ToString(CultureInfo.InvariantCulture) + "\u0000";
        });

        html = RichTextHtmlConverter.Escape(html);
        html = LinkRegex().Replace(html, match =>
        {
            string label = match.Groups[1].Value;
            string rawUrl = RichTextHtmlConverter.DecodeEntities(match.Groups[2].Value);
            return RichTextHtmlConverter.IsSafeUrl(rawUrl)
                ? $"<a href=\"{match.Groups[2].Value}\">{label}</a>"
                : label;
        });

        html = BoldRegex().Replace(html, "<strong>$2</strong>");
        html = StrikeRegex().Replace(html, "<s>$1</s>");
        html = ItalicStarRegex().Replace(html, "$1<em>$2</em>");
        html = ItalicUnderscoreRegex().Replace(html, "$1<em>$2</em>");

        // Restore whitelisted inline HTML tags written inside Markdown (<u>, <mark>, <sup>, <sub>).
        for (int pass = 0; pass < 3 && InlineHtmlTagRegex().IsMatch(html); pass++)
        {
            html = InlineHtmlTagRegex().Replace(html, "<$1>$2</$1>");
        }

        html = CodeSlotRegex().Replace(html, match =>
        {
            return int.TryParse(match.Groups[1].Value, CultureInfo.InvariantCulture, out int idx) && idx < codeSlots.Count
                ? codeSlots[idx] : match.Value;
        });

        var doc = RichTextHtmlConverter.FromHtml("<p>" + html + "</p>");
        return doc.Blocks.Length > 0 ? doc.Blocks[0].Runs : ImmutableArray<RichTextRun>.Empty;
    }

    private static bool IsClosingFence(string trimmedLine, char fenceChar)
    {
        for (int i = 0; i < trimmedLine.Length; i++)
        {
            if (trimmedLine[i] != fenceChar)
            {
                return false;
            }
        }
        return true;
    }

    private static List<string> SplitTableCells(string line)
    {
        string trimmed = line.Trim();
        var cells = new List<string>();
        var current = new StringBuilder();
        for (int i = 0; i < trimmed.Length; i++)
        {
            char c = trimmed[i];
            if (c == '\\' && i + 1 < trimmed.Length && trimmed[i + 1] == '|')
            {
                current.Append('|');
                i++;
            }
            else if (c == '|')
            {
                cells.Add(current.ToString().Trim());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }
        cells.Add(current.ToString().Trim());

        if (trimmed.StartsWith('|') && cells.Count > 0)
        {
            cells.RemoveAt(0);
        }
        if (trimmed.EndsWith('|') && !trimmed.EndsWith("\\|", StringComparison.Ordinal) && cells.Count > 0)
        {
            cells.RemoveAt(cells.Count - 1);
        }
        return cells;
    }

    private static RichTextAlignment[]? ParseTableAlignments(string delimiterLine, int expectedColumns)
    {
        if (expectedColumns <= 0 || !delimiterLine.Contains('-') || !TableRuleRegex().IsMatch(delimiterLine))
        {
            return null;
        }

        var cells = SplitTableCells(delimiterLine);
        if (cells.Count != expectedColumns)
        {
            return null;
        }

        var result = new RichTextAlignment[expectedColumns];
        for (int i = 0; i < cells.Count; i++)
        {
            string cell = cells[i];
            if (cell.Length < 3 || !TableCellRuleRegex().IsMatch(cell))
            {
                return null;
            }
            bool left = cell.StartsWith(':');
            bool right = cell.EndsWith(':');
            result[i] = left && right
                ? RichTextAlignment.Center
                : right
                    ? RichTextAlignment.End
                    : RichTextAlignment.Start;
        }
        return result;
    }

    [GeneratedRegex(@"^\s*(`{3,}(?!`)(?!.*`)|~{3,})(.*)$")]
    private static partial Regex FenceOpenRegex();

    [GeneratedRegex(@"^\s{0,3}(#{1,6})\s+(.*)$")]
    private static partial Regex HeadingRegex();

    [GeneratedRegex(@"^\s{0,3}([-*_])(?:\s*\1){2,}\s*$")]
    private static partial Regex RuleRegex();

    [GeneratedRegex(@"^\s{0,3}>\s?")]
    private static partial Regex QuoteRegex();

    [GeneratedRegex(@"^\s{0,3}>\s?")]
    private static partial Regex QuotePrefixRegex();

    [GeneratedRegex(@"^(\s*)([-*+]|\d+\.)\s+(.*)$")]
    private static partial Regex ListItemRegex();

    [GeneratedRegex(@"^\[( |x|X)\]\s+")]
    private static partial Regex TaskPrefixRegex();

    [GeneratedRegex(@"^\s*!\[([^\]]*)\]\(([^)\s]+)\)\s*$")]
    private static partial Regex ImageLineRegex();

    [GeneratedRegex(@"^\s*\|?[\s:\-|]+\|?\s*$")]
    private static partial Regex TableRuleRegex();

    [GeneratedRegex(@"^:?-+:?$")]
    private static partial Regex TableCellRuleRegex();

    [GeneratedRegex(@"[\\`*_~\[\]<>#|]|(?m:(?<=^\s*)[-+]|(?<=\d)\.(?=\s))")]
    private static partial Regex MarkdownLiteralRegex();

    [GeneratedRegex(@"\\([!-/:-@\[-`{-~])|(?<!`)(`+)(?!`)(.+?)(?<!`)\2(?!`)")]
    private static partial Regex ProtectedInlineRegex();

    [GeneratedRegex(@"\[([^\]]+)\]\(([^)\s]+)\)")]
    private static partial Regex LinkRegex();

    [GeneratedRegex(@"(\*\*|__)(?=\S)(.+?)(?<=\S)\1")]
    private static partial Regex BoldRegex();

    [GeneratedRegex(@"~~(?=\S)(.+?)(?<=\S)~~")]
    private static partial Regex StrikeRegex();

    [GeneratedRegex(@"(^|[^*])\*([^*\s][^*]*?)\*(?!\*)")]
    private static partial Regex ItalicStarRegex();

    [GeneratedRegex(@"(^|[^\w])_([^_\s][^_]*?)_(?!\w)")]
    private static partial Regex ItalicUnderscoreRegex();

    [GeneratedRegex(@"&lt;(u|mark|sup|sub)&gt;(.*?)&lt;/\1&gt;", RegexOptions.IgnoreCase)]
    private static partial Regex InlineHtmlTagRegex();

    [GeneratedRegex(@"\u0000(\d+)\u0000")]
    private static partial Regex CodeSlotRegex();

    [GeneratedRegex(@"^(#{1,6}\s|>\s|[-*+]\s|\d+\.\s|```|~~~|---|\*\*\*|\|.+\|)|(\*\*[^*]+\*\*|~~[^~]+~~|`[^`]+`|\[[^\]]+\]\([^)]+\))", RegexOptions.Multiline)]
    private static partial Regex MarkdownHeuristicRegex();

    [GeneratedRegex(@"^[a-zA-Z][a-zA-Z0-9+.\-]*:")]
    private static partial Regex SchemeRegex();

    [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$")]
    private static partial Regex EmailRegex();
}
