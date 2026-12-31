using System;
using System.Collections.Generic;
using AwAUI.Svg;
using static AwA.Arc.Special.Ai.ProviderStatusHealth;
using static AwA.Arc.Special.Ai.ProviderStatusStage;

namespace AwA.Arc.Special.Ai;

public sealed partial class ProviderStatus
{
    /// <summary>A six-provider dashboard with a local, repeatable incident feed. No requests are sent.</summary>
    public static ProviderStatus CreateCloudDashboard() => new()
    {
        Simulation = ProviderStatusSimulation.CreateCloudFeed(),
        ExpandedId = "openai",
        Labels = new ProviderStatusLabels
        {
            CheckNow = "Refresh now",
            Retry = "Retry now",
            NextCheck = static seconds => FormattableString.Invariant($"Refresh in {seconds}s"),
            NextCheckShort = static seconds => FormattableString.Invariant($"Refresh in {seconds}s"),
            SampleFootnote = "Simulated uptime over 30 days.",
            DayUptime = static percent => percent,
            Percent = static value => value >= 100 ? "100%" : FormattableString.Invariant($"{value:0.00}%"),
        },
    };

    private bool CloudDashboard => UsesSample && Simulation!.IsCloudFeed;
}

public sealed partial class ProviderStatusSimulation
{
    internal bool IsCloudFeed { get; private init; }

    /// <summary>Offline example. The clock, latencies, status notes, and dates are simulated.</summary>
    public static ProviderStatusSimulation CreateCloudFeed()
    {
        var checks = new List<ProviderStatusSimulationStep>(12);
        for (int i = 0; i < 12; i++)
            checks.Add(i == 6 ? new() { Fails = true } : new() { Providers = CloudCheck(i) });
        return new()
        {
            IsCloudFeed = true,
            CheckDelay = TimeSpan.FromMilliseconds(650),
            Interval = TimeSpan.FromSeconds(8),
            Steps = checks,
        };
    }

    private static IReadOnlyList<ProviderStatusItem> CloudCheck(int step)
    {
        ReadOnlySpan<int> latency = step switch
        {
            0 => [412, 2140, 1380, 367, 448, 543],
            1 => [426, 2220, 1420, 349, 462, 504],
            2 => [403, 842, 913, 359, 439, 527],
            3 => [434, 526, 1010, 356, 470, 509],
            4 => [395, 557, 597, 370, 431, 540],
            5 => [418, 534, 607, 824, 454, 517],
            7 => [400, 549, 604, 788, 436, 532],
            8 => [431, 531, 618, 850, 467, 514],
            9 => [408, 541, 595, 804, 444, 524],
            10 => [423, 538, 626, 344, 459, 521],
            _ => [405, 552, 587, 375, 441, 535],
        };
        const string sol = "Elevated error rates on GPT-6.1 Sol";
        const string argon = "Increased latency for Gemini 4 Argon";
        const string large = "Elevated errors on Mistral Large 4";
        var api = step <= 3 ? Incident("sol", sol, step + 1,
            new(Investigating, "14:02 UTC", "We are seeing elevated 5xx errors on the Responses API for GPT-6.1 Sol. GPT-6 Luna is not affected."),
            new(Identified, "14:19 UTC", "One inference cluster has insufficient capacity. We are shifting traffic to other regions."),
            new(Monitoring, "14:41 UTC", "Error rates are near normal. Some requests may still be slower as traffic rebalances."),
            new(Resolved, "14:58 UTC", "Error rates and latency have stayed normal for 15 minutes. The incident is resolved.")) : null;
        var slow = step <= 4 ? Incident("argon", argon, 2 + step / 2,
            new(Investigating, "13:37 UTC", "Some requests to Gemini 4 Argon in us-central1 see a longer time to first token."),
            new(Identified, "13:55 UTC", "A configuration change increased queue times on one serving pool. A rollback is in progress."),
            new(Monitoring, "14:24 UTC", "The rollback finished and latency is improving across us-central1."),
            new(Resolved, "14:50 UTC", "Latency has returned to normal in every region. The incident is resolved.")) : null;
        var chat = step is >= 5 and <= 10 ? Incident("large", large, step switch { 5 or 7 => 1, 8 => 2, 10 => 4, _ => 3 },
            new(Investigating, "15:06 UTC", "Some requests to Mistral Large 4 chat completions in the EU region are returning 503 errors."),
            new(Identified, "15:18 UTC", "A node pool upgrade failed. We are bringing replacement capacity online."),
            new(Monitoring, "15:31 UTC", "Capacity has recovered and errors have stopped. We are monitoring the EU region."),
            new(Resolved, "15:47 UTC", "Mistral Large 4 has stayed stable for 15 minutes. The incident is resolved.")) : null;
        return
        [
            Provider("anthropic", "Anthropic", "Claude Opus 5.5, Sonnet 5.5", AiMarks.Anthropic, latency[0], Operational, null,
                (11, 99.15, Degraded, "Elevated errors on Claude Opus 5.5 for 41 min"),
                (23, 99.65, Degraded, "Slow responses on the Messages API for 17 min")),
            Provider("openai", "OpenAI", "GPT-6.1 Sol, GPT-6 Luna", AiMarks.OpenAi, latency[1],
                step < 2 ? Outage : step == 2 ? Degraded : Operational, api,
                (5, 92.08, Outage, "API outage for 1 h 54 min"),
                (19, 99.38, Degraded, "Elevated latency on GPT-6 Luna for 30 min"),
                (29, 96.94, Outage, sol)),
            Provider("google", "Google Gemini", "Gemini 4 Argon, 3.8 Flash", AiMarks.Gemini, latency[2],
                step <= 3 ? Degraded : Operational, slow,
                (14, 99.50, Degraded, "Increased errors in europe-west4 for 24 min"),
                (29, 98.48, Degraded, argon)),
            Provider("mistral", "Mistral AI", "Mistral Large 4", AiMarks.Mistral, latency[3],
                step is >= 5 and < 10 ? Degraded : Operational, chat,
                (8, 94.24, Outage, "La Plateforme API unavailable for 1 h 23 min"),
                (29, step < 5 ? 100 : 99.15, step < 5 ? Operational : Degraded, step < 5 ? null : large)),
            Provider("xai", "xAI", "Grok 4.7", AiMarks.Xai, latency[4], Operational, null,
                (3, 99.54, Degraded, "Elevated errors on Grok 4.7 for 22 min"),
                (26, 99.75, Degraded, "Slow image generation for 12 min")),
            Provider("bedrock", "Amazon Bedrock", "Claude Sonnet 5.5 in us-east-1", AiMarks.Aws, latency[5], Operational, null,
                (17, 99.00, Degraded, "Throttling errors in us-east-1 for 48 min")),
        ];

        static ProviderStatusIncident Incident(string id, string title, int count, params ProviderStatusUpdate[] updates)
            => new(id, title, updates[..count]);

        static ProviderStatusItem Provider(string id, string name, string detail, SvgDocument mark,
            int latency, ProviderStatusHealth health, ProviderStatusIncident? incident,
            params (int Day, double Uptime, ProviderStatusHealth Health, string? Note)[] issues)
        {
            var days = new ProviderStatusDay[30];
            var start = new DateOnly(2026, 9, 28);
            for (int day = 0; day < days.Length; day++)
                days[day] = new() { Date = start.AddDays(day), Health = Operational, Uptime = 100 };
            foreach (var issue in issues)
                days[issue.Day] = days[issue.Day] with { Health = issue.Health, Uptime = issue.Uptime, Note = issue.Note };
            return new()
            {
                Id = id, Name = name, Detail = detail, Mark = mark, LatencyMs = latency,
                Health = health, Incident = incident, Days = days,
            };
        }
    }
}
