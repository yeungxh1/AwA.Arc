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
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="TeamSwitcher"/> and
/// <see cref="TeamSwitcherTile"/>, overriding <c>"team-switcher"</c> and its <c>special-ai-platform</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class TeamSwitcherDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("team-switcher", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-platform",
            "TeamSwitcher",
            new SpecialDemoItem(
                "TeamSwitcher",
                "1:1 Arc multi-tenant workspace switcher & TeamSwitcherTile: retained DrawingSurface face crossfades, shimmering Switching… & spinner, bounce-free spring gliding highlight, ⌘1..9 shortcuts, inline Create/Join forms, and 0 per-frame DOM rebuilds.",
                static () => new TeamSwitcher { SimulatedDelay = TimeSpan.FromMilliseconds(650) }));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "TeamSwitcher",
            [
                new PlaygroundKnob(
                    "Preset",
                    PlaygroundKnobKind.Choice,
                    "SaasDefault",
                    Group: "Data",
                    Choices:
                    [
                        new("SaasDefault", "SaaS 6-Workspace Simulation"),
                        new("BrandedLogos", "Branded Marks & Colors"),
                        new("Empty", "Empty (No Workspace)"),
                    ]),
                new PlaygroundKnob(
                    "SimulatedDelay",
                    PlaygroundKnobKind.Choice,
                    "650ms",
                    Group: "Simulation",
                    Choices:
                    [
                        new("650ms", "650 ms (Shimmer & Spinner)"),
                        new("0ms", "0 ms (Instant)"),
                    ]),
                new PlaygroundKnob("AllowCreate", PlaygroundKnobKind.Switch, true, Group: "Actions"),
                new PlaygroundKnob("AllowJoin", PlaygroundKnobKind.Switch, true, Group: "Actions"),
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
                string preset = KnobString(values, "Preset", "SaasDefault");
                string delayStr = KnobString(values, "SimulatedDelay", "650ms");
                bool allowCreate = KnobBool(values, "AllowCreate", true);
                bool allowJoin = KnobBool(values, "AllowJoin", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));
                var delay = delayStr == "0ms" ? TimeSpan.Zero : TimeSpan.FromMilliseconds(650);

                string key = FormattableString.Invariant($"ts-pg-{preset}-{delayStr}-{allowCreate}-{allowJoin}-{motion}");

                if (preset == "Empty")
                {
                    return new TeamSwitcher
                    {
                        Key = key,
                        Simulation = null,
                        SimulatedDelay = delay,
                        AllowCreate = allowCreate,
                        AllowJoin = allowJoin,
                        MotionLevelOverride = motion,
                    };
                }

                if (preset == "BrandedLogos")
                {
                    return new TeamSwitcher
                    {
                        Key = key,
                        Workspaces = BuildBrandedWorkspaces().Value,
                        SimulatedDelay = delay,
                        AllowCreate = allowCreate,
                        AllowJoin = allowJoin,
                        MotionLevelOverride = motion,
                    };
                }

                return new TeamSwitcher
                {
                    Key = key,
                    Simulation = TeamSwitcherSimulation.CreateDefault(),
                    SimulatedDelay = delay,
                    AllowCreate = allowCreate,
                    AllowJoin = allowJoin,
                    MotionLevelOverride = motion,
                };
            },
            values =>
            {
                string preset = KnobString(values, "Preset", "SaasDefault");
                string delayStr = KnobString(values, "SimulatedDelay", "650ms");
                bool allowCreate = KnobBool(values, "AllowCreate", true);
                bool allowJoin = KnobBool(values, "AllowJoin", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new TeamSwitcher");
                sb.AppendLine("{");
                if (preset == "Empty")
                {
                    sb.AppendLine("    Simulation = null,");
                }
                else if (preset == "BrandedLogos")
                {
                    sb.AppendLine($"    Workspaces = {BuildBrandedWorkspaces().Code},");
                }
                else
                {
                    sb.AppendLine("    Simulation = TeamSwitcherSimulation.CreateDefault(),");
                }
                if (delayStr != "0ms") sb.AppendLine("    SimulatedDelay = TimeSpan.FromMilliseconds(650),");
                if (!allowCreate) sb.AppendLine("    AllowCreate = false,");
                if (!allowJoin) sb.AppendLine("    AllowJoin = false,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.AppendLine("};");
                return sb.ToString().TrimEnd();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Playground",
                    "Search by workspace, plan or role. Switch with the keyboard, create a workspace, or use a sample invite to join one.",
                    _ => new Div
                    {
                        Class = "flex h-[540px] w-full items-start justify-center pt-6",
                        Children = [TeamSwitcher.CreateWorkspaces()],
                    },
                    "TeamSwitcher.CreateWorkspaces();",
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Async Switch & Error Recovery",
                    "Demonstrates custom SwitchHandler latency and error recovery: toggle failure mode to watch the trigger crossfade to the target workspace, fail with a Danger CircleAlert message, and revert cleanly.",
                    _ => new AsyncErrorRecoveryDemo(),
                    $$"""
                    Node BuildExample()
                    {
                        int attempts = 0;
                        return new TeamSwitcher
                        {
                            Workspaces = {{BuildBrandedWorkspaces().Code}},
                            SwitchHandler = async (ws, ct) =>
                            {
                                await Task.Delay(500, ct);
                                if (++attempts == 1) throw new InvalidOperationException("SSO session expired.");
                            },
                        };
                    }
                    """),
                new ComponentDemoSection(
                    "TeamSwitcherTile Brand Marks & Monograms",
                    "Standalone workspace tiles drawn on retained DrawingSurfaces: solid brand colors pick WCAG-contrasting ink automatically, while untinted workspaces hash deterministically onto Accent and Series 1–4.",
                    _ => BuildTileGallery(),
                    """
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-4",
                        Children =
                        [
                            new TeamSwitcherTile { Workspace = new("arc", "Arc Cloud", "Enterprise", 340, "Owner") { Logo = ArcIcons.Zap }, TileSize = 32f },
                            new TeamSwitcherTile { Workspace = new("ocean", "Oceanic Data", "Pro", 28, "Admin"), TileSize = 28f },
                        ],
                    };
                    """),
            ],
            [
                new("Workspaces", "IReadOnlyList<TeamSwitcherWorkspace>?", "Simulation list", "Workspaces shown in order; first 9 receive Cmd/Ctrl+1..9 shortcuts."),
                new("Value / SelectedId", "string?", "First workspace", "Active workspace id; updates on switch completion."),
                new("Simulation", "TeamSwitcherSimulation?", "Default 6-workspace", "Demo workspaces, invite codes, and created plan/role when Workspaces is null. Set explicitly to null for empty state."),
                new("SimulatedDelay", "TimeSpan", "0 ms", "Duration of simulated switch, create, and join when no async handler is provided."),
                new("SwitchHandler", "Func<TeamSwitcherWorkspace, CancellationToken, Task>?", "null (simulated)", "Custom async workspace loader; throwing reverts to previous workspace and shows Danger alert for 4 seconds."),
                new("CreateHandler / JoinHandler", "Func<string, CancellationToken, Task<TeamSwitcherWorkspace?>>?", "null (simulated)", "Custom async handlers for inline Create workspace and Join with invite forms."),
                new("AllowCreate / AllowJoin", "bool", "true / true", "Shows or hides the inline Create workspace and Join with invite action rows."),
                new("Labels", "TeamSwitcherLabels", "Default", "Complete localization table for headings, shortcuts, validation errors, and polite announcements."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ]);
    }

    private static AiPreview.Example<IReadOnlyList<TeamSwitcherWorkspace>> BuildBrandedWorkspaces() =>
        AiPreview.Capture<IReadOnlyList<TeamSwitcherWorkspace>>([
        new("brand-arc", "Arc Cloud", "Enterprise", 340, "Owner")
        {
            Logo = ArcIcons.Zap,
            TileBackground = Color.FromRgb(0x18, 0x18, 0x1B),
        },
        new("brand-amber", "Solaris Labs", "Pro", 28, "Admin")
        {
            Logo = ArcIcons.Sparkles,
            TileBackground = Color.FromRgb(0xFB, 0xBF, 0x24),
        },
        new("brand-ocean", "Oceanic Data", "Business", 94, "Member")
        {
            Logo = ArcIcons.Database,
            TileBackground = Color.FromRgb(0x02, 0x84, 0xC7),
        },
        new("brand-mint", "Veridian AI", "Team", 14, "Owner"),
    ]);

    private static Node BuildTileGallery()
    {
        var items = BuildBrandedWorkspaces().Value;
        var cards = new NodeList(items.Count);
        for (int i = 0; i < items.Count; i++)
        {
            var ws = items[i];
            cards.Add(new Div
            {
                Key = "tile-card-" + ws.Id,
                Class = "flex flex-col items-center gap-2 rounded-[14px] border border-border bg-surface p-3 min-w-[110px]",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            new TeamSwitcherTile { Key = "t24-" + ws.Id, Workspace = ws, TileSize = 24f },
                            new TeamSwitcherTile { Key = "t32-" + ws.Id, Workspace = ws, TileSize = 32f },
                            new TeamSwitcherTile { Key = "t40-" + ws.Id, Workspace = ws, TileSize = 40f },
                        ],
                    },
                    new UIText(ws.Name) { Class = "text-[12px] font-medium text-foreground" },
                ],
            });
        }
        return new Div
        {
            Class = "flex flex-wrap items-center justify-center gap-3 py-2",
            Children = cards,
        };
    }

    private sealed partial class AsyncErrorRecoveryDemo : Component
    {
        private readonly State<bool> _failNext = new(false);
        private readonly State<string> _status = new("Pick any workspace to run the async SwitchHandler.");

        protected override Node Build()
        {
            bool fail = _failNext.Value;
            return new Div
            {
                Class = "flex w-full max-w-[380px] flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new UIText(_status.Value) { Class = "text-[12px] text-muted" },
                            new UIButton
                            {
                                Class = "rounded-[8px] border border-border bg-surface px-2.5 py-1 text-[11px] font-medium text-foreground hover:bg-surface-muted cursor-pointer shrink-0",
                                OnClick = _ => _failNext.Value = !_failNext.Peek(),
                                Children = [new UIText(fail ? "Mode: Fail Switch" : "Mode: Succeed")],
                            },
                        ],
                    },
                    new TeamSwitcher
                    {
                        Workspaces = BuildBrandedWorkspaces().Value,
                        SwitchHandler = async (ws, ct) =>
                        {
                            await Task.Delay(450, ct);
                            if (_failNext.Peek())
                            {
                                throw new InvalidOperationException("SSO session expired for " + ws.Name + ".");
                            }
                        },
                        OnValueChanged = e => _status.Value = "Switched to " + e.Workspace.Name + ".",
                        OnSwitchFailed = e => _status.Value = "Reverted: " + e.Error.Message,
                    },
                ],
            };
        }
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
