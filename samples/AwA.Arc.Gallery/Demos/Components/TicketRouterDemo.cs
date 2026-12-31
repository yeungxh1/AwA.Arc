using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="TicketRouter"/>,
/// overriding <c>"ticket-router"</c> and its <c>special-ai-agents</c> item via
/// <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class TicketRouterDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("ticket-router", BuildSpec);
        ComponentDemoRegistry.RegisterSpecialItem(
            "special-ai-agents",
            "TicketRouter",
            new SpecialDemoItem(
                "TicketRouter",
                "1:1 Arc AI support ticket triage & routing card: incoming multi-channel ticket card with 100 ms/160 ms crossfade, shimmering classifier strip, staggered Intent/Sentiment/Confidence/Route chips, 240 ms connector tree pulse, rolling lane counts, landing row highlight, and one-click review confirmation with 0 per-frame DOM rebuilds.",
                static () => new TicketRouter
                {
                    Simulation = TicketRouterSimulation.CreateInbox(),
                    AutoPlay = true,
                }));
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "TicketRouter",
            [
                new PlaygroundKnob(
                    "Preset",
                    PlaygroundKnobKind.Choice,
                    "Support",
                    Group: "Inbox",
                    Choices:
                    [
                        new("Support", "Support Inbox · 6 tickets"),
                        new("Enterprise", "Enterprise Queue · 4 tickets"),
                    ]),
                new PlaygroundKnob(
                    "Speed",
                    PlaygroundKnobKind.Choice,
                    "1",
                    Group: "Playback",
                    Choices:
                    [
                        new("0.5", "0.5× (Slow)"),
                        new("1", "1× (~2s / ticket)"),
                        new("2", "2× (Fast)"),
                    ]),
                new PlaygroundKnob(
                    "ReviewThreshold",
                    PlaygroundKnobKind.Choice,
                    "0.70",
                    Group: "Classifier",
                    Choices:
                    [
                        new("0.60", "60% threshold"),
                        new("0.70", "70% threshold"),
                        new("0.85", "85% threshold"),
                    ]),
                new PlaygroundKnob("AutoPlay", PlaygroundKnobKind.Switch, true, Group: "Playback"),
                new PlaygroundKnob(
                    "Layout",
                    PlaygroundKnobKind.Choice,
                    "Wide",
                    Group: "Layout",
                    Choices:
                    [
                        new("Wide", "Wide (≥600 px · 4 cols)"),
                        new("Narrow", "Narrow (<600 px · 2×2)"),
                        new("Compact", "Compact (<400 px)"),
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
                string preset = KnobString(values, "Preset", "Support");
                double speed = double.TryParse(KnobString(values, "Speed", "1"), NumberStyles.Float, CultureInfo.InvariantCulture, out double s) ? s : 1.0;
                double threshold = double.TryParse(KnobString(values, "ReviewThreshold", "0.70"), NumberStyles.Float, CultureInfo.InvariantCulture, out double th) ? th : 0.70;
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                var layout = ParseLayout(KnobString(values, "Layout", "Wide"));
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                var sim = string.Equals(preset, "Enterprise", StringComparison.OrdinalIgnoreCase)
                    ? TicketRouterSimulation.CreateEnterpriseQueue()
                    : TicketRouterSimulation.CreateDefault();

                return new TicketRouter
                {
                    Key = FormattableString.Invariant($"tr-pg-{preset}-{speed:0.##}-{threshold:0.##}-{autoPlay}-{layout}-{motion}"),
                    Simulation = sim,
                    Speed = speed,
                    ReviewThreshold = threshold,
                    AutoPlay = autoPlay,
                    LayoutModeOverride = layout,
                    MotionLevelOverride = motion,
                };
            },
            values =>
            {
                string preset = KnobString(values, "Preset", "Support");
                string speed = KnobString(values, "Speed", "1");
                string threshold = KnobString(values, "ReviewThreshold", "0.70");
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                string layout = KnobString(values, "Layout", "Wide");
                string motion = KnobString(values, "Motion", "Full");
                string simCall = preset == "Enterprise"
                    ? "TicketRouterSimulation.CreateEnterpriseQueue()"
                    : "TicketRouterSimulation.CreateDefault()";

                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine("@using AwA.Arc.Special.Ai");
                sb.AppendLine();
                sb.AppendLine("<TicketRouter");
                sb.AppendLine($"    Simulation=\"{simCall}\"");
                if (speed != "1") sb.AppendLine($"    Speed=\"{speed}\"");
                if (threshold != "0.70") sb.AppendLine($"    ReviewThreshold=\"{threshold}\"");
                if (!autoPlay) sb.AppendLine("    AutoPlay=\"false\"");
                if (layout != "Wide") sb.AppendLine($"    LayoutModeOverride=\"TicketRouterLayoutMode.{layout}\"");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride=\"ArcMotionLevel.{motion}\"");
                sb.Append("/>");
                return sb.ToString();
            },
            values =>
            {
                string preset = KnobString(values, "Preset", "Support");
                string speed = KnobString(values, "Speed", "1");
                string threshold = KnobString(values, "ReviewThreshold", "0.70");
                bool autoPlay = KnobBool(values, "AutoPlay", true);
                string layout = KnobString(values, "Layout", "Wide");
                string motion = KnobString(values, "Motion", "Full");
                string simCall = preset == "Enterprise"
                    ? "TicketRouterSimulation.CreateEnterpriseQueue()"
                    : "TicketRouterSimulation.CreateDefault()";

                var sb = new StringBuilder();
                sb.AppendLine("new TicketRouter");
                sb.AppendLine("{");
                sb.AppendLine($"    Simulation = {simCall},");
                if (speed != "1") sb.AppendLine($"    Speed = {speed},");
                if (threshold != "0.70") sb.AppendLine($"    ReviewThreshold = {threshold},");
                if (!autoPlay) sb.AppendLine("    AutoPlay = false,");
                if (layout != "Wide") sb.AppendLine($"    LayoutModeOverride = TicketRouterLayoutMode.{layout},");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "AI support ticket triage & routing",
                    "Follow each ticket from classification to assignment. Pause the inbox or confirm a suggested team in Needs review.",
                    _ => new TicketRouter { Simulation = TicketRouterSimulation.CreateInbox() },
                    """
                    new TicketRouter { Simulation = TicketRouterSimulation.CreateInbox() };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "Enterprise support queue (manual stepping & review)",
                    "Paused enterprise inbox with Billing, Engineering, Enterprise, and Needs review lanes. Click any ticket in Needs review to confirm its suggested lane and assign it round-robin, or click Route next to step manually.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new TicketRouter
                            {
                                Simulation = TicketRouterSimulation.CreateEnterpriseQueue(),
                                AutoPlay = false,
                                ReviewThreshold = 0.75,
                            },
                        ],
                    },
                    """
                    new TicketRouter
                    {
                        Simulation = TicketRouterSimulation.CreateEnterpriseQueue(),
                        AutoPlay = false,
                        ReviewThreshold = 0.75,
                    };
                    """),
                new ComponentDemoSection(
                    "Narrow 2×2 layout & Reduced motion",
                    "Below 600 px of content width, the 4 lanes fold into a 2×2 grid (max 2 visible rows per lane), the connector tree hides, and the Route target chip stacks onto a second row. Under Reduced motion, connector pulses and upward rises are dropped while clean opacity fades remain.",
                    _ => new Div
                    {
                        Class = "flex w-full justify-center py-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "w-full max-w-[500px]",
                                Children =
                                [
                                    new TicketRouter
                                    {
                                        Simulation = TicketRouterSimulation.CreateDefault(),
                                        AutoPlay = false,
                                        LayoutModeOverride = TicketRouterLayoutMode.Narrow,
                                        MotionLevelOverride = ArcMotionLevel.Reduced,
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new TicketRouter
                    {
                        Simulation = TicketRouterSimulation.CreateDefault(),
                        AutoPlay = false,
                        LayoutModeOverride = TicketRouterLayoutMode.Narrow,
                        MotionLevelOverride = ArcMotionLevel.Reduced,
                    };
                    """),
            ],
            [
                new ApiPropSpec("Title", "string", "\"Ticket routing\"", "Card title in the header."),
                new ApiPropSpec("Model / ModelName", "string?", "Simulation.Model", "Classifier model name shown in the header and classifying shimmer."),
                new ApiPropSpec("Lanes", "IReadOnlyList<TicketLane>?", "null", "Team lanes left to right (and optional review lane); null uses Simulation or 4 defaults."),
                new ApiPropSpec("Tickets", "IReadOnlyList<TicketMessage>?", "null", "Incoming support messages processed in order; null plays Simulation."),
                new ApiPropSpec("InitialRouted", "IReadOnlyList<RoutedTicket>?", "null", "Tickets already in lanes on first render, newest first."),
                new ApiPropSpec("Simulation", "TicketRouterSimulation?", "CreateDefault()", "Built-in inbox played when Tickets is null; set explicitly to null for empty state."),
                new ApiPropSpec("Classifier", "Func<TicketMessage, CancellationToken, Task<TicketClassification>>?", "null", "Async classifier delegate; throwing enters Failed state with Retry & Send to review."),
                new ApiPropSpec("Route", "Func<TicketMessage, TicketClassification, string>?", "DefaultRoute", "Maps a classified ticket to a team lane id."),
                new ApiPropSpec("ReviewThreshold", "double", "0.70", "Confidence below this routes tickets to the review lane with a suggested destination."),
                new ApiPropSpec("AutoPlay / IsPaused", "bool", "true / false", "Controls automatic playback and pause state."),
                new ApiPropSpec("Loop", "bool?", "null", "Null loops Simulation and stops on CaughtUp for custom Tickets."),
                new ApiPropSpec("MaxVisible", "int", "3", "Rows shown per lane (narrow/compact caps at 2)."),
                new ApiPropSpec("Speed", "double", "1.0", "Playback speed multiplier (~2 s per ticket at 1.0)."),
                new ApiPropSpec("LayoutModeOverride", "TicketRouterLayoutMode?", "null", "Overrides responsive layout breakpoint (Wide, Narrow, Compact)."),
                new ApiPropSpec("MotionLevelOverride", "ArcMotionLevel?", "null", "Overrides motion level (Full, Reduced, Off)."),
                new ApiPropSpec("OnTicketRouted", "Action<RoutedTicket>?", "null", "Fired whenever a ticket lands in a lane."),
                new ApiPropSpec("OnReviewApproved / OnReviewConfirmed", "Action<RoutedTicket>?", "null", "Fired when a review ticket is confirmed into its destination lane."),
                new ApiPropSpec("OnClassificationFailed", "Action<TicketMessage, Exception>?", "null", "Fired when Classifier throws."),
            ]);
    }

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

    private static TicketRouterLayoutMode ParseLayout(string value) => value switch
    {
        "Narrow" => TicketRouterLayoutMode.Narrow,
        "Compact" => TicketRouterLayoutMode.Compact,
        _ => TicketRouterLayoutMode.Wide,
    };
}
