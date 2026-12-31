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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="CodeSuggestion"/>,
/// overriding <c>"code-suggestion"</c> and its <c>special-ai-creative-code</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class CodeSuggestionDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("code-suggestion", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-creative-code",
            "CodeSuggestion",
            new SpecialDemoItem(
                "CodeSuggestion",
                "1:1 Arc inline AI code diff reviewer: OKLCH syntax-highlighted Unified & Split diff on retained DrawingSurfaces, 120 ms streamed line reveal, 240 ms tint transitions, 0.26 s settle-spring hunk fold & review bars, per-hunk Accept/Reject/Undo, Accept all / Reject all shortcuts, Copy → Check morph, and interactive simulation.",
                static () => Review()));
    }

    private static AiPreview.Scenarios Review() => new()
    {
        Names = ["Suggestion", "No changes", "Error"],
        Class = "flex w-full min-h-[692px] flex-col items-center gap-4",
        Example = index => new CodeSuggestion
        {
            Simulation = CodeSuggestionSimulation.CreateBackoff(noChanges: index == 1, failFirstRun: index == 2),
            AutoPlay = index == 0,
            ErrorText = "The model stopped responding.",
            MaxCodeHeight = 420,
            ShowCopyButton = false,
            ShowViewModeToggle = false,
            Labels = new CodeSuggestionLabels
            {
                NoChanges = "No changes needed",
                Applied = (accepted, total) => accepted == total
                    ? $"{accepted} applied" : $"{accepted} applied, {total - accepted} rejected",
            },
        },
    };

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "CodeSuggestion",
            [
                new PlaygroundKnob(
                    "Sample",
                    PlaygroundKnobKind.Choice,
                    "fetch-invoice",
                    Group: "Content",
                    Choices:
                    [
                        new("fetch-invoice", "TypeScript (fetch-invoice.ts)"),
                        new("retry-policy", "C# (RetryPolicy.cs)"),
                    ]),
                new PlaygroundKnob(
                    "ViewMode",
                    PlaygroundKnobKind.Choice,
                    "Unified",
                    Group: "Layout",
                    Choices:
                    [
                        new("Unified", "Unified"),
                        new("Split", "Split"),
                    ]),
                new PlaygroundKnob("Simulate", PlaygroundKnobKind.Switch, true, Group: "Playback"),
                new PlaygroundKnob("AutoPlay", PlaygroundKnobKind.Switch, true, Group: "Playback"),
                new PlaygroundKnob("ShowCopyButton", PlaygroundKnobKind.Switch, true, Group: "Chrome"),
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
                string sample = KnobString(values, "Sample", "fetch-invoice");
                string modeStr = KnobString(values, "ViewMode", "Unified");
                bool simulate = KnobBool(values, "Simulate", true);
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                bool showCopy = KnobBool(values, "ShowCopyButton", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));
                var mode = string.Equals(modeStr, "Split", StringComparison.OrdinalIgnoreCase)
                    ? CodeSuggestionDiffViewMode.Split
                    : CodeSuggestionDiffViewMode.Unified;

                var sim = sample == "retry-policy"
                    ? CodeSuggestionSimulation.RetryPolicy
                    : CodeSuggestionSimulation.FetchInvoice;

                if (simulate)
                {
                    return new CodeSuggestion
                    {
                        Key = FormattableString.Invariant($"cs-pg-{sample}-{mode}-sim-{autoPlay}-{showCopy}-{motion}"),
                        Simulation = sim,
                        AutoPlay = autoPlay,
                        DiffViewMode = mode,
                        ShowCopyButton = showCopy,
                        MotionLevelOverride = motion,
                    };
                }

                return new CodeSuggestion
                {
                    Key = FormattableString.Invariant($"cs-pg-{sample}-{mode}-static-{showCopy}-{motion}"),
                    FileName = sim.FileName ?? "RetryPolicy.cs",
                    FilePath = sim.FilePath,
                    Instruction = sim.Instruction ?? "Apply AI suggestion",
                    ModelName = sim.ModelName,
                    Code = sim.Code,
                    Hunks = sim.Hunks,
                    DiffViewMode = mode,
                    ShowCopyButton = showCopy,
                    MotionLevelOverride = motion,
                };
            },
            values =>
            {
                string sample = KnobString(values, "Sample", "fetch-invoice");
                string modeStr = KnobString(values, "ViewMode", "Unified");
                bool simulate = KnobBool(values, "Simulate", true);
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                bool showCopy = KnobBool(values, "ShowCopyButton", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.AppendLine("<CodeSuggestion");
                if (simulate)
                {
                    string simName = sample == "retry-policy" ? "RetryPolicy" : "FetchInvoice";
                    sb.AppendLine($"    Simulation=\"CodeSuggestionSimulation.{simName}\"");
                    if (!autoPlay) sb.AppendLine("    AutoPlay=\"false\"");
                }
                if (modeStr != "Unified") sb.AppendLine($"    DiffViewMode=\"CodeSuggestionDiffViewMode.{modeStr}\"");
                if (!showCopy) sb.AppendLine("    ShowCopyButton=\"false\"");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride=\"ArcMotionLevel.{motion}\"");
                sb.Append("/>");
                return sb.ToString();
            },
            values =>
            {
                string sample = KnobString(values, "Sample", "fetch-invoice");
                string modeStr = KnobString(values, "ViewMode", "Unified");
                bool simulate = KnobBool(values, "Simulate", true);
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                bool showCopy = KnobBool(values, "ShowCopyButton", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new CodeSuggestion");
                sb.AppendLine("{");
                if (simulate)
                {
                    string simName = sample == "retry-policy" ? "RetryPolicy" : "FetchInvoice";
                    sb.AppendLine($"    Simulation = CodeSuggestionSimulation.{simName},");
                    if (!autoPlay) sb.AppendLine("    AutoPlay = false,");
                }
                if (modeStr != "Unified") sb.AppendLine($"    DiffViewMode = CodeSuggestionDiffViewMode.{modeStr},");
                if (!showCopy) sb.AppendLine("    ShowCopyButton = false,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive inline AI diff review",
                    "Review the proposed edits as they stream in. Accept and reject individual changes, use the bulk actions, or retry an interrupted generation.",
                    _ => Review(),
                    """
                    new CodeSuggestion
                    {
                        Simulation = CodeSuggestionSimulation.CreateBackoff(),
                        MaxCodeHeight = 420,
                        ShowCopyButton = false,
                        ShowViewModeToggle = false,
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Split diff view (C# RetryPolicy)",
                    "Switch to side-by-side Split diff mode to compare original lines on the left against proposed lines on the right, with full per-hunk Accept / Reject / Undo and Copy patched code.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new CodeSuggestion
                            {
                                DiffViewMode = CodeSuggestionDiffViewMode.Split,
                            },
                        ],
                    },
                    """
                    new CodeSuggestion
                    {
                        DiffViewMode = CodeSuggestionDiffViewMode.Split,
                    };
                    """),
                new ComponentDemoSection(
                    "Error recovery state",
                    "When Status = CodeSuggestionStatus.Error, the plain file remains untouched while the footer shows the error alert and Retry button.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new CodeSuggestion
                            {
                                Status = CodeSuggestionStatus.Error,
                                ErrorText = "The model stopped responding. Nothing was changed.",
                                AllowsRegenerate = true,
                            },
                        ],
                    },
                    """
                    new CodeSuggestion
                    {
                        Status = CodeSuggestionStatus.Error,
                        ErrorText = "The model stopped responding. Nothing was changed.",
                        AllowsRegenerate = true,
                    };
                    """),
            ],
            [
                new("Code", "string?", "null", "Original file contents (lines split on \\n). Leave null with Simulation to play a simulation."),
                new("Hunks", "IReadOnlyList<CodeSuggestionHunk>?", "null", "Proposed diff hunks (supports both legacy line lists and file-anchored Start/Remove/Insert spans)."),
                new("Status", "CodeSuggestionStatus?", "null", "Lifecycle status (Thinking, Streaming, Ready, Error)."),
                new("DiffViewMode", "CodeSuggestionDiffViewMode", "Unified", "Unified inline diff or side-by-side Split diff."),
                new("Simulation", "CodeSuggestionSimulation?", "null", "Built-in streaming & self-review simulation (e.g. FetchInvoice, RetryPolicy)."),
                new("AutoPlay", "bool", "true", "Simulation self-review and replay loop under Full motion."),
                new("AreShortcutsEnabled", "bool", "true", "Ctrl/Cmd+Enter Accept all, Ctrl/Cmd+Backspace Reject all, Ctrl/Cmd+Z Undo."),
                new("AllowsStop", "bool", "false", "Shows Stop during Thinking / Streaming."),
                new("AllowsRegenerate", "bool", "true", "Shows Regenerate after review and Retry on Error."),
                new("ShowCopyButton", "bool", "true", "Shows the morphing Copy → Check patched code button."),
                new("OnDecision", "Action<CodeSuggestionHunk, CodeSuggestionDecision>?", "null", "Invoked when a hunk decision changes."),
                new("OnResolved", "Action<CodeSuggestionResolvedEvent>?", "null", "Invoked once all hunks are decided with the final patched code."),
            ]);
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string name, string fallback)
        => values.TryGetValue(name, out var v) && v is string s ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string name, bool fallback)
        => values.TryGetValue(name, out var v) && v is bool b ? b : fallback;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
