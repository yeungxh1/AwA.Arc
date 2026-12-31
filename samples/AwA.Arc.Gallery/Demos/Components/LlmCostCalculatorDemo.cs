using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="LlmCostCalculator"/>, overriding
/// <c>"llm-cost-calculator"</c> and its <c>special-ai-platform</c> group item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class LlmCostCalculatorDemo
{
    private static readonly AiPreview.Example<IReadOnlyList<LlmModelPrice>> s_enterpriseModels =
        AiPreview.Capture<IReadOnlyList<LlmModelPrice>>([
        new("atlas-mini", "Atlas Mini", "Northwind", 0.15, 0.60, 0.015) { Mark = ArcIcons.Sparkles },
        new("cirrus-flash", "Cirrus Flash", "Lumen Labs", 0.30, 2.50, 0.03) { Mark = ArcIcons.Zap },
        new("orca-open", "Orca Open 70B", "Tidewater", 0.60, 0.80),
        new("kestrel-r", "Kestrel Reasoner", "Halcyon", 0.55, 2.20, 0.14) { Mark = ArcIcons.Cpu },
        new("atlas-pro", "Atlas Pro", "Northwind", 2.50, 10.00, 0.25) { Mark = ArcIcons.Sparkles },
        new("vega-large", "Vega Large", "Meridian", 3.00, 15.00, 0.30) { Mark = ArcIcons.Brain },
    ]);

#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("llm-cost-calculator", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-platform",
            "LlmCostCalculator",
            new SpecialDemoItem(
                "LlmCostCalculator",
                "1:1 Arc interactive LLM monthly/per-request cost estimator: rolling odometer totals, workload presets + Custom detection, interactive drag/keyboard sliders (input, output, requests/day, prompt cache hit rate %), spring-gliding cheapest-first model comparison bars with cache-savings ghosts, and 0 per-frame DOM rebuilds.",
                static () => new MonthlyExample()));
    }

    private sealed partial class MonthlyExample : Component
    {
        private readonly State<int> _scenario = new(0);
        private LlmUsage _usage = new(16_000, 500, 5_000, true);
        private string _selected = "sonnet";
        protected override Node Build()
        {
            int scenario = _scenario.Value;
            var calc = LlmCostCalculator.CreateMonthlyComparison();
            calc.Key = "scenario-" + scenario;
            calc.Usage = _usage;
            calc.SelectedId = _selected;
            calc.OnUsageChanged = value => _usage = value;
            calc.OnSelectedModelChanged = (model, _) => _selected = model.Id;
            calc.IsLoading = scenario == 1;
            calc.ErrorText = scenario == 2 ? "Simulated timeout" : null;
            calc.AllowsRetry = true;
            calc.OnRetryRequested = () => _scenario.Value = 0;
            if (scenario == 3) calc.Models = [];
            return new Div
            {
                Class = "flex w-full min-w-0 flex-col items-center gap-4",
                Children = [calc, AiPreview.Tabs(["Ready", "Loading", "Error", "Empty"], scenario, i => _scenario.Value = i, "Preview state")],
            };
        }
    }

    private static LlmUsage Preset(string presetKey, bool cached) => presetKey switch
    {
        "Coding" => new LlmUsage(16_000, 1_500, 1_000, cached),
        "Rag" => new LlmUsage(32_000, 800, 2_500, cached),
        "Batch" => new LlmUsage(4_000, 500, 50_000, cached),
        _ => new LlmUsage(2_000, 500, 5_000, cached),
    };

    private static double? Width(string widthKey) => widthKey switch
    {
        "Narrow" => 560.0,
        "Compact" => 460.0,
        _ => null,
    };

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "LlmCostCalculator",
            [
                new PlaygroundKnob(
                    "Preset",
                    PlaygroundKnobKind.Choice,
                    "Support",
                    Group: "Workload",
                    Choices:
                    [
                        new("Support", "Support bot"),
                        new("Coding", "Code assistant"),
                        new("Rag", "Document RAG"),
                        new("Batch", "Batch classifier"),
                    ]),
                new PlaygroundKnob("Cached", PlaygroundKnobKind.Switch, true, Group: "Workload"),
                new PlaygroundKnob(
                    "CacheHitRate",
                    PlaygroundKnobKind.Choice,
                    "60",
                    Group: "Workload",
                    Choices:
                    [
                        new("30", "30%"),
                        new("60", "60%"),
                        new("80", "80%"),
                        new("90", "90%"),
                    ]),
                new PlaygroundKnob("ShowCacheSlider", PlaygroundKnobKind.Switch, true, Group: "Controls"),
                new PlaygroundKnob(
                    "State",
                    PlaygroundKnobKind.Choice,
                    "List",
                    Group: "View",
                    Choices:
                    [
                        new("List", "Ranked List"),
                        new("Loading", "Loading Skeleton"),
                        new("Error", "Error + Retry"),
                        new("Empty", "Empty State"),
                    ]),
                new PlaygroundKnob(
                    "Width",
                    PlaygroundKnobKind.Choice,
                    "Wide",
                    Group: "Responsive",
                    Choices:
                    [
                        new("Wide", "Wide (720 px)"),
                        new("Narrow", "Narrow (560 px — stacked sliders)"),
                        new("Compact", "Compact (460 px — 2×2 breakdown)"),
                    ]),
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
            ],
            (values, _) =>
            {
                string presetKey = KnobString(values, "Preset", "Support");
                bool cached = KnobBool(values, "Cached", true);
                double cacheRate = KnobDouble(values, "CacheHitRate", 60.0) / 100.0;
                bool showCacheSlider = KnobBool(values, "ShowCacheSlider", true);
                string stateKey = KnobString(values, "State", "List");
                string widthKey = KnobString(values, "Width", "Wide");
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                var usage = Preset(presetKey, cached);
                double? widthOverride = Width(widthKey);

                var calc = new LlmCostCalculator
                {
                    Key = FormattableString.Invariant($"lcc-pg-{presetKey}-{cached}-{cacheRate:0.00}-{showCacheSlider}-{stateKey}-{widthKey}-{motion}"),
                    Usage = usage,
                    CacheHitRate = cacheRate,
                    ShowCacheHitRateSlider = showCacheSlider,
                    IsLoading = stateKey == "Loading",
                    ErrorText = stateKey == "Error" ? "Pricing catalog timed out after 5 seconds." : null,
                    AllowsRetry = stateKey == "Error",
                    Models = stateKey == "Empty" ? Array.Empty<LlmModelPrice>() : null,
                    ContainerWidthOverride = widthOverride,
                    MotionLevelOverride = motion,
                };

                return new Div
                {
                    Class = "mx-auto w-full max-w-3xl flex justify-center",
                    Children = [calc],
                };
            },
            values =>
            {
                bool cached = KnobBool(values, "Cached", true);
                var usage = Preset(KnobString(values, "Preset", "Support"), cached);
                double rate = KnobDouble(values, "CacheHitRate", 60.0) / 100.0;
                double? width = Width(KnobString(values, "Width", "Wide"));
                string stateKey = KnobString(values, "State", "List");
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new LlmCostCalculator");
                sb.AppendLine("{");
                sb.AppendLine(CultureInfo.InvariantCulture, $"    Usage = new LlmUsage({usage.InputTokens}, {usage.OutputTokens}, {usage.RequestsPerDay}, {(cached ? "true" : "false")}),");
                sb.AppendLine(CultureInfo.InvariantCulture, $"    CacheHitRate = {rate:0.##},");
                if (!KnobBool(values, "ShowCacheSlider", true)) sb.AppendLine("    ShowCacheHitRateSlider = false,");
                if (width.HasValue) sb.AppendLine(CultureInfo.InvariantCulture, $"    ContainerWidthOverride = {width:0},");
                if (stateKey == "Loading") sb.AppendLine("    IsLoading = true,");
                else if (stateKey == "Error")
                {
                    sb.AppendLine("    ErrorText = \"Pricing catalog timed out after 5 seconds.\",");
                    sb.AppendLine("    AllowsRetry = true,");
                }
                else if (stateKey == "Empty") sb.AppendLine("    Models = Array.Empty<LlmModelPrice>(),");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive LLM Cost Estimator",
                    "Compare eight example prices across four workloads, adjust usage and cache hits, or try loading and retry states.",
                    _ => new MonthlyExample(),
                    """
                    LlmCostCalculator.CreateMonthlyComparison();
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Custom model catalog & monogram fallback",
                    "Pass any custom pricing catalog with optional SVG marks (models without a mark automatically display a provider monogram square) and custom cache hit rate. Cache-enabled bars show a subtle green savings ghost segment.",
                    _ => new Div
                    {
                        Class = "mx-auto w-full max-w-3xl flex justify-center py-2",
                        Children =
                        [
                            new LlmCostCalculator
                            {
                                Title = "Enterprise Inference Estimate",
                                Description = "Internal negotiated rates · 30-day month · 75% cache hit rate",
                                Models = s_enterpriseModels.Value,
                                Usage = new LlmUsage(32_000, 1_000, 5_000, true),
                                CacheHitRate = 0.75,
                                SelectedId = "atlas-pro",
                            },
                        ],
                    },
                    $$"""
                    new LlmCostCalculator
                    {
                        Title = "Enterprise Inference Estimate",
                        Models = {{s_enterpriseModels.Code}},
                        Usage = new LlmUsage(32_000, 1_000, 5_000, true),
                        CacheHitRate = 0.75,
                    };
                    """),
                new ComponentDemoSection(
                    "Compact responsive layout (< 520 px)",
                    "Below 520 px the headline total stacks beneath the heading, each model's relative spend bar wraps cleanly to its own line (58 px rows), sliders stack vertically, and the breakdown wraps into a 2×2 grid.",
                    _ => new Div
                    {
                        Class = "mx-auto w-full flex justify-center py-2",
                        Children =
                        [
                            new LlmCostCalculator
                            {
                                ContainerWidthOverride = 460,
                                ShowCacheHitRateSlider = false,
                            },
                        ],
                    },
                    """
                    new LlmCostCalculator
                    {
                        ContainerWidthOverride = 460,
                    };
                    """),
            ],
            [
                new ApiPropSpec("Models", "IReadOnlyList<LlmModelPrice>?", "Curated 6 models", "Models to rank and compare (USD per 1M tokens). Empty list shows the empty state."),
                new ApiPropSpec("Presets", "IReadOnlyList<LlmUsagePreset>?", "4 presets", "Workload preset pills. Empty list hides the presets row; custom inputs light up Custom."),
                new ApiPropSpec("Usage", "LlmUsage?", "(4000, 800, 2500, true)", "Workload tokens in/out per request, requests/day, and prompt caching flag."),
                new ApiPropSpec("SelectedId", "string?", "\"claude-sonnet-4\"", "Selected model id for the headline total and breakdown; unknown id falls back to cheapest."),
                new ApiPropSpec("CacheHitRate", "double", "0.60", "Fraction of input tokens billed at the cache read rate (0..1)."),
                new ApiPropSpec("DaysPerMonth", "double", "30.0", "Billing days per month."),
                new ApiPropSpec("IsLoading", "bool", "false", "Shows pulsing placeholder skeleton rows with exact list geometry and disables controls."),
                new ApiPropSpec("ErrorText", "string?", "null", "Shows the error state with optional Try again retry button."),
                new ApiPropSpec("AllowsRetry", "bool", "false", "Displays the Try again button in error state and invokes OnRetryRequested."),
                new ApiPropSpec("ShowCacheHitRateSlider", "bool", "true", "Displays the interactive prompt cache hit rate % slider."),
                new ApiPropSpec("Labels", "LlmCostCalculatorLabels", "Default", "Localization strings and format delegates."),
                new ApiPropSpec("MotionLevelOverride", "ArcMotionLevel?", "null", "Overrides Arc theme motion level (Full, Reduced, Off)."),
                new ApiPropSpec("ContainerWidthOverride", "double?", "null", "Overrides responsive width for Narrow (< 600 px) and Compact (< 520 px) layouts."),
            ],
            "Interactive LLM workload cost estimator with rolling odometer figures, workload presets, drag/keyboard sliders, spring-ranked model comparison bars, and prompt cache savings breakdown.");
    }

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

    private static double KnobDouble(IReadOnlyDictionary<string, object> values, string key, double fallback)
        => values.TryGetValue(key, out var raw) && raw is string s && double.TryParse(s, out double d) ? d : fallback;
}
