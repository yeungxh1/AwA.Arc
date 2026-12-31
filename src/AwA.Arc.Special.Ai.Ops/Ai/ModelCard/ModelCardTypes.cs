using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Active view of <see cref="ModelCard"/>.</summary>
public enum ModelCardView
{
    /// <summary>The model's summary, modalities, limits, prices, cost estimate and benchmarks.</summary>
    Details = 0,

    /// <summary>A side-by-side table against one rival.</summary>
    Compare = 1,
}

/// <summary>Input/capability flags supported by a model in <see cref="ModelCard"/>. The card always shows all seven chips.</summary>
[Flags]
public enum ModelCardModalities
{
    /// <summary>Nothing listed.</summary>
    None = 0,

    /// <summary>Text in and out.</summary>
    Text = 1,

    /// <summary>Images as input.</summary>
    Image = 2,

    /// <summary>PDF documents as input.</summary>
    Pdf = 4,

    /// <summary>Audio as input.</summary>
    Audio = 8,

    /// <summary>Video as input.</summary>
    Video = 16,

    /// <summary>Tool (function) calling.</summary>
    Tools = 32,

    /// <summary>Extended reasoning.</summary>
    Reasoning = 64,
}

/// <summary>The four panels stacked in the body of a <see cref="ModelCard"/>.</summary>
public enum ModelCardPanelKind
{
    Details = 0,
    Compare = 1,
    Loading = 2,
    Error = 3,
}

/// <summary>Per-million-token pricing for a <see cref="ModelCardModel"/> in the card's <see cref="ModelCard.Currency"/>.</summary>
public sealed record ModelCardPricing(double Input, double Output, double? CachedInput = null)
{
    /// <summary>Creates a zero-initialized pricing record for object-initializer usage.</summary>
    public ModelCardPricing() : this(0.0, 0.0, null) { }
}

/// <summary>
/// Model specification record rendered or compared by <see cref="ModelCard"/>.
/// Every value except <see cref="Id"/> and <see cref="Name"/> is optional; missing values read as "Not listed".
/// </summary>
public sealed record ModelCardModel
{
    /// <summary>An empty model representing no selection.</summary>
    public static ModelCardModel Empty { get; } = new();

    /// <summary>The API model id, shown in the footer and copied by Copy model id.</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>The model's display name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>Who makes the model.</summary>
    public string? Provider { get; init; }

    /// <summary>
    /// Optional 24×24 stroked SVG mark (Lucide style). Null shows the first letter of the name in a tinted rounded square.
    /// </summary>
    public SvgDocument? Mark { get; init; }

    /// <summary>Optional mark color and tint of its square; null uses the theme accent.</summary>
    public Color? MarkColor { get; init; }

    /// <summary>One-sentence summary (two reserved lines; three on compact cards).</summary>
    public string? Summary { get; init; }

    /// <summary>Capabilities and input modalities supported by the model.</summary>
    public ModelCardModalities Modalities { get; init; }

    /// <summary>The context window in tokens (e.g. 1_000_000 reads as 1M).</summary>
    public long? ContextWindow { get; init; }

    /// <summary>The maximum tokens one response can hold.</summary>
    public long? MaxOutput { get; init; }

    /// <summary>Training cutoff as ISO month ("2026-03" -> "Mar 2026") or display text as-is.</summary>
    public string? KnowledgeCutoff { get; init; }

    /// <summary>Prices per million tokens.</summary>
    public ModelCardPricing? Pricing { get; init; }

    /// <summary>Benchmark scores keyed by <see cref="ModelCardBenchmark.Id"/>.</summary>
    public IReadOnlyDictionary<string, double>? Scores { get; init; }

    /// <summary>Creates an empty model for object-initializer usage.</summary>
    public ModelCardModel() { }

    /// <summary>Creates a model with positional arguments (100% backward compatible with legacy AwA.Arc API).</summary>
    public ModelCardModel(
        string Id,
        string Name,
        string? Provider,
        string? Summary,
        ModelCardModalities Modalities,
        long? ContextWindow,
        long? MaxOutput,
        string? KnowledgeCutoff,
        ModelCardPricing? Pricing,
        IReadOnlyDictionary<string, double>? Scores,
        SvgDocument? Mark = null,
        Color? MarkColor = null)
    {
        this.Id = Id ?? string.Empty;
        this.Name = Name ?? string.Empty;
        this.Provider = Provider;
        this.Summary = Summary;
        this.Modalities = Modalities;
        this.ContextWindow = ContextWindow;
        this.MaxOutput = MaxOutput;
        this.KnowledgeCutoff = KnowledgeCutoff;
        this.Pricing = Pricing;
        this.Scores = Scores;
        this.Mark = Mark;
        this.MarkColor = MarkColor;
    }

    /// <summary>Returns the score for <paramref name="benchmarkId"/>, or null when missing.</summary>
    public double? ScoreOf(string benchmarkId)
        => Scores is not null && Scores.TryGetValue(benchmarkId, out var score) ? score : null;
}

/// <summary>Benchmark metadata displayed in <see cref="ModelCard"/>.</summary>
public sealed record ModelCardBenchmark(
    string Id,
    string Name,
    string? ShortName = null,
    string? Description = null,
    double Max = 100.0,
    string Unit = "%")
{
    /// <summary>Creates an empty benchmark for object-initializer usage.</summary>
    public ModelCardBenchmark() : this(string.Empty, string.Empty) { }
}

/// <summary>The standard dashboard or compact overview with benchmark plots.</summary>
public enum ModelCardLayout { Standard, Overview }

/// <summary>Built-in default models and benchmarks for <see cref="ModelCard"/>.</summary>
public static class ModelCardPresets
{
    private const ModelCardModalities Common =
        ModelCardModalities.Text | ModelCardModalities.Image | ModelCardModalities.Tools | ModelCardModalities.Reasoning;

    /// <summary>Sample data for exploring the overview. These prices and scores are illustrative.</summary>
    public static IReadOnlyList<ModelCardModel> OverviewModels { get; } =
    [
        new("claude-opus-5-5", "Opus 5.5", "Anthropic", "Long-running agents and research.",
            Common | ModelCardModalities.Pdf, 1_000_000, 128_000, "2026-03", new(5, 25, .50),
            Scores(86.4, 89.2, 68.3), AiMarks.Claude),
        new("claude-sonnet-5-5", "Sonnet 5.5", "Anthropic", "Everyday coding and analysis.",
            Common | ModelCardModalities.Pdf, 1_000_000, 64_000, "2026-03", new(3, 15, .30),
            Scores(82.1, 85.4, 61.7), AiMarks.Claude),
        new("gpt-6.1-sol", "GPT-6.1", "OpenAI", "Reasoning across text and images.",
            Common | ModelCardModalities.Audio, 1_000_000, 128_000, "2026-01", new(4, 24, .40),
            Scores(84.1, 90.1, 63.9), AiMarks.OpenAi),
        new("gemini-4-argon", "Gemini 4", "Google", "Video and audio analysis.",
            Common | ModelCardModalities.Pdf | ModelCardModalities.Audio | ModelCardModalities.Video,
            2_000_000, 64_000, "2026-02", new(2.5, 15, .25), Scores(82.7, 88.5, 61.2), AiMarks.Gemini),
        new("grok-4-7", "Grok 4.7", "xAI", "Research and analysis.",
            Common, 512_000, 64_000, "2026-04", new(3, 15, .30), Scores(80.9, 87.3, 57.6), AiMarks.Grok),
    ];

    public static IReadOnlyList<ModelCardBenchmark> OverviewBenchmarks { get; } =
    [
        new("swe", "SWE-bench"),
        new("gpqa", "GPQA"),
        new("terminal", "Terminal-Bench"),
    ];

    private static Dictionary<string, double> Scores(double swe, double gpqa, double terminal)
        => new(StringComparer.Ordinal) { ["swe"] = swe, ["gpqa"] = gpqa, ["terminal"] = terminal };

    /// <summary>Build the comparison example with a switchable primary model and the monthly volume slider.</summary>
    public static ModelCard CreateOverview(int index = 0) => new()
    {
        Layout = ModelCardLayout.Overview,
        Model = OverviewModels[index],
        Rivals = [OverviewModels[0], OverviewModels[2], OverviewModels[3], OverviewModels[1], OverviewModels[4]],
        Benchmarks = OverviewBenchmarks,
        CanSelect = false,
        IsSample = true,
        Labels = new ModelCardLabels
        {
            ContextWindow = "Context", KnowledgeCutoff = "Knowledge", SampleScores = "Sample data",
            CachedInput = "Cached", CachedPrice = "Cached per 1M", PricesHeading = "per 1M tokens", CostAt = volume => $"{volume} a month",
        },
    };

    public static IReadOnlyList<ModelCardBenchmark> DefaultBenchmarks { get; } =
    [
        new("swe", "SWE-bench Verified", "SWE-bench", "Real GitHub issues resolved", 100, "%"),
        new("gpqa", "GPQA Diamond", "GPQA", "Graduate-level science reasoning", 100, "%"),
        new("mmlu", "MMLU-Pro", "MMLU-Pro", "Multi-domain expert reasoning", 100, "%"),
    ];

    public static ModelCardModel ClaudeSonnet4 { get; } = new(
        "claude-sonnet-4-20250514",
        "Claude Sonnet 4",
        "Anthropic",
        "Balanced frontier model for agentic coding, tool orchestration, and structured synthesis.",
        ModelCardModalities.Text | ModelCardModalities.Image | ModelCardModalities.Pdf | ModelCardModalities.Tools | ModelCardModalities.Reasoning,
        200_000,
        64_000,
        "2025-03",
        new ModelCardPricing(3.00, 15.00, 0.30),
        new Dictionary<string, double>(StringComparer.Ordinal) { ["swe"] = 72.7, ["gpqa"] = 75.4, ["mmlu"] = 84.2 });

    public static ModelCardModel Gpt41 { get; } = new(
        "gpt-4.1-2025-04-14",
        "GPT-4.1",
        "OpenAI",
        "Long-context general model tuned for strict instruction following and tool calling.",
        ModelCardModalities.Text | ModelCardModalities.Image | ModelCardModalities.Pdf | ModelCardModalities.Tools,
        1_000_000,
        32_768,
        "2024-06",
        new ModelCardPricing(2.00, 8.00, 0.50),
        new Dictionary<string, double>(StringComparer.Ordinal) { ["swe"] = 54.6, ["gpqa"] = 66.3, ["mmlu"] = 81.0 });

    public static ModelCardModel Gemini25Pro { get; } = new(
        "gemini-2.5-pro",
        "Gemini 2.5 Pro",
        "Google",
        "Native multimodal thinking model with 1M context window across code, video, and audio.",
        ModelCardModalities.Text | ModelCardModalities.Image | ModelCardModalities.Pdf | ModelCardModalities.Audio | ModelCardModalities.Video | ModelCardModalities.Tools | ModelCardModalities.Reasoning,
        1_000_000,
        65_536,
        "2025-01",
        new ModelCardPricing(1.25, 10.00, 0.31),
        new Dictionary<string, double>(StringComparer.Ordinal) { ["swe"] = 63.8, ["gpqa"] = 84.0, ["mmlu"] = 86.1 });

    public static ModelCardModel DeepSeekR1 { get; } = new(
        "deepseek-reasoner",
        "DeepSeek R1",
        "DeepSeek",
        "Open-weights reasoning model optimized for math, code verification, and low-cost batch synthesis.",
        ModelCardModalities.Text | ModelCardModalities.Tools | ModelCardModalities.Reasoning,
        128_000,
        32_768,
        "2024-12",
        new ModelCardPricing(0.55, 2.19, 0.14),
        new Dictionary<string, double>(StringComparer.Ordinal) { ["swe"] = 49.2, ["gpqa"] = 71.5, ["mmlu"] = 84.0 });

    public static IReadOnlyList<ModelCardModel> DefaultRivals { get; } = [Gpt41, Gemini25Pro];

    public static IReadOnlyList<ModelCardModel> AllSampleModels { get; } =
        [ClaudeSonnet4, Gpt41, Gemini25Pro, DeepSeekR1];
}
