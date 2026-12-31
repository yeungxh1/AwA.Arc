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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="ToolCall"/> and
/// <see cref="ToolCallGroup"/>, overriding <c>"tool-call"</c> and its <c>special-ai-agents</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class ToolCallDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("tool-call", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-agents",
            "ToolCall",
            new SpecialDemoItem(
                "ToolCall",
                "1:1 Arc agent tool invocation card & ToolCallGroup: shimmering running title, 450°/s spinner & 330 ms check draw-in, syntax-tinted foldable JSON/List/Table/Text outputs, morphing Copy → Check buttons, Allow/Deny/Retry actions, overlapping ToolCallMarkStack, and live ToolCallSimulation replay.",
                static () => new LiveToolCallGroupDemo { Release = true }));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "ToolCall",
            [
                new PlaygroundKnob(
                    "Status",
                    PlaygroundKnobKind.Choice,
                    "Approval",
                    Group: "State",
                    Choices:
                    [
                        new("Approval", "Approval (Allow / Deny)"),
                        new("Running", "Running (Shimmer + Spinner)"),
                        new("Success", "Success (Check + Output)"),
                        new("Error", "Error (Reason + Retry)"),
                        new("Denied", "Denied (Muted)"),
                        new("Empty", "Empty (No tool call)"),
                    ]),
                new PlaygroundKnob(
                    "OutputKind",
                    PlaygroundKnobKind.Choice,
                    "Json",
                    Group: "Payload",
                    Choices:
                    [
                        new("Json", "Tinted JSON"),
                        new("LongJson", "Foldable JSON (> 10 lines)"),
                        new("List", "Foldable List (> 5 rows)"),
                        new("Table", "Foldable Table (> 5 rows)"),
                        new("Text", "Plain Text"),
                    ]),
                new PlaygroundKnob("DefaultExpanded", PlaygroundKnobKind.Switch, true, Group: "Layout"),
                new PlaygroundKnob("ShowLiveDuration", PlaygroundKnobKind.Switch, true, Group: "Telemetry"),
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
                string statusStr = KnobString(values, "Status", "Approval");
                string outputKind = KnobString(values, "OutputKind", "Json");
                bool expanded = KnobBool(values, "DefaultExpanded", true);
                bool liveDuration = KnobBool(values, "ShowLiveDuration", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                if (statusStr == "Empty")
                {
                    return new ToolCall
                    {
                        Key = FormattableString.Invariant($"tc-pg-empty-{motion}"),
                        Item = null,
                        MotionLevelOverride = motion,
                    };
                }

                var status = ParseStatus(statusStr);
                var item = BuildSampleItem(status, outputKind);
                return new ToolCall
                {
                    Key = FormattableString.Invariant($"tc-pg-{statusStr}-{outputKind}-{expanded}-{liveDuration}-{motion}"),
                    Item = item,
                    DefaultExpanded = expanded,
                    ShowLiveDuration = liveDuration,
                    MotionLevelOverride = motion,
                };
            },
            values =>
            {
                string statusStr = KnobString(values, "Status", "Approval");
                bool expanded = KnobBool(values, "DefaultExpanded", true);
                bool liveDuration = KnobBool(values, "ShowLiveDuration", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new ToolCall");
                sb.AppendLine("{");
                string kind = KnobString(values, "OutputKind", "Json");
                string item = statusStr == "Empty" ? "null" : ItemCode(ParseStatus(statusStr), kind);
                sb.AppendLine($"    Item = {item},");
                if (!expanded) sb.AppendLine("    DefaultExpanded = false,");
                if (liveDuration) sb.AppendLine("    ShowLiveDuration = true,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive tool invocation card",
                    "Ported 1:1 from official TKCode.Arc onto retained DrawingSurfaces with 0 per-frame DOM rebuilds: shimmering running title (1.8 s 4.4 em bell band), 450°/s spinner & 330 ms check draw-in, smooth spring-height Input/Output disclosure, syntax-tinted foldable JSON/List/Table/Text outputs, morphing Copy → Check buttons (1.9 s hold), and Allow / Deny / Retry inline actions.",
                    _ => new LiveToolCallGroupDemo { Release = true },
                    """
                    new ToolCallGroup
                    {
                        Simulation = ToolCallSimulation.CreateRelease(),
                        AutoCollapse = true,
                        Class = "max-w-full",
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "ToolCallGroup with live ToolCallSimulation replay",
                    "Groups every tool call of an assistant turn into one quiet card with overlapping ToolCallMarkStack discs (up to 4, 20 px, 4 px overlap), shimmering 'Using N tools' header, staggered 20 ms row entrance, Retry on failure, Allow/Deny approval gate, and 450 ms AutoCollapse once settled.",
                    _ => new LiveToolCallGroupDemo(),
                    """
                    new ToolCallGroup
                    {
                        Simulation = ToolCallSimulation.CreateDefault(),
                        AutoCollapse = true,
                    };
                    """),
                new ComponentDemoSection(
                    "Structured outputs: List, Table, Tinted JSON & Error",
                    "Outputs automatically render as 32 px lead/title/tag lists (folded after 5 rows), 30 px tabular tables (folded after 5 rows), OKLab-tinted mono JSON (folded after 10 lines), or wrapped error diagnostics with one-click copy.",
                    _ => new Div
                    {
                        Class = "flex w-full flex-col items-center gap-3 py-2",
                        Children =
                        [
                            new ToolCall { Item = BuildSampleItem(ToolCallStatus.Running, "Json"), DefaultExpanded = false, ShowLiveDuration = true },
                            new ToolCall { Item = BuildSampleItem(ToolCallStatus.Success, "List"), DefaultExpanded = true },
                            new ToolCall { Item = BuildSampleItem(ToolCallStatus.Success, "Table"), DefaultExpanded = true },
                            new ToolCall { Item = BuildSampleItem(ToolCallStatus.Success, "LongJson"), DefaultExpanded = true },
                            new ToolCall { Item = BuildSampleItem(ToolCallStatus.Error, "Json"), DefaultExpanded = false },
                            new ToolCall { Item = BuildSampleItem(ToolCallStatus.Denied, "Text"), DefaultExpanded = false },
                        ],
                    },
                    $"new ToolCall {{ Item = {ItemCode(ToolCallStatus.Success, "LongJson")} }};"),
                new ComponentDemoSection(
                    "Compact (< 440 px) & Tight (< 370 px) responsive breakpoints",
                    "Below 440 px, action buttons stack cleanly beneath the reason line, body left inset tightens from 38 px to 12 px, and meta keeps only duration. Below 370 px, meta hides automatically with zero per-frame rebuilds.",
                    _ => new Div
                    {
                        Class = "flex w-full flex-col items-center gap-3 py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full max-w-[390px]",
                                Children = [new ToolCall { Item = BuildSampleItem(ToolCallStatus.Approval, "Json"), DefaultExpanded = false }],
                            },
                            new Div
                            {
                                Class = "w-full max-w-[330px]",
                                Children = [new ToolCall { Item = BuildSampleItem(ToolCallStatus.Success, "Text"), DefaultExpanded = false }],
                            },
                        ],
                    },
                    """
                    new Div { Class = "max-w-[390px]", Children = [new ToolCall { DefaultExpanded = false }] };
                    """),
            ],
            [
                new("Item", "ToolCallItem?", "Default showcase", "Tool invocation payload (Id, ToolName, ToolMark, Title, RunningTitle/ApprovalTitle/ErrorTitle, Status, Arguments, StructuredOutput, Message, Duration). Assign null explicitly for the empty state."),
                new("DefaultExpanded / IsExpanded", "bool / bool?", "true / null", "Initial or controlled Input/Output panel expansion state (flush group rows default to collapsed)."),
                new("IsFlush", "bool", "false", "Drops the 16 px Surface frame for seamless placement inside ToolCallGroup."),
                new("ShowLiveDuration", "bool", "false", "Renders a live tabular elapsed duration timer while Running with 0 DOM rebuilds."),
                new("OutputTemplate", "Func<ToolCallItem, Node?>?", "null", "Custom result renderer for the Output well; returns null to fall back to built-in List/Table/JSON/Text views."),
                new("Labels", "ToolCallLabels", "Default", "Full localization table for headings, copy prompts, fold labels, buttons, durations, group headers, and screen-reader announcements."),
                new("OnApprove / OnDeny / OnRetry", "Action<ToolCallItem>?", "null", "Interactive callbacks for Approval Allow/Deny and Error Retry actions."),
                new("ToolCallGroup.Simulation", "ToolCallSimulation?", "null", "Scripted multi-tool turn playback with exact 225 ms cadence, Retry/Approval pauses, and automatic lifecycle start/stop."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ],
            Guidance: "Use ToolCall for a single inspectable agent tool invocation, or wrap a turn's tool calls inside ToolCallGroup so overlapping tool marks, shimmering active status, staggered entrance, decision auto-open, and settled auto-collapse work together.");
    }

    private sealed partial class LiveToolCallGroupDemo : Component
    {
        public bool Release { get; init; }
        private ToolCallSimulation? _simulation;
        private readonly State<string> _note = new("");
        private readonly State<bool> _finished = new(false);

        private ToolCallSimulation NewRun()
        {
            var run = Release ? ToolCallSimulation.CreateRelease() : ToolCallSimulation.CreateDefault();
            run.Changed += OnChange;
            return run;
        }

        protected override void OnUnmount()
        {
            if (_simulation is null) return;
            _simulation.Changed -= OnChange;
            _simulation.Dispose();
            _simulation = null;
        }

        private void OnChange(object? sender, ToolCallSimulationEventArgs args)
        {
            _finished.Value = args.Phase == ToolCallSimulationPhase.Finished;
            if (Release)
            {
                _note.Value = args.Phase switch
                {
                    ToolCallSimulationPhase.CallFailed => "PostgreSQL timed out. Retry it to continue.",
                    ToolCallSimulationPhase.Allowed => "This preview simulates the post, so nothing was sent to Slack.",
                    ToolCallSimulationPhase.Finished => "Checkout bug #1284 and migration 0047 are blocking 2.8. "
                        + (_simulation!.WasDenied ? "Nothing posted." : "Simulated a post to #release."),
                    ToolCallSimulationPhase.Started => "",
                    _ => _note.Peek(),
                };
            }
            else
            {
                _note.Value = args.Phase switch
                {
                    ToolCallSimulationPhase.Started => "Agent turn started…",
                    ToolCallSimulationPhase.CallAppended => $"Running {args.Item?.ToolName} · {args.Item?.TitleFor(args.Item.Status)}",
                    ToolCallSimulationPhase.CallFailed => "Export failed. Click Retry to continue.",
                    ToolCallSimulationPhase.WaitingForApproval => "Slack needs approval. Click Allow or Deny.",
                    ToolCallSimulationPhase.Finished => "Turn settled — group auto-collapses after 450 ms unless touched.",
                    _ => _note.Peek(),
                };
            }
        }

        protected override Node Build()
        {
            var sim = _simulation ??= NewRun();
            var group = new ToolCallGroup { Simulation = sim, AutoCollapse = true, Class = "max-w-full" };
            if (!Release)
            {
                return new Div
                {
                    Class = "flex w-full flex-col items-center gap-3 py-2",
                    Children =
                    [
                        AiPreview.Action("Replay simulation", ArcIcons.RotateCcw, sim.Start),
                        new UIText(_note.Value) { Class = "text-xs text-muted" },
                        group,
                    ],
                };
            }

            var body = new Div
            {
                Class = "flex w-full min-w-0 max-w-[640px] flex-col items-start gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "mb-2 flex self-end rounded-[14px] bg-surface-muted px-3.5 py-2 text-[13px] leading-[19px]",
                        Children = [new UIText("What’s blocking 2.8?")],
                    },
                    new UIText("Checking issues and migrations.") { Class = "text-[13px] leading-5" },
                    group,
                ],
            };
            if (_finished.Value)
            {
                body.Children.Add(new AiPreview.Stream { Text = _note.Value });
                body.Children.Add(AiPreview.Action("Run again", ArcIcons.RotateCcw, sim.Start));
            }
            else
            {
                var live = new Span { Class = "sr-only", AriaLabel = _note.Value };
                live.Attributes["aria-live"] = "polite";
                body.Children.Add(live);
            }
            return body;
        }
    }

    private static string ItemCode(ToolCallStatus status, string kind)
    {
        var item = BuildSampleItem(status, kind);
        string message = item.Message is null ? "null" : $"\"{item.Message}\"";
        return $$"""
            new ToolCallItem(
                    "{{item.Id}}", "{{item.ToolName}}", "{{item.Title}}", ToolCallStatus.{{item.Status}},
                    [new("channel", "#finance-ops"), new("period", "2026-10"), new("include_deltas", "true")],
                    Message: {{message}}, DurationMs: {{item.DurationMs}})
                {
                    ToolMark = {{MarkFor(kind).Code}},
                    RunningTitle = "{{item.RunningTitle}}",
                    ApprovalTitle = "{{item.ApprovalTitle}}",
                    ErrorTitle = "{{item.ErrorTitle}}",
                    StructuredOutput = {{OutputFor(kind).Code}},
                }
            """;
    }

    private static AiPreview.Example<ToolCallOutput> OutputFor(string outputKind) => outputKind switch
    {
        "List" => AiPreview.Capture<ToolCallOutput>(new ToolCallListOutput(
        [
            new("#482", "Reconcile EMEA VAT accrual delta", "ready"),
            new("#487", "Verify Stripe payout batch #1194", "ready"),
            new("#491", "Confirm AWS reserved instance amortization", "ready"),
            new("#495", "Attach Q3 audit sign-off memo", "review"),
            new("#498", "Cross-check payroll FX conversion", "ready"),
            new("#502", "Archive superseded draft ledger", "low"),
            new("#507", "Validate deferred revenue schedule", "ready"),
        ])),
        "Table" => AiPreview.Capture<ToolCallOutput>(new ToolCallTableOutput(
            ["account", "booked_usd", "settled_usd", "delta_usd"],
            [
                ["4010-rev", "184,220.00", "184,220.00", "0.00"],
                ["4020-usage", "42,910.50", "42,910.50", "0.00"],
                ["5100-cloud", "19,405.12", "19,405.12", "0.00"],
                ["5200-fx", "3,120.00", "3,120.00", "0.00"],
                ["6100-vat", "11,840.25", "11,840.25", "0.00"],
                ["6400-misc", "480.00", "480.00", "0.00"],
            ])),
        "LongJson" => AiPreview.Capture<ToolCallOutput>(ToolCallJsonOutput.Parse("""
            {
              "job_id": "exp_2026_10_final",
              "status": "verified",
              "reconciled": true,
              "items_checked": 4,
              "delta_usd": 0,
              "currency": "USD",
              "signed_by": "close-bot",
              "artifacts": {
                "csv": "s3://finance-close/2026-10/summary.csv",
                "pdf": "s3://finance-close/2026-10/close-pack.pdf"
              },
              "checksum_sha256": "9f86d081884c7d659a2feaa0c55ad015",
              "verified_at": "2026-10-31T21:14:09Z",
              "warnings": null
            }
            """)),
        "Text" => AiPreview.Capture<ToolCallOutput>(new ToolCallTextOutput("Posted monthly close 2026-10 summary to #finance-ops.\nAll 4 reconciled items balanced with $0.00 delta.")),
        _ => AiPreview.Capture<ToolCallOutput>(ToolCallJsonOutput.Parse("""
            {
              "posted": true,
              "channel": "#finance-ops",
              "items": 4,
              "delta_usd": 0,
              "warnings": null
            }
            """)),
    };

    private static AiPreview.Example<AwAUI.Svg.SvgDocument> MarkFor(string outputKind) => outputKind switch
    {
        "List" => AiPreview.Capture(ArcIcons.Search),
        "Table" => AiPreview.Capture(ArcIcons.Database),
        "LongJson" => AiPreview.Capture(ArcIcons.Terminal),
        _ => AiPreview.Capture(ArcIcons.Send),
    };

    private static ToolCallItem BuildSampleItem(ToolCallStatus status, string outputKind)
    {
        string toolName = outputKind switch
        {
            "List" => "Search",
            "Table" => "Postgres",
            "LongJson" => "Export",
            _ => "Slack",
        };

        return new ToolCallItem(
            $"demo-{status}-{outputKind}",
            toolName,
            outputKind switch
            {
                "List" => "Searched tickets in finance/close",
                "Table" => "Queried ledger_deltas for 2026-10",
                "LongJson" => "Fetched close export job snapshot",
                _ => "Posted monthly close summary to #finance-ops",
            },
            status,
            [
                new("channel", "#finance-ops"),
                new("period", "2026-10"),
                new("include_deltas", "true"),
            ],
            Summary: null,
            Message: status == ToolCallStatus.Error
                ? "Upstream export worker timed out after 5s (504 Gateway Timeout)."
                : status == ToolCallStatus.Approval
                    ? "This tool will post a message visible to 18 workspace members."
                    : null,
            Output: null,
            DurationMs: 640)
        {
            ToolMark = MarkFor(outputKind).Value,
            RunningTitle = outputKind switch
            {
                "List" => "Searching tickets in finance/close",
                "Table" => "Querying ledger_deltas for 2026-10",
                "LongJson" => "Fetching close export job snapshot",
                _ => "Posting monthly close summary to #finance-ops",
            },
            ApprovalTitle = "Post monthly close summary to #finance-ops",
            ErrorTitle = "Could not read the export job snapshot",
            StructuredOutput = OutputFor(outputKind).Value,
        };
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string name, string fallback)
        => values.TryGetValue(name, out var v) && v is not null ? v.ToString() ?? fallback : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string name, bool fallback)
        => values.TryGetValue(name, out var v) && v is bool b ? b : fallback;

    private static ToolCallStatus ParseStatus(string value) => value switch
    {
        "Running" => ToolCallStatus.Running,
        "Success" => ToolCallStatus.Success,
        "Error" => ToolCallStatus.Error,
        "Denied" => ToolCallStatus.Denied,
        _ => ToolCallStatus.Approval,
    };

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
