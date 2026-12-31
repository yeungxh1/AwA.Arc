using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="AskYourData"/>,
/// overriding <c>"ask-your-data"</c> and its <c>special-ai-chat-assist</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class AskYourDataDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("ask-your-data", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-chat-assist",
            "AskYourData",
            new SpecialDemoItem(
                "AskYourData",
                "1:1 Arc natural-language-to-SQL analytics card: question input with source badge, collapsible OKLCH syntax-highlighted streaming SQL drawer with Copy → Check morph, rolling rows-scanned odometer over a 12-bar breathing skeleton, switchable Bar / Line / Table views with hover spotlight & auto-flipping tooltip, and streaming AI narrative insight.",
                static () => new AskYourData
                {
                    Simulation = AskYourDataSimulation.CreateWeeklySignups(),
                    AutoRun = true,
                }));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "AskYourData",
            [
                new PlaygroundKnob(
                    "DefaultChart",
                    PlaygroundKnobKind.Choice,
                    "Bar",
                    Group: "Visualization",
                    Choices:
                    [
                        new("Bar", "Bars"),
                        new("Line", "Lines"),
                        new("Table", "Table"),
                    ]),
                new PlaygroundKnob("KeepSqlOpen", PlaygroundKnobKind.Switch, false, Group: "SQL"),
                new PlaygroundKnob("AutoRun", PlaygroundKnobKind.Switch, true, Group: "Playback"),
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
                string chartStr = KnobString(values, "DefaultChart", "Bar");
                bool keepSql = KnobBool(values, "KeepSqlOpen", false);
                bool autoRun = KnobBool(values, "AutoRun", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));
                var chart = ParseChart(chartStr);

                return new AskYourData
                {
                    Key = FormattableString.Invariant($"ayd-pg-{chart}-{keepSql}-{autoRun}-{motion}"),
                    Simulation = AskYourDataSimulation.CreateDefault(),
                    DefaultChart = chart,
                    Chart = chart,
                    KeepSqlOpen = keepSql,
                    AutoRun = autoRun,
                    MotionLevelOverride = motion,
                };
            },
            values =>
            {
                string chartStr = KnobString(values, "DefaultChart", "Bar");
                bool keepSql = KnobBool(values, "KeepSqlOpen", false);
                bool autoRun = KnobBool(values, "AutoRun", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.AppendLine("<AskYourData");
                sb.AppendLine("    Simulation=\"AskYourDataSimulation.CreateDefault()\"");
                if (chartStr != "Bar") sb.AppendLine($"    DefaultChart=\"AskYourDataChartKind.{chartStr}\"");
                if (keepSql) sb.AppendLine("    KeepSqlOpen=\"true\"");
                if (!autoRun) sb.AppendLine("    AutoRun=\"false\"");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride=\"ArcMotionLevel.{motion}\"");
                sb.Append("/>");
                return sb.ToString();
            },
            values =>
            {
                string chartStr = KnobString(values, "DefaultChart", "Bar");
                bool keepSql = KnobBool(values, "KeepSqlOpen", false);
                bool autoRun = KnobBool(values, "AutoRun", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new AskYourData");
                sb.AppendLine("{");
                sb.AppendLine("    Simulation = AskYourDataSimulation.CreateDefault(),");
                if (chartStr != "Bar") sb.AppendLine($"    DefaultChart = AskYourDataChartKind.{chartStr},");
                if (keepSql) sb.AppendLine("    KeepSqlOpen = true,");
                if (!autoRun) sb.AppendLine("    AutoRun = false,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Ask-Your-Data analytics card",
                    "Watch a read-only query run on sample data. Inspect the SQL, explore the chart or compare weekly totals in the table.",
                    _ => new AskYourData
                    {
                        Simulation = AskYourDataSimulation.CreateWeeklySignups(),
                        AutoRun = true,
                    },
                    """
                    new AskYourData
                    {
                        Simulation = AskYourDataSimulation.CreateWeeklySignups(),
                        AutoRun = true,
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Empty state & starter prompt suggestions",
                    "Starting in Idle with AutoRun = false displays the source-aware prompt, quiet hint, and clickable starter prompt pills that launch the full Writing → Running → Done pipeline.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full max-w-[680px]",
                                Children =
                                [
                                    new AskYourData
                                    {
                                        Simulation = AskYourDataSimulation.CreateDefault(),
                                        AutoRun = false,
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new AskYourData
                    {
                        Simulation = AskYourDataSimulation.CreateDefault(),
                        AutoRun = false,
                    };
                    """),
                new ComponentDemoSection(
                    "Compact width & SQL drawer kept open",
                    "Below 520 px the source keeps only its cylinder glyph and the chart switcher moves cleanly into the result body. KeepSqlOpen = true leaves the syntax-highlighted SQL drawer expanded.",
                    _ => new Div
                    {
                        Class = "flex w-full flex-col items-center gap-4 py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full max-w-[460px]",
                                Children =
                                [
                                    new UIText("Compact (460 px) · SQL open") { Class = "mb-1.5 text-xs font-medium text-muted" },
                                    new AskYourData
                                    {
                                        KeepSqlOpen = true,
                                        DefaultChart = AskYourDataChartKind.Line,
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "max-w-[460px]",
                        Children = [new AskYourData { KeepSqlOpen = true, DefaultChart = AskYourDataChartKind.Line }],
                    };
                    """),
            ],
            [
                new("Question", "string?", "Simulation question", "Natural-language question shown in the input field."),
                new("Source", "AskYourDataSource?", "analytics · PostgreSQL", "Database metadata (Name, Dialect, optional SVG Mark)."),
                new("Simulation", "AskYourDataSimulation?", "Default analytics", "Built-in or custom simulation with keyword-matched answers, SQL, rows scanned, and chartable results."),
                new("GenerateSql / StreamSql", "Func<AskYourDataSqlRequest, ...>?", "null", "Wire your LLM to generate a complete SQL string or stream incremental SQL chunks."),
                new("RunQuery", "Func<AskYourDataQueryRequest, Task<AskYourDataResult>>?", "null", "Execute read-only SQL, report row-scan progress, and return a chartable AskYourDataResult."),
                new("Chart / DefaultChart", "AskYourDataChartKind", "Bar", "Active or default visualization: Bar (stacked or grouped), Line, or Table."),
                new("KeepSqlOpen", "bool", "false", "Keeps the Generated SQL panel open after query execution starts instead of auto-folding."),
                new("AutoRun", "bool?", "Auto for Simulation", "Automatically runs the initial question on mount."),
                new("Labels", "AskYourDataLabels", "Default", "All localizable strings and count/duration formatters."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ],
            Guidance: "Use AskYourData to turn natural-language questions into inspectable SQL, live query progress, interactive Bar/Line/Table charts, and a streamed narrative takeaway.");
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var val) && val is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var val) && val is bool b ? b : fallback;

    private static AskYourDataChartKind ParseChart(string raw) => raw switch
    {
        "Line" => AskYourDataChartKind.Line,
        "Table" => AskYourDataChartKind.Table,
        _ => AskYourDataChartKind.Bar,
    };

    private static ArcMotionLevel ParseMotion(string raw) => raw switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
