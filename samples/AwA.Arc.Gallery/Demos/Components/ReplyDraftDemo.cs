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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="ReplyDraft"/>,
/// overriding <c>"reply-draft"</c> and its <c>special-ai-chat-assist</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class ReplyDraftDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("reply-draft", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-chat-assist",
            "ReplyDraft",
            new SpecialDemoItem(
                "ReplyDraft",
                "1:1 Arc AI email reply drafter: incoming message context, quick-reply intent chips, 3–8 word chunked streaming with 140 ms per-chunk fades, dimmed rewrite crossfade, 0.26 s settle-spring gliding tone & length pills, editable plain-text draft, and Copy → Check spring morph.",
                static () => new RenewalExample()));
    }

    private sealed partial class RenewalExample : Component
    {
        private readonly ReplyDraftSimulation _renewal = ReplyDraftSimulation.CreateRenewal();
        private readonly State<bool> _failNext = new(false);
        private static readonly ReplyDraftLabels Labels = new()
        {
            Ready = "Ready",
            Failed = "Failed",
            FailedMessage = "The model timed out. Nothing was sent.",
        };

        protected override Node Build()
        {
            _renewal.OnFailure = () => _failNext.Value = false;
            return new Div
            {
                Class = "flex w-full flex-col items-center gap-3",
                Children =
                [
                    new ReplyDraft
                    {
                        Simulation = _renewal,
                        Length = ReplyDraftLength.Short,
                        AutoPlay = ArcThemeManager.MotionLevel == ArcMotionLevel.Full,
                        ShowCopyButton = false,
                        Labels = Labels,
                    },
                    AiPreview.Toggle("Simulate draft error", _failNext.Value, enabled =>
                    {
                        _renewal.FailNextRequest = enabled;
                        _failNext.Value = enabled;
                    }, legacy: true),
                ],
            };
        }
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "ReplyDraft",
            [
                new PlaygroundKnob(
                    "Preset",
                    PlaygroundKnobKind.Choice,
                    "DesignReview",
                    Group: "Data",
                    Choices:
                    [
                        new("DesignReview", "Design Review (Default)"),
                        new("Simulation", "Live Simulation Stream"),
                        new("CustomerSupport", "Customer Escalation"),
                    ]),
                new PlaygroundKnob(
                    "Tone",
                    PlaygroundKnobKind.Choice,
                    "Friendly",
                    Group: "Style",
                    Choices:
                    [
                        new("Friendly", "Friendly"),
                        new("Concise", "Concise"),
                        new("Formal", "Formal"),
                    ]),
                new PlaygroundKnob(
                    "Length",
                    PlaygroundKnobKind.Choice,
                    "Medium",
                    Group: "Style",
                    Choices:
                    [
                        new("Short", "Short"),
                        new("Medium", "Medium"),
                        new("Long", "Long"),
                    ]),
                new PlaygroundKnob("AutoStart", PlaygroundKnobKind.Switch, true, Group: "Lifecycle"),
                new PlaygroundKnob("AutoPlay", PlaygroundKnobKind.Switch, false, Group: "Lifecycle"),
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
                string preset = KnobString(values, "Preset", "DesignReview");
                var tone = ParseTone(KnobString(values, "Tone", "Friendly"));
                var length = ParseLength(KnobString(values, "Length", "Medium"));
                bool autoStart = KnobBool(values, "AutoStart", true);
                bool autoPlay = KnobBool(values, "AutoPlay", false);
                bool showCopy = KnobBool(values, "ShowCopyButton", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                string key = FormattableString.Invariant(
                    $"rd-pg-{preset}-{tone}-{length}-{autoStart}-{autoPlay}-{showCopy}-{motion}");

                if (preset == "Simulation")
                {
                    return new ReplyDraft
                    {
                        Key = key,
                        Simulation = ReplyDraftSimulation.CreateDefault(),
                        Tone = tone,
                        Length = length,
                        AutoStart = autoStart,
                        AutoPlay = autoPlay,
                        ShowCopyButton = showCopy,
                        MotionLevelOverride = motion,
                    };
                }

                if (preset == "CustomerSupport")
                {
                    return new ReplyDraft
                    {
                        Key = key,
                        Message = BuildSupportMessage().Value,
                        Suggestions =
                        [
                            new("investigate", "Investigating now"),
                            new("credit", "Apply credit"),
                            new("call", "Schedule call"),
                        ],
                        ModelName = "Arc Support",
                        Tone = tone,
                        Length = length,
                        AutoStart = autoStart,
                        AutoPlay = autoPlay,
                        ShowCopyButton = showCopy,
                        MotionLevelOverride = motion,
                        DraftBuilder = BuildSupportDraft,
                    };
                }

                return new ReplyDraft
                {
                    Key = key,
                    Tone = tone,
                    Length = length,
                    AutoStart = autoStart,
                    AutoPlay = autoPlay,
                    ShowCopyButton = showCopy,
                    MotionLevelOverride = motion,
                };
            },
            BuildCode);

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Playground",
                    "Choose a day or include a specialist, then adjust the tone and length. An unsuccessful rewrite keeps your previous draft available.",
                    _ => new RenewalExample(),
                    """
                    new ReplyDraft
                    {
                        Simulation = ReplyDraftSimulation.CreateRenewal(),
                        Length = ReplyDraftLength.Short,
                        ShowCopyButton = false,
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Scripted AutoPlay Tour",
                    "Streams the initial reply and then tours Concise, Formal, Short, a second quick reply, Insert, and a fresh reset on a loop. Any pointer or keyboard interaction stops the tour immediately.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new ReplyDraft
                            {
                                Simulation = ReplyDraftSimulation.CreateDefault(),
                                AutoPlay = true,
                            },
                        ],
                    },
                    """
                    new ReplyDraft
                    {
                        Simulation = ReplyDraftSimulation.CreateDefault(),
                        AutoPlay = true,
                    };
                    """),
                new ComponentDemoSection(
                    "Manual Start (AutoStart = false)",
                    "Starts in Idle with an empty prompt and a Draft reply button so the user explicitly opts in before invoking the model.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new ReplyDraft
                            {
                                Simulation = ReplyDraftSimulation.CreateDefault(),
                                AutoStart = false,
                                AutoPlay = false,
                            },
                        ],
                    },
                    """
                    new ReplyDraft
                    {
                        Simulation = ReplyDraftSimulation.CreateDefault(),
                        AutoStart = false,
                        AutoPlay = false,
                    };
                    """),
            ],
            [
                new("Message", "ReplyDraftMessage?", "Default / Simulation", "Incoming email with sender, subject, multi-paragraph body, email address, recipient, and timestamp."),
                new("Suggestions", "IReadOnlyList<ReplyDraftSuggestion>?", "3 default chips", "Quick-reply intent chips shown above the draft box; selecting one streams a fresh draft."),
                new("SelectedSuggestionId", "string?", "First suggestion", "Currently active quick-reply suggestion id."),
                new("Tone", "ReplyDraftTone", "Friendly", "Voice tone (Friendly, Concise, Formal). Changing it rewrites a finished draft with a dimmed crossfade."),
                new("Length", "ReplyDraftLength", "Medium", "Length target (Short, Medium, Long). Changing it rewrites a finished draft with a dimmed crossfade."),
                new("Generator", "ReplyDraftGenerator?", "null", "Async streaming generator returning IAsyncEnumerable<string> deltas (honors CancellationToken)."),
                new("DraftBuilder", "Func<string, ReplyDraftTone, ReplyDraftLength, string>?", "null", "Synchronous draft composer fallback for custom deterministic replies."),
                new("Simulation", "ReplyDraftSimulation?", "null", "Self-contained email, suggestions, model credit, and pre-written replies for offline previews."),
                new("AutoStart / AutoPlay", "bool / bool?", "true / null", "AutoStart triggers the initial draft on mount; AutoPlay runs the 6-step guided tour until user input."),
                new("InsertHandler / OnInsert / OnCopy", "Callbacks", "null", "Async InsertHandler (shows Inserting status) plus synchronous OnInsert and OnCopy hooks."),
                new("Labels", "ReplyDraftLabels", "Default", "Full localization table for every visible string, shortcut hint, and polite announcement."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ]);
    }

    private static AiPreview.Example<ReplyDraftMessage> BuildSupportMessage() =>
        AiPreview.Capture<ReplyDraftMessage>(new(
        "Jordan Patel",
        "Webhook retries spiking after v2.8 deploy",
        "Hi support, our EU-West billing webhooks started returning 502s around 09:40 UTC right after we rolled out v2.8.\n\nCould you check if the regional ingress edge is throttling our retry burst?",
        "jordan@northstar.io",
        "09:48 UTC")
    {
        To = "Enterprise Support",
    });

    private static string BuildSupportDraft(string intentId, ReplyDraftTone tone, ReplyDraftLength length)
    {
        string greeting = tone switch
        {
            ReplyDraftTone.Formal => "Dear Jordan,",
            ReplyDraftTone.Concise => "Jordan,",
            _ => "Hi Jordan,",
        };
        string core = intentId switch
        {
            "credit" => "We confirmed the brief EU-West ingress spike at 09:40 UTC and have queued a service credit for the affected webhook window.",
            "call" => "We are reviewing the EU-West ingress logs from 09:40 UTC now and would be glad to jump on a 15-minute call to walk through the findings.",
            _ => "Thanks for flagging this — our on-call engineer is inspecting the EU-West ingress telemetry around 09:40 UTC right now.",
        };
        string extra = length switch
        {
            ReplyDraftLength.Short => string.Empty,
            ReplyDraftLength.Long => " We have temporarily raised your retry burst quota so queued billing events drain cleanly, and we will follow up with a full incident summary within 30 minutes.",
            _ => " We will share an update as soon as the edge logs finish indexing.",
        };
        string signoff = tone switch
        {
            ReplyDraftTone.Formal => "\n\nKind regards,\nArc Support",
            ReplyDraftTone.Concise => string.Empty,
            _ => "\n\nBest,\nArc Support",
        };
        return greeting + " " + core + extra + signoff;
    }

    private static string BuildCode(IReadOnlyDictionary<string, object> values)
    {
        string preset = KnobString(values, "Preset", "DesignReview");
        string tone = KnobString(values, "Tone", "Friendly");
        string length = KnobString(values, "Length", "Medium");
        bool autoStart = KnobBool(values, "AutoStart", true);
        bool autoPlay = KnobBool(values, "AutoPlay", false);
        bool showCopy = KnobBool(values, "ShowCopyButton", true);
        string motion = KnobString(values, "Motion", "Full");

        var sb = new StringBuilder();
        sb.AppendLine("new ReplyDraft");
        sb.AppendLine("{");
        if (preset == "Simulation")
        {
            sb.AppendLine("    Simulation = ReplyDraftSimulation.CreateDefault(),");
        }
        else if (preset == "CustomerSupport")
        {
            sb.AppendLine($"    Message = {BuildSupportMessage().Code},");
            sb.AppendLine("    Suggestions = [new(\"investigate\", \"Investigating now\"), new(\"credit\", \"Apply credit\"), new(\"call\", \"Schedule call\")],");
            sb.AppendLine("    ModelName = \"Arc Support\",");
        }
        if (tone != "Friendly") sb.AppendLine($"    Tone = ReplyDraftTone.{tone},");
        if (length != "Medium") sb.AppendLine($"    Length = ReplyDraftLength.{length},");
        if (!autoStart) sb.AppendLine("    AutoStart = false,");
        if (autoPlay) sb.AppendLine("    AutoPlay = true,");
        if (!showCopy) sb.AppendLine("    ShowCopyButton = false,");
        if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
        sb.Append("};");
        return sb.ToString();
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback) =>
        values.TryGetValue(key, out var raw) && raw is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback) =>
        values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static ReplyDraftTone ParseTone(string value) => value switch
    {
        "Concise" => ReplyDraftTone.Concise,
        "Formal" => ReplyDraftTone.Formal,
        _ => ReplyDraftTone.Friendly,
    };

    private static ReplyDraftLength ParseLength(string value) => value switch
    {
        "Short" => ReplyDraftLength.Short,
        "Long" => ReplyDraftLength.Long,
        _ => ReplyDraftLength.Medium,
    };

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
