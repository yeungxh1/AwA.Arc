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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="TldrToggle"/>,
/// overriding <c>"tldr-toggle"</c> and its <c>special-ai-creative-code</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class TldrToggleDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("tldr-toggle", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-creative-code",
            "TldrToggle",
            new SpecialDemoItem(
                "TldrToggle",
                "1:1 Arc AI document summarizer toggle: gliding Full / Summary / Key points switcher, 1–5 length slider (~35–130 words / 3–7 points), 3–8 word chunked streaming with 140 ms per-chunk fades, spring-interpolated height morph, ¶ source jump highlights, word/reading-time reduction pill, and Copy → Check morph.",
                static () => new WorkspaceDemo()));
    }

    private sealed partial class WorkspaceDemo : Component
    {
        private readonly State<bool> _fail = new(false);
        private readonly TldrToggleSimulation _workspace = TldrToggleSimulation.CreateWorkspaceArticle();

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full flex-col items-center gap-4",
                Children =
                [
                    new TldrToggle
                    {
                        Simulation = _workspace, Mode = TldrMode.Summary, Length = 2, ShowReductionPill = false,
                    },
                    AiPreview.Toggle("Simulate a failure", _fail.Value, enabled =>
                    {
                        _workspace.SimulateFailure = enabled;
                        _fail.Value = enabled;
                    }, legacy: true),
                ],
            };
        }
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "TldrToggle",
            [
                new PlaygroundKnob(
                    "Preset",
                    PlaygroundKnobKind.Choice,
                    "Editorial",
                    Group: "Data",
                    Choices:
                    [
                        new("Editorial", "Vector Pipeline (Default)"),
                        new("ReleaseNote", "Arc Runtime 2.4 Notes"),
                        new("Empty", "Empty Article State"),
                    ]),
                new PlaygroundKnob(
                    "Mode",
                    PlaygroundKnobKind.Choice,
                    "Full",
                    Group: "View",
                    Choices:
                    [
                        new("Full", "Full"),
                        new("Summary", "Summary"),
                        new("KeyPoints", "Key points"),
                    ]),
                new PlaygroundKnob(
                    "Length",
                    PlaygroundKnobKind.Choice,
                    "2",
                    Group: "View",
                    Choices:
                    [
                        new("1", "1 (~35 words / 3 pts)"),
                        new("2", "2 (~60 words / 4 pts)"),
                        new("3", "3 (~85 words / 5 pts)"),
                        new("4", "4 (~100 words / 6 pts)"),
                        new("5", "5 (~130 words / 7 pts)"),
                    ]),
                new PlaygroundKnob("AutoPlay", PlaygroundKnobKind.Switch, false, Group: "Lifecycle"),
                new PlaygroundKnob("ShowReductionPill", PlaygroundKnobKind.Switch, true, Group: "Chrome"),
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
                string preset = KnobString(values, "Preset", "Editorial");
                var mode = ParseMode(KnobString(values, "Mode", "Full"));
                int length = ParseLength(KnobString(values, "Length", "2"));
                bool autoPlay = KnobBool(values, "AutoPlay", false);
                bool showReduction = KnobBool(values, "ShowReductionPill", true);
                bool showCopy = KnobBool(values, "ShowCopyButton", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                string key = FormattableString.Invariant(
                    $"tldr-pg-{preset}-{mode}-{length}-{autoPlay}-{showReduction}-{showCopy}-{motion}");

                if (preset == "Empty")
                {
                    return new TldrToggle
                    {
                        Key = key,
                        Article = new TldrArticle("Draft Architecture Memo", [], SourceName: "Arc Docs", AuthorName: "Devon Brooks"),
                        Mode = mode,
                        Length = length,
                        AutoPlay = false,
                        ShowReductionPill = showReduction,
                        ShowCopyButton = showCopy,
                        MotionLevelOverride = motion,
                    };
                }

                var sim = preset == "ReleaseNote"
                    ? TldrToggleSimulation.CreateReleaseNote()
                    : TldrToggleSimulation.CreateDefault();

                return new TldrToggle
                {
                    Key = key,
                    Simulation = sim,
                    Mode = mode,
                    Length = length,
                    AutoPlay = autoPlay,
                    ShowReductionPill = showReduction,
                    ShowCopyButton = showCopy,
                    MotionLevelOverride = motion,
                };
            },
            BuildCode);

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Playground",
                    "Read a summary of the workspace sync article, adjust the length or follow a key point to the source paragraph.",
                    _ => new WorkspaceDemo(),
                    """
                    new TldrToggle
                    {
                        Simulation = TldrToggleSimulation.CreateWorkspaceArticle(),
                        Mode = TldrMode.Summary,
                        Length = 2,
                        ShowReductionPill = false,
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "AutoPlay Editorial Simulation",
                    "Automatically opens the streaming TL;DR summary 1 second after mounting unless the reader interacts first, then caches results per mode and length for instant switching.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new TldrToggle
                            {
                                Simulation = TldrToggleSimulation.CreateReleaseNote(),
                                AutoPlay = true,
                            },
                        ],
                    },
                    """
                    new TldrToggle
                    {
                        Simulation = TldrToggleSimulation.CreateReleaseNote(),
                        AutoPlay = true,
                    };
                    """),
                new ComponentDemoSection(
                    "Key Points Checklist & Source Jump",
                    "Streams ranked takeaways in article order, ticking each item from a dashed circle to a check mark and revealing ¶ jump links that highlight the source paragraph in Full mode.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new TldrToggle
                            {
                                Simulation = TldrToggleSimulation.CreateDefault(),
                                Mode = TldrMode.KeyPoints,
                                Length = 3,
                                AutoPlay = false,
                            },
                        ],
                    },
                    """
                    new TldrToggle
                    {
                        Simulation = TldrToggleSimulation.CreateDefault(),
                        Mode = TldrMode.KeyPoints,
                        Length = 3,
                    };
                    """),
            ],
            [
                new("Article", "TldrArticle?", "Default / Simulation", "Article title, paragraphs with stable ids, source, author, date, and optional reading time."),
                new("Summarizer", "TldrSummarizer?", "null", "Async streaming summarizer yielding TldrStreamEvent chunks (honors CancellationToken)."),
                new("Simulation", "TldrToggleSimulation?", "Default", "Self-contained article, model credit, 5 length-tuned summaries, and ranked key points."),
                new("Mode", "TldrMode", "Full", "Active reading view: Full article, streaming Summary prose, or KeyPoints checklist."),
                new("Length", "int", "2", "Summary length 1–5 (~35, 60, 85, 100, 130 words; or 3–7 key points)."),
                new("Model", "TldrModel?", "Simulation model", "Model name, mark, and optional accent tint credited in the footer."),
                new("AutoPlay", "bool?", "null", "Automatically opens Summary 1 second after mounting unless the reader interacts first."),
                new("ShowReductionPill", "bool", "true", "Shows the word and reading-time reduction badge (e.g. -74% · ~1 min saved)."),
                new("ShowCopyButton", "bool", "true", "Shows the Copy → Check spring-morph action button in the footer."),
                new("OnModeChanged / OnLengthChanged / OnJumpToParagraph / OnCompleted / OnCopy", "Callbacks", "null", "Lifecycle and interaction hooks for mode switches, length changes, ¶ jumps, completions, and copy."),
                new("Labels", "TldrToggleLabels", "Default", "Complete localization table for all visible strings, tooltips, and live announcements."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ]);
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback) =>
        values.TryGetValue(key, out var raw) && raw is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback) =>
        values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static TldrMode ParseMode(string value) => value switch
    {
        "Summary" => TldrMode.Summary,
        "KeyPoints" => TldrMode.KeyPoints,
        _ => TldrMode.Full,
    };

    private static int ParseLength(string value) =>
        int.TryParse(value, out int n) ? Math.Clamp(n, 1, 5) : 2;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };

    private static string BuildCode(IReadOnlyDictionary<string, object> values)
    {
        string preset = KnobString(values, "Preset", "Editorial");
        string mode = KnobString(values, "Mode", "Full");
        int length = ParseLength(KnobString(values, "Length", "2"));
        bool autoPlay = KnobBool(values, "AutoPlay", false);
        bool showReduction = KnobBool(values, "ShowReductionPill", true);
        bool showCopy = KnobBool(values, "ShowCopyButton", true);
        string motion = KnobString(values, "Motion", "Full");

        var sb = new StringBuilder();
        sb.AppendLine("new TldrToggle");
        sb.AppendLine("{");
        if (preset == "Empty")
        {
            sb.AppendLine("    Article = new TldrArticle(\"Draft Architecture Memo\", []),");
        }
        else if (preset == "ReleaseNote")
        {
            sb.AppendLine("    Simulation = TldrToggleSimulation.CreateReleaseNote(),");
        }
        else
        {
            sb.AppendLine("    Simulation = TldrToggleSimulation.CreateDefault(),");
        }
        if (mode != "Full") sb.AppendLine($"    Mode = TldrMode.{mode},");
        if (length != 2) sb.AppendLine($"    Length = {length},");
        if (autoPlay) sb.AppendLine("    AutoPlay = true,");
        if (!showReduction) sb.AppendLine("    ShowReductionPill = false,");
        if (!showCopy) sb.AppendLine("    ShowCopyButton = false,");
        if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
        sb.Append("};");
        return sb.ToString();
    }
}
