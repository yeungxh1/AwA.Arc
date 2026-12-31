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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="ConnectorSetup"/> and
/// <see cref="ConnectorMark"/>, overriding <c>"connector-setup"</c> and its <c>special-ai-platform</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class ConnectorSetupDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("connector-setup", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-platform",
            "ConnectorSetup",
            new SpecialDemoItem(
                "ConnectorSetup",
                "1:1 Arc AI tool connector setup card & ConnectorMark: 60 px rows, retained 2 px progress hairline, inline OAuth Redirecting → Authorizing → Syncing (tabular rolling counter) → Connected flow, spring-expanding scope details, two-step inline disconnect confirmation, and zero-DOM-rebuild search.",
                static () => ConnectorSetup.CreateWorkspace()));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "ConnectorSetup",
            [
                new PlaygroundKnob(
                    "Preset",
                    PlaygroundKnobKind.Choice,
                    "AtlasDefault",
                    Group: "Data",
                    Choices:
                    [
                        new("AtlasDefault", "Atlas 8-App Workspace"),
                        new("Engineering", "Engineering 4-App Stack"),
                        new("AllConnected", "All Connected"),
                        new("Empty", "Empty (No Apps)"),
                    ]),
                new PlaygroundKnob("IsSearchable", PlaygroundKnobKind.Switch, true, Group: "Chrome"),
                new PlaygroundKnob("IsFooterVisible", PlaygroundKnobKind.Switch, true, Group: "Chrome"),
                new PlaygroundKnob("AutoPlay", PlaygroundKnobKind.Switch, false, Group: "Simulation"),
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
                string preset = KnobString(values, "Preset", "AtlasDefault");
                bool searchable = KnobBool(values, "IsSearchable", true);
                bool footerVisible = KnobBool(values, "IsFooterVisible", true);
                bool autoPlay = KnobBool(values, "AutoPlay", false);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                string key = FormattableString.Invariant($"cs-pg-{preset}-{searchable}-{footerVisible}-{autoPlay}-{motion}");

                if (preset == "Empty")
                {
                    return new ConnectorSetup
                    {
                        Key = key,
                        Simulation = null,
                        IsSearchable = searchable,
                        IsFooterVisible = footerVisible,
                        MotionLevelOverride = motion,
                    };
                }

                if (preset == "Engineering")
                {
                    return new ConnectorSetup
                    {
                        Key = key,
                        AssistantName = "Arc",
                        Connectors = BuildEngineeringApps().Value,
                        ConnectedIds = ["git"],
                        IsSearchable = searchable,
                        IsFooterVisible = footerVisible,
                        MotionLevelOverride = motion,
                    };
                }

                if (preset == "AllConnected")
                {
                    var apps = BuildEngineeringApps().Value;
                    return new ConnectorSetup
                    {
                        Key = key,
                        AssistantName = "Arc",
                        Connectors = apps,
                        ConnectedIds = ["git", "db", "issues", "cloud"],
                        IsSearchable = searchable,
                        IsFooterVisible = footerVisible,
                        MotionLevelOverride = motion,
                    };
                }

                return new ConnectorSetup
                {
                    Key = key,
                    Simulation = ConnectorSetupSimulation.CreateDefault(),
                    AutoPlay = autoPlay,
                    IsSearchable = searchable,
                    IsFooterVisible = footerVisible,
                    MotionLevelOverride = motion,
                };
            },
            values =>
            {
                string preset = KnobString(values, "Preset", "AtlasDefault");
                bool searchable = KnobBool(values, "IsSearchable", true);
                bool footerVisible = KnobBool(values, "IsFooterVisible", true);
                bool autoPlay = KnobBool(values, "AutoPlay", false);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new ConnectorSetup");
                sb.AppendLine("{");
                if (preset == "Empty")
                {
                    sb.AppendLine("    Simulation = null,");
                }
                else if (preset == "AtlasDefault")
                {
                    sb.AppendLine("    Simulation = ConnectorSetupSimulation.CreateDefault(),");
                    sb.AppendLine($"    AutoPlay = {(autoPlay ? "true" : "false")},");
                }
                else
                {
                    sb.AppendLine("    AssistantName = \"Arc\",");
                    sb.AppendLine($"    Connectors = {BuildEngineeringApps().Code},");
                    sb.AppendLine(preset == "AllConnected"
                        ? "    ConnectedIds = [\"git\", \"db\", \"issues\", \"cloud\"],"
                        : "    ConnectedIds = [\"git\"],");
                }
                if (!searchable) sb.AppendLine("    IsSearchable = false,");
                if (!footerVisible) sb.AppendLine("    IsFooterVisible = false,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.AppendLine("};");
                return sb.ToString().TrimEnd();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Playground",
                    "Search eight workspace apps, preview the access each app needs, or inspect and disconnect an existing integration. The example works offline.",
                    _ => ConnectorSetup.CreateWorkspace(),
                    """
                    ConnectorSetup.CreateWorkspace();
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Scripted AutoPlay Simulation",
                    "Watches Atlas connect Chat, hit \"Needs admin approval\" on CRM, and automatically retry CRM to completion. Any pointer or keyboard interaction stops AutoPlay immediately.",
                    _ => new LiveSimulationDemo(),
                    """
                    new ConnectorSetup
                    {
                        Simulation = ConnectorSetupSimulation.CreateDefault(),
                        AutoPlay = true,
                    };
                    """),
                new ComponentDemoSection(
                    "ConnectorMark Tiles",
                    "Neutral Lucide glyphs inside quiet 36 px rounded tiles (10 px radius, 1 px hairline border) — plus custom SVG glyphs and uppercase monogram fallback.",
                    _ => BuildMarkGallery(),
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-4",
                        Children =
                        [
                            new ConnectorMark { Kind = ConnectorMarkKind.Chat },
                            new ConnectorMark { Kind = ConnectorMarkKind.Code },
                            new ConnectorMark { Kind = ConnectorMarkKind.None, Monogram = "Stripe" },
                        ],
                    };
                    """),
            ],
            [
                new("Connectors", "IReadOnlyList<ConnectorApp>?", "Simulation apps", "Apps to display in order; when null, falls back to Simulation.Apps."),
                new("ConnectedIds", "IReadOnlyList<string>?", "null", "Initially connected app ids; updated as connections complete or revoke."),
                new("ConnectHandler", "ConnectorSetupConnectHandler?", "null (simulated)", "Custom async OAuth handler reporting Authorizing / Syncing steps via ConnectorConnectContext."),
                new("DisconnectHandler", "ConnectorSetupDisconnectHandler?", "null (simulated)", "Custom async revoke handler invoked after the inline confirmation."),
                new("Simulation", "ConnectorSetupSimulation?", "Atlas default", "Showcase apps, pre-connected ids, and scripted AutoPlay steps. Set explicitly to null for empty list."),
                new("AutoPlay", "bool?", "null", "Plays Simulation.Steps once mounted; halts on first pointer or keyboard interaction."),
                new("AssistantName", "string?", "null", "Assistant name interpolated into description, scopes heading, disconnect question, and privacy footer."),
                new("IsSearchable / SearchText", "bool / string?", "true / \"\"", "Zero-DOM-rebuild filter matching name, description, account, and keywords (Escape clears)."),
                new("Labels", "ConnectorSetupLabels", "Default", "Full localization table for headings, buttons, phase text, count formatting, and polite announcements."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ],
            Guidance: "Use ConnectorSetup when letting users authorize external workspace tools for an AI assistant. Write scopes as plain-language capabilities rather than raw OAuth strings, and pair with ConnectorMark in adjacent settings views.");
    }

    private static AiPreview.Example<IReadOnlyList<ConnectorApp>> BuildEngineeringApps() =>
        AiPreview.Capture<IReadOnlyList<ConnectorApp>>([
        new("git", "Code Host", "Repositories, pull requests and release tags", ConnectorMarkKind.Code, "org/northwind",
            ["Read repositories & diffs", "Open draft pull requests"])
        {
            Host = "git.northwind.dev",
            SyncCount = 86,
            SyncNoun = "repositories",
            Keywords = ["github", "git", "pr"],
        },
        new("db", "Analytics Warehouse", "Read-only SQL views and schema catalog", ConnectorMarkKind.Database, "prod-readonly",
            ["Inspect table schemas", "Run read-only queries"])
        {
            Host = "warehouse.northwind.dev",
            SyncCount = 142,
            SyncNoun = "tables",
            Keywords = ["sql", "postgres", "warehouse"],
        },
        new("issues", "Issue Tracker", "Project sprints, bugs and triage queues", ConnectorMarkKind.Issues, "northwind-eng",
            ["Read issues & comments", "Create & label tickets"])
        {
            Host = "issues.northwind.dev",
            SyncCount = 418,
            SyncNoun = "tickets",
            Keywords = ["linear", "jira", "bugs"],
        },
        new("cloud", "Cloud Deploy", "Preview deployments and edge logs", ConnectorMarkKind.Cloud, "us-east-1",
            ["Read deployment logs", "Trigger preview builds"])
        {
            Host = "deploy.northwind.dev",
            SyncCount = 64,
            SyncNoun = "deployments",
            Keywords = ["vercel", "aws", "edge"],
        },
    ]);

    private static Node BuildMarkGallery()
    {
        (ConnectorMarkKind Kind, string Label, string? Monogram)[] items =
        [
            (ConnectorMarkKind.Chat, "Chat", null),
            (ConnectorMarkKind.Code, "Code", null),
            (ConnectorMarkKind.Docs, "Docs", null),
            (ConnectorMarkKind.Drive, "Drive", null),
            (ConnectorMarkKind.Issues, "Issues", null),
            (ConnectorMarkKind.Calendar, "Calendar", null),
            (ConnectorMarkKind.Mail, "Mail", null),
            (ConnectorMarkKind.Crm, "CRM", null),
            (ConnectorMarkKind.Database, "Database", null),
            (ConnectorMarkKind.Analytics, "Analytics", null),
            (ConnectorMarkKind.Cloud, "Cloud", null),
            (ConnectorMarkKind.None, "Monogram", "Stripe"),
        ];

        var chips = new NodeList(items.Length);
        for (int i = 0; i < items.Length; i++)
        {
            var item = items[i];
            chips.Add(new Div
            {
                Key = "mark-" + item.Label,
                Class = "flex flex-col items-center gap-1.5 rounded-control border border-border-subtle bg-surface px-3 py-2.5 min-w-[76px]",
                Children =
                [
                    new ConnectorMark
                    {
                        Key = "cm-" + item.Label,
                        Kind = item.Kind,
                        Monogram = item.Monogram ?? item.Label,
                    },
                    new UIText(item.Label) { Class = "text-[11px] font-medium text-secondary" },
                ],
            });
        }

        return new Div
        {
            Class = "flex flex-wrap items-center justify-center gap-2.5 py-2",
            Children = chips,
        };
    }

    private sealed partial class LiveSimulationDemo : Component
    {
        private readonly State<int> _runId = new(1);

        protected override Node Build()
        {
            int runId = _runId.Value;
            return new Div
            {
                Class = "flex w-full flex-col items-center gap-3 py-2",
                Children =
                [
                    new UIButton
                    {
                        Class = "inline-flex h-8 cursor-pointer items-center gap-1.5 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted",
                        OnClick = _ => _runId.Value = _runId.Peek() + 1,
                        Children =
                        [
                            new AwAUI.UI.Svg(ArcIcons.RotateCcw) { Class = "size-3.5 pointer-events-none" },
                            new UIText("Replay scripted run"),
                        ],
                    },
                    new ConnectorSetup
                    {
                        Key = FormattableString.Invariant($"cs-sim-{runId}"),
                        Simulation = ConnectorSetupSimulation.CreateDefault(),
                        AutoPlay = true,
                    },
                ],
            };
        }
    }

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
