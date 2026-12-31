using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="EnrichColumn"/>,
/// overriding <c>"enrich-column"</c> and its <c>special-ai-creative-code</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class EnrichColumnDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("enrich-column", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-creative-code",
            "EnrichColumn",
            new SpecialDemoItem(
                "EnrichColumn",
                "1:1 Arc AI spreadsheet column enrichment table: staggered concurrent workers (140 ms), 16 px multi-glyph status icons (dashed idle, clock queued, 800 ms spinner, 240 ms stroke-drawn check, circle-alert failed), shimmering activity labels, source citations, fold-down column editor, 2 px progress hairline, and rolling tabular counter with 0 per-frame DOM rebuilds.",
                static () => new AccountSources()));
    }

    private sealed partial class AccountSources : Component
    {
        protected override Node Build() => new EnrichColumn
        {
            Simulation = EnrichColumnSimulation.CreateAccounts(),
            AutoRun = false,
            OnSourceRequested = (_, source) => AiPreview.OpenSource(Platform, source.Href),
        };
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "EnrichColumn",
            [
                new PlaygroundKnob(
                    "Preset",
                    PlaygroundKnobKind.Choice,
                    "Prospects",
                    Group: "Data",
                    Choices:
                    [
                        new("Prospects", "Prospects · 5 rows"),
                        new("Enterprise", "Series B · 7 rows"),
                    ]),
                new PlaygroundKnob(
                    "Concurrency",
                    PlaygroundKnobKind.Choice,
                    "2",
                    Group: "Runner",
                    Choices:
                    [
                        new("1", "1 worker"),
                        new("2", "2 workers"),
                        new("3", "3 workers"),
                    ]),
                new PlaygroundKnob("AutoRun", PlaygroundKnobKind.Switch, true, Group: "Runner"),
                new PlaygroundKnob("IsEditable", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob(
                    "Density",
                    PlaygroundKnobKind.Choice,
                    "Auto",
                    Group: "Layout",
                    Choices:
                    [
                        new("Auto", "Auto"),
                        new("Regular", "Regular (≥560 px)"),
                        new("Compact", "Compact (<560 px)"),
                        new("Narrow", "Narrow (<440 px)"),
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
                string preset = KnobString(values, "Preset", "Prospects");
                int concurrency = int.TryParse(KnobString(values, "Concurrency", "2"), out int c) ? c : 2;
                bool autoRun = KnobBool(values, "AutoRun", true);
                bool editable = KnobBool(values, "IsEditable", true);
                var density = ParseDensity(KnobString(values, "Density", "Auto"));
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                var sim = string.Equals(preset, "Enterprise", StringComparison.OrdinalIgnoreCase)
                    ? EnrichColumnSimulation.CreateEnterpriseLeads()
                    : EnrichColumnSimulation.CreateDefault();

                return new EnrichColumn
                {
                    Key = FormattableString.Invariant($"ec-pg-{preset}-{concurrency}-{autoRun}-{editable}-{density}-{motion}"),
                    Simulation = sim,
                    Concurrency = concurrency,
                    AutoRun = autoRun,
                    IsEditable = editable,
                    DensityOverride = density,
                    MotionLevelOverride = motion,
                };
            },
            values =>
            {
                string preset = KnobString(values, "Preset", "Prospects");
                string concurrency = KnobString(values, "Concurrency", "2");
                bool autoRun = KnobBool(values, "AutoRun", true);
                bool editable = KnobBool(values, "IsEditable", true);
                string density = KnobString(values, "Density", "Auto");
                string motion = KnobString(values, "Motion", "Full");
                string simCall = preset == "Enterprise"
                    ? "EnrichColumnSimulation.CreateEnterpriseLeads()"
                    : "EnrichColumnSimulation.CreateDefault()";

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.AppendLine("<EnrichColumn");
                sb.AppendLine($"    Simulation=\"{simCall}\"");
                if (concurrency != "2") sb.AppendLine($"    Concurrency=\"{concurrency}\"");
                if (!autoRun) sb.AppendLine("    AutoRun=\"false\"");
                if (!editable) sb.AppendLine("    IsEditable=\"false\"");
                if (density != "Auto") sb.AppendLine($"    DensityOverride=\"EnrichColumnDensity.{density}\"");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride=\"ArcMotionLevel.{motion}\"");
                sb.Append("/>");
                return sb.ToString();
            },
            values =>
            {
                string preset = KnobString(values, "Preset", "Prospects");
                string concurrency = KnobString(values, "Concurrency", "2");
                bool autoRun = KnobBool(values, "AutoRun", true);
                bool editable = KnobBool(values, "IsEditable", true);
                string density = KnobString(values, "Density", "Auto");
                string motion = KnobString(values, "Motion", "Full");
                string simCall = preset == "Enterprise"
                    ? "EnrichColumnSimulation.CreateEnterpriseLeads()"
                    : "EnrichColumnSimulation.CreateDefault()";

                var sb = new StringBuilder();
                sb.AppendLine("new EnrichColumn");
                sb.AppendLine("{");
                sb.AppendLine($"    Simulation = {simCall},");
                if (concurrency != "2") sb.AppendLine($"    Concurrency = {concurrency},");
                if (!autoRun) sb.AppendLine("    AutoRun = false,");
                if (!editable) sb.AppendLine("    IsEditable = false,");
                if (density != "Auto") sb.AppendLine($"    DensityOverride = EnrichColumnDensity.{density},");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "AI spreadsheet column enrichment",
                    "Run the column to research five accounts. Retry a missing source or edit the prompt and run all rows again.",
                    _ => new AccountSources(),
                    """
                    new EnrichColumn
                    {
                        Simulation = EnrichColumnSimulation.CreateAccounts(),
                        AutoRun = false,
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Series B compliance table (7 rows · 3 concurrent workers)",
                    "Multi-step simulated web research across 7 enterprise accounts, demonstrating staggered 3-worker execution, mid-run Stop & state restoration, and single-row Retry on timeout.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new EnrichColumn
                            {
                                Simulation = EnrichColumnSimulation.CreateEnterpriseLeads(),
                                Concurrency = 3,
                                AutoRun = false,
                            },
                        ],
                    },
                    """
                    new EnrichColumn
                    {
                        Simulation = EnrichColumnSimulation.CreateEnterpriseLeads(),
                        Concurrency = 3,
                        AutoRun = false,
                    };
                    """),
                new ComponentDemoSection(
                    "Narrow density & Reduced motion",
                    "Below 440 px gutters tighten to 16 px, domains & source labels fold away, values wrap to 2 lines in 60 px rows, and failure reasons tuck behind Failed. Under Reduced motion, spinners turn at half speed and check draw-in settles immediately.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full max-w-[380px]",
                                Children =
                                [
                                    new EnrichColumn
                                    {
                                        Simulation = EnrichColumnSimulation.CreateDefault(),
                                        AutoRun = false,
                                        DensityOverride = EnrichColumnDensity.Narrow,
                                        MotionLevelOverride = ArcMotionLevel.Reduced,
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new EnrichColumn
                    {
                        Simulation = EnrichColumnSimulation.CreateDefault(),
                        AutoRun = false,
                        DensityOverride = EnrichColumnDensity.Narrow,
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                    };
                    """),
            ],
            [
                new ApiPropSpec("Title", "string", "\"Prospects\"", "Table name in the top bar (falls back to Simulation.Title when not explicitly set)."),
                new ApiPropSpec("Column", "EnrichColumnDefinition?", "null", "AI column name and prompt (takes precedence over ColumnName/Prompt)."),
                new ApiPropSpec("Rows", "IReadOnlyList<EnrichColumnRow>?", "null", "Rows to enrich; null plays Simulation.Rows."),
                new ApiPropSpec("Enrich", "Func<EnrichColumnRow, string, int, EnrichColumnResult>?", "null", "Synchronous enrichment delegate (row, prompt, attempt)."),
                new ApiPropSpec("EnrichAsync", "Func<EnrichColumnRow, EnrichColumnContext, Task<EnrichColumnResult>>?", "null", "Async enrichment delegate with SetActivity and CancellationToken."),
                new ApiPropSpec("InitialCells", "IReadOnlyDictionary<string, EnrichColumnCell>?", "null", "Pre-populated cells keyed by row ID."),
                new ApiPropSpec("Concurrency", "int", "2", "Maximum cells running concurrently (staggered 140 ms apart)."),
                new ApiPropSpec("Simulation", "EnrichColumnSimulation?", "CreateDefault()", "Built-in simulation played when Rows is null; set explicitly to null for an empty frame."),
                new ApiPropSpec("Model", "EnrichColumnModel?", "null", "Model name, detail, and mark shown in the footer."),
                new ApiPropSpec("IsEditable", "bool", "true", "Shows the inline column editor pencil button."),
                new ApiPropSpec("AutoRun", "bool", "true", "Automatically runs on mount when no cells are pre-populated."),
                new ApiPropSpec("Labels", "EnrichColumnLabels", "EnrichColumnLabels.Default", "Localization and screen-reader wording."),
                new ApiPropSpec("MotionLevelOverride", "ArcMotionLevel?", "null", "Overrides theme motion level (Full, Reduced, Off)."),
                new ApiPropSpec("DensityOverride", "EnrichColumnDensity?", "null", "Overrides responsive density (Regular, Compact, Narrow)."),
                new ApiPropSpec("OnCellChanged", "Action<EnrichColumnRow, EnrichColumnCellStatus, string?>?", "null", "Fired whenever a cell transitions state."),
                new ApiPropSpec("OnRunCompleted", "Action<int, int>?", "null", "Fired when a full run finishes with (doneCount, failedCount)."),
                new ApiPropSpec("OnSourceRequested", "Action<EnrichColumnRow, EnrichColumnSource>?", "null", "Fired when a user clicks a source citation link."),
            ]);
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var v) && v is string s ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var v) && v is bool b ? b : fallback;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };

    private static EnrichColumnDensity? ParseDensity(string value) => value switch
    {
        "Auto" => null,
        "Compact" => EnrichColumnDensity.Compact,
        "Narrow" => EnrichColumnDensity.Narrow,
        _ => EnrichColumnDensity.Regular,
    };
}
