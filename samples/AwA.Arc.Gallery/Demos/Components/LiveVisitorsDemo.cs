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
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="LiveVisitors"/>, overriding
/// <c>"live-visitors"</c> and its <c>special-ai-platform</c> group item via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class LiveVisitorsDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("live-visitors", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-platform",
            "LiveVisitors",
            new SpecialDemoItem(
                "LiveVisitors",
                "1:1 Arc realtime visitors analytics card: pulsing status indicator, 280 ms ease-out rolling odometer count, pre-baked Natural Earth dotted world map with arrival rings & 2 s city pills, spring-reordering top pages bars, and live-aging conversion ticker.",
                static () => new LiveVisitors()));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "LiveVisitors",
            [
                new PlaygroundKnob(
                    "Connection",
                    PlaygroundKnobKind.Choice,
                    "Live",
                    Group: "Stream",
                    Choices:
                    [
                        new("Live", "Live"),
                        new("Reconnecting", "Reconnecting"),
                        new("Connecting", "Connecting"),
                        new("Offline", "Offline"),
                    ]),
                new PlaygroundKnob(
                    "MaxPages",
                    PlaygroundKnobKind.Choice,
                    "4",
                    Group: "Lists",
                    Choices:
                    [
                        new("2", "2 rows"),
                        new("4", "4 rows"),
                        new("6", "6 rows"),
                    ]),
                new PlaygroundKnob(
                    "MaxEvents",
                    PlaygroundKnobKind.Choice,
                    "4",
                    Group: "Lists",
                    Choices:
                    [
                        new("2", "2 rows"),
                        new("4", "4 rows"),
                        new("6", "6 rows"),
                    ]),
                new PlaygroundKnob("IsPaused", PlaygroundKnobKind.Switch, false, Group: "Controls"),
                new PlaygroundKnob("IsPauseVisible", PlaygroundKnobKind.Switch, true, Group: "Controls"),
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
                var connection = ParseConnection(KnobString(values, "Connection", "Live"));
                int maxPages = ParseInt(KnobString(values, "MaxPages", "4"), 4);
                int maxEvents = ParseInt(KnobString(values, "MaxEvents", "4"), 4);
                bool paused = KnobBool(values, "IsPaused", false);
                bool pauseVisible = KnobBool(values, "IsPauseVisible", true);
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                return new LiveVisitors
                {
                    Key = FormattableString.Invariant($"lv-pg-{connection}-{maxPages}-{maxEvents}-{paused}-{pauseVisible}-{motion}"),
                    Connection = connection,
                    MaxPages = maxPages,
                    MaxEvents = maxEvents,
                    IsPaused = paused,
                    IsPauseVisible = pauseVisible,
                    MotionLevelOverride = motion,
                };
            },
            values =>
            {
                string connection = KnobString(values, "Connection", "Live");
                int maxPages = ParseInt(KnobString(values, "MaxPages", "4"), 4);
                int maxEvents = ParseInt(KnobString(values, "MaxEvents", "4"), 4);
                bool paused = KnobBool(values, "IsPaused", false);
                bool pauseVisible = KnobBool(values, "IsPauseVisible", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.AppendLine("<LiveVisitors");
                if (connection != "Live") sb.AppendLine($"    Connection=\"LiveVisitorsConnection.{connection}\"");
                if (maxPages != 4) sb.AppendLine($"    MaxPages=\"{maxPages}\"");
                if (maxEvents != 4) sb.AppendLine($"    MaxEvents=\"{maxEvents}\"");
                if (paused) sb.AppendLine("    IsPaused=\"true\"");
                if (!pauseVisible) sb.AppendLine("    IsPauseVisible=\"false\"");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride=\"ArcMotionLevel.{motion}\"");
                sb.Append("/>");
                return sb.ToString();
            },
            values =>
            {
                string connection = KnobString(values, "Connection", "Live");
                int maxPages = ParseInt(KnobString(values, "MaxPages", "4"), 4);
                int maxEvents = ParseInt(KnobString(values, "MaxEvents", "4"), 4);
                bool paused = KnobBool(values, "IsPaused", false);
                bool pauseVisible = KnobBool(values, "IsPauseVisible", true);
                string motion = KnobString(values, "Motion", "Full");

                var sb = new StringBuilder();
                sb.AppendLine("new LiveVisitors");
                sb.AppendLine("{");
                if (connection != "Live") sb.AppendLine($"    Connection = LiveVisitorsConnection.{connection},");
                if (maxPages != 4) sb.AppendLine($"    MaxPages = {maxPages},");
                if (maxEvents != 4) sb.AppendLine($"    MaxEvents = {maxEvents},");
                if (paused) sb.AppendLine("    IsPaused = true,");
                if (!pauseVisible) sb.AppendLine("    IsPauseVisible = false,");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Realtime visitors card",
                    "Watch page traffic and new signups in a simulated stream. Pause the feed to inspect a snapshot or resume to continue.",
                    _ => LiveVisitors.CreateAnalytics(),
                    "LiveVisitors.CreateAnalytics();",
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Interactive push arrivals & conversions",
                    "Wire your own WebSocket or Server-Sent Events stream with PushVisitor and PushEvent. Pushed arrivals ripple onto the map and expire cleanly after 6 seconds; conversions with coordinates ping with a stronger ring and show a 2-second city pill.",
                    _ => new PushDemoWidget(),
                    """
                    new LiveVisitors
                    {
                        OnReady = card =>
                        {
                            card.PushVisitor(35.68, 139.69);
                            card.PushEvent(new LiveVisitorsEvent("e9", "Upgraded to Pro", "Tokyo", "JP", DateTimeOffset.UtcNow)
                            {
                                Latitude = 35.68,
                                Longitude = 139.69,
                            });
                        },
                    };
                    """),
                new ComponentDemoSection(
                    "Connection & empty states",
                    "Connecting and empty cards (Simulation = null) hold the exact geometry with rounded placeholder bars so nothing jumps when data arrives. Reconnecting retains the last snapshot under a warning dot.",
                    _ => new Div
                    {
                        Class = "flex w-full flex-col items-center gap-4 py-2",
                        Children =
                        [
                            new UIText("Connecting (placeholder geometry)") { Class = "text-xs font-medium text-muted" },
                            new LiveVisitors { Connection = LiveVisitorsConnection.Connecting },
                            new UIText("Reconnecting (last snapshot preserved)") { Class = "text-xs font-medium text-muted" },
                            new LiveVisitors { Connection = LiveVisitorsConnection.Reconnecting },
                            new UIText("No data (Simulation = null)") { Class = "text-xs font-medium text-muted" },
                            new LiveVisitors { Simulation = null },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "flex w-full min-w-0 flex-col gap-4",
                        Children =
                        [
                            new LiveVisitors { Connection = LiveVisitorsConnection.Connecting },
                            new LiveVisitors { Connection = LiveVisitorsConnection.Reconnecting },
                            new LiveVisitors { Simulation = null },
                        ],
                    };
                    """),
                new ComponentDemoSection(
                    "Compact narrow layout (< 520 px)",
                    "Below 520 px card width, padding tightens to 16 px and the Top pages and Signups and upgrades lists stack vertically.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full max-w-[440px]",
                                Children = [new LiveVisitors()],
                            },
                        ],
                    },
                    """
                    new Div
                    {
                        Class = "w-full max-w-[440px]",
                        Children = [new LiveVisitors()],
                    };
                    """),
                new ComponentDemoSection(
                    "Motion compliance (Reduced & Off)",
                    "Reduced motion keeps fades, bar eases, and 2 s city labels while suppressing arrival rings, pulsing halo, and row slides. Off switches everything instantaneously.",
                    _ => new Div
                    {
                        Class = "flex w-full flex-col items-center gap-4 py-2",
                        Children =
                        [
                            new UIText("MotionLevelOverride = ArcMotionLevel.Reduced") { Class = "text-xs font-medium text-muted" },
                            new LiveVisitors { MotionLevelOverride = ArcMotionLevel.Reduced },
                        ],
                    },
                    """
                    new LiveVisitors
                    {
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                    };
                    """),
            ],
            [
                new("Count", "int?", "null (simulated)", "Explicit live visitor count. Leave null to play Simulation; once set, app data wins over simulation."),
                new("Pages / MaxPages", "IReadOnlyList<LiveVisitorsPage>? / int", "null / 4", "Active pages sorted busiest-first with 280 ms eased bars and 0.28 s bounce-free slide springs."),
                new("Visitors", "IReadOnlyList<LiveVisitorsPing>?", "null", "Rolling window of geographic arrival pings plotted on the pre-baked Natural Earth dot matrix."),
                new("Events / MaxEvents", "IReadOnlyList<LiveVisitorsEvent>? / int", "null / 4", "Recent conversions with country code chips, live-aging timestamps, and 2 s map city labels."),
                new("Connection", "LiveVisitorsConnection", "Live", "Stream health: Live/Connected, Connecting (placeholders), Reconnecting (warning), or Offline (danger)."),
                new("IsPaused / IsPauseVisible", "bool / bool", "false / true", "Freezes the current snapshot and stops the clock loop cleanly; optional Pause/Resume toggle button."),
                new("Simulation", "LiveVisitorsSimulation?", "CreateDefault()", "Deterministic seeded traffic simulation; set explicitly to null for an empty No data card."),
                new("Labels", "LiveVisitorsLabels", "Default", "Complete localization table for headings, statuses, relative times, country names, and screen-reader sentences."),
                new("PushVisitor / PushEvent", "method", "—", "Imperatively push single arrivals (6 s map lifetime) or conversions (stronger ring + 2 s city label)."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance."),
            ],
            Guidance: "Use LiveVisitors for realtime telemetry dashboards and launch-day presence monitors. Pass live snapshots via Count/Pages/Visitors/Events or push single arrivals via PushVisitor/PushEvent; never put personally identifiable data like emails in the conversion ticker.");
    }

    private sealed partial class PushDemoWidget : Component
    {
        private static readonly (string City, string Country, double Lat, double Lon)[] s_spots =
        [
            ("Tokyo", "JP", 35.68, 139.69),
            ("Berlin", "DE", 52.52, 13.40),
            ("San Francisco", "US", 37.77, -122.42),
            ("São Paulo", "BR", -23.55, -46.63),
            ("Sydney", "AU", -33.87, 151.21),
            ("London", "GB", 51.51, -0.13),
        ];

        private LiveVisitors? _card;
        private int _spotIdx;
        private int _count = 84;

        protected override Node Build()
        {
            var now = DateTimeOffset.UtcNow;
            var card = new LiveVisitors
            {
                Count = _count,
                Pages =
                [
                    new("/pricing", 32),
                    new("/", 24),
                    new("/docs/quickstart", 18),
                    new("/changelog", 10),
                ],
                Visitors =
                [
                    new("seed-1", 51.51, -0.13) { City = "London" },
                    new("seed-2", 40.71, -74.01) { City = "New York" },
                ],
                Events =
                [
                    new("seed-ev-1", "Signed up", "Berlin", "DE", now.AddSeconds(-18)) { Latitude = 52.52, Longitude = 13.40 },
                    new("seed-ev-2", "Upgraded to Pro", "London", "GB", now.AddMinutes(-2)) { Latitude = 51.51, Longitude = -0.13 },
                ],
                OnReady = c => _card = c,
            };

            var pushVisitBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer",
                OnClick = _ =>
                {
                    if (_card is null) return;
                    var spot = s_spots[_spotIdx++ % s_spots.Length];
                    _count++;
                    _card.Count = _count;
                    _card.PushVisitor(new LiveVisitorsPing(string.Empty, spot.Lat, spot.Lon, LiveVisitorsPingKind.Visit) { City = spot.City });
                },
                Children = [new UIText("Push arrival")],
            };

            var pushConvBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer",
                OnClick = _ =>
                {
                    if (_card is null) return;
                    var spot = s_spots[_spotIdx++ % s_spots.Length];
                    _count += 2;
                    _card.Count = _count;
                    _card.PushEvent(new LiveVisitorsEvent(
                        string.Empty,
                        _spotIdx % 2 == 0 ? "Upgraded to Pro" : "Signed up",
                        spot.City,
                        spot.Country,
                        DateTimeOffset.UtcNow)
                    {
                        Latitude = spot.Lat,
                        Longitude = spot.Lon,
                    });
                },
                Children = [new UIText("Push conversion")],
            };

            return new Div
            {
                Class = "flex w-full flex-col items-center gap-3 py-2",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children = [pushVisitBtn, pushConvBtn],
                    },
                    card,
                ],
            };
        }
    }

    private static LiveVisitorsConnection ParseConnection(string value) => value switch
    {
        "Connecting" => LiveVisitorsConnection.Connecting,
        "Reconnecting" => LiveVisitorsConnection.Reconnecting,
        "Offline" => LiveVisitorsConnection.Offline,
        _ => LiveVisitorsConnection.Live,
    };

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };

    private static int ParseInt(string value, int fallback)
        => int.TryParse(value, out int n) ? n : fallback;

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;
}
