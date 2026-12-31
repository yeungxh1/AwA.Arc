using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="GenerationStats"/>, overriding
/// <c>"generation-stats"</c> and its <c>special-ai-platform</c> group item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class GenerationStatsDemo
{
    private static readonly GenerationModel s_atlasPro = new("Atlas 3 Pro", "anthropic", "atlas-3-pro");
    private static readonly GenerationPricing s_proPricing = new(3.0, 15.0, 0.3);
    private static readonly double[] s_sampleSpeeds =
    [
        44, 58, 72, 81, 88, 92, 95, 91, 87, 94, 97, 93, 89, 92, 96, 91,
    ];

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("generation-stats", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-platform",
            "GenerationStats",
            new SpecialDemoItem(
                "GenerationStats",
                "1:1 Arc live LLM generation telemetry strip: 0.8 s quarter-arc spinner & self-drawing check, 100 ms linear-gliding tabular numbers, EMA-smoothed sparkline, latency bar + token/rate/cost breakdown table, inline variant, and 0 per-frame DOM rebuilds.",
                static () => GenerationStats.CreateExample()));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "GenerationStats",
            [
                new PlaygroundKnob(
                    "Variant",
                    PlaygroundKnobKind.Choice,
                    "Card",
                    Group: "Layout",
                    Choices:
                    [
                        new("Card", "Card"),
                        new("Inline", "Inline"),
                    ]),
                new PlaygroundKnob(
                    "State",
                    PlaygroundKnobKind.Choice,
                    "Simulated",
                    Group: "Stream",
                    Choices:
                    [
                        new("Simulated", "Simulated (4 runs)"),
                        new("Streaming", "Streaming"),
                        new("Done", "Done"),
                        new("Waiting", "Waiting"),
                        new("Stopped", "Stopped"),
                        new("Error", "Error"),
                        new("Idle", "Idle"),
                    ]),
                new PlaygroundKnob(
                    "Width",
                    PlaygroundKnobKind.Choice,
                    "Wide",
                    Group: "Responsive",
                    Choices:
                    [
                        new("Wide", "Wide (720 px — 1×4 row)"),
                        new("Narrow", "Narrow (520 px — 2×2 grid)"),
                        new("Compact", "Compact (400 px — icon Details)"),
                    ]),
                new PlaygroundKnob("IsExpanded", PlaygroundKnobKind.Switch, false, Group: "Breakdown"),
                new PlaygroundKnob("WithPricing", PlaygroundKnobKind.Switch, true, Group: "Breakdown"),
                new PlaygroundKnob(
                    "Motion",
                    PlaygroundKnobKind.Choice,
                    "Full",
                    Group: "Motion",
                    Choices:
                    [
                        new("Full", "Full"),
                        new("Reduced", "Reduced"),
                        new("Off", "Off"),
                    ]),
                new PlaygroundKnob("IsPaused", PlaygroundKnobKind.Switch, false, Group: "Motion"),
            ],
            (values, _) =>
            {
                var variant = ParseVariant(KnobString(values, "Variant", "Card"));
                string stateKey = KnobString(values, "State", "Simulated");
                string widthKey = KnobString(values, "Width", "Wide");
                bool expanded = KnobBool(values, "IsExpanded", false);
                bool withPricing = KnobBool(values, "WithPricing", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));
                bool paused = KnobBool(values, "IsPaused", false);

                var stats = new GenerationStats
                {
                    Key = FormattableString.Invariant($"gs-pg-{variant}-{stateKey}-{widthKey}-{expanded}-{withPricing}-{motion}"),
                    Variant = variant,
                    IsExpanded = expanded,
                    ContainerWidthOverride = WidthOverride(widthKey),
                    MotionLevelOverride = motion,
                    IsPaused = paused,
                };

                ApplyStatePreset(stats, stateKey, withPricing);

                return new Div
                {
                    Class = "mx-auto w-full max-w-2xl",
                    Children = [stats],
                };
            },
            values =>
            {
                string variant = KnobString(values, "Variant", "Card");
                string widthKey = KnobString(values, "Width", "Wide");
                string stateKey = KnobString(values, "State", "Simulated");
                bool expanded = KnobBool(values, "IsExpanded", false);
                bool withPricing = KnobBool(values, "WithPricing", true);
                string motion = KnobString(values, "Motion", "Full");
                bool paused = KnobBool(values, "IsPaused", false);

                var sb = new StringBuilder();
                sb.AppendLine("new GenerationStats");
                sb.AppendLine("{");
                if (variant != "Card") sb.AppendLine($"    Variant = GenerationStatsVariant.{variant},");
                if (WidthOverride(widthKey) is { } width) sb.AppendLine($"    ContainerWidthOverride = {width},");
                if (stateKey == "Simulated")
                {
                    sb.AppendLine($"    Simulation = {Simulation(withPricing).Code},");
                }
                else
                {
                    var sample = new GenerationStats();
                    ApplyStatePreset(sample, stateKey, withPricing);
                    sb.AppendLine("    Simulation = null,");
                    sb.AppendLine($"    Status = GenerationStatus.{sample.Status},");
                    sb.AppendLine("    Model = new GenerationModel(\"Atlas 3 Pro\", \"anthropic\", \"atlas-3-pro\"),");
                    if (withPricing) sb.AppendLine("    Pricing = new GenerationPricing(3.0, 15.0, 0.3),");
                    if (StartOffset(stateKey) is { } delay)
                        sb.AppendLine($"    StartedAt = DateTimeOffset.UtcNow.AddMilliseconds(-{delay}),");
                    var usage = sample.Usage!;
                    sb.AppendLine("    Usage = new GenerationUsage");
                    sb.AppendLine("    {");
                    if (usage.InputTokens is { } input) sb.AppendLine($"        InputTokens = {input},");
                    if (usage.CachedTokens is { } cached) sb.AppendLine($"        CachedTokens = {cached},");
                    if (usage.OutputTokens is { } output) sb.AppendLine($"        OutputTokens = {output},");
                    if (usage.Ttft is { } ttft) sb.AppendLine(CultureInfo.InvariantCulture, $"        Ttft = TimeSpan.FromMilliseconds({ttft.TotalMilliseconds}),");
                    if (usage.Duration is { } duration) sb.AppendLine(CultureInfo.InvariantCulture, $"        Duration = TimeSpan.FromMilliseconds({duration.TotalMilliseconds}),");
                    if (usage.TokensPerSecond is { } speed) sb.AppendLine(CultureInfo.InvariantCulture, $"        TokensPerSecond = {speed},");
                    if (usage.CostUsd is { } cost) sb.AppendLine(CultureInfo.InvariantCulture, $"        CostUsd = {cost},");
                    sb.AppendLine("    },");
                    if (sample.SpeedSamples is { } speeds)
                        sb.AppendLine($"    SpeedSamples = [{string.Join(", ", speeds.Select(s => s.ToString(CultureInfo.InvariantCulture)))}],");
                    if (sample.ErrorText is { } error) sb.AppendLine($"    ErrorText = {AiPreview.Quote(error)},");
                }
                if (expanded) sb.AppendLine("    IsExpanded = true,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                if (paused) sb.AppendLine("    IsPaused = true,");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Live simulated generation telemetry",
                    "Watch the first token, speed, output and cost change over four simulated model responses. Open Details to hold a run or retry a failed stream.",
                    _ => GenerationStats.CreateExample(),
                    """
                    GenerationStats.CreateExample();
                    """,
                    IsHero: true,
                    Playground: playground),

                new ComponentDemoSection(
                    "Expanded latency bar and token breakdown",
                    "Details opens a two-segment pill latency bar (First token vs Generation) and a 6-row fixed-column tabular token/rate/cost table with an AOT-safe JSON copy button.",
                    _ => new Div
                    {
                        Class = "mx-auto w-full max-w-2xl py-2",
                        Children =
                        [
                            new GenerationStats
                            {
                                Status = GenerationStatus.Done,
                                Model = s_atlasPro,
                                Pricing = s_proPricing,
                                Usage = new GenerationUsage
                                {
                                    InputTokens = 3_682,
                                    CachedTokens = 2_816,
                                    OutputTokens = 284,
                                    ReasoningTokens = 128,
                                    Ttft = TimeSpan.FromMilliseconds(412),
                                    Duration = TimeSpan.FromMilliseconds(4_180),
                                },
                                SpeedSamples = s_sampleSpeeds,
                                IsExpanded = true,
                                Note = "List rates as of 2026-10 · prompt cache hit 76%.",
                            },
                        ],
                    },
                    """
                    new GenerationStats
                    {
                        Status = GenerationStatus.Done,
                        Model = new GenerationModel("Atlas 3 Pro", "anthropic", "atlas-3-pro"),
                        Pricing = new GenerationPricing(3.0, 15.0, 0.3),
                        Usage = new GenerationUsage
                        {
                            InputTokens = 3_682,
                            CachedTokens = 2_816,
                            OutputTokens = 284,
                            ReasoningTokens = 128,
                            Ttft = TimeSpan.FromMilliseconds(412),
                            Duration = TimeSpan.FromMilliseconds(4_180),
                        },
                        IsExpanded = true,
                    };
                    """),

                new ComponentDemoSection(
                    "Inline strip under a chat message",
                    "Variant=Inline drops the card chrome into one quiet wrapping line sized for beneath an AI reply; Details opens the breakdown as a bordered 14 px rounded panel below it.",
                    _ => new Div
                    {
                        Class = "mx-auto flex w-full max-w-2xl flex-col gap-3 py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "rounded-panel border border-border-subtle bg-surface-muted/50 px-4 py-3 text-sm text-foreground",
                                Children =
                                [
                                    new UIText("Prompt caching reduced uncached input tokens by 76%, cutting total cost to $0.0077 while keeping generation steady at 75 tok/s."),
                                ],
                            },
                            new GenerationStats
                            {
                                Variant = GenerationStatsVariant.Inline,
                                Status = GenerationStatus.Done,
                                Model = s_atlasPro,
                                Pricing = s_proPricing,
                                Usage = new GenerationUsage
                                {
                                    InputTokens = 3_682,
                                    CachedTokens = 2_816,
                                    OutputTokens = 284,
                                    Ttft = TimeSpan.FromMilliseconds(412),
                                    Duration = TimeSpan.FromMilliseconds(4_180),
                                },
                            },
                        ],
                    },
                    """
                    new GenerationStats
                    {
                        Variant = GenerationStatsVariant.Inline,
                        Status = GenerationStatus.Done,
                        Model = new GenerationModel("Atlas 3 Pro"),
                        Pricing = new GenerationPricing(3.0, 15.0, 0.3),
                        Usage = new GenerationUsage
                        {
                            InputTokens = 3_682,
                            CachedTokens = 2_816,
                            OutputTokens = 284,
                            Ttft = TimeSpan.FromMilliseconds(412),
                            Duration = TimeSpan.FromMilliseconds(4_180),
                        },
                    };
                    """),

                new ComponentDemoSection(
                    "Lifecycle states: Waiting, Stopped, and Error with Retry",
                    "Every status has a distinct geometric glyph so color is never the only cue: spinning quarter-arc for Waiting/Streaming, self-drawing check for Done, square for Stopped, and CircleAlert with a Retry row for Error.",
                    _ => new Div
                    {
                        Class = "mx-auto flex w-full max-w-2xl flex-col gap-3 py-2",
                        Children =
                        [
                            new GenerationStats
                            {
                                Status = GenerationStatus.Stopped,
                                Model = new GenerationModel("Atlas 3", "anthropic", "atlas-3"),
                                Pricing = new GenerationPricing(2.5, 10.0, 0.25),
                                Usage = new GenerationUsage
                                {
                                    InputTokens = 2_400,
                                    OutputTokens = 120,
                                    Ttft = TimeSpan.FromMilliseconds(400),
                                    Duration = TimeSpan.FromMilliseconds(1_900),
                                },
                                SpeedSamples = [42, 68, 84, 79, 82],
                            },
                            new GenerationStats
                            {
                                Status = GenerationStatus.Error,
                                Model = new GenerationModel("Atlas Vision", null, "atlas-vision"),
                                Pricing = new GenerationPricing(2.0, 6.0, 0.2),
                                Usage = new GenerationUsage
                                {
                                    InputTokens = 1_890,
                                    OutputTokens = 120,
                                    Ttft = TimeSpan.FromMilliseconds(520),
                                    Duration = TimeSpan.FromMilliseconds(2_240),
                                },
                                SpeedSamples = [38, 56, 71, 69, 48],
                                ErrorText = "The provider closed the stream.",
                            },
                        ],
                    },
                    """
                    Node BuildExample()
                    {
                        var stats = new GenerationStats
                        {
                            Status = GenerationStatus.Error,
                            Model = new GenerationModel("Atlas Vision"),
                            ErrorText = "The provider closed the stream.",
                        };
                        stats.OnRetry = () => stats.Status = GenerationStatus.Waiting;
                        return stats;
                    }
                    """),

                new ComponentDemoSection(
                    "Responsive breakpoints: Narrow (2×2 grid) & Compact (< 440 px)",
                    "Below 600 px the four cells rearrange into a 2×2 hairline cross so the speed sparkline keeps room; below 440 px Details becomes an icon-only chevron and the token table hides its Rate column.",
                    _ => new Div
                    {
                        Class = "mx-auto flex w-full flex-col items-center gap-4 py-2",
                        Children =
                        [
                            new GenerationStats
                            {
                                Status = GenerationStatus.Done,
                                Model = s_atlasPro,
                                Pricing = s_proPricing,
                                Usage = new GenerationUsage
                                {
                                    InputTokens = 3_682,
                                    CachedTokens = 2_816,
                                    OutputTokens = 284,
                                    Ttft = TimeSpan.FromMilliseconds(412),
                                    Duration = TimeSpan.FromMilliseconds(4_180),
                                },
                                SpeedSamples = s_sampleSpeeds,
                                ContainerWidthOverride = 520.0,
                            },
                            new GenerationStats
                            {
                                Status = GenerationStatus.Done,
                                Model = s_atlasPro,
                                Pricing = s_proPricing,
                                Usage = new GenerationUsage
                                {
                                    InputTokens = 3_682,
                                    CachedTokens = 2_816,
                                    OutputTokens = 284,
                                    Ttft = TimeSpan.FromMilliseconds(412),
                                    Duration = TimeSpan.FromMilliseconds(4_180),
                                },
                                SpeedSamples = s_sampleSpeeds,
                                ContainerWidthOverride = 400.0,
                                IsExpanded = true,
                            },
                        ],
                    },
                    """
                    // Automatically responds to container width (< 600px: 2x2 grid; < 440px: compact Details & no Rate column)
                    new GenerationStats { Status = GenerationStatus.Done, ContainerWidthOverride = 400.0, IsExpanded = true };
                    """),
            ],
            [
                new ApiPropSpec("Status", "GenerationStatus?", "null", "Lifecycle phase (Idle, Waiting, Streaming, Done/Complete, Stopped, Error). Null plays Simulation."),
                new ApiPropSpec("Variant", "GenerationStatsVariant", "Card", "Bordered four-cell Card or compact wrapping Inline strip."),
                new ApiPropSpec("Model", "GenerationModel?", "null", "Model name, provider key, API id, and optional custom SvgDocument mark."),
                new ApiPropSpec("ModelName", "string", "\"Claude Sonnet 4\"", "Backward-compatible display name fallback when Model is null."),
                new ApiPropSpec("StartedAt", "DateTimeOffset?", "null", "Request start timestamp used to count live TTFT and total latency."),
                new ApiPropSpec("Usage", "GenerationUsage?", "null", "Token usage (input, cached, output, reasoning), TTFT, duration, speed, and reported cost."),
                new ApiPropSpec("Pricing", "GenerationPricing?", "null", "Per-million-token USD rates (input, cachedInput, output); null hides Rate column."),
                new ApiPropSpec("SpeedSamples", "IReadOnlyList<double>?", "null", "Explicit tokens/sec sparkline readings overriding the 160 ms EMA series."),
                new ApiPropSpec("ErrorText", "string?", "null", "Reason shown in the error row when Status is Error."),
                new ApiPropSpec("AllowsRetry", "bool", "true", "Shows the Retry button inside the error row."),
                new ApiPropSpec("IsExpanded", "bool", "false", "Whether the latency bar and token breakdown table are expanded."),
                new ApiPropSpec("Note", "object?", "null", "Footnote string or Node displayed beside the Copy JSON button."),
                new ApiPropSpec("Simulation", "GenerationStatsSimulation?", "CreateDefault()", "Deterministic multi-run stream simulation; set null for Idle strip."),
                new ApiPropSpec("Labels", "GenerationStatsLabels", "Default", "All visible and screen-reader copy & formatting callbacks."),
                new ApiPropSpec("AutoPlay", "bool", "true", "Automatically plays the simulation on mount when Status is null."),
                new ApiPropSpec("IsPaused", "bool", "false", "Pauses simulation & frame clock with zero idle timers."),
                new ApiPropSpec("MotionLevelOverride", "ArcMotionLevel?", "null", "Overrides Full / Reduced / Off motion behavior."),
                new ApiPropSpec("ContainerWidthOverride", "double?", "null", "Optional fixed width for testing 600 px / 440 px breakpoints."),
                new ApiPropSpec("OnDetailsToggled", "Action<bool>?", "null", "Callback when the user expands or collapses Details."),
                new ApiPropSpec("OnRetry", "Action?", "null", "Callback when the user clicks Retry on a failed response."),
                new ApiPropSpec("OnCopyJson", "Action<string>?", "null", "Callback receiving the AOT-safe indented JSON payload when copied."),
            ]);
    }

    private static int? WidthOverride(string key) => key switch
    {
        "Narrow" => 520,
        "Compact" => 400,
        _ => null,
    };

    private static int? StartOffset(string state) => state switch
    {
        "Waiting" => 320,
        "Streaming" => 2100,
        _ => null,
    };

    private static AiPreview.Example<GenerationStatsSimulation> Simulation(bool withPricing) => withPricing
        ? AiPreview.Capture(GenerationStatsSimulation.CreateDefault())
        : AiPreview.Capture(new GenerationStatsSimulation
        {
            Runs = [.. GenerationStatsSimulation.DefaultRuns.Select(run => run with { Pricing = null })],
        });

    private static void ApplyStatePreset(GenerationStats stats, string stateKey, bool withPricing)
    {
        if (stateKey == "Simulated")
        {
            stats.Status = null;
            stats.Simulation = Simulation(withPricing).Value;
            return;
        }

        stats.Simulation = null;
        stats.Model = s_atlasPro;
        stats.Pricing = withPricing ? s_proPricing : null;
        if (StartOffset(stateKey) is { } delay) stats.StartedAt = DateTimeOffset.UtcNow.AddMilliseconds(-delay);

        switch (stateKey)
        {
            case "Idle":
                stats.Status = GenerationStatus.Idle;
                stats.Usage = new GenerationUsage();
                break;

            case "Waiting":
                stats.Status = GenerationStatus.Waiting;
                stats.Usage = new GenerationUsage { InputTokens = 3_682, CachedTokens = 2_816 };
                break;

            case "Streaming":
                stats.Status = GenerationStatus.Streaming;
                stats.Usage = new GenerationUsage
                {
                    InputTokens = 3_682,
                    CachedTokens = 2_816,
                    OutputTokens = 164,
                    Ttft = TimeSpan.FromMilliseconds(412),
                    TokensPerSecond = 94,
                    CostUsd = withPricing ? null : 0.0056,
                };
                stats.SpeedSamples = s_sampleSpeeds[..10];
                break;

            case "Stopped":
                stats.Status = GenerationStatus.Stopped;
                stats.Usage = new GenerationUsage
                {
                    InputTokens = 3_682,
                    CachedTokens = 2_816,
                    OutputTokens = 120,
                    Ttft = TimeSpan.FromMilliseconds(400),
                    Duration = TimeSpan.FromMilliseconds(1_900),
                    CostUsd = withPricing ? null : 0.0052,
                };
                stats.SpeedSamples = s_sampleSpeeds[..8];
                break;

            case "Error":
                stats.Status = GenerationStatus.Error;
                stats.Usage = new GenerationUsage
                {
                    InputTokens = 1_890,
                    OutputTokens = 120,
                    Ttft = TimeSpan.FromMilliseconds(520),
                    Duration = TimeSpan.FromMilliseconds(2_240),
                    CostUsd = withPricing ? null : 0.0045,
                };
                stats.SpeedSamples = [38, 56, 71, 69, 48];
                stats.ErrorText = "The provider closed the stream.";
                break;

            default:
                stats.Status = GenerationStatus.Done;
                stats.Usage = new GenerationUsage
                {
                    InputTokens = 3_682,
                    CachedTokens = 2_816,
                    OutputTokens = 284,
                    Ttft = TimeSpan.FromMilliseconds(412),
                    Duration = TimeSpan.FromMilliseconds(4_180),
                    CostUsd = withPricing ? null : 0.0077,
                };
                stats.SpeedSamples = s_sampleSpeeds;
                break;
        }
    }

    private static GenerationStatsVariant ParseVariant(string s)
        => string.Equals(s, "Inline", StringComparison.OrdinalIgnoreCase)
            ? GenerationStatsVariant.Inline
            : GenerationStatsVariant.Card;

    private static ArcMotionLevel ParseMotion(string s) => s switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;
}
