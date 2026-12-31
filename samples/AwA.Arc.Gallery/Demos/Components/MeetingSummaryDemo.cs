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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="MeetingSummary"/>,
/// overriding <c>"meeting-summary"</c> and its <c>special-ai-chat-assist</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class MeetingSummaryDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("meeting-summary", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-chat-assist",
            "MeetingSummary",
            new SpecialDemoItem(
                "MeetingSummary",
                "1:1 Arc AI meeting recap card: 36 px platform mark, attendee stack, shimmering summarizing pass, 3–8 word chunk streaming with 140 ms fade-in, stroke-drawn action checkboxes with 240 ms strikethrough sweep, rolling tabular completion counter, multi-target Send chips, clickable transcript quotes, and Copy → Check morph — all with 0 per-frame DOM rebuilds.",
                static () => Preview()));
    }

    private static Node Preview() => new MeetingExample();

    private sealed partial class MeetingExample : Component
    {
        private readonly State<int> _scenario = new(0);
        private readonly MeetingSummarySimulation _review = MeetingSummarySimulation.CreateAnnualReview();
        private readonly Ref<Element> _example = new();

        protected override Node Build()
        {
            int scenario = _scenario.Value;
            bool failed = scenario == 1;
            bool empty = scenario == 2;
            var meeting = _review.Meeting!;
            if (failed) meeting = meeting with { Title = "Annual billing launch review", TranscriptWords = 6214 };
            if (empty)
            {
                meeting = meeting with
                {
                    Title = "Weekly design critique", Platform = "Zoom", PlatformMark = AiMarks.Zoom,
                    DateLabel = "Mon, Oct 26  ·  15:30 to 15:58", DurationLabel = "28 min",
                    Summary = [], Decisions = [], ActionItems = [],
                };
            }

            return new Div
            {
                Ref = _example,
                Class = "relative flex w-full flex-col items-center gap-5",
                Children =
                [
                    AiPreview.WidthProbe(width => _example.Current?.SetAttributeOverride("data-narrow-tabs", width < 333 ? "true" : "false")),
                    AiPreview.Tabs(["Live", "Error", "No transcript"], scenario, i => _scenario.Value = i, "Scenario"),
                    new MeetingSummary
                    {
                        Key = scenario.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        Meeting = failed || empty ? meeting : null,
                        Simulation = _review,
                        Status = failed ? MeetingSummaryStatus.Error : null,
                        ErrorText = failed ? "Google Meet is still uploading the recording." : null,
                        AutoPlay = scenario == 0,
                        OnRegenerate = failed ? () => _scenario.Value = 0 : null,
                        Compact = true,
                        PreserveCheckedItems = true,
                        ModelName = _review.ModelName!,
                        SendTargets = [new("linear", "Linear", AiMarks.Linear), new("notion", "Notion", AiMarks.Notion)],
                        Labels = new MeetingSummaryLabels
                        {
                            EmptyText = "Transcription was off for this call. Turn it on in Zoom to get notes next time.",
                            SummarizedBy = model => model,
                            ShowQuote = time => "Transcript quote at " + time,
                            Copy = "Copy notes as Markdown",
                            Regenerate = "Regenerate notes",
                            Check = text => text,
                            SendTo = (text, target) => $"Send to {target}: {text}",
                        },
                    },
                    new UIText("Demo only. No tasks are sent.") { Class = "text-[15px] leading-[21px] text-foreground" },
                ],
            };
        }
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "MeetingSummary",
            [
                new PlaygroundKnob(
                    "Preset",
                    PlaygroundKnobKind.Choice,
                    "DefaultSync",
                    Group: "Data",
                    Choices:
                    [
                        new("DefaultSync", "Q3 Design System & SDK Sync"),
                        new("LaunchReview", "v2.5 Launch Readiness Review"),
                        new("Summarizing", "Summarizing Shimmer"),
                        new("Error", "Error + Try Again"),
                        new("Empty", "Empty (No Transcript)"),
                    ]),
                new PlaygroundKnob("AutoPlay", PlaygroundKnobKind.Switch, false, Group: "Streaming"),
                new PlaygroundKnob("StreamIn", PlaygroundKnobKind.Switch, true, Group: "Streaming"),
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
                string preset = KnobString(values, "Preset", "DefaultSync");
                bool autoPlay = KnobBool(values, "AutoPlay", false);
                bool streamIn = KnobBool(values, "StreamIn", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                string key = FormattableString.Invariant($"ms-pg-{preset}-{autoPlay}-{streamIn}-{motion}");

                if (preset == "Empty")
                {
                    return new MeetingSummary
                    {
                        Key = key,
                        Simulation = null,
                        MotionLevelOverride = motion,
                    };
                }

                if (preset == "Summarizing")
                {
                    return new MeetingSummary
                    {
                        Key = key,
                        Status = MeetingSummaryStatus.Summarizing,
                        MotionLevelOverride = motion,
                    };
                }

                if (preset == "Error")
                {
                    return new MeetingSummary
                    {
                        Key = key,
                        Status = MeetingSummaryStatus.Error,
                        ErrorText = "The audio track ended unexpectedly before diarization finished.",
                        MotionLevelOverride = motion,
                    };
                }

                if (preset == "LaunchReview")
                {
                    return new MeetingSummary
                    {
                        Key = key,
                        Meeting = BuildLaunchReviewMeeting().Value,
                        ModelName = "Claude Opus 4",
                        SendTargetName = "Issues",
                        AutoPlay = autoPlay,
                        StreamIn = streamIn,
                        MotionLevelOverride = motion,
                    };
                }

                return new MeetingSummary
                {
                    Key = key,
                    AutoPlay = autoPlay,
                    StreamIn = streamIn,
                    MotionLevelOverride = motion,
                };
            },
            values =>
            {
                string preset = KnobString(values, "Preset", "DefaultSync");
                bool autoPlay = KnobBool(values, "AutoPlay", false);
                bool streamIn = KnobBool(values, "StreamIn", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new MeetingSummary");
                sb.AppendLine("{");
                if (preset == "Empty")
                {
                    sb.AppendLine("    Simulation = null,");
                }
                else if (preset == "Summarizing")
                {
                    sb.AppendLine("    Status = MeetingSummaryStatus.Summarizing,");
                }
                else if (preset == "Error")
                {
                    sb.AppendLine("    Status = MeetingSummaryStatus.Error,");
                    sb.AppendLine("    ErrorText = \"The audio track ended unexpectedly before diarization finished.\",");
                }
                else if (preset == "LaunchReview")
                {
                    sb.AppendLine($"    Meeting = {BuildLaunchReviewMeeting().Code},");
                    sb.AppendLine("    ModelName = \"Claude Opus 4\",");
                    sb.AppendLine($"    AutoPlay = {(autoPlay ? "true" : "false")},");
                    sb.AppendLine($"    StreamIn = {(streamIn ? "true" : "false")},");
                }
                else
                {
                    sb.AppendLine($"    AutoPlay = {(autoPlay ? "true" : "false")},");
                    sb.AppendLine($"    StreamIn = {(streamIn ? "true" : "false")},");
                }
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.AppendLine("};");
                return sb.ToString().TrimEnd();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Playground",
                    "Open a timestamp to inspect a quote, check off a task or simulate sending it to Linear and Notion. Regenerating preserves your completed work.",
                    _ => Preview(),
                    """
                    new MeetingSummary
                    {
                        Simulation = MeetingSummarySimulation.CreateAnnualReview(),
                        AutoPlay = true,
                        ModelName = "Claude Sonnet 5.5",
                        Compact = true,
                        PreserveCheckedItems = true,
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Streaming Pass & Replay",
                    "Plays the 1 s shimmering summarizing pass, streams every note in 3–8 word chunks with 140 ms opacity fade-ins, and lets you replay on demand.",
                    _ => new ReplayDemo(),
                    """
                    new MeetingSummary
                    {
                        AutoPlay = true,
                        StreamIn = true,
                    };
                    """),
                new ComponentDemoSection(
                    "Summarizing, Error & Empty States",
                    "Explicit status views for active synthesis, recoverable failure with Try again, and recordings too short to summarize.",
                    _ => new Div
                    {
                        Class = "flex w-full flex-col items-center gap-4",
                        Children =
                        [
                            new MeetingSummary { Key = "ms-st-sum", Status = MeetingSummaryStatus.Summarizing },
                            new MeetingSummary
                            {
                                Key = "ms-st-err",
                                Status = MeetingSummaryStatus.Error,
                                ErrorText = "Transcript service timed out after 30 seconds.",
                            },
                            new MeetingSummary { Key = "ms-st-empty", Simulation = null },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex w-full min-w-0 flex-col gap-4",
                        Children =
                        [
                            new MeetingSummary { Status = MeetingSummaryStatus.Summarizing },
                            new MeetingSummary { Status = MeetingSummaryStatus.Error, ErrorText = "Transcript service timed out." },
                            new MeetingSummary { Simulation = null },
                        ],
                    };
                    """),
            ],
            [
                new("Meeting", "MeetingSummaryData?", "null", "Structured meeting notes; defaults to sample notes unless Simulation is explicitly set to null."),
                new("Status", "MeetingSummaryStatus?", "null", "Explicit status override (Summarizing / Ready / Error). Leave null for self-driven AutoPlay & Regenerate."),
                new("AutoPlay", "bool", "false", "Automatically plays the summarizing pass and word-chunk stream when mounted."),
                new("StreamIn", "bool", "true", "Streams notes 3–8 words per 34 ms tick with 140 ms per-chunk fade-in when moving from Summarizing to Ready."),
                new("SendTargets", "IReadOnlyList<MeetingSummarySendTarget>?", "[Issues, Docs]", "Tracker/docs destinations for action items (Idle → Sending spinner → Sent chip / Failed Retry)."),
                new("Summarizer", "Func<CancellationToken, IAsyncEnumerable<MeetingSummaryData>>?", "null", "Async streaming delegate yielding progressive summary snapshots."),
                new("SendHandler", "Func<MeetingActionItem, MeetingSummarySendTarget, CancellationToken, Task<MeetingSummarySendResult?>>?", "null", "Custom async send handler; simulated on UIClock when null."),
                new("OnActionItemChanged", "Action<MeetingActionItem, bool>?", "null", "Invoked when an action item is checked or unchecked."),
                new("OnSendActionItem", "Action<MeetingActionItem, string>?", "null", "Invoked when an action item is exported with its resulting reference key."),
                new("OnCopy", "Action<string>?", "null", "Invoked with formatted plain-text notes when Copy is clicked."),
                new("OnRegenerate", "Action?", "null", "Invoked when Regenerate or Try again is clicked."),
            ]);
    }

    private sealed partial class ReplayDemo : Component
    {
        private MeetingSummary? _card;

        protected override Node Build()
        {
            var replayBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center gap-1.5 rounded-control border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => _card?.Regenerate(),
                Children = [new UIText("Replay summarizing pass")],
            };

            return new Div
            {
                Class = "flex w-full flex-col items-center gap-3",
                Children =
                [
                    replayBtn,
                    new MeetingSummary
                    {
                        AutoPlay = true,
                        StreamIn = true,
                        OnReady = c => _card = c,
                    },
                ],
            };
        }
    }

    private static AiPreview.Example<MeetingSummaryData> BuildLaunchReviewMeeting() =>
        AiPreview.Capture<MeetingSummaryData>(new(
        "v2.5 Launch Readiness & Telemetry Review",
        "Nov 4 · 2:00 PM",
        "45 min",
        [
            new("elena", "Elena Rostova", "Engineering"),
            new("marcus", "Marcus Vance", "Design"),
            new("priya", "Priya Nair", "PM"),
            new("devon", "Devon Brooks", "Infra"),
            new("hana", "Hana Sato", "QA"),
        ],
        [
            new("lr-s1", "Confirmed p99 frame time stays under 1.8 ms on software rasterizer across all 12 AI cards.", new("elena", TimeSpan.FromMinutes(6) + TimeSpan.FromSeconds(12), "Every retained surface stayed below two milliseconds even during simultaneous streaming.")),
            new("lr-s2", "Finalized OKLCH dark-theme contrast ratios for warning and danger chips.", new("marcus", TimeSpan.FromMinutes(18) + TimeSpan.FromSeconds(45), "Bumping danger chroma by 0.02 brought contrast cleanly over 4.5:1.")),
        ],
        [
            new("lr-d1", "Ship v2.5.0-rc1 on Wednesday with zero-DOM-rebuild verification gated in CI.", new("priya", TimeSpan.FromMinutes(29) + TimeSpan.FromSeconds(3), "Let's gate every PR on BuildCount invariance so regressions never slip in.")),
        ],
        [
            new("lr-a1", "Publish migration notes for MeetingSummary streaming API", "priya", new DateOnly(2026, 11, 6), false, new("priya", TimeSpan.FromMinutes(34) + TimeSpan.FromSeconds(20), "I'll draft the migration section right after this call.")),
            new("lr-a2", "Verify Linux x64 NativeAOT publish artifact size", "devon", new DateOnly(2026, 11, 5), false, new("devon", TimeSpan.FromMinutes(39) + TimeSpan.FromSeconds(51), "I'll run the Release AOT matrix tonight.")),
        ])
    {
        Platform = "Google Meet",
        DurationMinutes = 45,
        TranscriptWords = 6340,
    });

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
}
