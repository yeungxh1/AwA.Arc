using System;
using System.Collections.Generic;
using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>Syntax role for a token span inside <see cref="CodeSuggestion"/> diff rows.</summary>
internal enum CodeSuggestionSyntaxKind : byte
{
    None,
    Comment,
    String,
    Number,
    Keyword,
    Type,
    Function,
    Property,
    Tag,
    Punctuation,
}

/// <summary>One syntax-highlighted character span relative to a code row's text.</summary>
internal readonly record struct CodeSuggestionSyntaxSpan(int Start, int Length, CodeSuggestionSyntaxKind Kind);

/// <summary>
/// NativeAOT-safe, zero-reflection, synchronous per-line syntax highlighter for <see cref="CodeSuggestion"/>
/// supporting C#, TypeScript/TSX/JavaScript/JSX, Python, Rust, Go, JSON, HTML/XML/XAML, CSS, and SQL using
/// Arc's exact Light &amp; Dark OKLCH syntax palette.
/// </summary>
internal static class CodeSuggestionHighlighter
{
    private static readonly HashSet<string> s_tsKeywords = new(StringComparer.Ordinal)
    {
        "import", "export", "from", "default", "function", "const", "let", "var", "return", "if", "else",
        "for", "while", "do", "switch", "case", "break", "continue", "try", "catch", "finally", "throw",
        "async", "await", "yield", "new", "delete", "typeof", "instanceof", "in", "of", "as", "is",
        "class", "extends", "implements", "interface", "type", "enum", "namespace", "readonly",
        "public", "private", "protected", "static", "abstract", "override", "get", "set", "super", "this",
        "true", "false", "null", "undefined", "void", "never", "unknown", "any",
    };

    private static readonly HashSet<string> s_csKeywords = new(StringComparer.Ordinal)
    {
        "public", "private", "protected", "internal", "static", "readonly", "sealed", "abstract", "virtual",
        "override", "partial", "async", "await", "class", "struct", "record", "interface", "enum", "namespace",
        "using", "var", "new", "return", "if", "else", "switch", "case", "default", "for", "foreach", "while",
        "do", "break", "continue", "try", "catch", "finally", "throw", "when", "in", "out", "ref", "params",
        "is", "as", "not", "and", "or", "with", "init", "get", "set", "where", "yield", "const", "true",
        "false", "null", "this", "base", "void", "bool", "byte", "short", "int", "long", "float", "double",
        "decimal", "char", "string", "object",
    };

    private static readonly HashSet<string> s_pyKeywords = new(StringComparer.Ordinal)
    {
        "def", "class", "return", "if", "elif", "else", "for", "while", "break", "continue", "pass",
        "import", "from", "as", "try", "except", "finally", "raise", "with", "async", "await", "yield",
        "lambda", "and", "or", "not", "in", "is", "True", "False", "None", "self",
    };

    private static readonly HashSet<string> s_rustGoKeywords = new(StringComparer.Ordinal)
    {
        "fn", "func", "let", "mut", "const", "pub", "struct", "enum", "impl", "trait", "type", "interface",
        "package", "import", "use", "mod", "match", "switch", "case", "default", "if", "else", "for",
        "while", "loop", "break", "continue", "return", "async", "await", "defer", "go", "chan", "select",
        "range", "var", "true", "false", "nil", "self", "Self", "Some", "None", "Ok", "Err",
    };

    private static readonly HashSet<string> s_tsBuiltinTypes = new(StringComparer.Ordinal)
    {
        "string", "number", "boolean", "bigint", "symbol", "object", "Record", "Promise", "Array", "Map", "Set",
        "ReactNode", "FC", "JSX", "HTMLElement",
    };

    /// <summary>Whether the language has a syntax grammar.</summary>
    public static bool Supports(string? language)
    {
        if (string.IsNullOrWhiteSpace(language)) return false;
        string norm = language.Trim().ToLowerInvariant();
        if (norm.StartsWith('.')) norm = norm[1..];
        return norm is not ("txt" or "text" or "plaintext" or "plain" or "log");
    }

    /// <summary>Tokenizes one source line into non-overlapping syntax spans.</summary>
    public static CodeSuggestionSyntaxSpan[] TokenizeLine(ReadOnlySpan<char> line, string language, bool inline = false)
    {
        if (line.IsEmpty || !Supports(language))
        {
            return [];
        }

        string lang = language.Trim().ToLowerInvariant();
        if (lang.StartsWith('.')) lang = lang[1..];

        bool isJson = lang is "json" or "jsonc";
        bool isHtml = lang is "html" or "xml" or "xaml" or "axaml" or "svg" or "vue";
        bool isCss = lang is "css" or "scss" or "less";
        bool isCSharp = lang is "cs" or "csx" or "csharp" or "c#";
        bool isPython = lang is "py" or "python";
        bool isRustGo = lang is "rs" or "rust" or "go";
        bool isTsx = !isJson && !isHtml && !isCss && !isCSharp && !isPython && !isRustGo;

        HashSet<string>? keywords = isCSharp
            ? s_csKeywords
            : isPython
                ? s_pyKeywords
                : isRustGo
                    ? s_rustGoKeywords
                    : isTsx
                        ? s_tsKeywords
                        : null;

        var spans = new List<CodeSuggestionSyntaxSpan>(16);
        int i = 0;
        int n = line.Length;
        bool inTag = false;

        while (i < n)
        {
            char c = line[i];

            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }

            // Line comments: //, #, or HTML <!--
            if ((c == '/' && i + 1 < n && line[i + 1] == '/')
                || (isPython && c == '#')
                || (isHtml && c == '<' && i + 3 < n && line[i + 1] == '!' && line[i + 2] == '-' && line[i + 3] == '-'))
            {
                spans.Add(new(i, n - i, CodeSuggestionSyntaxKind.Comment));
                break;
            }

            // Block comment /* ... */
            if (c == '/' && i + 1 < n && line[i + 1] == '*')
            {
                int start = i;
                i += 2;
                while (i + 1 < n && !(line[i] == '*' && line[i + 1] == '/')) i++;
                i = i + 1 < n ? i + 2 : n;
                spans.Add(new(start, i - start, CodeSuggestionSyntaxKind.Comment));
                continue;
            }

            // Strings ("...", '...', `...`)
            if (c is '"' or '\'' or '`')
            {
                int start = i;
                char quote = c;
                i++;
                while (i < n)
                {
                    if (line[i] == '\\' && i + 1 < n)
                    {
                        i += 2;
                        continue;
                    }
                    if (line[i] == quote)
                    {
                        i++;
                        break;
                    }
                    i++;
                }
                int len = i - start;
                var kind = CodeSuggestionSyntaxKind.String;
                if (isJson)
                {
                    int k = i;
                    while (k < n && char.IsWhiteSpace(line[k])) k++;
                    if (k < n && line[k] == ':')
                    {
                        kind = CodeSuggestionSyntaxKind.Property;
                    }
                }
                spans.Add(new(start, len, kind));
                continue;
            }

            // JSX / HTML tag opening <tag or </tag
            if ((isTsx || isHtml) && c == '<')
            {
                int tagStart = i;
                int j = i + 1;
                if (j < n && line[j] == '/') j++;
                if (j < n && (char.IsLetter(line[j]) || line[j] == '_'))
                {
                    spans.Add(new(tagStart, j - tagStart, CodeSuggestionSyntaxKind.Punctuation));
                    int nameStart = j;
                    while (j < n && (char.IsLetterOrDigit(line[j]) || line[j] is '-' or '_' or '.')) j++;
                    bool isComponent = char.IsUpper(line[nameStart]);
                    spans.Add(new(nameStart, j - nameStart, isComponent ? CodeSuggestionSyntaxKind.Type : CodeSuggestionSyntaxKind.Tag));
                    inTag = true;
                    i = j;
                    continue;
                }
            }

            // Tag closing > or />
            if (inTag && (c == '>' || (c == '/' && i + 1 < n && line[i + 1] == '>')))
            {
                int len = c == '/' ? 2 : 1;
                spans.Add(new(i, len, CodeSuggestionSyntaxKind.Punctuation));
                inTag = false;
                i += len;
                continue;
            }

            // Numbers
            if (char.IsDigit(c) || (c == '-' && i + 1 < n && char.IsDigit(line[i + 1]) && (i == 0 || !char.IsLetterOrDigit(line[i - 1]))))
            {
                int start = i;
                i++;
                while (i < n && (char.IsLetterOrDigit(line[i]) || line[i] is '.' or '_' or '%')) i++;
                spans.Add(new(start, i - start, CodeSuggestionSyntaxKind.Number));
                continue;
            }

            // Identifiers / words
            if (char.IsLetter(c) || c is '_' or '$' or '@')
            {
                int start = i;
                i++;
                while (i < n && (char.IsLetterOrDigit(line[i]) || line[i] is '_' or '$' or '-')) i++;
                var word = line.Slice(start, i - start);
                int k = i;
                while (k < n && line[k] == ' ') k++;
                char nextNonSpace = k < n ? line[k] : '\0';

                CodeSuggestionSyntaxKind kind;
                if (isCss && c == '@')
                {
                    kind = CodeSuggestionSyntaxKind.Keyword;
                }
                else if (isCss && nextNonSpace == ':')
                {
                    kind = CodeSuggestionSyntaxKind.Property;
                }
                else if (inTag && nextNonSpace == '=')
                {
                    kind = CodeSuggestionSyntaxKind.Property;
                }
                else if (isJson && (word.SequenceEqual("true") || word.SequenceEqual("false") || word.SequenceEqual("null")))
                {
                    kind = CodeSuggestionSyntaxKind.Keyword;
                }
                else if (keywords is not null && ContainsWord(keywords, word))
                {
                    kind = CodeSuggestionSyntaxKind.Keyword;
                }
                else if (isTsx && ContainsWord(s_tsBuiltinTypes, word) && (!inline || char.IsUpper(word[0])))
                {
                    kind = CodeSuggestionSyntaxKind.Type;
                }
                else if (nextNonSpace == '(')
                {
                    kind = CodeSuggestionSyntaxKind.Function;
                }
                else if (char.IsUpper(word[0]) && (inline || HasLower(word)))
                {
                    kind = CodeSuggestionSyntaxKind.Type;
                }
                else if (start > 0 && line[start - 1] == '.')
                {
                    kind = nextNonSpace == '(' ? CodeSuggestionSyntaxKind.Function : CodeSuggestionSyntaxKind.Property;
                }
                else if (nextNonSpace == ':' && !inTag)
                {
                    kind = CodeSuggestionSyntaxKind.Property;
                }
                else
                {
                    kind = CodeSuggestionSyntaxKind.None;
                }

                if (kind != CodeSuggestionSyntaxKind.None)
                {
                    spans.Add(new(start, i - start, kind));
                }
                continue;
            }

            // Punctuation
            int pStart = i;
            i++;
            while (i < n && IsPunctuation(line[i]))
            {
                if ((line[i] == '<' && (isTsx || isHtml)) || line[i] is '"' or '\'' or '`') break;
                if (line[i] == '/' && i + 1 < n && (line[i + 1] == '/' || line[i + 1] == '*')) break;
                if (inTag && line[i] == '>') break;
                i++;
            }
            spans.Add(new(pStart, i - pStart, CodeSuggestionSyntaxKind.Punctuation));
        }

        return spans.Count == 0 ? [] : spans.ToArray();
    }

    /// <summary>Exact Arc OKLCH Light &amp; Dark syntax role colors (mirrors official <c>CodeBlockSyntaxColors</c>).</summary>
    public static Color ColorFor(CodeSuggestionSyntaxKind kind, ArcDesignTokens tokens, bool inline = false)
    {
        bool dark = tokens.IsDark;
        if (inline && !tokens.IsHighContrast)
        {
            return kind switch
            {
                CodeSuggestionSyntaxKind.Keyword => dark ? Color.FromRgb(176, 76, 186) : Color.FromRgb(120, 26, 148),
                CodeSuggestionSyntaxKind.String => dark ? Color.FromRgb(218, 149, 0) : Color.FromRgb(149, 96, 0),
                CodeSuggestionSyntaxKind.Number => dark ? Color.FromRgb(97, 161, 238) : Color.FromRgb(0, 82, 181),
                CodeSuggestionSyntaxKind.Function => dark ? Color.FromRgb(63, 148, 241) : Color.FromRgb(0, 88, 229),
                CodeSuggestionSyntaxKind.Type => dark ? Color.FromRgb(140, 188, 238) : Color.FromRgb(22, 58, 112),
                CodeSuggestionSyntaxKind.Comment or CodeSuggestionSyntaxKind.Punctuation => tokens.TextSecondary,
                _ => tokens.Foreground,
            };
        }
        return kind switch
        {
            CodeSuggestionSyntaxKind.Comment => tokens.TextMuted,
            CodeSuggestionSyntaxKind.Punctuation => tokens.TextSecondary,
            CodeSuggestionSyntaxKind.String => dark ? Oklch.ToColor(0.77, 0.15, 150) : Oklch.ToColor(0.46, 0.13, 150),
            CodeSuggestionSyntaxKind.Number => dark ? Oklch.ToColor(0.80, 0.14, 75) : Oklch.ToColor(0.50, 0.14, 55),
            CodeSuggestionSyntaxKind.Keyword => dark ? Oklch.ToColor(0.78, 0.16, 285) : Oklch.ToColor(0.48, 0.15, 285),
            CodeSuggestionSyntaxKind.Type => dark ? Oklch.ToColor(0.79, 0.13, 230) : Oklch.ToColor(0.46, 0.13, 230),
            CodeSuggestionSyntaxKind.Function => dark ? Oklch.ToColor(0.80, 0.13, 25) : Oklch.ToColor(0.43, 0.12, 25),
            CodeSuggestionSyntaxKind.Property => dark ? Oklch.ToColor(0.79, 0.12, 85) : Oklch.ToColor(0.44, 0.12, 85),
            CodeSuggestionSyntaxKind.Tag => dark ? Oklch.ToColor(0.79, 0.13, 230) : Oklch.ToColor(0.46, 0.13, 230),
            _ => tokens.Foreground,
        };
    }

    private static bool ContainsWord(HashSet<string> set, ReadOnlySpan<char> word)
    {
        var lookup = set.GetAlternateLookup<ReadOnlySpan<char>>();
        return lookup.Contains(word);
    }

    private static bool HasLower(ReadOnlySpan<char> word)
    {
        for (int i = 1; i < word.Length; i++)
        {
            if (char.IsLower(word[i])) return true;
        }
        return false;
    }

    private static bool IsPunctuation(char c) =>
        !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c) && c is not ('_' or '$' or '@' or '"' or '\'' or '`');
}
