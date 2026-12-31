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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="ContextWindow"/>, overriding
/// <c>"context-window"</c> and its <c>special-ai-platform</c> group item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class ContextWindowDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("context-window", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-platform",
            "ContextWindow",
            new SpecialDemoItem(
                "ContextWindow",
                "1:1 Arc 200-cell OKLab context-window budget visualizer: proportional meter bar, Append/Insert/Relayout OKLab waves, 720 ms fold sweep, 400 ms rolling tabular counters, hover/click category isolation & floating cell tooltip, auto-compaction, and 0 per-frame DOM rebuilds.",
                static () => ContextWindowPresets.CreateBilling()));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "ContextWindow",
            [
                new PlaygroundKnob(
                    "Model",
                    PlaygroundKnobKind.Choice,
                    "atlas-1",
                    Group: "Budget",
                    Choices:
                    [
                        new("atlas-1", "Atlas 1 (1M)"),
                        new("cirrus-m", "Cirrus M (512K)"),
                        new("kestrel-s", "Kestrel S (400K)"),
                    ]),
                new PlaygroundKnob(
                    "Threshold",
                    PlaygroundKnobKind.Choice,
                    "80",
                    Group: "Budget",
                    Choices:
                    [
                        new("80", "80% (Row 8)"),
                        new("65", "65% (Row 7)"),
                        new("50", "50% (Row 5)"),
                    ]),
                new PlaygroundKnob(
                    "Width",
                    PlaygroundKnobKind.Choice,
                    "Wide",
                    Group: "Responsive",
                    Choices:
                    [
                        new("Wide", "Wide (744 px — side-by-side)"),
                        new("Stacked", "Stacked (600 px — legend below)"),
                        new("Compact", "Compact (440 px — stacked header)"),
                    ]),
                new PlaygroundKnob("ShowBudgetBar", PlaygroundKnobKind.Switch, true, Group: "Visual"),
                new PlaygroundKnob("ShowTrimClear", PlaygroundKnobKind.Switch, false, Group: "Actions"),
                new PlaygroundKnob("AutoCompact", PlaygroundKnobKind.Switch, true, Group: "Actions"),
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
                string modelId = KnobString(values, "Model", "atlas-1");
                double threshold = KnobString(values, "Threshold", "80") switch
                {
                    "65" => 0.65,
                    "50" => 0.50,
                    _ => 0.80,
                };
                string widthKey = KnobString(values, "Width", "Wide");
                bool showBar = KnobBool(values, "ShowBudgetBar", true);
                bool showTrimClear = KnobBool(values, "ShowTrimClear", false);
                bool autoCompact = KnobBool(values, "AutoCompact", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                var models = ContextWindowPresets.CreateModels();
                ContextWindowModel selected = models[0];
                for (int i = 0; i < models.Count; i++)
                {
                    if (string.Equals(models[i].Id, modelId, StringComparison.Ordinal))
                    {
                        selected = models[i];
                        break;
                    }
                }

                var cw = new ContextWindow
                {
                    Key = FormattableString.Invariant($"cw-pg-{modelId}-{threshold:0.##}-{widthKey}-{showBar}-{showTrimClear}-{autoCompact}-{motion}"),
                    Models = models,
                    SelectedModel = selected,
                    Threshold = threshold,
                    ShowBudgetBar = showBar,
                    ShowTrimAction = showTrimClear,
                    ShowClearAction = showTrimClear,
                    AutoCompact = autoCompact,
                    MotionLevelOverride = motion,
                };

                return new Div
                {
                    Class = widthKey switch
                    {
                        "Stacked" => "mx-auto flex w-full min-w-0 max-w-[600px] justify-center",
                        "Compact" => "mx-auto flex w-full min-w-0 max-w-[440px] justify-center",
                        _ => "mx-auto flex w-full min-w-0 justify-center",
                    },
                    Children = [cw],
                };
            },
            values =>
            {
                string modelId = KnobString(values, "Model", "atlas-1");
                int model = ContextWindowPresets.CreateModels().ToList().FindIndex(m => m.Id == modelId);
                string width = KnobString(values, "Width", "Wide");
                string threshold = KnobString(values, "Threshold", "80");
                bool showBar = KnobBool(values, "ShowBudgetBar", true);
                bool showTrimClear = KnobBool(values, "ShowTrimClear", false);
                bool autoCompact = KnobBool(values, "AutoCompact", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new ContextWindow");
                sb.AppendLine("{");
                sb.AppendLine("    Models = ContextWindowPresets.CreateModels(),");
                sb.AppendLine($"    SelectedModel = ContextWindowPresets.CreateModels()[{Math.Max(0, model)}],");
                if (width != "Wide") sb.AppendLine($"    Class = \"max-w-[{(width == "Stacked" ? 600 : 440)}px]\",");
                if (threshold != "80") sb.AppendLine($"    Threshold = 0.{threshold},");
                if (!showBar) sb.AppendLine("    ShowBudgetBar = false,");
                if (showTrimClear)
                {
                    sb.AppendLine("    ShowTrimAction = true,");
                    sb.AppendLine("    ShowClearAction = true,");
                }
                if (!autoCompact) sb.AppendLine("    AutoCompact = false,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive 200-cell context window",
                    "Ported 1:1 from TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: hover any grid cell for a floating OKLCH tooltip, click any cell or legend row to isolate a category, switch models to trigger a 1.4 ms/cell relayout wave, or send turns until crossing the 80% threshold to watch automatic compaction fold older messages.",
                    _ => ContextWindowPresets.CreateBilling(),
                    """
                    ContextWindowPresets.CreateBilling();
                    """,
                    IsHero: true,
                    Playground: playground),

                new ComponentDemoSection(
                    "Trim, Compact & Clear context controls",
                    "Enable ShowTrimAction and ShowClearAction to expose direct Trim oldest and Clear actions alongside Send message, Attach file, and Compact now — every action reflows the 200-cell grid in OKLab space and smoothly rolls all 8 tabular counters.",
                    _ => new Div
                    {
                        Class = "mx-auto flex w-full justify-center py-2",
                        Children =
                        [
                            new ContextWindow
                            {
                                ShowTrimAction = true,
                                ShowClearAction = true,
                                AutoCompact = false,
                            },
                        ],
                    },
                    """
                    new ContextWindow
                    {
                        ShowTrimAction = true,
                        ShowClearAction = true,
                        AutoCompact = false,
                    };
                    """),

                new ComponentDemoSection(
                    "Near-threshold & Overflow protection",
                    "On a compact 400K Kestrel S window with large attached files and AutoCompact disabled, usage pushes past 100% (112% used, 0 free) while the outlined output reserve stays protected at the end of the 200-cell grid and warning/critical tinting activates.",
                    _ =>
                    {
                        var models = ContextWindowPresets.CreateModels();
                        var items = new List<ContextWindowItem>
                        {
                            new("sys", "System prompt", ContextWindowCategory.System, 4_100),
                            new("tools", "MCP tool schemas", ContextWindowCategory.Tools, 32_000),
                            new("files", "repo-index + trace dumps", ContextWindowCategory.Files, 373_000),
                            new("sum", "Earlier summary", ContextWindowCategory.Summary, 16_000),
                            new("m1", "Turn 1 · Diagnostics", ContextWindowCategory.Messages, 11_600),
                            new("m2", "Turn 2 · Follow-up", ContextWindowCategory.Messages, 12_800),
                        };
                        return new Div
                        {
                            Class = "mx-auto flex w-full justify-center py-2",
                            Children =
                            [
                                new ContextWindow
                                {
                                    Models = models,
                                    SelectedModel = models[2],
                                    Items = items,
                                    AutoCompact = false,
                                    ShowTrimAction = true,
                                    ShowClearAction = true,
                                },
                            ],
                        };
                    },
                    """
                    Node BuildExample()
                    {
                        var models = ContextWindowPresets.CreateModels();
                        return new ContextWindow
                        {
                            Models = models,
                            SelectedModel = models[2], // Kestrel S (400K)
                            AutoCompact = false,
                            ShowTrimAction = true,
                            ShowClearAction = true,
                        };
                    }
                    """),

                new ComponentDemoSection(
                    "Responsive breakpoints (640 px stacked & 420 px compact header)",
                    "Breakpoints follow card content width (card width minus 48 px padding): at ≤ 640 px the legend stacks below the grid and cells tighten from 3 px to 2 px gap/radius; at ≤ 420 px the model pill moves below the readout.",
                    _ => new Div
                    {
                        Class = "flex w-full min-w-0 flex-wrap items-start justify-center gap-6 py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex w-full min-w-0 max-w-[600px] flex-col gap-2",
                                Children =
                                [
                                    new UIText("Stacked legend (600 px card · 552 px content)") { Class = "text-xs font-medium text-muted" },
                                    new ContextWindow(),
                                ],
                            },
                            new Div
                            {
                                Class = "flex w-full min-w-0 max-w-[440px] flex-col gap-2",
                                Children =
                                [
                                    new UIText("Compact header (440 px card · 392 px content)") { Class = "text-xs font-medium text-muted" },
                                    new ContextWindow(),
                                ],
                            },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex w-full min-w-0 flex-col gap-4",
                        Children =
                        [
                            new ContextWindow { Class = "max-w-[600px]" },
                            new ContextWindow { Class = "max-w-[440px]" },
                        ],
                    };
                    """),

                new ComponentDemoSection(
                    "Custom labels & Reduced motion",
                    "Every displayed sentence, legend row, caption, and screen-reader announcement can be localized via ContextWindowLabels. Under Reduced or Off motion, all cell recolors, number rolls, hover dims, and compaction phases settle immediately without idle timers.",
                    _ => new Div
                    {
                        Class = "mx-auto flex w-full justify-center py-2",
                        Children =
                        [
                            new ContextWindow
                            {
                                Threshold = 0.60,
                                MotionLevelOverride = ArcMotionLevel.Reduced,
                                Labels = new ContextWindowLabels
                                {
                                    Send = "Envoyer",
                                    Attach = "Joindre fichier",
                                    Compact = "Compacter",
                                    Messages = "Messages",
                                    OfTokens = w => $"sur {w} jetons",
                                    Idle = p => $"Compactage auto à {p} %",
                                },
                            },
                        ],
                    },
                    """
                    new ContextWindow
                    {
                        Threshold = 0.60,
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                        Labels = new ContextWindowLabels
                        {
                            Send = "Envoyer",
                            Compact = "Compacter",
                            Idle = p => $"Compactage auto à {p} %",
                        },
                    };
                    """),
            ],
            [
                new ApiPropSpec("Models", "IReadOnlyList<ContextWindowModel>?", "Atlas 1 / Cirrus M / Kestrel S", "Selectable model budgets with window size, output reserve, and optional SVG mark."),
                new ApiPropSpec("SelectedModel", "ContextWindowModel?", "First model", "Active model shown in the pill and driving the 200-cell budget arithmetic."),
                new ApiPropSpec("Items / InitialItems", "IReadOnlyList<ContextWindowItem>?", "436K sample session", "Token-consuming items grouped by System, Tools, Files, Summary, and Messages."),
                new ApiPropSpec("Turns / Files", "IReadOnlyList<ContextWindowTurn>?", "5 turns / 3 files", "Queued items added by Send message and Attach file; empty hides the button."),
                new ApiPropSpec("Threshold", "double", "0.80", "Share of window (0.01..1.0) where the dashed line sits and auto-compaction fires."),
                new ApiPropSpec("KeepRecentMessages", "int", "2", "Number of newest conversation messages preserved during compaction."),
                new ApiPropSpec("AutoCompact", "bool", "true", "Automatically folds older messages 540 ms after crossing threshold or 600 ms after switching to a smaller model."),
                new ApiPropSpec("Summarizer", "Func<IReadOnlyList<ContextWindowItem>, long>?", "6% (4K..24K)", "Optional custom summary token estimator for folded messages."),
                new ApiPropSpec("ShowBudgetBar", "bool", "true", "Shows the proportional 5 px segmented token-budget meter bar above the 200-cell grid."),
                new ApiPropSpec("ShowTrimAction / ShowClearAction", "bool", "false", "Optionally exposes Trim oldest and Clear actions in the footer."),
                new ApiPropSpec("Labels", "ContextWindowLabels?", "Default", "All visible strings, formatters, and screen-reader labels."),
                new ApiPropSpec("MotionLevelOverride", "ArcMotionLevel?", "null", "Overrides Full / Reduced / Off motion compliance."),
                new ApiPropSpec("ContainerWidthOverride", "double?", "null", "Fixed width override for deterministic 640 px stacked and 420 px compact header layouts."),
                new ApiPropSpec("OnModelChanged / ModelChanged", "Action / Event", "null", "Raised after switching models."),
                new ApiPropSpec("OnCompacted / Compacted", "Action / Event", "null", "Raised when compaction lands (saved tokens + detailed event args)."),
            ]);
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var v) && v is not null ? Convert.ToString(v, CultureInfo.InvariantCulture) ?? fallback : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var v) && v is bool b ? b : fallback;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
