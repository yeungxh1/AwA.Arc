using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Localization;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Token budget category inside <see cref="ContextWindow"/>. The 200-cell grid fills in this order:
/// System prompt, Tools, Files &amp; memory, Summary of folded messages, then Conversation messages.
/// </summary>
public enum ContextWindowCategory
{
    /// <summary>The system prompt and other fixed instructions.</summary>
    System = 0,

    /// <summary>Tool definitions (function schemas, connected servers).</summary>
    Tools = 1,

    /// <summary>Attached files and memory. Compaction never folds them.</summary>
    Files = 2,

    /// <summary>The summary written in place of folded messages. Never folded again.</summary>
    Summary = 3,

    /// <summary>Conversation turns (messages, tool results, replies). Compaction folds older ones.</summary>
    Messages = 4,
}

/// <summary>Compaction activity phase of <see cref="ContextWindow"/>.</summary>
public enum ContextWindowPhase
{
    /// <summary>Idle; actions and model switcher are available.</summary>
    Idle = 0,

    /// <summary>Older messages are being folded into a summary; actions and model switcher are disabled.</summary>
    Summarizing = 1,
}

/// <summary>Why a <see cref="ContextWindow"/> compaction ran (1:1 TKCode.Arc).</summary>
public enum ContextWindowCompactReason
{
    /// <summary>User clicked Compact now or code called <see cref="ContextWindow.Compact"/>.</summary>
    Manual = 0,

    /// <summary>A message, file, or added item crossed the compaction threshold.</summary>
    Threshold = 1,

    /// <summary>Switching to a smaller model left the window past its threshold.</summary>
    ModelSwitch = 2,
}

/// <summary>What changed the items of a <see cref="ContextWindow"/> (1:1 TKCode.Arc + Trim/Clear/Reset).</summary>
public enum ContextWindowChange
{
    /// <summary>Send message added the next turn.</summary>
    Sent = 0,

    /// <summary>Attach file added the next file.</summary>
    Attached = 1,

    /// <summary>Code added an item with <see cref="ContextWindow.AddItem"/>.</summary>
    Added = 2,

    /// <summary>Compaction folded older messages into the summary.</summary>
    Compacted = 3,

    /// <summary>Trim removed the oldest removable item.</summary>
    Trimmed = 4,

    /// <summary>Clear removed conversation messages and summary.</summary>
    Cleared = 5,

    /// <summary>Reset restored the initial items.</summary>
    Reset = 6,
}

/// <summary>
/// Selectable LLM context window budget specification (100% backward compatible with AwA.Arc + 1:1 TKCode.Arc).
/// </summary>
public sealed record ContextWindowModel(
    string Id,
    string Name,
    long WindowTokens,
    long ReserveTokens,
    SvgDocument? Mark = null,
    Color? MarkColor = null)
{
    /// <summary>Alias for <see cref="WindowTokens"/> matching <c>TKCode.Arc.ContextWindowModel.Window</c>.</summary>
    public long Window => WindowTokens;

    /// <summary>Alias for <see cref="ReserveTokens"/> matching <c>TKCode.Arc.ContextWindowModel.Reserve</c>.</summary>
    public long Reserve => ReserveTokens;
}

/// <summary>
/// One token-consuming item inside <see cref="ContextWindow"/> (100% backward compatible with AwA.Arc + 1:1 TKCode.Arc).
/// </summary>
public sealed record ContextWindowItem(
    string Id,
    string Label,
    ContextWindowCategory Category,
    long Tokens)
{
    /// <summary>Convenience constructor matching <c>TKCode.Arc.ContextWindowItem(category, label, tokens, id)</c>.</summary>
    public ContextWindowItem(ContextWindowCategory category, string label, long tokens, string? id = null)
        : this(id ?? string.Empty, label, category, Math.Max(0, tokens))
    {
    }
}

/// <summary>A queued turn or file added by Send message or Attach file (1:1 TKCode.Arc).</summary>
public sealed record ContextWindowTurn(string Label, long Tokens);

/// <summary>Arguments raised when a compaction lands (1:1 TKCode.Arc).</summary>
public sealed class ContextWindowCompactedEventArgs : EventArgs
{
    public ContextWindowCompactedEventArgs(
        IReadOnlyList<ContextWindowItem> foldedItems,
        long foldedTokens,
        long summaryTokens,
        long before,
        long after,
        ContextWindowCompactReason reason)
    {
        FoldedItems = foldedItems;
        FoldedTokens = foldedTokens;
        SummaryTokens = summaryTokens;
        Before = before;
        After = after;
        Reason = reason;
    }

    public IReadOnlyList<ContextWindowItem> FoldedItems { get; }
    public int FoldedCount => FoldedItems.Count;
    public long FoldedTokens { get; }
    public long SummaryTokens { get; }
    public long Before { get; }
    public long After { get; }
    public ContextWindowCompactReason Reason { get; }
    public bool IsAutomatic => Reason != ContextWindowCompactReason.Manual;
    public long SavedTokens => Math.Max(0, FoldedTokens - SummaryTokens);
}

/// <summary>Arguments raised after the active model changed (1:1 TKCode.Arc).</summary>
public sealed class ContextWindowModelChangedEventArgs : EventArgs
{
    public ContextWindowModelChangedEventArgs(ContextWindowModel? oldModel, ContextWindowModel? newModel)
    {
        OldModel = oldModel;
        NewModel = newModel;
    }

    public ContextWindowModel? OldModel { get; }
    public ContextWindowModel? NewModel { get; }
}

/// <summary>Arguments raised after items changed (1:1 TKCode.Arc).</summary>
public sealed class ContextWindowItemsChangedEventArgs : EventArgs
{
    public ContextWindowItemsChangedEventArgs(
        IReadOnlyList<ContextWindowItem> items,
        ContextWindowChange change,
        ContextWindowItem? item)
    {
        Items = items;
        Change = change;
        Item = item;
    }

    public IReadOnlyList<ContextWindowItem> Items { get; }
    public ContextWindowChange Change { get; }
    public ContextWindowItem? Item { get; }
}

/// <summary>
/// Every user-facing string and accessible label of <see cref="ContextWindow"/> (1:1 TKCode.Arc).
/// </summary>
public sealed class ContextWindowLabels
{
    public static readonly ContextWindowLabels Default = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static ContextWindowLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static ContextWindowLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static ContextWindowLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new ContextWindowLabels
        {
            Region = ArcLocalization.Text(localization, "arc.ContextWindow.Region", d.Region),
            OfTokens = window => ArcLocalization.Text(localization, "arc.ContextWindow.OfTokens", "of {0} tokens", window),
            Used = ArcLocalization.Text(localization, "arc.ContextWindow.Used", d.Used),
            FreeTokens = free => ArcLocalization.Text(localization, "arc.ContextWindow.FreeTokens", "{0} free", free),
            CellSize = perCell => ArcLocalization.Text(localization, "arc.ContextWindow.CellSize", "Each cell is {0} tokens", perCell),
            CompactsAt = percent => ArcLocalization.Text(localization, "arc.ContextWindow.CompactsAt", "Compacts at {0}%", percent),
            SystemPrompt = ArcLocalization.Text(localization, "arc.ContextWindow.SystemPrompt", d.SystemPrompt),
            Tools = ArcLocalization.Text(localization, "arc.ContextWindow.Tools", d.Tools),
            Files = ArcLocalization.Text(localization, "arc.ContextWindow.Files", d.Files),
            Summary = ArcLocalization.Text(localization, "arc.ContextWindow.Summary", d.Summary),
            Messages = ArcLocalization.Text(localization, "arc.ContextWindow.Messages", d.Messages),
            Free = ArcLocalization.Text(localization, "arc.ContextWindow.Free", d.Free),
            Reserve = ArcLocalization.Text(localization, "arc.ContextWindow.Reserve", d.Reserve),
            NoSummary = ArcLocalization.Text(localization, "arc.ContextWindow.NoSummary", d.NoSummary),
            SummaryItem = ArcLocalization.Text(localization, "arc.ContextWindow.SummaryItem", d.SummaryItem),
            Legend = ArcLocalization.Text(localization, "arc.ContextWindow.Legend", d.Legend),
            LegendRow = (name, tokens, percent) => percent.Length == 0
                ? ArcLocalization.Text(localization, "arc.ContextWindow.LegendRow", "{0}, {1}", name, tokens)
                : ArcLocalization.Text(localization, "arc.ContextWindow.LegendRowWithPercent", "{0}, {1}, {2}", name, tokens, percent),
            Send = ArcLocalization.Text(localization, "arc.ContextWindow.Send", d.Send),
            Attach = ArcLocalization.Text(localization, "arc.ContextWindow.Attach", d.Attach),
            Compact = ArcLocalization.Text(localization, "arc.ContextWindow.Compact", d.Compact),
            Trim = ArcLocalization.Text(localization, "arc.ContextWindow.Trim", d.Trim),
            Clear = ArcLocalization.Text(localization, "arc.ContextWindow.Clear", d.Clear),
            ModelPill = (name, window) => ArcLocalization.Text(localization, "arc.ContextWindow.ModelPill",
                "Model {0}, {1} window. Change model", name, window),
            ModelOption = (name, window) => ArcLocalization.Text(localization, "arc.ContextWindow.ModelOption",
                "{0}, {1} window", name, window),
            ModelMenu = ArcLocalization.Text(localization, "arc.ContextWindow.ModelMenu", d.ModelMenu),
            GridPart = (name, tokens) => ArcLocalization.Text(localization, "arc.ContextWindow.GridPart",
                "{0} {1}", name, tokens),
            GridDescription = (model, used, window, parts, threshold) => model.Length == 0
                ? ArcLocalization.Text(localization, "arc.ContextWindow.GridDescription",
                    "Context window: {0} of {1} tokens used. {2}. Compacts at {3}%.", used, window, parts, threshold)
                : ArcLocalization.Text(localization, "arc.ContextWindow.GridDescriptionWithModel",
                    "{0} context window: {1} of {2} tokens used. {3}. Compacts at {4}%.", model, used, window, parts, threshold),
            Idle = percent => ArcLocalization.Text(localization, "arc.ContextWindow.Idle", "Auto-compacts at {0}%", percent),
            Sent = (message, tokens) => ArcLocalization.Text(localization, "arc.ContextWindow.Sent",
                "Added “{0}” (+{1})", message, tokens),
            Attached = (file, tokens) => ArcLocalization.Text(localization, "arc.ContextWindow.Attached",
                "Attached {0} (+{1})", file, tokens),
            Added = (label, tokens) => ArcLocalization.Text(localization, "arc.ContextWindow.Added",
                "Added {0} (+{1})", label, tokens),
            NearThreshold = percent => ArcLocalization.Text(localization, "arc.ContextWindow.NearThreshold",
                " · compacts at {0}%", percent),
            PastThreshold = percent => ArcLocalization.Text(localization, "arc.ContextWindow.PastThreshold",
                " · past {0}%", percent),
            Folding = count => count == 1
                ? ArcLocalization.Text(localization, "arc.ContextWindow.FoldingOne", "Folding 1 earlier message…")
                : ArcLocalization.Text(localization, "arc.ContextWindow.Folding", "Folding {0} earlier messages…", count),
            FoldingPastThreshold = (percent, count) => count == 1
                ? ArcLocalization.Text(localization, "arc.ContextWindow.FoldingPastThresholdOne",
                    "Past {0}%: folding 1 earlier message…", percent)
                : ArcLocalization.Text(localization, "arc.ContextWindow.FoldingPastThreshold",
                    "Past {0}%: folding {1} earlier messages…", percent, count),
            FoldingForModel = (model, count) => count == 1
                ? ArcLocalization.Text(localization, "arc.ContextWindow.FoldingForModelOne",
                    "Too full for {0}: folding 1 earlier message…", model)
                : ArcLocalization.Text(localization, "arc.ContextWindow.FoldingForModel",
                    "Too full for {0}: folding {1} earlier messages…", model, count),
            Folded = (folded, summary) => ArcLocalization.Text(localization, "arc.ContextWindow.Folded",
                "Folded {0} into a {1} summary", folded, summary),
            StillOver = (folded, percent) => ArcLocalization.Text(localization, "arc.ContextWindow.StillOver",
                "Folded {0}; still over {1}%. Remove files to make room", folded, percent),
            NothingToFold = ArcLocalization.Text(localization, "arc.ContextWindow.NothingToFold", d.NothingToFold),
            Switched = (model, window) => ArcLocalization.Text(localization, "arc.ContextWindow.Switched",
                "Now on {0} ({1} window)", model, window),
            OverModel = (used, percent, model) => ArcLocalization.Text(localization, "arc.ContextWindow.OverModel",
                "{0} is over {1}% of {2}", used, percent, model),
            Trimmed = (label, tokens) => ArcLocalization.Text(localization, "arc.ContextWindow.Trimmed",
                "Trimmed “{0}” (−{1})", label, tokens),
            Cleared = tokens => ArcLocalization.Text(localization, "arc.ContextWindow.Cleared",
                "Cleared {0} of conversation context", tokens),
            NothingToClear = ArcLocalization.Text(localization, "arc.ContextWindow.NothingToClear", d.NothingToClear),
        };
    }

    public string Region { get; init; } = "Context window";
    public Func<string, string> OfTokens { get; init; } = static window => $"of {window} tokens";
    public string Used { get; init; } = "used";
    public Func<string, string> FreeTokens { get; init; } = static free => $"{free} free";
    public Func<string, string> CellSize { get; init; } = static perCell => $"Each cell is {perCell} tokens";
    public Func<int, string> CompactsAt { get; init; } = static percent => $"Compacts at {percent}%";

    public string SystemPrompt { get; init; } = "System prompt";
    public string Tools { get; init; } = "Tools";
    public string Files { get; init; } = "Files & memory";
    public string Summary { get; init; } = "Summary";
    public string Messages { get; init; } = "Conversation";
    public string Free { get; init; } = "Free";
    public string Reserve { get; init; } = "Output reserve";
    public string NoSummary { get; init; } = "No summary yet";
    public string SummaryItem { get; init; } = "Summary of earlier messages";

    public string Legend { get; init; } = "Context breakdown";
    public Func<string, string, string, string> LegendRow { get; init; } =
        static (name, tokens, percent) => percent.Length == 0 ? $"{name}, {tokens}" : $"{name}, {tokens}, {percent}";

    public string Send { get; init; } = "Send message";
    public string Attach { get; init; } = "Attach file";
    public string Compact { get; init; } = "Compact now";
    public string Trim { get; init; } = "Trim oldest";
    public string Clear { get; init; } = "Clear";

    public Func<string, string, string> ModelPill { get; init; } = static (name, window) => $"Model {name}, {window} window. Change model";
    public Func<string, string, string> ModelOption { get; init; } = static (name, window) => $"{name}, {window} window";
    public string ModelMenu { get; init; } = "Models";

    public Func<string, string, string> GridPart { get; init; } = static (name, tokens) => $"{name} {tokens}";
    public Func<string, string, string, string, int, string> GridDescription { get; init; } =
        static (model, used, window, parts, threshold) =>
            (model.Length == 0 ? "Context window" : $"{model} context window") +
            $": {used} of {window} tokens used. {parts}. Compacts at {threshold}%.";

    public Func<int, string> Idle { get; init; } = static percent => $"Auto-compacts at {percent}%";
    public Func<string, string, string> Sent { get; init; } = static (message, tokens) => $"Added “{message}” (+{tokens})";
    public Func<string, string, string> Attached { get; init; } = static (file, tokens) => $"Attached {file} (+{tokens})";
    public Func<string, string, string> Added { get; init; } = static (label, tokens) => $"Added {label} (+{tokens})";
    public Func<int, string> NearThreshold { get; init; } = static percent => $" · compacts at {percent}%";
    public Func<int, string> PastThreshold { get; init; } = static percent => $" · past {percent}%";

    public Func<int, string> Folding { get; init; } = static count =>
        count == 1 ? "Folding 1 earlier message…" : $"Folding {count} earlier messages…";

    public Func<int, int, string> FoldingPastThreshold { get; init; } = static (percent, count) =>
        count == 1 ? $"Past {percent}%: folding 1 earlier message…" : $"Past {percent}%: folding {count} earlier messages…";

    public Func<string, int, string> FoldingForModel { get; init; } = static (model, count) =>
        count == 1 ? $"Too full for {model}: folding 1 earlier message…" : $"Too full for {model}: folding {count} earlier messages…";

    public Func<string, string, string> Folded { get; init; } = static (folded, summary) => $"Folded {folded} into a {summary} summary";
    public Func<string, int, string> StillOver { get; init; } = static (folded, percent) =>
        $"Folded {folded}; still over {percent}%. Remove files to make room";
    public string NothingToFold { get; init; } = "Nothing to fold yet";

    public Func<string, string, string> Switched { get; init; } = static (model, window) => $"Now on {model} ({window} window)";
    public Func<string, int, string, string> OverModel { get; init; } = static (used, percent, model) => $"{used} is over {percent}% of {model}";

    public Func<string, string, string> Trimmed { get; init; } = static (label, tokens) => $"Trimmed “{label}” (−{tokens})";
    public Func<string, string> Cleared { get; init; } = static tokens => $"Cleared {tokens} of conversation context";
    public string NothingToClear { get; init; } = "Nothing to clear";

    internal static bool ContentEquals(ContextWindowLabels? a, ContextWindowLabels? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        return string.Equals(a.Region, b.Region, StringComparison.Ordinal)
            && Equals(a.OfTokens, b.OfTokens)
            && string.Equals(a.Used, b.Used, StringComparison.Ordinal)
            && Equals(a.FreeTokens, b.FreeTokens)
            && Equals(a.CellSize, b.CellSize)
            && Equals(a.CompactsAt, b.CompactsAt)
            && string.Equals(a.SystemPrompt, b.SystemPrompt, StringComparison.Ordinal)
            && string.Equals(a.Tools, b.Tools, StringComparison.Ordinal)
            && string.Equals(a.Files, b.Files, StringComparison.Ordinal)
            && string.Equals(a.Summary, b.Summary, StringComparison.Ordinal)
            && string.Equals(a.Messages, b.Messages, StringComparison.Ordinal)
            && string.Equals(a.Free, b.Free, StringComparison.Ordinal)
            && string.Equals(a.Reserve, b.Reserve, StringComparison.Ordinal)
            && string.Equals(a.NoSummary, b.NoSummary, StringComparison.Ordinal)
            && string.Equals(a.SummaryItem, b.SummaryItem, StringComparison.Ordinal)
            && string.Equals(a.Legend, b.Legend, StringComparison.Ordinal)
            && Equals(a.LegendRow, b.LegendRow)
            && string.Equals(a.Send, b.Send, StringComparison.Ordinal)
            && string.Equals(a.Attach, b.Attach, StringComparison.Ordinal)
            && string.Equals(a.Compact, b.Compact, StringComparison.Ordinal)
            && string.Equals(a.Trim, b.Trim, StringComparison.Ordinal)
            && string.Equals(a.Clear, b.Clear, StringComparison.Ordinal)
            && Equals(a.ModelPill, b.ModelPill)
            && Equals(a.ModelOption, b.ModelOption)
            && string.Equals(a.ModelMenu, b.ModelMenu, StringComparison.Ordinal)
            && Equals(a.GridPart, b.GridPart)
            && Equals(a.GridDescription, b.GridDescription)
            && Equals(a.Idle, b.Idle)
            && Equals(a.Sent, b.Sent)
            && Equals(a.Attached, b.Attached)
            && Equals(a.Added, b.Added)
            && Equals(a.NearThreshold, b.NearThreshold)
            && Equals(a.PastThreshold, b.PastThreshold)
            && Equals(a.Folding, b.Folding)
            && Equals(a.FoldingPastThreshold, b.FoldingPastThreshold)
            && Equals(a.FoldingForModel, b.FoldingForModel)
            && Equals(a.Folded, b.Folded)
            && Equals(a.StillOver, b.StillOver)
            && string.Equals(a.NothingToFold, b.NothingToFold, StringComparison.Ordinal)
            && Equals(a.Switched, b.Switched)
            && Equals(a.OverModel, b.OverModel)
            && Equals(a.Trimmed, b.Trimmed)
            && Equals(a.Cleared, b.Cleared)
            && string.Equals(a.NothingToClear, b.NothingToClear, StringComparison.Ordinal);
    }
}

/// <summary>Built-in deterministic sample models, items, turns, and files matching official TKCode.Arc.</summary>
public static class ContextWindowPresets
{
    private static readonly Color s_atlasMarkColor = new(0xE5 / 255f, 0x8F / 255f, 0f, 1f);

    private static readonly (string Label, long Tokens)[] s_defaultMessages =
    [
        ("Plan the importer rewrite", 9_400),
        ("Fix the flaky retry test", 14_200),
        ("Map the CSV columns to the schema", 7_800),
        ("Explain the backoff settings", 18_600),
        ("Add logging around the batch writer", 11_300),
        ("Split the parser into two stages", 6_400),
        ("Review the queue consumer", 22_100),
        ("Handle empty rows in the import", 13_700),
        ("Bump the client library", 8_900),
        ("Trace the duplicate events", 16_200),
        ("Write a migration for the status column", 10_500),
        ("Profile the nightly job", 24_300),
        ("Tidy the config loader", 7_100),
        ("Add a health check endpoint", 12_800),
        ("Investigate the memory spike", 15_600),
        ("Cache the schema lookups", 9_700),
        ("Document the import flags", 19_400),
        ("Rename the staging tables", 6_900),
        ("Check the timezone handling", 11_800),
        ("Speed up the dedupe query", 13_100),
        ("Add retries to the uploader", 8_200),
        ("Summarize the open questions", 11_000),
        ("Draft the rollout checklist", 11_600),
        ("Review the failing import run", 13_400),
    ];

    /// <summary>The billing session used in the interactive context window example.</summary>
    public static ContextWindow CreateBilling() => new()
    {
        UseExampleTheme = true,
        Models =
        [
            new("claude", "Claude Opus 5.5", 1_000_000, 64_000, AiMarks.Claude),
            new("kimi", "Kimi K3", 512_000, 32_000, AiMarks.Kimi),
            new("gpt", "GPT-6 Luna", 400_000, 32_000, AiMarks.OpenAi),
        ],
        InitialItems =
        [
            new("system", "System prompt", ContextWindowCategory.System, 4_100),
            new("tools", "Tools", ContextWindowCategory.Tools, 32_000),
            new("files", "Files and memory", ContextWindowCategory.Files, 100_000),
            new("investigate", "Investigate the duplicate charges", ContextWindowCategory.Messages, 35_500),
            new("billing", "Read the billing service", ContextWindowCategory.Messages, 42_800),
            new("invoices", "Look at invoices", ContextWindowCategory.Messages, 32_000),
            new("compare", "Compare retry policies", ContextWindowCategory.Messages, 36_000),
            new("errors", "Trace failed invoice events", ContextWindowCategory.Messages, 38_400),
            new("tests", "Run billing tests", ContextWindowCategory.Messages, 44_500),
            new("patch", "Review the webhook handler", ContextWindowCategory.Messages, 49_100),
            new("summary", "Check the proposed fix", ContextWindowCategory.Messages, 13_000),
        ],
        Turns =
        [
            new("Retry failed invoices with backoff", 31_100),
            new("Add tests for the retry schedule", 27_800),
            new("Explain the failing Sentry event", 36_200),
            new("Update the migration for retry_count", 24_600),
            new("Summarize the changes for the PR", 18_900),
        ],
        Files =
        [
            new("api/openapi.yaml", 64_000),
            new("docs/billing-runbook.md", 22_000),
            new("src/billing/retry.ts", 19_000),
        ],
        ShowBudgetBar = false,
        Labels = new ContextWindowLabels
        {
            Files = "Files and memory", Messages = "Messages", Reserve = "Reserved for output", NoSummary = "None yet",
            Send = "Send", Attach = "Attach", Compact = "Compact",
            Idle = static _ => "",
            Sent = static (message, tokens) => $"Sent \"{message}\" · +{tokens}",
            Attached = static (name, tokens) => $"Attached {name} · +{tokens}",
            Folded = static (folded, summary) => $"Compacted {folded} of messages into a {summary} summary",
        },
    };

    /// <summary>Three default models: Atlas 1 (1M, 64K reserve), Cirrus M (512K, 32K), Kestrel S (400K, 32K).</summary>
    public static IReadOnlyList<ContextWindowModel> CreateModels() =>
    [
        new("atlas-1", "Atlas 1", 1_000_000, 64_000, ArcIcons.Sparkles, s_atlasMarkColor),
        new("cirrus-m", "Cirrus M", 512_000, 32_000, ArcIcons.Cloud),
        new("kestrel-s", "Kestrel S", 400_000, 32_000, ArcIcons.Zap),
    ];

    /// <summary>A 436K-token session: 3.8K system prompt, 30.2K tools, 98K files, and 24 turns (304K).</summary>
    public static IReadOnlyList<ContextWindowItem> CreateItems()
    {
        var items = new List<ContextWindowItem>(8 + s_defaultMessages.Length)
        {
            new("system", "System prompt", ContextWindowCategory.System, 3_800),
            new("tool-search-docs", "search_docs", ContextWindowCategory.Tools, 12_400),
            new("tool-run-tests", "run_tests", ContextWindowCategory.Tools, 9_100),
            new("tool-query-db", "query_db", ContextWindowCategory.Tools, 8_700),
            new("file-agents", "AGENTS.md", ContextWindowCategory.Files, 6_200),
            new("file-notes", "memory/project-notes.md", ContextWindowCategory.Files, 21_800),
            new("file-schema", "schema.sql", ContextWindowCategory.Files, 20_500),
            new("file-queue", "src/ingest/queue.go", ContextWindowCategory.Files, 49_500),
        };
        for (int i = 0; i < s_defaultMessages.Length; i++)
        {
            var (label, tokens) = s_defaultMessages[i];
            items.Add(new ContextWindowItem($"message-{i + 1}", label, ContextWindowCategory.Messages, tokens));
        }
        return items;
    }

    /// <summary>Five turns for Send message: 30.6K, 27.4K, 35.2K, 24.8K, and 18.6K.</summary>
    public static IReadOnlyList<ContextWindowTurn> CreateTurns() =>
    [
        new("Add a dry-run flag to the import job", 30_600),
        new("Write tests for the dedupe step", 27_400),
        new("Why does the nightly sync time out?", 35_200),
        new("Rename the queue metrics to snake_case", 24_800),
        new("Draft release notes for 2.4", 18_600),
    ];

    /// <summary>Three files for Attach file: 62K, 21K, and 18.5K.</summary>
    public static IReadOnlyList<ContextWindowTurn> CreateFiles() =>
    [
        new("spec/ingest-api.yaml", 62_000),
        new("docs/oncall-playbook.md", 21_000),
        new("src/ingest/dedupe.go", 18_500),
    ];
}

// ------------------------------------------------------------------ Internal enums & timer abstraction

/// <summary>What one of the 200 cells of a <see cref="ContextWindow"/> shows.</summary>
internal enum ContextWindowCellKind : byte
{
    System = 0,
    Tools = 1,
    Files = 2,
    Summary = 3,
    Messages = 4,
    Free = 5,
    FreeAfter = 6,
    Reserve = 7,
}

/// <summary>The seven rows of the legend in order (also what hover/click isolates in the grid).</summary>
internal enum ContextWindowPart : byte
{
    System = 0,
    Tools = 1,
    Files = 2,
    Summary = 3,
    Messages = 4,
    Free = 5,
    Reserve = 6,
}

/// <summary>The icon and icon color of a context window status sentence.</summary>
internal enum ContextWindowTone : byte
{
    Info = 0,
    Warning = 1,
    Working = 2,
    Success = 3,
}

/// <summary>How a new grid arrangement reaches the screen.</summary>
internal enum ContextWindowWave : byte
{
    None = 0,
    Append = 1,
    Insert = 2,
    Relayout = 3,
}

/// <summary>One-shot timer scheduler for automatic compaction delay and summarizing duration (injectable in tests).</summary>
internal interface IContextWindowTimers
{
    IDisposable Start(TimeSpan delay, Action callback);
}

internal sealed class ContextWindowUiClockTimers(Func<AwAUI.UI.UIClock?> clockAccessor) : IContextWindowTimers
{
    private sealed class ImmediateNoop : IDisposable
    {
        public static readonly ImmediateNoop Instance = new();
        public void Dispose() { }
    }

    public IDisposable Start(TimeSpan delay, Action callback)
    {
        var clock = clockAccessor();
        if (clock is null)
        {
            callback();
            return ImmediateNoop.Instance;
        }
        return clock.Schedule(delay <= TimeSpan.Zero ? TimeSpan.FromMilliseconds(1) : delay, callback);
    }
}
