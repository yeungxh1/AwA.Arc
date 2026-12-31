using System;
using System.Collections.Generic;
using System.Globalization;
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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="AgentTimeline"/>, overriding
/// <c>"agent-timeline"</c> and its <c>special-ai-agents</c> group item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class AgentTimelineDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("agent-timeline", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-agents",
            "AgentTimeline",
            new SpecialDemoItem(
                "AgentTimeline",
                "1:1 Arc multi-agent Gantt timeline: synchronized per-agent lanes with model marks, Thinking/Tool/Waiting/Failed/Retry spans, 7 px elbow handoff connectors with directional arrowheads, sweeping playhead & drag-to-scrub axis, floating inspector card, live streaming mode, and 0 per-frame DOM rebuilds.",
                static () => new AgentTimeline { Run = AgentTimelineRun.CreateCheckoutRun(), FitPlot = true, Speeds = [1, 2] }));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "AgentTimeline",
            [
                new PlaygroundKnob(
                    "Scenario",
                    PlaygroundKnobKind.Choice,
                    "Incident",
                    Group: "Run",
                    Choices:
                    [
                        new("Incident", "Incident triage (5 agents, 30 spans)"),
                        new("Refund", "Refund summary (2 agents, 4 spans)"),
                        new("Empty", "Empty run"),
                    ]),
                new PlaygroundKnob(
                    "Speed",
                    PlaygroundKnobKind.Choice,
                    "1",
                    Group: "Playback",
                    Choices:
                    [
                        new("1", "1x"),
                        new("2", "2x"),
                        new("4", "4x"),
                    ]),
                new PlaygroundKnob("AutoPlay", PlaygroundKnobKind.Switch, true, Group: "Playback"),
                new PlaygroundKnob(
                    "Width",
                    PlaygroundKnobKind.Choice,
                    "Wide",
                    Group: "Responsive",
                    Choices:
                    [
                        new("Wide", "Wide (744 px)"),
                        new("Narrow", "Narrow (440 px — compact labels + scroll)"),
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
                string scenario = KnobString(values, "Scenario", "Incident");
                double speed = KnobDouble(values, "Speed", 1.0);
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                string widthKey = KnobString(values, "Width", "Wide");
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                AgentTimelineRun? run = scenario switch
                {
                    "Refund" => AgentTimelineRun.CreateRefundRun(),
                    "Empty" => null,
                    _ => AgentTimelineRun.CreateIncidentRun(),
                };

                var timeline = new AgentTimeline
                {
                    Key = FormattableString.Invariant($"at-pg-{scenario}-{speed:0.##}-{autoPlay}-{widthKey}-{motion}"),
                    Run = run,
                    Speed = speed,
                    AutoPlay = autoPlay,
                    MotionLevelOverride = motion,
                };

                return new Div
                {
                    Class = widthKey == "Narrow"
                        ? "mx-auto flex w-full min-w-0 max-w-[440px] justify-center"
                        : "mx-auto flex w-full min-w-0 max-w-[744px] justify-center",
                    Children = [timeline],
                };
            },
            values =>
            {
                string scenario = KnobString(values, "Scenario", "Incident");
                string speed = KnobString(values, "Speed", "1");
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.Append("<AgentTimeline");
                if (KnobString(values, "Width", "Wide") == "Narrow") sb.Append(" Class=\"max-w-[440px]\"");
                if (scenario == "Incident") sb.Append(" Run=\"@AgentTimelineRun.CreateIncidentRun()\"");
                else if (scenario == "Refund") sb.Append(" Run=\"@AgentTimelineRun.CreateRefundRun()\"");
                else if (scenario == "Empty") sb.Append(" Run=\"@((AgentTimelineRun?)null)\"");
                if (speed != "1") sb.Append($" Speed=\"{speed}\"");
                if (!autoPlay) sb.Append(" AutoPlay=\"false\"");
                if (motion != "Full") sb.Append($" MotionLevelOverride=\"ArcMotionLevel.{motion}\"");
                sb.Append(" />");
                return sb.ToString();
            },
            values =>
            {
                string scenario = KnobString(values, "Scenario", "Incident");
                string speed = KnobString(values, "Speed", "1");
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new AgentTimeline");
                sb.AppendLine("{");
                if (KnobString(values, "Width", "Wide") == "Narrow") sb.AppendLine("    Class = \"max-w-[440px]\",");
                if (scenario == "Incident") sb.AppendLine("    Run = AgentTimelineRun.CreateIncidentRun(),");
                else if (scenario == "Refund") sb.AppendLine("    Run = AgentTimelineRun.CreateRefundRun(),");
                else sb.AppendLine("    Run = null,");
                if (speed != "1") sb.AppendLine($"    Speed = {speed}.0,");
                if (!autoPlay) sb.AppendLine("    AutoPlay = false,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Multi-agent incident investigation",
                    "Investigate a checkout regression with five agents. Hover a span to inspect it, click to pin a handoff path, or drag the time axis to scrub.",
                    _ => new AgentTimeline { Run = AgentTimelineRun.CreateCheckoutRun(), FitPlot = true, Speeds = [1, 2], AutoPlay = true,
                        Labels = new AgentTimelineLabels { Speedup = factor => FormattableString.Invariant($"{factor:0.0}× faster") } },
                    """
                    new AgentTimeline
                    {
                        Run = AgentTimelineRun.CreateCheckoutRun(),
                        FitPlot = true,
                        Speeds = [1, 2],
                        AutoPlay = true,
                        Labels = new AgentTimelineLabels
                        {
                            Speedup = factor => FormattableString.Invariant($"{factor:0.0}× faster"),
                        },
                    };
                    """,
                    IsHero: true,
                    Playground: playground),

                new ComponentDemoSection(
                    "Live streaming mode with AgentTimelineLiveDriver",
                    "Follows an active orchestration in real time: open spans grow smoothly to the live clock, the axis expands in calm stepped increments (5s -> 8s -> 12s -> ...), playback controls hide while live, and the timeline settles into its parallel speedup summary once complete.",
                    _ => new Div
                    {
                        Class = "mx-auto flex w-full max-w-[744px] justify-center py-2",
                        Children = [new LiveDriverShowcase()],
                    },
                    """
                    new AgentTimeline
                    {
                        AutoPlay = false,
                        OnReady = timeline =>
                        {
                            var driver = new AgentTimelineLiveDriver(AgentTimelineRun.CreateRefundRun());
                            driver.Start(timeline);
                        },
                    };
                    """),

                new ComponentDemoSection(
                    "Pinned handoff path & failure inspection",
                    "Clicking a span pins it and smoothly dims every span off its handoff path to 28% (connectors to 16%), keeping the floating inspector card visible with failure notes, tool marks, duration, and token totals.",
                    _ =>
                    {
                        var run = AgentTimelineRun.CreateIncidentRun();
                        AgentTimelineSpan? failedSpan = null;
                        for (int i = 0; i < run.Spans.Count; i++)
                        {
                            if (run.Spans[i].Status == AgentTimelineSpanStatus.Failed)
                            {
                                failedSpan = run.Spans[i];
                                break;
                            }
                        }
                        return new Div
                        {
                            Class = "mx-auto flex w-full max-w-[744px] justify-center py-2",
                            Children =
                            [
                                new AgentTimeline
                                {
                                    Run = run,
                                    AutoPlay = false,
                                    PinnedSpan = failedSpan,
                                },
                            ],
                        };
                    },
                    """
                    Node BuildExample()
                    {
                        var run = AgentTimelineRun.CreateIncidentRun();
                        var failed = run.Spans.First(s => s.Status == AgentTimelineSpanStatus.Failed);
                        return new AgentTimeline
                        {
                            Run = run,
                            AutoPlay = false,
                            PinnedSpan = failed,
                        };
                    }
                    """),

                new ComponentDemoSection(
                    "Narrow responsive container (< 520 px)",
                    "Below 520 px the label column collapses from 176 px to 132 px (hiding model lines while keeping them in the inspector card) and the plot preserves its 300 px minimum width with horizontal scrolling.",
                    _ => new Div
                    {
                        Class = "mx-auto flex w-full min-w-0 max-w-[440px] justify-center py-2",
                        Children =
                        [
                            new AgentTimeline
                            {
                                Run = AgentTimelineRun.CreateRefundRun(),
                                AutoPlay = false,
                            },
                        ],
                    },
                    """
                    new AgentTimeline
                    {
                        Run = AgentTimelineRun.CreateRefundRun(),
                        AutoPlay = false,
                        Class = "max-w-[440px]",
                    };
                    """),
            ],
            [
                new("Run", "AgentTimelineRun?", "CreateIncidentRun()", "Orchestrated run (agents, spans, handoffs, duration, StartedAt). Set null explicitly for empty state."),
                new("Title", "string?", "null", "Optional heading; falls back to Run.Title then Labels.DefaultTitle."),
                new("Agents", "IReadOnlyList<AgentTimelineAgent>?", "null", "Overrides Run.Agents (each agent renders a 44 px row with dot, name, model mark & name)."),
                new("Spans", "IReadOnlyList<AgentTimelineSpan>?", "null", "Overrides Run.Spans (Thinking, Tool, Waiting; open spans have End = double.NaN)."),
                new("Handoffs", "IReadOnlyList<AgentTimelineHandoff>?", "null", "Overrides Run.Handoffs (supports both TKCode.Arc agent-ID and legacy span-ID handoffs)."),
                new("AutoPlay", "bool", "true", "Replays from zero on mount under Full motion. Reduced/Off motion opens finished."),
                new("FitPlot", "bool", "false", "Use the compact time axis, narrower labels and touch-friendly tick spacing on small cards."),
                new("Speed", "double", "1.0", "Playback speed multiplier (clamped to (0, 16])."),
                new("Speeds", "IReadOnlyList<double>?", "[1, 2, 4]", "Speed presets shown in the footer segmented control (hides when <= 1 option)."),
                new("IsLive", "bool", "false", "Follows an in-progress run with growing open spans, stepped live axis, and hidden controls."),
                new("IsPlaying", "bool", "false", "True while actively replaying; set to play or pause imperatively."),
                new("PinnedSpan", "AgentTimelineSpan?", "null", "Pinned span whose handoff path stays highlighted while off-path spans dim to 28%."),
                new("Labels", "AgentTimelineLabels", "Default", "Localization strings and formatters for status words, summary, card notes, and accessibility."),
                new("MotionLevelOverride", "ArcMotionLevel?", "null", "Optional Full/Reduced/Off motion override."),
                new("ContainerWidthOverride", "double?", "null", "Optional width override in px to preview wide vs narrow (< 520 px) layout."),
                new("OnSpanSelected", "Action<AgentTimelineSpan?>?", "null", "Callback raised when a span is pinned or unpinned."),
                new("OnCompleted", "Action?", "null", "Callback raised when playback finishes or live mode stops."),
                new("OnPlaybackChanged", "Action<AgentTimelinePlaybackEvent>?", "null", "Callback raised on Play, Pause, Restart, Seek, or Speed change."),
            ],
            "Synchronized multi-agent Gantt execution timeline with elbow handoffs, sweeping playhead, interactive scrubber, floating span inspector card, live streaming mode, and 0 per-frame DOM rebuilds.");
    }

    private sealed partial class LiveDriverShowcase : Component
    {
        private readonly State<int> _epoch = new(0);
        private AgentTimeline? _timeline;
        private AgentTimelineLiveDriver? _driver;
        private readonly Ref<Element> _preview = new();
        private DemoViewport? _viewport;

        protected override void OnUnmount()
        {
            _viewport?.Cancel();
            _driver?.Dispose();
            _driver = null;
            _timeline = null;
        }

        private void StartWhenVisible()
        {
            // This replay only starts once. Do not let it finish before the reader
            // reaches this example. A running live timeline still follows UTC.
            if (_timeline is null || _driver is not null || !IsMounted) return;
            if ((_viewport ??= new(_preview, StartStream)).WaitIfHidden(Root)) return;
            StartStream();
        }

        private void StartStream()
        {
            if (_timeline is null) return;
            _viewport?.Cancel();
            _driver?.Dispose();
            _driver = new AgentTimelineLiveDriver(AgentTimelineRun.CreateRefundRun());
            _driver.Start(_timeline);
        }

        protected override Node Build()
        {
            _ = _epoch.Value;
            var triggerBtn = new UIButton("Replay live stream")
            {
                Class = "inline-flex h-8 items-center gap-1.5 rounded-control border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => StartStream(),
            };
            triggerBtn.Attributes["type"] = "button";

            return new Div
            {
                Ref = _preview,
                Class = "flex w-full flex-col gap-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new UIText("Streams spans open -> closed with live axis growth") { Class = "text-xs text-muted" },
                            triggerBtn,
                        ],
                    },
                    new AgentTimeline
                    {
                        AutoPlay = false,
                        Run = AgentTimelineRun.CreateRefundRun(),
                        OnReady = tl =>
                        {
                            _timeline = tl;
                            if (DemoViewport.Enabled && Root is { } root)
                                root.RequestAfterLayout(StartWhenVisible);
                            else
                                StartStream();
                        },
                    },
                ],
            };
        }
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static double KnobDouble(IReadOnlyDictionary<string, object> values, string key, double fallback)
        => values.TryGetValue(key, out var raw) && raw is string s && double.TryParse(s, CultureInfo.InvariantCulture, out double v) ? v : fallback;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
