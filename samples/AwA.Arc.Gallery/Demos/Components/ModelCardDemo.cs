using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="ModelCard"/>,
/// overriding <c>"model-card"</c> and its <c>special-ai-platform</c> group item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class ModelCardDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("model-card", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-platform",
            "ModelCard",
            new SpecialDemoItem(
                "ModelCard",
                "1:1 Arc LLM specification & side-by-side comparison card: crossfading mark/name/summary, 7 modality chips (solid vs dashed), context gauge & pages, Input/Output/Cached pricing, 9-stop geometric cost slider, spring benchmark bars with hover emphasis & rank readout, Compare verdict table, and 0 per-frame DOM rebuilds.",
                static () => new ModelCardLiveShowcase()));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "ModelCard",
            [
                new PlaygroundKnob(
                    "Model",
                    PlaygroundKnobKind.Choice,
                    "ClaudeSonnet4",
                    Group: "Data",
                    Choices:
                    [
                        new("ClaudeSonnet4", "Claude Sonnet 4"),
                        new("Gpt41", "GPT-4.1"),
                        new("Gemini25Pro", "Gemini 2.5 Pro"),
                        new("DeepSeekR1", "DeepSeek R1"),
                        new("Empty", "Empty (No model)"),
                    ]),
                new PlaygroundKnob(
                    "View",
                    PlaygroundKnobKind.Choice,
                    "Details",
                    Group: "State",
                    Choices:
                    [
                        new("Details", "Details"),
                        new("Compare", "Compare"),
                    ]),
                new PlaygroundKnob(
                    "Currency",
                    PlaygroundKnobKind.Choice,
                    "USD",
                    Group: "Pricing",
                    Choices:
                    [
                        new("USD", "USD ($)"),
                        new("EUR", "EUR (€)"),
                        new("GBP", "GBP (£)"),
                        new("JPY", "JPY (¥)"),
                    ]),
                new PlaygroundKnob("IsSample", PlaygroundKnobKind.Switch, true, Group: "Data"),
                new PlaygroundKnob("CanSelect", PlaygroundKnobKind.Switch, true, Group: "Actions"),
                new PlaygroundKnob("IsSelected", PlaygroundKnobKind.Switch, false, Group: "Actions"),
                new PlaygroundKnob("IsLoading", PlaygroundKnobKind.Switch, false, Group: "State"),
                new PlaygroundKnob("ShowError", PlaygroundKnobKind.Switch, false, Group: "State"),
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
                string modelKey = KnobString(values, "Model", "ClaudeSonnet4");
                string viewKey = KnobString(values, "View", "Details");
                string currency = KnobString(values, "Currency", "USD");
                bool isSample = KnobBool(values, "IsSample", true);
                bool canSelect = KnobBool(values, "CanSelect", true);
                bool isSelected = KnobBool(values, "IsSelected", false);
                bool isLoading = KnobBool(values, "IsLoading", false);
                bool showError = KnobBool(values, "ShowError", false);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                var model = ResolvePreset(modelKey);
                var card = new ModelCard
                {
                    Key = FormattableString.Invariant($"mc-pg-{modelKey}-{viewKey}-{currency}-{isSample}-{canSelect}-{isSelected}-{isLoading}-{showError}-{motion}"),
                    Model = model,
                    AllowEmpty = model is null,
                    Rivals = model is null ? Array.Empty<ModelCardModel>() : ModelCardPresets.AllSampleModels,
                    Benchmarks = ModelCardPresets.DefaultBenchmarks,
                    View = viewKey == "Compare" ? ModelCardView.Compare : ModelCardView.Details,
                    Currency = currency,
                    IsSample = isSample,
                    CanSelect = canSelect,
                    IsSelected = isSelected,
                    IsLoading = isLoading,
                    ErrorText = showError ? "Unable to load live pricing and benchmark telemetry from the registry." : null,
                    CanRetry = showError,
                    MotionLevelOverride = motion,
                };

                return new Div
                {
                    Class = "flex w-full justify-center py-2",
                    Children = [card],
                };
            },
            values =>
            {
                string modelKey = KnobString(values, "Model", "ClaudeSonnet4");
                string viewKey = KnobString(values, "View", "Details");
                string currency = KnobString(values, "Currency", "USD");
                bool isSample = KnobBool(values, "IsSample", true);
                bool canSelect = KnobBool(values, "CanSelect", true);
                bool isSelected = KnobBool(values, "IsSelected", false);
                bool isLoading = KnobBool(values, "IsLoading", false);
                bool showError = KnobBool(values, "ShowError", false);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new ModelCard");
                sb.AppendLine("{");
                if (modelKey == "Empty")
                {
                    sb.AppendLine("    AllowEmpty = true,");
                }
                else
                {
                    sb.AppendLine($"    Model = ModelCardPresets.{modelKey},");
                    sb.AppendLine("    Rivals = ModelCardPresets.AllSampleModels,");
                    sb.AppendLine("    Benchmarks = ModelCardPresets.DefaultBenchmarks,");
                }
                if (viewKey == "Compare") sb.AppendLine("    View = ModelCardView.Compare,");
                if (currency != "USD") sb.AppendLine($"    Currency = \"{currency}\",");
                if (isSample) sb.AppendLine("    IsSample = true,");
                if (!canSelect) sb.AppendLine("    CanSelect = false,");
                if (isSelected) sb.AppendLine("    IsSelected = true,");
                if (isLoading) sb.AppendLine("    IsLoading = true,");
                if (showError)
                {
                    sb.AppendLine("    ErrorText = \"Unable to load live pricing and benchmark telemetry.\",");
                    sb.AppendLine("    CanRetry = true,");
                }
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive model switcher & live cost estimator",
                    "Select a model, adjust monthly volume or click a benchmark marker to compare two models. All prices and scores use sample data.",
                    _ => new ModelCardLiveShowcase(),
                    """
                    ModelCardPresets.CreateOverview();
                    """,
                    IsHero: true,
                    Playground: playground),

                new ComponentDemoSection(
                    "Side-by-side Compare mode",
                    "Compare crossfades (100 ms out / 160 ms in) to a side-by-side table against any rival in the pool, highlighting winning values with a green checkmark, formatted margin (+25%, 2.5x, −20%, +2.3, +3 mo), 36×4 px mini benchmark bars, and a win tally.",
                    _ => new Div
                    {
                        Class = "mx-auto flex w-full max-w-2xl justify-center py-2",
                        Children =
                        [
                            new ModelCard
                            {
                                Model = ModelCardPresets.ClaudeSonnet4,
                                Rivals = ModelCardPresets.AllSampleModels,
                                Benchmarks = ModelCardPresets.DefaultBenchmarks,
                                View = ModelCardView.Compare,
                                CompareWith = ModelCardPresets.Gemini25Pro.Id,
                                IsSample = true,
                            },
                        ],
                    },
                    """
                    new ModelCard
                    {
                        Model = ModelCardPresets.ClaudeSonnet4,
                        Rivals = ModelCardPresets.AllSampleModels,
                        Benchmarks = ModelCardPresets.DefaultBenchmarks,
                        View = ModelCardView.Compare,
                        CompareWith = ModelCardPresets.Gemini25Pro.Id,
                        IsSample = true,
                    };
                    """),

                new ComponentDemoSection(
                    "Loading skeleton, Error & Empty states",
                    "All four stacked panels keep a stable frame: Loading pulses between 0.5 and 1.0 over 1.6 s in Full motion; Error presents a Danger alert glyph and Retry action; Empty preserves the card chrome with \"No model selected\" and \"Not listed\" placeholders.",
                    _ => new Div
                    {
                        Class = "mx-auto flex w-full max-w-2xl flex-col gap-4 py-2",
                        Children =
                        [
                            new ModelCard
                            {
                                Model = ModelCardPresets.ClaudeSonnet4,
                                ErrorText = "Model registry timed out after 5 seconds.",
                                CanRetry = true,
                            },
                            new ModelCard
                            {
                                AllowEmpty = true,
                            },
                        ],
                    },
                    """
                    new ModelCard
                    {
                        Model = ModelCardPresets.ClaudeSonnet4,
                        ErrorText = "Model registry timed out after 5 seconds.",
                        CanRetry = true,
                    };
                    """),
            ],
            [
                new ApiPropSpec("Model", "ModelCardModel?", "ClaudeSonnet4 (sample)", "Primary model specification rendered by the card; null with AllowEmpty=true shows the empty state."),
                new ApiPropSpec("Rivals", "IReadOnlyList<ModelCardModel>?", "DefaultRivals", "Pool of rival models for benchmark rows and Compare mode; the primary model is automatically filtered out."),
                new ApiPropSpec("Benchmarks", "IReadOnlyList<ModelCardBenchmark>?", "DefaultBenchmarks", "Ordered benchmarks offered in the switcher and Compare table."),
                new ApiPropSpec("View", "ModelCardView", "Details", "Active panel view: Details or Compare."),
                new ApiPropSpec("CompareWith", "string?", "first rival", "Rival model ID selected in Compare view."),
                new ApiPropSpec("Benchmark", "string?", "first scored", "Benchmark ID currently displayed in the Details bar chart."),
                new ApiPropSpec("MonthlyTokens", "long", "100_000_000", "Monthly token volume for the cost estimator, snapped to 9 geometric stops (1M..1B)."),
                new ApiPropSpec("InputShare", "double", "0.75", "Share of monthly tokens billed at input price (remainder at output price)."),
                new ApiPropSpec("Currency", "string", "\"USD\"", "ISO 4217 currency code used to format prices and cost estimates."),
                new ApiPropSpec("IsSample / Note", "bool / string?", "false / null", "Labels figures as samples or displays a custom footnote under the Compare table."),
                new ApiPropSpec("IsLoading / ErrorText / CanRetry", "bool / string? / bool", "false / null / false", "Loading skeleton pulse and Error state with optional Retry button."),
                new ApiPropSpec("CanSelect / IsSelected / SelectLabel", "bool / bool / string?", "true / false / null", "Footer primary selection action state and custom label."),
                new ApiPropSpec("Labels", "ModelCardLabels", "Default", "All visible copy and formatting functions for localization."),
                new ApiPropSpec("MotionLevelOverride", "ArcMotionLevel?", "null", "Per-instance Full / Reduced / Off motion compliance override."),
            ],
            "1:1 fidelity Arc ModelCard built on retained DrawingSurfaces with 0 per-frame DOM rebuilds.");
    }

    private sealed partial class ModelCardLiveShowcase : Component
    {
        private readonly State<int> _selected = new(0);
        private readonly State<bool> _touch = new(false);
        private ModelCard? _card;

        protected override Node Build()
        {
            int selected = _selected.Value;
            var card = ModelCardPresets.CreateOverview(selected);
            card.OnReady = mounted => _card = mounted;
            // A model switch keeps the active volume and comparison mode.
            if (_card is { } current)
            {
                card.MonthlyTokens = current.MonthlyTokens;
                card.View = current.View;
                card.CompareWith = current.CompareWith;
            }
            return new Div
            {
                Class = "relative flex w-full min-w-0 flex-col items-center gap-4",
                Children =
                [
                    AiPreview.WidthProbe(width => _touch.Value = width < 555f),
                    AiPreview.Tabs(["Opus", "Sonnet", "GPT", "Gemini"], selected, i => _selected.Value = i, "Model", _touch.Value),
                    card,
                ],
            };
        }
    }

    private static ModelCardModel? ResolvePreset(string key) => key switch
    {
        "Gpt41" => ModelCardPresets.Gpt41,
        "Gemini25Pro" => ModelCardPresets.Gemini25Pro,
        "DeepSeekR1" => ModelCardPresets.DeepSeekR1,
        "Empty" => null,
        _ => ModelCardPresets.ClaudeSonnet4,
    };

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
