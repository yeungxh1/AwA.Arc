using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace AwA.Arc.Special.Ai;

/// <summary>Syntax token kind for a tinted JSON line (1:1 with <c>TKCode.Arc.ToolCallJsonTokenKind</c>).</summary>
public enum ToolCallJsonTokenKind
{
    /// <summary>Braces, brackets, colons, commas, and whitespace (TextSecondary).</summary>
    Punctuation,

    /// <summary>An object key including quotes (Foreground).</summary>
    Key,

    /// <summary>A string value including quotes (Oklab mix Foreground -> Success 80%).</summary>
    String,

    /// <summary>A numeric value (Oklab mix Foreground -> Warning 82%).</summary>
    Number,

    /// <summary><c>true</c>, <c>false</c>, or <c>null</c> (TextMuted).</summary>
    Literal,
}

/// <summary>One syntax-tinted piece of a JSON line.</summary>
public readonly record struct ToolCallJsonToken(string Text, ToolCallJsonTokenKind Kind);

/// <summary>
/// Zero-reflection, NativeAOT-safe JSON formatting and syntax tokenization for <see cref="ToolCall"/>
/// (1:1 port of <c>TKCode.Arc.ToolCallJson</c>).
/// </summary>
public static class ToolCallJson
{
    private static readonly JsonWriterOptions s_writerOptions = new()
    {
        Indented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <summary>Formats <paramref name="node"/> as two-space indented JSON text (<c>"null"</c> for null) with LF endings.</summary>
    public static string Format(JsonNode? node)
    {
        if (node is null)
        {
            return "null";
        }
        var buffer = new ArrayBufferWriter<byte>(256);
        using (var writer = new Utf8JsonWriter(buffer, s_writerOptions))
        {
            node.WriteTo(writer);
        }
        string text = Encoding.UTF8.GetString(buffer.WrittenSpan);
        return text.IndexOf('\r') >= 0 ? text.Replace("\r\n", "\n", StringComparison.Ordinal) : text;
    }

    /// <summary>Formats key/value input arguments as an indented JSON object (used for Input copy clipboard text).</summary>
    public static string FormatObject(IEnumerable<KeyValuePair<string, string>> pairs)
    {
        var buffer = new ArrayBufferWriter<byte>(256);
        using (var writer = new Utf8JsonWriter(buffer, s_writerOptions))
        {
            writer.WriteStartObject();
            foreach (var (key, value) in pairs)
            {
                writer.WriteString(key, value);
            }
            writer.WriteEndObject();
        }
        string text = Encoding.UTF8.GetString(buffer.WrittenSpan);
        return text.IndexOf('\r') >= 0 ? text.Replace("\r\n", "\n", StringComparison.Ordinal) : text;
    }

    /// <summary>Formats <see cref="ToolCallArgument"/> entries as an indented JSON object.</summary>
    public static string FormatArguments(IReadOnlyList<ToolCallArgument> arguments)
    {
        var buffer = new ArrayBufferWriter<byte>(256);
        using (var writer = new Utf8JsonWriter(buffer, s_writerOptions))
        {
            writer.WriteStartObject();
            for (int i = 0; i < arguments.Count; i++)
            {
                writer.WriteString(arguments[i].Key, arguments[i].Value);
            }
            writer.WriteEndObject();
        }
        string text = Encoding.UTF8.GetString(buffer.WrittenSpan);
        return text.IndexOf('\r') >= 0 ? text.Replace("\r\n", "\n", StringComparison.Ordinal) : text;
    }

    /// <summary>Splits indented JSON <paramref name="text"/> into tokenized lines.</summary>
    public static ToolCallJsonToken[][] Tokenize(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return [];
        }
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var result = new ToolCallJsonToken[lines.Length][];
        for (int i = 0; i < lines.Length; i++)
        {
            result[i] = TokenizeLine(lines[i]);
        }
        return result;
    }

    /// <summary>Tokenizes a single JSON line into punctuation, keys, strings, numbers, and literals.</summary>
    public static ToolCallJsonToken[] TokenizeLine(string line)
    {
        var tokens = new List<ToolCallJsonToken>(8);
        var plain = new StringBuilder();
        int i = 0;
        while (i < line.Length)
        {
            char c = line[i];
            if (c == '"')
            {
                int end = i + 1;
                while (end < line.Length && line[end] != '"')
                {
                    end += line[end] == '\\' ? 2 : 1;
                }
                end = Math.Min(end + 1, line.Length);
                int after = end;
                while (after < line.Length && line[after] == ' ')
                {
                    after++;
                }
                var kind = after < line.Length && line[after] == ':'
                    ? ToolCallJsonTokenKind.Key
                    : ToolCallJsonTokenKind.String;
                Flush(tokens, plain);
                tokens.Add(new ToolCallJsonToken(line[i..end], kind));
                i = end;
            }
            else if (c == '-' || char.IsAsciiDigit(c))
            {
                int end = i + 1;
                while (end < line.Length && (char.IsAsciiDigit(line[end]) || line[end] is '.' or 'e' or 'E' or '+' or '-'))
                {
                    end++;
                }
                Flush(tokens, plain);
                tokens.Add(new ToolCallJsonToken(line[i..end], ToolCallJsonTokenKind.Number));
                i = end;
            }
            else if (MatchLiteral(line, i) is { } literal)
            {
                Flush(tokens, plain);
                tokens.Add(new ToolCallJsonToken(literal, ToolCallJsonTokenKind.Literal));
                i += literal.Length;
            }
            else
            {
                plain.Append(c);
                i++;
            }
        }
        Flush(tokens, plain);
        return tokens.ToArray();
    }

    private static string? MatchLiteral(string line, int at)
    {
        ReadOnlySpan<string> words = ["true", "false", "null"];
        for (int w = 0; w < words.Length; w++)
        {
            string word = words[w];
            if (at + word.Length <= line.Length && string.CompareOrdinal(line, at, word, 0, word.Length) == 0)
            {
                int next = at + word.Length;
                if (next >= line.Length || !char.IsAsciiLetterOrDigit(line[next]))
                {
                    return word;
                }
            }
        }
        return null;
    }

    private static void Flush(List<ToolCallJsonToken> tokens, StringBuilder plain)
    {
        if (plain.Length == 0)
        {
            return;
        }
        tokens.Add(new ToolCallJsonToken(plain.ToString(), ToolCallJsonTokenKind.Punctuation));
        plain.Clear();
    }
}
