using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="ResponseFeedback"/>
/// and <see cref="FeedbackActions"/>, overriding <c>"response-feedback"</c> and its
/// <c>special-ai-chat-assist</c> item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class ResponseFeedbackDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("response-feedback", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-chat-assist",
            "ResponseFeedback",
            new SpecialDemoItem(
                "ResponseFeedback",
                "1:1 Arc AI response feedback card & standalone FeedbackActions bar: Copy → Check spring morph, 0.94 press-scale thumbs with 160 ms fill crossfade, bounce-free 0.24 s spring-height reason/comment drawer, 280 ms stroke-draw thank-you confirmation & Undo — with 0 per-frame DOM rebuilds.",
                static () => new QueryExample()));
    }

    private sealed partial class QueryExample : Component
    {
        private readonly State<bool> _failNext = new(false);

        protected override Node Build()
        {
            var example = ResponseFeedback.CreateQueryExample();
            example.SimulateSendError = () =>
            {
                bool fail = _failNext.Value;
                _failNext.Value = false;
                return fail;
            };
            return new Div
            {
                Class = "flex w-full min-w-0 flex-col items-center gap-4",
                Children = [example, new ErrorToggle { Enabled = _failNext }],
            };
        }
    }

    private sealed partial class ErrorToggle : Component
    {
        public required State<bool> Enabled { get; init; }
        protected override Node Build() => AiPreview.Toggle("Simulate send error", Enabled.Value, enabled => Enabled.Value = enabled);
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "ResponseFeedback",
            [
                new PlaygroundKnob(
                    "Preset",
                    PlaygroundKnobKind.Choice,
                    "EdgeWorker",
                    Group: "Data",
                    Choices:
                    [
                        new("EdgeWorker", "Edge Worker Reply (Default)"),
                        new("CodeReview", "Code Review Assistant"),
                        new("StandaloneActions", "Standalone FeedbackActions"),
                    ]),
                new PlaygroundKnob("AllowsRegenerate", PlaygroundKnobKind.Switch, true, Group: "Actions"),
                new PlaygroundKnob("AllowsShare", PlaygroundKnobKind.Switch, false, Group: "Actions"),
                new PlaygroundKnob("AllowComment", PlaygroundKnobKind.Switch, true, Group: "Form"),
                new PlaygroundKnob("AllowUndo", PlaygroundKnobKind.Switch, true, Group: "Form"),
                new PlaygroundKnob("RequireSelection", PlaygroundKnobKind.Switch, false, Group: "Form"),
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
                string preset = KnobString(values, "Preset", "EdgeWorker");
                bool allowsRegen = KnobBool(values, "AllowsRegenerate", true);
                bool allowsShare = KnobBool(values, "AllowsShare", false);
                bool allowComment = KnobBool(values, "AllowComment", true);
                bool allowUndo = KnobBool(values, "AllowUndo", true);
                bool requireSelection = KnobBool(values, "RequireSelection", false);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                string key = FormattableString.Invariant(
                    $"rf-pg-{preset}-{allowsRegen}-{allowsShare}-{allowComment}-{allowUndo}-{requireSelection}-{motion}");

                if (preset == "StandaloneActions")
                {
                    return new Div
                    {
                        Key = key,
                        Class = "w-full max-w-[520px] rounded-[16px] border border-border bg-surface p-4",
                        Children =
                        [
                            new UIText("Embed FeedbackActions directly underneath any custom message row.")
                            {
                                Class = "mb-2 text-[13px] leading-[22px] text-foreground",
                            },
                            new FeedbackActions
                            {
                                MessageId = "msg-standalone-1",
                                AllowComment = allowComment,
                                AllowUndo = allowUndo,
                                RequireSelectionToSubmit = requireSelection,
                                MotionLevelOverride = motion,
                                Trailing = new UIText("142 tok · 0.6s") { Class = "text-xs text-muted" },
                            },
                        ],
                    };
                }

                if (preset == "CodeReview")
                {
                    return new ResponseFeedback
                    {
                        Key = key,
                        MessageId = "msg-review-7",
                        ModelName = "Arc Code Reviewer",
                        PromptText = "Why is our NativeAOT binary retaining the reflection serializer?",
                        ReplyText = "A generic JsonSerializer.Serialize<T> call in TelemetryExporter is missing the source-generated JsonTypeInfo overload. Pass TelemetryJsonContext.Default.MetricBatch to drop ~1.8 MB from the trimmed image.",
                        AllowsRegenerate = allowsRegen,
                        AllowsShare = allowsShare,
                        AllowComment = allowComment,
                        AllowUndo = allowUndo,
                        RequireSelectionToSubmit = requireSelection,
                        MotionLevelOverride = motion,
                        Trailing = new UIText("Just now") { Class = "text-xs text-muted" },
                    };
                }

                return new ResponseFeedback
                {
                    Key = key,
                    AllowsRegenerate = allowsRegen,
                    AllowsShare = allowsShare,
                    AllowComment = allowComment,
                    AllowUndo = allowUndo,
                    RequireSelectionToSubmit = requireSelection,
                    MotionLevelOverride = motion,
                };
            },
            BuildCode);

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Playground",
                    "Rate a reply, choose reasons, submit details or try a simulated send failure.",
                    _ => new QueryExample(),
                    """
                    ResponseFeedback.CreateQueryExample();
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Standalone FeedbackActions Bar",
                    "Use FeedbackActions directly inside your own chat bubble layout with optional Trailing metadata (timestamps, token counts) and zero extra chrome.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full max-w-[520px] rounded-[16px] border border-border bg-surface p-4",
                                Children =
                                [
                                    new UIText("We enabled HTTP/3 QUIC on the APAC edge POPs; p99 TTFB dropped from 184 ms to 62 ms.")
                                    {
                                        Class = "mb-2 text-[13px] leading-[22px] text-foreground",
                                    },
                                    new FeedbackActions
                                    {
                                        MessageId = "msg-edge-9",
                                        Trailing = new UIText("09:42 · 86 tok") { Class = "text-xs text-muted" },
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new FeedbackActions
                    {
                        MessageId = "msg-edge-9",
                        Trailing = new Text("09:42 · 86 tok") { Class = "text-xs text-muted" },
                    };
                    """),
                new ComponentDemoSection(
                    "Async Persistence & Retry Recovery",
                    "Wire FeedbackHandler to persist both Rating and Details stages. If the first details request fails, the drawer stays open with an inline alert and switches Submit to Try again.",
                    _ =>
                    {
                        int detailsAttempts = 0;
                        return new Div
                        {
                            Class = "flex w-full justify-center py-2",
                            Children =
                            [
                                new ResponseFeedback
                                {
                                    MessageId = "msg-retry-1",
                                    ModelName = "Arc Assistant",
                                    PromptText = "Summarize the Q3 reliability retro in one sentence.",
                                    ReplyText = "Moving health probes off the shared worker pool eliminated cascading timeouts across all three regional clusters.",
                                    FeedbackHandler = async (submission, ct) =>
                                    {
                                        await Task.Delay(260, ct);
                                        if (submission.Stage == FeedbackStage.Details && Interlocked.Increment(ref detailsAttempts) == 1)
                                        {
                                            throw new InvalidOperationException("Simulated transient network error.");
                                        }
                                    },
                                },
                            ],
                        };
                    },
                    """
                    Node BuildExample()
                    {
                        int attempts = 0;
                        return new ResponseFeedback
                        {
                            MessageId = "msg-retry-1",
                            FeedbackHandler = async (submission, ct) =>
                            {
                                await Task.Delay(600, ct);
                                if (++attempts == 1) throw new InvalidOperationException("Connection lost. Please retry.");
                            },
                        };
                    }
                    """),
            ],
            [
                new("MessageId", "string?", "\"msg-42\"", "Message identifier echoed on every FeedbackSubmission payload."),
                new("ModelName / ModelMark", "string / SvgDocument?", "\"Arc Assistant\" / Sparkles", "Model header label and 16 px stroked glyph."),
                new("PromptText / ReplyText", "string? / string", "Default sample", "Optional right-aligned user prompt bubble and assistant reply body."),
                new("AllowsRegenerate / AllowsShare / ShowCopyButton", "bool", "true / false / true", "Toggle leading Copy → Check morph, Regenerate spin, and Share row actions."),
                new("NegativeReasons / PositiveReasons", "IReadOnlyList<string>?", "5 / 4 defaults", "Reason chip lists for thumbs down and thumbs up panels. Empty positive list skips the positive drawer."),
                new("AllowComment / CommentPlaceholder / CommentMaxLength", "bool / string / int", "true / \"Add details (optional)\" / 1000", "Controls the optional note textarea shown after thumbs down (selecting \"Other\" swaps placeholder)."),
                new("FeedbackHandler", "Func<FeedbackSubmission, CancellationToken, Task>?", "null (simulated)", "Async persistence callback for both FeedbackStage.Rating and FeedbackStage.Details with cancellation & inline retry."),
                new("ThanksMessage / ThanksDuration / AllowUndo", "string? / TimeSpan / bool", "null / 1.6s / true", "Configures the 280 ms stroke-draw thank-you confirmation, auto-fold duration, and Undo button."),
                new("IsRatingEnabled / RequireSelectionToSubmit", "bool", "true / false", "Disable thumbs while streaming, or require at least one chip/comment before submitting."),
                new("Labels", "ResponseFeedbackLabels", "Default", "Complete localization table for visible labels, placeholders, errors, and polite live announcements."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ]);
    }

    private static string BuildCode(IReadOnlyDictionary<string, object> values)
    {
        string preset = KnobString(values, "Preset", "EdgeWorker");
        bool allowsRegen = KnobBool(values, "AllowsRegenerate", true);
        bool allowsShare = KnobBool(values, "AllowsShare", false);
        bool allowComment = KnobBool(values, "AllowComment", true);
        bool allowUndo = KnobBool(values, "AllowUndo", true);
        bool requireSelection = KnobBool(values, "RequireSelection", false);
        string motion = KnobString(values, "Motion", "Full");

        var sb = new StringBuilder();

        if (preset == "StandaloneActions")
        {
            sb.AppendLine("new FeedbackActions");
            sb.AppendLine("{");
            sb.AppendLine("    MessageId = \"msg-standalone-1\",");
            if (!allowComment) sb.AppendLine("    AllowComment = false,");
            if (!allowUndo) sb.AppendLine("    AllowUndo = false,");
            if (requireSelection) sb.AppendLine("    RequireSelectionToSubmit = true,");
            if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
            sb.Append("};");
            return sb.ToString();
        }

        sb.AppendLine("new ResponseFeedback");
        sb.AppendLine("{");
        if (preset == "CodeReview")
        {
            sb.AppendLine("    MessageId = \"msg-review-7\",");
            sb.AppendLine("    ModelName = \"Arc Code Reviewer\",");
        }
        if (!allowsRegen) sb.AppendLine("    AllowsRegenerate = false,");
        if (allowsShare) sb.AppendLine("    AllowsShare = true,");
        if (!allowComment) sb.AppendLine("    AllowComment = false,");
        if (!allowUndo) sb.AppendLine("    AllowUndo = false,");
        if (requireSelection) sb.AppendLine("    RequireSelectionToSubmit = true,");
        if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
        sb.Append("};");
        return sb.ToString();
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback) =>
        values.TryGetValue(key, out var raw) && raw is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback) =>
        values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
