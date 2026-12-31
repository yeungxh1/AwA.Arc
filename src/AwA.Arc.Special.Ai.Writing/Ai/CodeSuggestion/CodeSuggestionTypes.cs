using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Lifecycle status of a <see cref="CodeSuggestion"/>.</summary>
public enum CodeSuggestionStatus
{
    /// <summary>The model is reading the file: a shimmering label over the plain file, no hunks yet.</summary>
    Thinking,

    /// <summary>The model is writing: hunks show as they grow, new lines fade in one by one.</summary>
    Streaming,

    /// <summary>The suggestion is complete: every hunk has Reject and Accept under it.</summary>
    Ready,

    /// <summary>The suggestion failed: the plain file, the error message and Retry.</summary>
    Error,
}

/// <summary>Reviewer decision for a single hunk in <see cref="CodeSuggestion"/>.</summary>
public enum CodeSuggestionDecision
{
    /// <summary>Not decided yet.</summary>
    Pending,

    /// <summary>Kept: its removed lines fold away and its new lines settle into the file.</summary>
    Accepted,

    /// <summary>Dropped: its new lines fold away and the original lines stay.</summary>
    Rejected,
}

/// <summary>Layout mode for rendering diff hunks inside <see cref="CodeSuggestion"/>.</summary>
public enum CodeSuggestionDiffViewMode
{
    /// <summary>Inline unified diff (official TKCode.Arc default): removed lines above added lines.</summary>
    Unified,

    /// <summary>Side-by-side split diff: original file on the left, proposed file on the right.</summary>
    Split,
}

/// <summary>
/// One proposed diff hunk inside <see cref="CodeSuggestion"/>.
/// Supports both legacy line-list construction <c>(id, summary, removedLines, addedLines)</c> and
/// official file-anchored span construction <c>(id, start, remove, params insert)</c>.
/// </summary>
public sealed record CodeSuggestionHunk(
    string Id,
    string Summary,
    IReadOnlyList<string> RemovedLines,
    IReadOnlyList<string> AddedLines)
{
    /// <summary>
    /// Zero-based line index of the first removed line (or insertion point when <see cref="Remove"/> is 0) in
    /// <see cref="CodeSuggestion.Code"/>. Negative (<c>-1</c>) indicates a legacy standalone hunk whose context is
    /// synthesized automatically when no full <see cref="CodeSuggestion.Code"/> is supplied.
    /// </summary>
    public int Start { get; init; } = -1;

    /// <summary>
    /// Number of original lines removed by this hunk (0 for a pure insertion). Defaults to
    /// <see cref="RemovedLines"/> count when not explicitly specified.
    /// </summary>
    public int Remove { get; init; } = -1;

    /// <summary>Effective count of removed lines (uses <see cref="Remove"/> if non-negative, else <see cref="RemovedLines"/> count).</summary>
    public int EffectiveRemove => Remove >= 0 ? Remove : (RemovedLines?.Count ?? 0);

    /// <summary>Alias for <see cref="AddedLines"/> matching official <c>TKCode.Arc.CodeSuggestionHunk.Insert</c>.</summary>
    public IReadOnlyList<string> Insert => AddedLines ?? Array.Empty<string>();

    /// <summary>The added lines joined by <c>\n</c>.</summary>
    public string InsertText => string.Join('\n', Insert);

    /// <summary>
    /// Creates an official file-anchored hunk replacing <paramref name="remove"/> lines starting at zero-based
    /// <paramref name="start"/> with <paramref name="insert"/>.
    /// </summary>
    public CodeSuggestionHunk(string id, int start, int remove, params string[] insert)
        : this(id, string.Empty, Array.Empty<string>(), insert ?? Array.Empty<string>())
    {
        Start = start;
        Remove = remove;
    }

    /// <summary>Returns a copy with one additional streamed line appended to <see cref="AddedLines"/>.</summary>
    public CodeSuggestionHunk WithAppendedLine(string line)
    {
        var current = Insert;
        var next = new string[current.Count + 1];
        for (int i = 0; i < current.Count; i++) next[i] = current[i];
        next[current.Count] = line;
        return this with { AddedLines = next };
    }

    /// <summary>Returns a shallow copy with independent line arrays.</summary>
    public CodeSuggestionHunk Copy()
    {
        var rem = RemovedLines is { Count: > 0 } r ? [.. r] : Array.Empty<string>();
        var add = AddedLines is { Count: > 0 } a ? [.. a] : Array.Empty<string>();
        return new CodeSuggestionHunk(Id, Summary, rem, add)
        {
            Start = Start,
            Remove = Remove,
        };
    }

    /// <inheritdoc />
    public override string ToString() => !string.IsNullOrWhiteSpace(Summary) ? Summary : Id;
}

/// <summary>Event data delivered when a hunk decision is made in <see cref="CodeSuggestion"/>.</summary>
public sealed record CodeSuggestionDecisionEvent(
    CodeSuggestionHunk Hunk,
    CodeSuggestionDecision Decision,
    string Code);

/// <summary>Event data delivered once every hunk in <see cref="CodeSuggestion"/> has been decided.</summary>
public sealed record CodeSuggestionResolvedEvent(
    string Code,
    IReadOnlyList<string> Accepted,
    IReadOnlyList<string> Rejected);

/// <summary>
/// A simulated suggestion for <see cref="CodeSuggestion"/> (1:1 port of official <c>TKCode.Arc.CodeSuggestionSimulation</c>):
/// reads <see cref="Code"/> for 0.8 s, then opens each hunk (removed lines tint red in 240 ms) and streams its new lines
/// one every 38 ms. With <see cref="CodeSuggestion.AutoPlay"/> enabled under Full motion, it then self-reviews
/// (one hunk at a time on odd runs, Accept all on even runs) and replays 2.6 s after resolving until a person interacts.
/// </summary>
public sealed class CodeSuggestionSimulation
{
    /// <summary>Use a compact inline review with line numbers for the proposed file.</summary>
    public bool InlineReview { get; init; }

    /// <summary>Begin in the error state and let Retry play the suggestion.</summary>
    public bool FailFirstRun { get; init; }

    /// <summary>Optional scripted first review, in file order. The next pass accepts all changes.</summary>
    public IReadOnlyList<CodeSuggestionDecision>? Review { get; init; }

    /// <summary>Three independent changes to an invoice client, with simulated review decisions.</summary>
    public static CodeSuggestionSimulation CreateBackoff(bool noChanges = false, bool failFirstRun = false) => new()
    {
        InlineReview = true,
        FailFirstRun = failFirstRun,
        FileName = "fetch-invoice.ts",
        FilePath = "src/billing",
        Instruction = noChanges ? "Use the shared fetch client" : "Add retry with backoff",
        ModelName = "Claude Sonnet 5.5",
        ModelMark = AiMarks.Claude,
        Code =
            """
            import type { Invoice } from "./types";

            export async function fetchInvoice(id: string): Promise<Invoice> {
              const res = await fetch(`/api/invoices/${id}`);
              if (!res.ok) throw new Error(`Invoice ${id} failed: ${res.status}`);
              return res.json();
            }
            """,
        Hunks = noChanges ? [] :
        [
            new CodeSuggestionHunk("limits", 1, 0,
                "import { sleep } from \"./sleep\";", "",
                "const MAX_ATTEMPTS = 4;", "const BASE_DELAY_MS = 250;")
                { Summary = "Add retry limits" },
            new CodeSuggestionHunk("retry", 3, 1,
                "  let res = await fetch(`/api/invoices/${id}`);",
                "  for (let attempt = 1; attempt < MAX_ATTEMPTS; attempt++) {",
                "    if (res.status !== 429 && res.status < 500) break;",
                "    await sleep(BASE_DELAY_MS * 2 ** (attempt - 1));",
                "    res = await fetch(`/api/invoices/${id}`);",
                "  }") { Summary = "Retry 429 and 5xx with backoff" },
            new CodeSuggestionHunk("message", 4, 1,
                "  if (!res.ok) {",
                "    throw new Error(`Invoice ${id} failed after retries: ${res.status}`);",
                "  }") { Summary = "Mention retries in the error" },
        ],
        Review = [CodeSuggestionDecision.Accepted, CodeSuggestionDecision.Accepted, CodeSuggestionDecision.Rejected],
    };

    /// <summary>Built-in TypeScript invoice retry simulation (mirrors official TKCode.Arc demo).</summary>
    public static CodeSuggestionSimulation FetchInvoice { get; } = new()
    {
        FileName = "fetch-invoice.ts",
        FilePath = "src/billing",
        Instruction = "Add retry with exponential backoff for 429 and 5xx",
        ModelName = "Claude Sonnet 4",
        Code =
            """
            export interface Invoice {
              id: string;
              amountCents: number;
              status: "draft" | "open" | "paid";
            }

            export async function fetchInvoice(id: string): Promise<Invoice> {
              const res = await fetch(`/api/invoices/${id}`);
              if (!res.ok) {
                throw new Error(`Invoice ${id} failed: ${res.status}`);
              }
              return (await res.json()) as Invoice;
            }
            """,
        Hunks =
        [
            new CodeSuggestionHunk(
                "retry-config",
                start: 5,
                remove: 0,
                "const MAX_ATTEMPTS = 3;",
                "const BASE_DELAY_MS = 250;",
                "")
            {
                Summary = "Add retry limits",
            },
            new CodeSuggestionHunk(
                "retry-loop",
                start: 7,
                remove: 4,
                "  for (let attempt = 0; attempt < MAX_ATTEMPTS; attempt++) {",
                "    const res = await fetch(`/api/invoices/${id}`);",
                "    if (res.ok) return (await res.json()) as Invoice;",
                "    const transient = res.status === 429 || res.status >= 500;",
                "    if (!transient || attempt === MAX_ATTEMPTS - 1) {",
                "      throw new Error(`Invoice ${id} failed: ${res.status}`);",
                "    }",
                "    const jitter = Math.random() * 120;",
                "    await new Promise((r) => setTimeout(r, BASE_DELAY_MS * 2 ** attempt + jitter));",
                "  }",
                "  throw new Error(`Invoice ${id} exhausted retries`);")
            {
                Summary = "Retry 429 and 5xx with backoff",
            },
        ],
    };

    /// <summary>Built-in C# RetryPolicy simulation (aligned with AwA.Arc default sample).</summary>
    public static CodeSuggestionSimulation RetryPolicy { get; } = new()
    {
        FileName = "RetryPolicy.cs",
        FilePath = "src/Net/RetryPolicy.cs",
        Instruction = "Use exponential backoff with jitter and skip 4xx errors",
        ModelName = "Claude Sonnet",
        Code =
            """
            public sealed class RetryPolicy
            {
                private const int MaxRetries = 3;

                public async Task<HttpResponseMessage> ExecuteAsync(
                    Func<CancellationToken, Task<HttpResponseMessage>> action,
                    CancellationToken ct)
                {
                    for (int attempt = 0; ; attempt++)
                    {
                        try
                        {
                            return await action(ct);
                        }
                        catch (HttpRequestException ex) when (attempt < MaxRetries)
                        {
                            await Task.Delay(TimeSpan.FromSeconds(1), ct);
                        }
                    }
                }
            }
            """,
        Hunks =
        [
            new CodeSuggestionHunk(
                "h1",
                start: 14,
                remove: 1,
                "            catch (HttpRequestException ex) when (attempt < MaxRetries && IsTransient(ex.StatusCode))")
            {
                Summary = "Skip retries on non-transient 4xx status codes",
            },
            new CodeSuggestionHunk(
                "h2",
                start: 16,
                remove: 1,
                "                var delay = TimeSpan.FromMilliseconds(200 * Math.Pow(2, attempt) + Random.Shared.Next(0, 120));",
                "                await Task.Delay(delay, ct);")
            {
                Summary = "Add exponential backoff with jitter",
            },
        ],
    };

    /// <summary>The original file contents, lines split on <c>\n</c>.</summary>
    public string? Code { get; set; }

    /// <summary>The complete hunks the simulated model streams, in file order.</summary>
    public IReadOnlyList<CodeSuggestionHunk>? Hunks { get; set; }

    /// <summary>Optional file name metadata for the simulation.</summary>
    public string? FileName { get; set; }

    /// <summary>Optional folder/file path metadata for the simulation.</summary>
    public string? FilePath { get; set; }

    /// <summary>Optional instruction header for the simulation.</summary>
    public string? Instruction { get; set; }

    /// <summary>Optional model display name for the simulation.</summary>
    public string? ModelName { get; set; }

    /// <summary>Optional custom model mark icon.</summary>
    public SvgDocument? ModelMark { get; set; }

    /// <summary>Optional custom model mark accent color.</summary>
    public Color? ModelMarkColor { get; set; }

    /// <summary>Asks any attached <see cref="CodeSuggestion"/> playing this simulation to restart from the plain file.</summary>
    public void Restart() => RestartRequested?.Invoke(this, EventArgs.Empty);

    internal event EventHandler? RestartRequested;

    internal List<CodeSuggestionHunk> CopyHunks()
    {
        var source = Hunks;
        if (source is null || source.Count == 0)
        {
            return [];
        }
        var copies = new List<CodeSuggestionHunk>(source.Count);
        for (int i = 0; i < source.Count; i++)
        {
            copies.Add(source[i].Copy());
        }
        return copies;
    }
}
