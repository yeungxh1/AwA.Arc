using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Execution state of a <see cref="ToolCall"/> row (1:1 with <c>TKCode.Arc.ToolCallStatus</c>).</summary>
public enum ToolCallStatus
{
    /// <summary>The call is running: the title shimmers and a spinner turns.</summary>
    Running,

    /// <summary>The call finished: a check draws in, with quiet summary and duration.</summary>
    Success,

    /// <summary>The call failed: the reason shows under the title with a Retry button.</summary>
    Error,

    /// <summary>The call waits for approval: an accent tint/outline, reason line, and Deny / Allow actions.</summary>
    Approval,

    /// <summary>A person denied the call, so it never ran.</summary>
    Denied,
}

/// <summary>Controls how tool marks appear in a <see cref="ToolCallGroup"/> header.</summary>
public enum ToolCallGroupHeaderMarkMode
{
    /// <summary>Default overlapping stack of up to 4 distinct tool marks.</summary>
    Stack,

    /// <summary>Single clean icon (<see cref="ToolCallGroup.HeaderMark"/> or <see cref="ArcIcons.Wrench"/>) without stacked discs.</summary>
    Single,

    /// <summary>Hides the header mark completely.</summary>
    None,
}

/// <summary>How a <see cref="ToolCallTextEngine"/> trades one text for the next.</summary>
public enum ToolCallTextSwap
{
    /// <summary>New text rises 0.3 em over 240 ms (enter curve) while old lifts -0.24 em and fades over 160 ms.</summary>
    Rise,

    /// <summary>Plain crossfade, 160 ms each way on CSS ease-out (group header meta).</summary>
    Fade,

    /// <summary>Old text fades over 100 ms; new rises 2 px and fades in over 160 ms (enter curve).</summary>
    Lift,
}

/// <summary>Key-value input parameter displayed in <see cref="ToolCall"/>'s monospace Input list.</summary>
public sealed record ToolCallArgument(string Key, string Value)
{
    /// <summary>Creates an empty argument.</summary>
    public ToolCallArgument() : this(string.Empty, string.Empty)
    {
    }

    /// <inheritdoc />
    public override string ToString() => Key + ": " + Value;
}

/// <summary>
/// Structured output returned by a <see cref="ToolCall"/> (1:1 with <c>TKCode.Arc.ToolCallOutput</c>):
/// <see cref="ToolCallListOutput"/>, <see cref="ToolCallTableOutput"/>, <see cref="ToolCallJsonOutput"/>,
/// or <see cref="ToolCallTextOutput"/>.
/// </summary>
public abstract class ToolCallOutput
{
    private protected ToolCallOutput()
    {
    }

    /// <summary>
    /// Clipboard text for the Output copy button: formatted JSON for JSON, one line per entry for a list,
    /// tab-separated rows with header for a table, or raw text for text.
    /// </summary>
    public abstract string ToClipboardText();

    /// <summary>Quiet summary derived when the call has no explicit <see cref="ToolCallItem.Summary"/>.</summary>
    internal abstract string? DeriveSummary(ToolCallLabels labels);
}

/// <summary>One entry of a <see cref="ToolCallListOutput"/>: a short mono lead (e.g. "#482"), title, and optional tag.</summary>
public sealed record ToolCallListEntry(string? Lead, string Title, string? Tag = null)
{
    /// <summary>Creates an empty entry.</summary>
    public ToolCallListEntry() : this(null, string.Empty, null)
    {
    }
}

/// <summary>A list result (search hits, tickets): 32 px rows of lead, title, and tag, folding after five rows.</summary>
public sealed class ToolCallListOutput : ToolCallOutput
{
    /// <summary>Creates an empty list output.</summary>
    public ToolCallListOutput()
    {
        Items = [];
    }

    /// <summary>Creates a list output containing <paramref name="items"/>.</summary>
    public ToolCallListOutput(IEnumerable<ToolCallListEntry> items)
    {
        Items = items is IReadOnlyList<ToolCallListEntry> list ? list : new List<ToolCallListEntry>(items);
    }

    /// <summary>The entries in display order.</summary>
    public IReadOnlyList<ToolCallListEntry> Items { get; init; }

    /// <inheritdoc />
    public override string ToClipboardText()
    {
        var sb = new StringBuilder();
        for (int i = 0; i < Items.Count; i++)
        {
            if (sb.Length > 0)
            {
                sb.Append('\n');
            }
            var entry = Items[i];
            bool first = true;
            AppendPart(sb, entry.Lead, ref first);
            AppendPart(sb, entry.Title, ref first);
            AppendPart(sb, entry.Tag, ref first);
        }
        return sb.ToString();
    }

    internal override string? DeriveSummary(ToolCallLabels labels) => labels.Results(Items.Count);

    private static void AppendPart(StringBuilder sb, string? part, ref bool first)
    {
        if (string.IsNullOrEmpty(part))
        {
            return;
        }
        if (!first)
        {
            sb.Append(' ');
        }
        sb.Append(part);
        first = false;
    }
}

/// <summary>A table result (database rows): column headers and mono tabular cells, 30 px rows, folding after five rows.</summary>
public sealed class ToolCallTableOutput : ToolCallOutput
{
    /// <summary>Creates an empty table output.</summary>
    public ToolCallTableOutput()
    {
        Columns = [];
        Rows = [];
    }

    /// <summary>Creates a table output with <paramref name="columns"/> and <paramref name="rows"/>.</summary>
    public ToolCallTableOutput(IEnumerable<string> columns, IEnumerable<IReadOnlyList<string?>> rows)
    {
        Columns = columns is IReadOnlyList<string> cols ? cols : new List<string>(columns);
        Rows = rows is IReadOnlyList<IReadOnlyList<string?>> r ? r : new List<IReadOnlyList<string?>>(rows);
    }

    /// <summary>The column headers.</summary>
    public IReadOnlyList<string> Columns { get; init; }

    /// <summary>The rows; null cells render as <c>"null"</c>.</summary>
    public IReadOnlyList<IReadOnlyList<string?>> Rows { get; init; }

    /// <summary>Formatted cell text (null reads <c>"null"</c>; missing cell is empty).</summary>
    internal static string CellText(IReadOnlyList<string?> row, int column)
        => column < row.Count ? row[column] ?? "null" : string.Empty;

    /// <inheritdoc />
    public override string ToClipboardText()
    {
        var sb = new StringBuilder();
        for (int c = 0; c < Columns.Count; c++)
        {
            if (c > 0) sb.Append('\t');
            sb.Append(Columns[c]);
        }
        for (int r = 0; r < Rows.Count; r++)
        {
            sb.Append('\n');
            var row = Rows[r];
            int count = Math.Max(Columns.Count, row.Count);
            for (int c = 0; c < count; c++)
            {
                if (c > 0) sb.Append('\t');
                sb.Append(CellText(row, c));
            }
        }
        return sb.ToString();
    }

    internal override string? DeriveSummary(ToolCallLabels labels) => labels.Rows(Rows.Count);
}

/// <summary>
/// A JSON result (API response): indented two spaces, syntax-tinted, 20 px lines, folding after ten lines.
/// Built on <see cref="System.Text.Json.Nodes"/> — zero reflection, fully NativeAOT safe.
/// </summary>
public sealed class ToolCallJsonOutput : ToolCallOutput
{
    private JsonNode? _value;
    private string? _text;

    /// <summary>Creates an empty JSON output.</summary>
    public ToolCallJsonOutput()
    {
    }

    /// <summary>Creates a JSON output from a <see cref="JsonNode"/>.</summary>
    public ToolCallJsonOutput(JsonNode? value)
    {
        Value = value;
    }

    /// <summary>Parses <paramref name="json"/> into a <see cref="ToolCallJsonOutput"/>.</summary>
    public static ToolCallJsonOutput Parse(string json) => new(JsonNode.Parse(json));

    /// <summary>Attempts to parse <paramref name="json"/> as a JSON object or array.</summary>
    public static bool TryParse(string? json, out ToolCallJsonOutput? output)
    {
        output = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }
        var span = json.AsSpan().Trim();
        if (span.Length < 2 || (span[0] != '{' && span[0] != '['))
        {
            return false;
        }
        try
        {
            var node = JsonNode.Parse(json);
            if (node is JsonObject or JsonArray)
            {
                output = new ToolCallJsonOutput(node);
                return true;
            }
        }
        catch (JsonException)
        {
            // Fall back to plain text output.
        }
        return false;
    }

    /// <summary>The parsed JSON value.</summary>
    public JsonNode? Value
    {
        get => _value;
        set
        {
            _value = value;
            _text = null;
        }
    }

    /// <summary>Indented JSON text (two spaces, LF line endings).</summary>
    public string Json
    {
        get => _text ??= ToolCallJson.Format(_value);
        set => Value = JsonNode.Parse(value);
    }

    /// <inheritdoc />
    public override string ToClipboardText() => Json;

    internal override string? DeriveSummary(ToolCallLabels labels) => _value switch
    {
        JsonObject obj => labels.Fields(obj.Count),
        JsonArray array => labels.Items(array.Count),
        _ => null,
    };
}

/// <summary>A plain text result (sent message, short log): wraps cleanly while preserving line breaks.</summary>
public sealed class ToolCallTextOutput : ToolCallOutput
{
    /// <summary>Creates an empty text output.</summary>
    public ToolCallTextOutput()
    {
    }

    /// <summary>Creates a text output.</summary>
    public ToolCallTextOutput(string text)
    {
        Text = text;
    }

    /// <summary>The output text; line breaks are preserved.</summary>
    public string Text { get; set; } = string.Empty;

    /// <inheritdoc />
    public override string ToClipboardText() => Text;

    internal override string? DeriveSummary(ToolCallLabels labels) => null;
}

/// <summary>
/// Metadata and payload for a single agent tool invocation.
/// Preserves the exact 9-parameter positional record signature for 100% backward compatibility while adding
/// full <c>TKCode.Arc.ToolCallItem</c> capabilities (custom tool mark/color, per-status titles, rich
/// <see cref="ToolCallOutput"/>, and <see cref="TimeSpan"/> duration).
/// </summary>
public sealed record ToolCallItem(
    string Id,
    string ToolName,
    string Title,
    ToolCallStatus Status,
    IReadOnlyList<ToolCallArgument> Arguments,
    string? Summary = null,
    string? Message = null,
    string? Output = null,
    int? DurationMs = null)
{
    private ToolCallOutput? _cachedDerivedOutput;
    private bool _derivedOutputComputed;

    /// <summary>Creates a tool call item with empty arguments.</summary>
    public ToolCallItem(string id, string toolName, string title, ToolCallStatus status)
        : this(id, toolName, title, status, Array.Empty<ToolCallArgument>())
    {
    }

    /// <summary>Creates a tool call item with empty arguments and a custom 24×24 SVG tool mark.</summary>
    public ToolCallItem(string id, string toolName, string title, ToolCallStatus status, SvgDocument toolMark)
        : this(id, toolName, title, status, Array.Empty<ToolCallArgument>())
    {
        ToolMark = toolMark;
    }

    /// <summary>Alias for <see cref="Arguments"/> matching <c>TKCode.Arc.ToolCallItem.Input</c>.</summary>
    public IReadOnlyList<ToolCallArgument> Input => Arguments ?? Array.Empty<ToolCallArgument>();

    /// <summary>The tool's 24×24 stroked SVG mark (drawn at 16 px in rows and 12 px in group mark stacks). Null uses <see cref="ArcIcons.Wrench"/>.</summary>
    public SvgDocument? ToolMark { get; init; }

    /// <summary>Optional explicit color for <see cref="ToolMark"/>; null follows theme Foreground.</summary>
    public Color? ToolMarkColor { get; init; }

    /// <summary>Present-tense verb phrase shown while <see cref="ToolCallStatus.Running"/> (e.g. "Searching tickets"). Null uses <see cref="Title"/>.</summary>
    public string? RunningTitle { get; init; }

    /// <summary>Request verb phrase shown while <see cref="ToolCallStatus.Approval"/>. Null uses <see cref="Title"/>.</summary>
    public string? ApprovalTitle { get; init; }

    /// <summary>Failure verb phrase shown while <see cref="ToolCallStatus.Error"/>. Null uses <see cref="Title"/>.</summary>
    public string? ErrorTitle { get; init; }

    /// <summary>Structured output (<see cref="ToolCallListOutput"/>, <see cref="ToolCallTableOutput"/>, <see cref="ToolCallJsonOutput"/>, or <see cref="ToolCallTextOutput"/>).</summary>
    public ToolCallOutput? StructuredOutput { get; init; }

    /// <summary>Explicit duration; takes precedence over <see cref="DurationMs"/> when set.</summary>
    public TimeSpan? Duration { get; init; }

    /// <summary>Effective duration resolved from <see cref="Duration"/> or <see cref="DurationMs"/>.</summary>
    public TimeSpan? EffectiveDuration => Duration ?? (DurationMs.HasValue ? TimeSpan.FromMilliseconds(DurationMs.Value) : null);

    /// <summary>Effective structured output: <see cref="StructuredOutput"/> when set, or auto-parsed JSON / text from <see cref="Output"/>.</summary>
    public ToolCallOutput? EffectiveOutput
    {
        get
        {
            if (StructuredOutput is not null)
            {
                return StructuredOutput;
            }
            if (_derivedOutputComputed)
            {
                return _cachedDerivedOutput;
            }
            _derivedOutputComputed = true;
            if (!string.IsNullOrEmpty(Output))
            {
                _cachedDerivedOutput = ToolCallJsonOutput.TryParse(Output, out var jsonOut)
                    ? jsonOut
                    : new ToolCallTextOutput(Output);
            }
            return _cachedDerivedOutput;
        }
    }

    /// <summary>The phrase shown for <paramref name="status"/> (status-specific phrase when set, otherwise <see cref="Title"/>).</summary>
    public string TitleFor(ToolCallStatus status)
    {
        string? phrase = status switch
        {
            ToolCallStatus.Running => RunningTitle,
            ToolCallStatus.Approval => ApprovalTitle,
            ToolCallStatus.Error => ErrorTitle,
            _ => null,
        };
        return string.IsNullOrEmpty(phrase) ? Title : phrase;
    }

    /// <summary>Quiet summary shown before the duration: explicit <see cref="Summary"/>, or derived from <see cref="EffectiveOutput"/>.</summary>
    public string? SummaryText(ToolCallLabels? labels = null)
        => !string.IsNullOrEmpty(Summary) ? Summary : EffectiveOutput?.DeriveSummary(labels ?? ToolCallLabels.Default);

    /// <summary>The simulation that owns this call, if any.</summary>
    internal ToolCallSimulation? Simulation { get; init; }

    /// <summary>Creates a clean copy for simulation replay.</summary>
    internal ToolCallItem CopyForSimulation(ToolCallSimulation? simulation, ToolCallStatus? statusOverride = null)
        => this with
        {
            Status = statusOverride ?? Status,
            Simulation = simulation,
        };
}
