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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="ProviderStatus"/>, overriding
/// <c>"provider-status"</c> and its <c>special-ai-platform</c> group item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class ProviderStatusDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("provider-status", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-platform",
            "ProviderStatus",
            new SpecialDemoItem(
                "ProviderStatus",
                "1:1 Arc upstream AI provider status dashboard: pulsing health beacon, draining countdown ring, tabular p50 latency, 30/90-day segmented uptime bars with shared hover tooltip & 240 ms OKLab recoloring, and spring-animated incident timelines.",
                static () => ProviderStatus.CreateCloudDashboard()));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = AiPreview.CSharpPlayground(
            "ProviderStatus",
            [
                new PlaygroundKnob(
                    "Scenario",
                    PlaygroundKnobKind.Choice,
                    "Simulation",
                    Group: "Feed",
                    Choices:
                    [
                        new("Simulation", "Live simulation"),
                        new("AllOperational", "All operational"),
                        new("DegradedOutage", "Degraded & outage"),
                        new("ErrorState", "Error + retry"),
                        new("Loading", "Loading skeleton"),
                        new("Empty", "No providers"),
                    ]),
                new PlaygroundKnob(
                    "HistoryDays",
                    PlaygroundKnobKind.Choice,
                    "30",
                    Group: "Uptime",
                    Choices:
                    [
                        new("30", "30 days"),
                        new("90", "90 days"),
                    ]),
                new PlaygroundKnob(
                    "ExpandedId",
                    PlaygroundKnobKind.Choice,
                    "none",
                    Group: "Incident",
                    Choices:
                    [
                        new("none", "Collapsed"),
                        new("northwind", "Northwind AI"),
                        new("contoso", "Contoso Labs"),
                    ]),
                new PlaygroundKnob("AutoPlay", PlaygroundKnobKind.Switch, true, Group: "Feed"),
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
                string scenario = KnobString(values, "Scenario", "Simulation");
                int historyDays = ParseInt(KnobString(values, "HistoryDays", "30"), 30);
                string expanded = KnobString(values, "ExpandedId", "none");
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                var card = new ProviderStatus
                {
                    Key = FormattableString.Invariant($"ps-pg-{scenario}-{historyDays}-{expanded}-{autoPlay}-{motion}"),
                    HistoryDays = historyDays,
                    ExpandedId = expanded == "none" ? null : expanded,
                    AutoPlay = autoPlay,
                    MotionLevelOverride = motion,
                };

                switch (scenario)
                {
                    case "AllOperational":
                        card.Providers = BuildOperationalProviders(historyDays);
                        break;
                    case "DegradedOutage":
                        card.Providers = ProviderStatusSimulation.BuildSampleProviders(0, DateTimeOffset.UtcNow, historyDays);
                        card.RefreshHandler = ct => SimulateCustomCheckAsync(historyDays, ct);
                        break;
                    case "ErrorState":
                        card.Providers = BuildOperationalProviders(historyDays);
                        card.ErrorText = "Couldn’t reach the status feeds. Showing the last results.";
                        card.RefreshHandler = _ => Task.FromException<IReadOnlyList<ProviderStatusItem>?>(
                            new InvalidOperationException("Upstream status aggregator timed out."));
                        break;
                    case "Loading":
                        card.IsLoading = true;
                        card.Providers = [];
                        break;
                    case "Empty":
                        card.Simulation = null;
                        break;
                    default:
                        card.Simulation = ProviderStatusSimulation.CreateDefault(historyDays);
                        break;
                }

                return card;
            },
            values =>
            {
                string scenario = KnobString(values, "Scenario", "Simulation");
                int historyDays = ParseInt(KnobString(values, "HistoryDays", "30"), 30);
                string expanded = KnobString(values, "ExpandedId", "none");
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new ProviderStatus");
                sb.AppendLine("{");
                if (historyDays != 30) sb.AppendLine($"    HistoryDays = {historyDays},");
                if (expanded != "none") sb.AppendLine($"    ExpandedId = \"{expanded}\",");
                if (!autoPlay) sb.AppendLine("    AutoPlay = false,");
                switch (scenario)
                {
                    case "AllOperational":
                    case "ErrorState":
                        sb.AppendLine($"    Providers = [.. ProviderStatusSimulation.BuildSampleProviders(5, DateTimeOffset.UtcNow, {historyDays})");
                        sb.AppendLine("        .Select(p => p with { Health = ProviderStatusHealth.Operational, Incident = null })],");
                        if (scenario == "ErrorState")
                        {
                            sb.AppendLine("    ErrorText = \"Couldn’t reach the status feeds. Showing the last results.\",");
                            sb.AppendLine("    RefreshHandler = _ => Task.FromException<System.Collections.Generic.IReadOnlyList<ProviderStatusItem>?>(");
                            sb.AppendLine("        new InvalidOperationException(\"Upstream status aggregator timed out.\")),");
                        }
                        break;
                    case "DegradedOutage":
                        sb.AppendLine($"    Providers = ProviderStatusSimulation.BuildSampleProviders(0, DateTimeOffset.UtcNow, {historyDays}),");
                        sb.AppendLine("    RefreshHandler = async ct =>");
                        sb.AppendLine("    {");
                        sb.AppendLine("        await Task.Delay(350, ct);");
                        sb.AppendLine($"        return ProviderStatusSimulation.BuildSampleProviders(2, DateTimeOffset.UtcNow, {historyDays});");
                        sb.AppendLine("    },");
                        break;
                    case "Loading":
                        sb.AppendLine("    IsLoading = true,");
                        sb.AppendLine("    Providers = [],");
                        break;
                    case "Empty":
                        sb.AppendLine("    Simulation = null,");
                        break;
                    default:
                        sb.AppendLine($"    Simulation = ProviderStatusSimulation.CreateDefault({historyDays}),");
                        break;
                }
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Live upstream AI provider status",
                    "Refresh a simulated feed for six providers. Select a provider to inspect incident updates, or use the arrow keys on an uptime bar to inspect a day.",
                    _ => ProviderStatus.CreateCloudDashboard(),
                    """
                    ProviderStatus.CreateCloudDashboard();
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "90-day uptime history & interactive refresh",
                    "Switch HistoryDays to 90 to inspect a full quarter of daily availability in a single retained DrawingSurface. Use Check now or trigger an error step to observe preserved results, error summary crossfade, and 10 s retry cap.",
                    _ => new InteractiveProviderStatusDemo(),
                    """
                    new ProviderStatus
                    {
                        HistoryDays = 90,
                        RefreshInterval = TimeSpan.FromSeconds(30),
                        RefreshHandler = async ct =>
                        {
                            await Task.Delay(350, ct);
                            return ProviderStatusSimulation.BuildSampleProviders(2, DateTimeOffset.UtcNow, 90);
                        },
                    };
                    """),
                new ComponentDemoSection(
                    "Narrow responsive card (< 560 px)",
                    "Below 560 px card width, rows automatically fold into a crisp two-line layout: mark, name with p50 latency underneath, right-aligned status and chevron on line 1; full-width uptime bar and percentage on line 2.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full max-w-[420px]",
                                Children = [new ProviderStatus { AutoPlay = false }],
                            },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "max-w-[420px]",
                        Children = [new ProviderStatus()],
                    };
                    """),
                new ComponentDemoSection(
                    "Loading skeleton, error & empty states",
                    "Loading displays pulsing skeleton rows matching exact row geometry; errors preserve the last known provider rows under a Danger header with retry countdown; Simulation = null renders a clean empty summary.",
                    _ => new Div
                    {
                        Class = "flex w-full flex-col items-center gap-4 py-2",
                        Children =
                        [
                            new UIText("Initial load skeleton") { Class = "text-xs font-medium text-muted" },
                            new ProviderStatus { IsLoading = true, Providers = [] },
                            new UIText("No providers (Simulation = null)") { Class = "text-xs font-medium text-muted" },
                            new ProviderStatus { Simulation = null },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex w-full min-w-0 flex-col gap-4",
                        Children =
                        [
                            new ProviderStatus { IsLoading = true, Providers = [] },
                            new ProviderStatus { Simulation = null },
                        ],
                    };
                    """),
            ],
            [
                new("Title", "string", "\"AI providers\"", "Card heading rendered beside the pulsing overall health beacon."),
                new("Providers", "IReadOnlyList<ProviderStatusItem>?", "null (simulated)", "Explicit list of upstream AI providers. Leave null with no RefreshHandler to play Simulation."),
                new("RefreshHandler", "Func<CancellationToken, Task<IReadOnlyList<ProviderStatusItem>?>>?", "null", "Async status fetcher triggered by countdown or the refresh button; supersedes in-flight checks and caps retries at 10 s."),
                new("RefreshInterval", "TimeSpan?", "30s", "Automatic check cadence (8 s during Simulation). Set null to hide the countdown while keeping manual Check now."),
                new("HistoryDays", "int", "30", "Number of daily ticks in the segmented uptime bar (supports 30 or 90 days)."),
                new("ExpandedId", "string?", "null", "Provider id whose incident & region timeline drawer is currently expanded."),
                new("IsLoading / ErrorText", "bool / string?", "false / null", "Shows pulsing skeleton rows during initial load or displays a Danger error header while keeping last results."),
                new("Simulation", "ProviderStatusSimulation?", "CreateDefault()", "Built-in 11-step, 6-provider status story; set explicitly to null for an empty No providers card."),
                new("Labels", "ProviderStatusLabels", "Default", "Complete localization table for statuses, column headers, countdowns, tooltips, and screen-reader announcements."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ],
            Guidance: "Use ProviderStatus to surface upstream model availability, p50 latency, 30/90-day uptime history, and active incident updates. Wire RefreshHandler to your backend health aggregator and leave Simulation as the built-in preview story during prototyping.");
    }

    private sealed partial class InteractiveProviderStatusDemo : Component
    {
        private ProviderStatus? _card;
        private readonly State<int> _historyDays = new(90);
        private readonly State<string> _lastAction = new("Hover any tick or click Check now to advance the live story.");

        protected override Node Build()
        {
            int days = _historyDays.Value;
            return new Div
            {
                Class = "flex w-full flex-col items-center gap-3 py-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center gap-2",
                        Children =
                        [
                            new UIButton
                            {
                                Class = "inline-flex h-8 cursor-pointer items-center rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted",
                                OnClick = e =>
                                {
                                    _lastAction.Value = "Running manual status check...";
                                    _ = _card?.CheckNow();
                                },
                                Children = [new UIText("Check now")],
                            },
                            new UIButton
                            {
                                Class = "inline-flex h-8 cursor-pointer items-center rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted",
                                OnClick = _ =>
                                {
                                    int next = days == 90 ? 30 : 90;
                                    _historyDays.Value = next;
                                    _lastAction.Value = FormattableString.Invariant($"Switched to {next}-day uptime window.");
                                },
                                Children = [new UIText(days == 90 ? "Switch to 30 days" : "Switch to 90 days")],
                            },
                            new UIText(_lastAction.Value) { Class = "text-xs text-muted" },
                        ],
                    },
                    new ProviderStatus
                    {
                        Key = FormattableString.Invariant($"ps-interactive-{days}"),
                        Title = "Inference cluster status",
                        HistoryDays = days,
                        OnReady = c => _card = c,
                        OnExpandedChanged = id => _lastAction.Value = id is null ? "Collapsed incident timeline." : $"Inspecting incident for {id}.",
                        OnIncidentOpened = (p, inc) => _lastAction.Value = $"Opened status page for {p.Name}: {inc.Title}",
                    },
                ],
            };
        }
    }

    private static IReadOnlyList<ProviderStatusItem> BuildOperationalProviders(int historyDays)
    {
        var baseList = ProviderStatusSimulation.BuildSampleProviders(5, DateTimeOffset.UtcNow, historyDays);
        var result = new List<ProviderStatusItem>(baseList.Count);
        for (int i = 0; i < baseList.Count; i++)
        {
            var p = baseList[i];
            result.Add(p with { Health = ProviderStatusHealth.Operational, Incident = null });
        }
        return result;
    }

    private static async Task<IReadOnlyList<ProviderStatusItem>?> SimulateCustomCheckAsync(int historyDays, CancellationToken ct)
    {
        await Task.Delay(350, ct);
        return ProviderStatusSimulation.BuildSampleProviders(2, DateTimeOffset.UtcNow, historyDays);
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string name, string fallback)
        => values.TryGetValue(name, out var v) && v is not null ? v.ToString() ?? fallback : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string name, bool fallback)
        => values.TryGetValue(name, out var v) && v is bool b ? b : fallback;

    private static int ParseInt(string value, int fallback)
        => int.TryParse(value, out int n) ? n : fallback;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
