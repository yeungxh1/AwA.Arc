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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="SourceCards"/> and
/// <see cref="SourceCitation"/>, overriding <c>"source-cards"</c> and its <c>special-ai-creative-code</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class SourceCardsDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("source-cards", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-creative-code",
            "SourceCards",
            new SpecialDemoItem(
                "SourceCards",
                "1:1 Arc grounded AI citation cards & inline SourceCitation pills: shimmering status line, rolling tabular counts, pulsing skeleton slots, overlapping ringed favicon stack (+N more), hover/focus preview cards, and live SourceCardsSimulation replay.",
                static () => new WebhookSources()));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "SourceCards",
            [
                new PlaygroundKnob(
                    "Status",
                    PlaygroundKnobKind.Choice,
                    "Done",
                    Group: "State",
                    Choices:
                    [
                        new("Done", "Done (6 sources · 2.1s)"),
                        new("Searching", "Searching (3 of 6 + Skeletons)"),
                        new("Error", "Error (Partial + Retry)"),
                        new("Empty", "Empty (No sources found)"),
                    ]),
                new PlaygroundKnob(
                    "Max",
                    PlaygroundKnobKind.Choice,
                    "3",
                    Group: "Layout",
                    Choices:
                    [
                        new("2", "2 (+4 stack)"),
                        new("3", "3 (+3 stack)"),
                        new("4", "4 (+2 stack)"),
                    ]),
                new PlaygroundKnob("IsExpanded", PlaygroundKnobKind.Switch, false, Group: "Layout"),
                new PlaygroundKnob("IsStatusVisible", PlaygroundKnobKind.Switch, true, Group: "Layout"),
                new PlaygroundKnob("AllowsRetry", PlaygroundKnobKind.Switch, true, Group: "Actions"),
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
                string statusStr = KnobString(values, "Status", "Done");
                int max = int.TryParse(KnobString(values, "Max", "3"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int m) ? m : 3;
                bool expanded = KnobBool(values, "IsExpanded", false);
                bool statusVisible = KnobBool(values, "IsStatusVisible", true);
                bool allowsRetry = KnobBool(values, "AllowsRetry", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                IReadOnlyList<SourceCardsSource> sources = statusStr switch
                {
                    "Searching" => SampleSources[..3],
                    "Error" => SampleSources[..2],
                    "Empty" => Array.Empty<SourceCardsSource>(),
                    _ => SampleSources,
                };
                var status = statusStr switch
                {
                    "Searching" => SourceCardsStatus.Searching,
                    "Error" => SourceCardsStatus.Error,
                    _ => SourceCardsStatus.Done,
                };

                return new Div
                {
                    Class = "w-full max-w-[680px] py-2",
                    Children =
                    [
                        new SourceCards
                        {
                            Key = FormattableString.Invariant($"sc-pg-{statusStr}-{max}-{expanded}-{statusVisible}-{allowsRetry}-{motion}"),
                            Sources = sources,
                            Status = status,
                            Total = status == SourceCardsStatus.Searching ? 6 : null,
                            Query = status is SourceCardsStatus.Searching || statusStr == "Empty"
                                ? "webhook signature verification"
                                : null,
                            Duration = status == SourceCardsStatus.Done && sources.Count > 0
                                ? TimeSpan.FromMilliseconds(2100)
                                : null,
                            ErrorText = status == SourceCardsStatus.Error
                                ? "The search provider timed out after 8s."
                                : null,
                            Max = max,
                            IsExpanded = expanded,
                            IsStatusVisible = statusVisible,
                            AllowsRetry = allowsRetry,
                            MotionLevelOverride = motion,
                            Content = statusStr == "Done" ? BuildCitedAnswerNode().Value : null,
                        },
                    ],
                };
            },
            values =>
            {
                string statusStr = KnobString(values, "Status", "Done");
                string maxStr = KnobString(values, "Max", "3");
                bool expanded = KnobBool(values, "IsExpanded", false);
                bool statusVisible = KnobBool(values, "IsStatusVisible", true);
                bool allowsRetry = KnobBool(values, "AllowsRetry", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new SourceCards");
                sb.AppendLine("{");
                string sources = statusStr switch
                {
                    "Empty" => "[]",
                    "Error" => $"((SourceCardsSource[]){SampleData.Code})[..2]",
                    "Searching" => $"((SourceCardsSource[]){SampleData.Code})[..3]",
                    _ => SampleData.Code,
                };
                sb.AppendLine($"    Sources = {sources},");
                if (statusStr == "Empty") sb.AppendLine("    Query = \"webhook signature verification\",");
                if (statusStr == "Searching")
                {
                    sb.AppendLine("    Status = SourceCardsStatus.Searching,");
                    sb.AppendLine("    Total = 6,");
                    sb.AppendLine("    Query = \"webhook signature verification\",");
                }
                else if (statusStr == "Error")
                {
                    sb.AppendLine("    Status = SourceCardsStatus.Error,");
                    sb.AppendLine("    ErrorText = \"The search provider timed out after 8s.\",");
                }
                else if (statusStr == "Done")
                {
                    sb.AppendLine("    Duration = TimeSpan.FromMilliseconds(2100),");
                    sb.AppendLine($"    Content = {BuildCitedAnswerNode().Code},");
                }
                if (maxStr != "3") sb.AppendLine($"    Max = {maxStr},");
                if (expanded) sb.AppendLine("    IsExpanded = true,");
                if (!statusVisible) sb.AppendLine("    IsStatusVisible = false,");
                if (allowsRetry) sb.AppendLine("    AllowsRetry = true,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Grounded AI answer with inline SourceCitation pills",
                    "Follow a simulated search, inspect the cited sources or switch to a timeout or empty result.",
                    _ => new WebhookSources(),
                    """
                    new SourceCards
                    {
                        Simulation = SourceCardsSimulation.CreateWebhook(),
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Live SourceCardsSimulation replay (Live / Error / Empty)",
                    "Watches sources stream into reserved pulsing skeleton slots under 'Searching 3 of 6', finishes with rolling count & duration, streams the cited answer word-by-word with interactive SourceCitation chips, tours two citations (opening the stack), and loops until you interact.",
                    _ => new LiveSimulationDemo(),
                    """
                    new SourceCards
                    {
                        Simulation = SourceCardsSimulation.CreateDefault(SourceCardsScenario.Live),
                    };
                    """),
                new ComponentDemoSection(
                    "Searching, Error with partial results, Empty & Narrow (< 540px)",
                    "All official lifecycle states: shimmering 'Searching' with synchronized 1.6s pulsing reserved slots, Error keeping arrived sources with Retry, Empty ('No sources found') with Search again, and automatic 2-column responsive layout below 540px.",
                    _ => new Div
                    {
                        Class = "flex w-full flex-col items-center gap-6 py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full max-w-[680px]",
                                Children =
                                [
                                    new SourceCards
                                    {
                                        Sources = SampleSources[..2],
                                        Status = SourceCardsStatus.Searching,
                                        Total = 6,
                                        Query = "webhook signature verification",
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "w-full max-w-[680px]",
                                Children =
                                [
                                    new SourceCards
                                    {
                                        Sources = SampleSources[..2],
                                        Status = SourceCardsStatus.Error,
                                        ErrorText = "The search provider timed out after 8s.",
                                        AllowsRetry = true,
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "w-full max-w-[680px]",
                                Children =
                                [
                                    new SourceCards
                                    {
                                        Sources = Array.Empty<SourceCardsSource>(),
                                        Status = SourceCardsStatus.Done,
                                        Query = "webhook retries on the moon",
                                        AllowsRetry = true,
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "w-full max-w-[420px] rounded-panel border border-border-subtle p-3",
                                Children =
                                [
                                    new SourceCards
                                    {
                                        Sources = SampleSources,
                                        Duration = TimeSpan.FromMilliseconds(1800),
                                    },
                                ],
                            },
                        ],
                    },
                    $$"""
                    new SourceCards
                    {
                        Sources = ((SourceCardsSource[]){{SampleData.Code}})[..2],
                        Status = SourceCardsStatus.Searching,
                        Total = 6,
                        Query = "webhook signature verification",
                    };
                    """),
            ],
            [
                new("Sources", "IReadOnlyList<SourceCardsSource>?", "Default showcase", "Cited sources in 1-based citation order. Supports ObservableCollection/INotifyCollectionChanged for live streaming arrivals. Assign null or empty for 'No sources found'."),
                new("Status", "SourceCardsStatus", "Done (Ready)", "Retrieval state: Searching (spinner + shimmering word + rolling count + pulsing skeletons), Done/Ready, or Error (keeps arrived sources + Retry)."),
                new("Total / Query / Duration", "int? / string? / TimeSpan?", "null", "Expected total sources during Searching ('3 of 7'), muted query detail, and elapsed search duration ('· 2.1s')."),
                new("Max / IsExpanded", "int / bool", "3 / false", "Maximum cards shown before collapsing overflow into the overlapping ringed favicon stack (+N more); grid uses Max + 1 columns >= 540px and 2 columns below 540px."),
                new("Highlighted / HighlightSource(int)", "int? / method", "null", "1-based highlighted source number. Inline SourceCitation presses highlight the card for 2.6s and auto-expand the stack when hidden."),
                new("Content", "Node?", "null", "Optional AI answer placed between status line and grid; inline SourceCitation chips inside automatically register via component context."),
                new("Simulation", "SourceCardsSimulation?", "null", "Self-playing search, streaming answer with inline citations, citation tours, and loop replay (Live / Error / Empty) while Sources is null."),
                new("Labels", "SourceCardsLabels", "Default", "Full localization table for status words, counts, durations, buttons, accessible names, and polite screen-reader announcements."),
                new("AllowsRetry / ErrorText / OpensLinks", "bool / string? / bool", "false / null / true", "Controls Retry / Search again visibility, error detail text, and link-opening accessible hints."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ],
            Guidance: "Place SourceCards directly beneath a grounded AI answer (or pass the answer into Content with inline SourceCitation pills) so readers can verify claims via linked highlights, hover/focus passage previews, and overlapping overflow stacks.");
    }

    private sealed partial class WebhookSources : Component
    {
        private readonly State<int> _scenario = new(0);
        private readonly Ref<Element> _panel = new();
        private bool _compact;
        private string Padding => _compact ? "8px 0" : "24px 24px 16px";

        private void Resize(float width)
        {
            _compact = width < 360;
            _panel.Current?.SetStyleOverride("padding", Padding);
        }

        protected override Node Build()
        {
            int selected = _scenario.Value;
            var simulation = SourceCardsSimulation.CreateWebhook((SourceCardsScenario)selected);
            string question = selected == 2
                ? "Where is the changelog for our internal billing-sync service?"
                : "Why does my Stripe webhook fail signature verification in a Next.js route handler?";
            return new Div
            {
                Class = "relative flex w-full min-w-0 flex-col items-center gap-4",
                Children =
                [
                    AiPreview.WidthProbe(Resize),
                    AiPreview.Tabs(["Live", "Failed", "No results"], selected, i => _scenario.Value = i, "Search scenario"),
                    new Div
                    {
                        Key = selected,
                        Ref = _panel,
                        Style = "padding:" + Padding,
                        Class = "flex w-full min-w-0 flex-col gap-3 rounded-[20px] border border-border bg-surface",
                        Children =
                        [
                            new UIText(question) { Class = "text-[13px] font-medium leading-[19px]" },
                            new SourceCards
                            {
                                Simulation = simulation,
                                OnOpenSource = (source, _) => AiPreview.OpenSource(Platform, source.Url),
                                Labels = new SourceCardsLabels { ShowAll = "Show all 7", ShowLess = "Show fewer" },
                                OnRetry = () => _scenario.Value = 0,
                            },
                            new UIText("Simulated search") { Class = "text-xs leading-[18px] text-secondary" },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class LiveSimulationDemo : Component
    {
        private readonly State<SourceCardsScenario> _scenario = new(SourceCardsScenario.Live);
        private readonly State<int> _runId = new(0);

        protected override Node Build()
        {
            var scenario = _scenario.Value;
            int runId = _runId.Value;

            return new Div
            {
                Class = "flex w-full max-w-[680px] flex-col gap-3 py-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-1.5",
                        Children =
                        [
                            ScenarioPill("Live replay", SourceCardsScenario.Live, scenario),
                            ScenarioPill("Error after 2", SourceCardsScenario.Error, scenario),
                            ScenarioPill("Empty result", SourceCardsScenario.Empty, scenario),
                            new UIButton
                            {
                                Class = "ml-auto inline-flex h-7 cursor-pointer items-center gap-1.5 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground",
                                OnClick = _ => _runId.Value = _runId.Peek() + 1,
                                Children = [new UIText("Replay")],
                            },
                        ],
                    },
                    new SourceCards
                    {
                        Key = FormattableString.Invariant($"sc-sim-{scenario}-{runId}"),
                        Simulation = SourceCardsSimulation.CreateDefault(scenario),
                    },
                ],
            };
        }

        private Node ScenarioPill(string label, SourceCardsScenario value, SourceCardsScenario active)
        {
            bool selected = value == active;
            var btn = new UIButton
            {
                Class = selected
                    ? "inline-flex h-7 cursor-pointer items-center rounded-pill border border-accent bg-accent px-3 text-xs font-medium text-accent-foreground"
                    : "inline-flex h-7 cursor-pointer items-center rounded-pill border border-border bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground",
                OnClick = _ =>
                {
                    _scenario.Value = value;
                    _runId.Value = _runId.Peek() + 1;
                },
                Children = [new UIText(label)],
            };
            btn.Attributes["type"] = "button";
            return btn;
        }
    }

    private static AiPreview.Example<Node> BuildCitedAnswerNode() => AiPreview.Capture<Node>(new Div
    {
        Class = "flex flex-wrap items-baseline gap-y-0.5 text-sm leading-[22px] text-foreground",
        Children =
        [
            new AwAUI.UI.Text("Read the raw request body before parsing it "),
            new SourceCitation { Number = 1 },
            new SourceCitation { Number = 2 },
            new AwAUI.UI.Text(". Compare the HMAC digest in constant time "),
            new SourceCitation { Number = 3 },
            new SourceCitation { Number = 6 },
            new AwAUI.UI.Text(". Most mismatches come from middleware parsing JSON first "),
            new SourceCitation { Number = 4 },
            new AwAUI.UI.Text("; disable auto-parsing on the webhook route "),
            new SourceCitation { Number = 5 },
            new AwAUI.UI.Text("."),
        ],
    });

    private static SourceCardsSource[] SampleSources => SampleData.Value;

    private static readonly AiPreview.Example<SourceCardsSource[]> SampleData =
        AiPreview.Capture<SourceCardsSource[]>([
        new(
            "Verify webhook signatures",
            "https://docs.ledgerpay.dev/webhooks/signatures",
            "Ledgerpay Docs",
            "Compute an HMAC-SHA256 digest over the exact raw request bytes before any middleware parses or normalizes JSON whitespace.",
            "Oct 9, 2026")
        {
            Id = "ledgerpay-webhooks",
            Icon = ArcIcons.ShieldCheck,
            Relevance = 0.98,
        },
        new(
            "Request: text() method — Web APIs",
            "https://webref.dev/api/request/text",
            "WebRef",
            "Calling request.text() reads the stream as UTF-8 without mutating key ordering, making it safe for cryptographic signature checks.",
            "Sep 28, 2026")
        {
            Id = "webref-request-text",
            Icon = ArcIcons.BookOpen,
            Relevance = 0.95,
        },
        new(
            "Constant-time comparison in .NET & JS",
            "https://cryptonotes.io/posts/constant-time-compare",
            "CryptoNotes",
            "Use CryptographicOperations.FixedTimeEquals or timingSafeEqual so response latency never leaks matching prefix bytes.",
            "Sep 14, 2026")
        {
            Id = "cryptonotes-compare",
            Icon = ArcIcons.Lock,
            Relevance = 0.93,
        },
        new(
            "Why does my webhook HMAC never match in production?",
            "https://devanswers.net/q/webhook-hmac-mismatch",
            "DevAnswers",
            "Re-serializing a parsed body alters floating-point formatting and escaped unicode characters, invalidating the upstream digest.",
            "Aug 30, 2026")
        {
            Id = "devanswers-mismatch",
            Relevance = 0.89,
        },
        new(
            "Preserving raw request bodies in edge functions",
            "https://edgehost.app/docs/raw-body",
            "Edgehost Docs",
            "Disable automatic body parsing on the webhook route handler so the worker passes the original byte buffer directly to the verifier.",
            "Oct 2, 2026")
        {
            Id = "edgehost-raw-body",
            Icon = ArcIcons.Zap,
            Relevance = 0.91,
        },
        new(
            "HMAC — Keyed-Hash Message Authentication Code",
            "https://wikiref.org/wiki/HMAC",
            "WikiRef",
            "HMAC combines a cryptographic hash function with a secret key and is resistant to length-extension attacks when verified in constant time.",
            "Jul 19, 2026")
        {
            Id = "wikiref-hmac",
            Relevance = 0.86,
        },
    ]);

    private static string KnobString(IReadOnlyDictionary<string, object> values, string name, string fallback)
        => values.TryGetValue(name, out var v) && v is not null ? v.ToString() ?? fallback : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string name, bool fallback)
        => values.TryGetValue(name, out var v) && v is bool b ? b : fallback;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
