using System;
using System.Collections.Generic;
using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>Syntax token role for <see cref="InstallSnippetHighlighter"/>.</summary>
internal enum InstallSnippetSyntaxKind : byte
{
    None = 0,
    Comment,
    String,
    Number,
    Keyword,
    Type,
    Function,
    Property,
    Command,
    Flag,
    Tag,
    Punctuation,
}

/// <summary>One syntax-highlighted character span within a single line of code.</summary>
internal readonly record struct InstallSnippetSyntaxSpan(int Start, int Length, InstallSnippetSyntaxKind Kind);

/// <summary>
/// NativeAOT-safe, zero-reflection, synchronous, memoized (64-entry cache) syntax highlighter for
/// <see cref="InstallSnippet"/> supporting Bash/Shell/cURL, TypeScript/JavaScript, Python, Go, C#/.NET,
/// HTML/XML, JSON, and YAML in Arc's Light and Dark OKLCH syntax palettes.
/// </summary>
internal static class InstallSnippetHighlighter
{
    private const int CacheCapacity = 64;

    private static readonly Dictionary<string, InstallSnippetSyntaxSpan[][]> s_cache = new(StringComparer.Ordinal);
#if NET9_0_OR_GREATER
    private static readonly System.Threading.Lock s_gate = new();
#else
    private static readonly object s_gate = new();
#endif

    private static readonly HashSet<string> s_tsKeywords = new(StringComparer.Ordinal)
    {
        "import", "export", "from", "default", "function", "const", "let", "var", "return", "if", "else",
        "for", "while", "do", "switch", "case", "break", "continue", "try", "catch", "finally", "throw",
        "async", "await", "yield", "new", "typeof", "in", "of", "as", "is", "class", "extends",
        "interface", "type", "enum", "true", "false", "null", "undefined", "void",
    };

    private static readonly HashSet<string> s_pyKeywords = new(StringComparer.Ordinal)
    {
        "def", "class", "return", "if", "elif", "else", "for", "while", "break", "continue", "pass",
        "import", "from", "as", "try", "except", "finally", "raise", "with", "async", "await", "yield",
        "lambda", "and", "or", "not", "in", "is", "True", "False", "None", "self", "print",
    };

    private static readonly HashSet<string> s_goKeywords = new(StringComparer.Ordinal)
    {
        "func", "package", "import", "var", "const", "type", "struct", "interface", "map", "chan",
        "if", "else", "for", "range", "switch", "case", "default", "return", "defer", "go", "select",
        "true", "false", "nil", "err",
    };

    private static readonly HashSet<string> s_csKeywords = new(StringComparer.Ordinal)
    {
        "using", "namespace", "class", "struct", "record", "interface", "enum", "public", "private",
        "protected", "internal", "static", "readonly", "sealed", "async", "await", "var", "new",
        "return", "if", "else", "for", "foreach", "while", "switch", "case", "default", "try", "catch",
        "throw", "true", "false", "null", "void", "string", "int", "bool", "double", "float",
    };

    private static readonly HashSet<string> s_bashCommands = new(StringComparer.Ordinal)
    {
        "npm", "pnpm", "yarn", "bun", "npx", "pip", "pip3", "uv", "poetry", "go", "curl", "dotnet",
        "export", "set", "brew", "cargo", "gem", "composer", "docker", "git",
    };

    private static readonly HashSet<string> s_bashSubcommands = new(StringComparer.Ordinal)
    {
        "install", "add", "get", "package", "user-secrets", "run", "build", "init", "create",
    };

    /// <summary>Whether the language has a syntax grammar.</summary>
    public static bool Supports(string? language)
    {
        if (string.IsNullOrWhiteSpace(language)) return false;
        string norm = language.Trim().ToLowerInvariant();
        if (norm.StartsWith('.')) norm = norm[1..];
        return norm is not ("txt" or "text" or "plaintext" or "plain" or "log");
    }

    /// <summary>Returns memoized per-line syntax spans for <paramref name="code"/> in <paramref name="language"/>.</summary>
    public static InstallSnippetSyntaxSpan[][] Highlight(string code, string language)
    {
        if (string.IsNullOrEmpty(code) || !Supports(language))
        {
            return [];
        }

        string lang = language.Trim().ToLowerInvariant();
        string cacheKey = lang + "\n" + code;
        lock (s_gate)
        {
            if (s_cache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }
        }

        string[] lines = code.Split('\n');
        var result = new InstallSnippetSyntaxSpan[lines.Length][];
        for (int i = 0; i < lines.Length; i++)
        {
            result[i] = TokenizeLine(lines[i].AsSpan(), lang);
        }

        lock (s_gate)
        {
            if (s_cache.Count >= CacheCapacity)
            {
                s_cache.Clear();
            }
            s_cache[cacheKey] = result;
        }
        return result;
    }

    /// <summary>Clears the memoized syntax cache (tests).</summary>
    internal static void ClearCache()
    {
        lock (s_gate)
        {
            s_cache.Clear();
        }
    }

    internal static Color ExampleColor(InstallSnippetSyntaxKind kind, ArcDesignTokens tokens) => kind switch
    {
        InstallSnippetSyntaxKind.Keyword or InstallSnippetSyntaxKind.Tag =>
            tokens.IsDark ? Color.FromRgb(195, 102, 215) : Color.FromRgb(112, 31, 148),
        InstallSnippetSyntaxKind.String =>
            tokens.IsDark ? Color.FromRgb(30, 181, 155) : Color.FromRgb(0, 124, 119),
        InstallSnippetSyntaxKind.Number or InstallSnippetSyntaxKind.Property or InstallSnippetSyntaxKind.Flag =>
            tokens.IsDark ? Color.FromRgb(245, 176, 0) : Color.FromRgb(166, 102, 0),
        InstallSnippetSyntaxKind.Function or InstallSnippetSyntaxKind.Command => tokens.Accent,
        InstallSnippetSyntaxKind.Comment => tokens.TextMuted,
        InstallSnippetSyntaxKind.Punctuation => tokens.TextSecondary,
        _ => tokens.Foreground,
    };

    /// <summary>Maps a syntax role to its exact Light or Dark Arc OKLCH-derived color.</summary>
    public static Color ColorFor(InstallSnippetSyntaxKind kind, ArcDesignTokens tokens, bool dark)
    {
        if (dark)
        {
            return kind switch
            {
                InstallSnippetSyntaxKind.Comment => Color.FromRgb(124, 134, 152),
                InstallSnippetSyntaxKind.String => Color.FromRgb(134, 214, 162),
                InstallSnippetSyntaxKind.Number => Color.FromRgb(242, 184, 114),
                InstallSnippetSyntaxKind.Keyword => Color.FromRgb(198, 152, 248),
                InstallSnippetSyntaxKind.Type => Color.FromRgb(126, 204, 244),
                InstallSnippetSyntaxKind.Function => Color.FromRgb(138, 184, 252),
                InstallSnippetSyntaxKind.Property => Color.FromRgb(166, 212, 236),
                InstallSnippetSyntaxKind.Command => Color.FromRgb(138, 184, 252),
                InstallSnippetSyntaxKind.Flag => Color.FromRgb(242, 184, 114),
                InstallSnippetSyntaxKind.Tag => Color.FromRgb(244, 146, 158),
                InstallSnippetSyntaxKind.Punctuation => Color.FromRgb(152, 160, 176),
                _ => tokens.Foreground,
            };
        }

        return kind switch
        {
            InstallSnippetSyntaxKind.Comment => Color.FromRgb(118, 126, 140),
            InstallSnippetSyntaxKind.String => Color.FromRgb(20, 128, 72),
            InstallSnippetSyntaxKind.Number => Color.FromRgb(186, 98, 16),
            InstallSnippetSyntaxKind.Keyword => Color.FromRgb(124, 58, 210),
            InstallSnippetSyntaxKind.Type => Color.FromRgb(14, 116, 168),
            InstallSnippetSyntaxKind.Function => Color.FromRgb(32, 92, 210),
            InstallSnippetSyntaxKind.Property => Color.FromRgb(42, 108, 144),
            InstallSnippetSyntaxKind.Command => Color.FromRgb(32, 92, 210),
            InstallSnippetSyntaxKind.Flag => Color.FromRgb(176, 92, 16),
            InstallSnippetSyntaxKind.Tag => Color.FromRgb(188, 46, 74),
            InstallSnippetSyntaxKind.Punctuation => Color.FromRgb(106, 114, 128),
            _ => tokens.Foreground,
        };
    }

    private static InstallSnippetSyntaxSpan[] TokenizeLine(ReadOnlySpan<char> line, string lang)
    {
        if (line.IsEmpty) return [];

        bool isBash = lang is "bash" or "sh" or "shell" or "zsh" or "curl";
        bool isHtml = lang is "html" or "htm" or "xml" or "vue";
        bool markup = isHtml || lang is "jsx" or "tsx";
        bool inTag = false;
        bool isPy = lang is "py" or "python";
        bool isGo = lang is "go";
        bool isCs = lang is "cs" or "csharp" or "c#";
        bool isJson = lang is "json";

        HashSet<string>? keywords = isCs ? s_csKeywords
            : isPy ? s_pyKeywords
            : isGo ? s_goKeywords
            : (!isBash && !isHtml && !isJson) ? s_tsKeywords
            : null;

        var spans = new List<InstallSnippetSyntaxSpan>(16);
        int i = 0;
        int n = line.Length;
        bool expectCommand = isBash;

        while (i < n)
        {
            char c = line[i];

            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }

            // Line comments
            if ((c == '#' && (isBash || isPy))
                || (c == '/' && i + 1 < n && line[i + 1] == '/' && !isBash && !isPy && !isHtml))
            {
                spans.Add(new InstallSnippetSyntaxSpan(i, n - i, InstallSnippetSyntaxKind.Comment));
                break;
            }

            // Strings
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
                spans.Add(new InstallSnippetSyntaxSpan(start, i - start, InstallSnippetSyntaxKind.String));
                expectCommand = false;
                continue;
            }

            // Bash flags (-H, --version)
            if (isBash && c == '-' && i + 1 < n && (char.IsLetter(line[i + 1]) || line[i + 1] == '-'))
            {
                int start = i;
                i++;
                while (i < n && !char.IsWhiteSpace(line[i])) i++;
                spans.Add(new InstallSnippetSyntaxSpan(start, i - start, InstallSnippetSyntaxKind.Flag));
                continue;
            }

            // HTML tags
            if (markup && c == '<' && i + 1 < n && (char.IsLetter(line[i + 1]) || line[i + 1] == '/'))
            {
                inTag = true;
                int start = i;
                i++;
                if (i < n && line[i] == '/') i++;
                int tagStart = i;
                while (i < n && (char.IsLetterOrDigit(line[i]) || line[i] is '-' or ':')) i++;
                if (i > tagStart)
                {
                    spans.Add(new InstallSnippetSyntaxSpan(start, i - start, InstallSnippetSyntaxKind.Tag));
                }
                continue;
            }

            // Numbers
            if (inTag && (c == '>' || (c == '/' && i + 1 < n && line[i + 1] == '>')))
            {
                int length = c == '>' ? 1 : 2;
                spans.Add(new InstallSnippetSyntaxSpan(i, length, InstallSnippetSyntaxKind.Tag));
                inTag = false;
                i += length;
                continue;
            }
            if (char.IsDigit(c))
            {
                int start = i;
                while (i < n && (char.IsDigit(line[i]) || line[i] is '.' or '_' or 'x' or 'X')) i++;
                spans.Add(new InstallSnippetSyntaxSpan(start, i - start, InstallSnippetSyntaxKind.Number));
                expectCommand = false;
                continue;
            }

            // Bash URLs or scoped package names (@arc-ai/sdk, https://...)
            if (isBash && (c == '@' || (c == 'h' && line[i..].StartsWith("http", StringComparison.Ordinal))))
            {
                int start = i;
                while (i < n && !char.IsWhiteSpace(line[i])) i++;
                spans.Add(new InstallSnippetSyntaxSpan(start, i - start, InstallSnippetSyntaxKind.String));
                expectCommand = false;
                continue;
            }

            // Identifiers / keywords / commands / env keys
            if (char.IsLetter(c) || c == '_' || c == '$')
            {
                int start = i;
                i++;
                while (i < n && (char.IsLetterOrDigit(line[i]) || line[i] is '_' or '-'))
                {
                    if (!isBash && line[i] == '-') break;
                    i++;
                }

                string word = line.Slice(start, i - start).ToString();
                if (isBash)
                {
                    if (i < n && line[i] == '=')
                    {
                        spans.Add(new InstallSnippetSyntaxSpan(start, i - start, InstallSnippetSyntaxKind.Property));
                    }
                    else if (expectCommand && s_bashCommands.Contains(word))
                    {
                        spans.Add(new InstallSnippetSyntaxSpan(start, i - start, InstallSnippetSyntaxKind.Command));
                    }
                    else if (s_bashSubcommands.Contains(word))
                    {
                        spans.Add(new InstallSnippetSyntaxSpan(start, i - start, InstallSnippetSyntaxKind.Keyword));
                    }
                    expectCommand = false;
                    continue;
                }

                if ((inTag || lang == "env") && i < n && line[i] == '=')
                {
                    spans.Add(new InstallSnippetSyntaxSpan(start, i - start, InstallSnippetSyntaxKind.Property));
                }
                else if (keywords is not null && keywords.Contains(word))
                {
                    spans.Add(new InstallSnippetSyntaxSpan(start, i - start, InstallSnippetSyntaxKind.Keyword));
                }
                else if (i < n && line[i] == '(')
                {
                    spans.Add(new InstallSnippetSyntaxSpan(start, i - start, InstallSnippetSyntaxKind.Function));
                }
                else if (i < n && line[i] == ':')
                {
                    spans.Add(new InstallSnippetSyntaxSpan(start, i - start, InstallSnippetSyntaxKind.Property));
                }
                else if (word.Length > 1 && char.IsUpper(word[0]) && !IsAllUpper(word))
                {
                    spans.Add(new InstallSnippetSyntaxSpan(start, i - start, InstallSnippetSyntaxKind.Type));
                }
                continue;
            }

            // Punctuation
            if (c is '{' or '}' or '(' or ')' or '[' or ']' or ';' or ',' or '.' or ':' or '=' or '\\')
            {
                spans.Add(new InstallSnippetSyntaxSpan(i, 1, InstallSnippetSyntaxKind.Punctuation));
            }
            i++;
        }

        return spans.Count == 0 ? [] : [.. spans];
    }

    private static bool IsAllUpper(string s)
    {
        for (int i = 0; i < s.Length; i++)
        {
            if (char.IsLetter(s[i]) && !char.IsUpper(s[i])) return false;
        }
        return true;
    }
}
