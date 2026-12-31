using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AwA.Arc.Special.Ai;

/// <summary>One simulated check of a <see cref="ProviderStatusSimulation"/>: what it returns, or that it fails.</summary>
public sealed class ProviderStatusSimulationStep
{
    /// <summary>The providers the check returns.</summary>
    public IReadOnlyList<ProviderStatusItem> Providers { get; set; } = [];

    /// <summary>The check fails instead: the card shows its error state, keeps the last results and retries.</summary>
    public bool Fails { get; set; }
}

/// <summary>
/// A simulated status feed for a <see cref="ProviderStatus"/> that has no <see cref="ProviderStatus.Providers"/> and no
/// <see cref="ProviderStatus.RefreshHandler"/> (1:1 port of official <c>TKCode.Arc.ProviderStatusSimulation</c>).
/// The card shows the first step's providers, then runs a simulated check every <see cref="Interval"/> on its countdown
/// (or when the refresh button is pressed): each check takes <see cref="CheckDelay"/> and moves to the next step,
/// looping, so incidents can open, post updates, fail on step 9, and resolve.
/// </summary>
public sealed partial class ProviderStatusSimulation
{
    /// <summary>Default 11-step story length before looping.</summary>
    public const int DefaultStoryLength = 11;

    /// <summary>Index of the failing check step in the default story.</summary>
    public const int DefaultFailingStep = 9;

    private IReadOnlyList<ProviderStatusSimulationStep> _steps = [];

    /// <summary>The story, one step per check; the first step is what the card shows before any check.</summary>
    public IReadOnlyList<ProviderStatusSimulationStep> Steps
    {
        get => _steps;
        set
        {
            _steps = value ?? [];
            Restart();
        }
    }

    /// <summary>How often the simulation checks again (8 seconds by default).</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromSeconds(8);

    /// <summary>How long a simulated check takes (900ms by default).</summary>
    public TimeSpan CheckDelay { get; set; } = TimeSpan.FromMilliseconds(900);

    /// <summary>How many checks have run since the start.</summary>
    public int Check { get; private set; }

    /// <summary>The providers of the last successful step (the first step's before any check).</summary>
    public IReadOnlyList<ProviderStatusItem> Current { get; private set; } = [];

    /// <summary>Starts the story again from its first step.</summary>
    public void Restart()
    {
        Check = 0;
        Current = _steps.Count > 0 ? _steps[0].Providers : [];
    }

    /// <summary>
    /// Advances synchronously to the next step and returns its providers, or throws
    /// <see cref="ProviderStatusSimulationException"/> when the step fails.
    /// Used by <see cref="ProviderStatus"/> after scheduling <see cref="CheckDelay"/> on <see cref="AwAUI.UIClock"/>.
    /// </summary>
    internal IReadOnlyList<ProviderStatusItem> AdvanceStep()
    {
        int next = Check + 1;
        Check = next;
        if (_steps.Count == 0)
        {
            return Current;
        }
        var step = _steps[next % _steps.Count];
        if (step.Fails)
        {
            throw new ProviderStatusSimulationException();
        }
        Current = step.Providers;
        return Current;
    }

    /// <summary>
    /// Runs the next check: waits <see cref="CheckDelay"/>, moves to the next step and returns its providers, or throws when
    /// the step fails.
    /// </summary>
    public async Task<IReadOnlyList<ProviderStatusItem>> CheckAsync(CancellationToken cancellationToken)
    {
        if (CheckDelay > TimeSpan.Zero)
        {
            await Task.Delay(CheckDelay, cancellationToken);
        }
        cancellationToken.ThrowIfCancellationRequested();
        return AdvanceStep();
    }

    /// <summary>
    /// Creates the official 11-step, 6-provider Arc sample story (Northwind AI, Contoso Labs, Fabrikam,
    /// Northwind AI EU, Contoso Labs Batch with padded No-data days, and Fabrikam Edge with a maintenance gap).
    /// </summary>
    public static ProviderStatusSimulation CreateDefault(int historyDays = ProviderStatusFormat.WindowDays, DateTimeOffset? now = null)
    {
        var anchor = now ?? DateTimeOffset.UtcNow;
        var steps = BuildStorySteps(anchor, historyDays);
        return new ProviderStatusSimulation
        {
            Interval = TimeSpan.FromSeconds(8),
            CheckDelay = TimeSpan.FromMilliseconds(900),
            Steps = steps,
        };
    }

    /// <summary>Builds the 11-step sample story with <paramref name="historyDays"/> daily entries per provider.</summary>
    public static IReadOnlyList<ProviderStatusSimulationStep> BuildStorySteps(DateTimeOffset now, int historyDays = ProviderStatusFormat.WindowDays)
    {
        int window = Math.Clamp(historyDays, 7, 180);
        var list = new List<ProviderStatusSimulationStep>(DefaultStoryLength);
        for (int step = 0; step < DefaultStoryLength; step++)
        {
            list.Add(step == DefaultFailingStep
                ? new ProviderStatusSimulationStep { Fails = true }
                : new ProviderStatusSimulationStep { Providers = BuildSampleProviders(step, now, window) });
        }
        return list;
    }

    /// <summary>Builds the 6 sample providers for a given step in the looping story.</summary>
    public static IReadOnlyList<ProviderStatusItem> BuildSampleProviders(int check, DateTimeOffset now, int historyDays = ProviderStatusFormat.WindowDays)
    {
        int step = ((check % DefaultStoryLength) + DefaultStoryLength) % DefaultStoryLength;
        int window = Math.Clamp(historyDays, 7, 180);
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var minute = new DateTimeOffset(
            now.UtcDateTime.Year,
            now.UtcDateTime.Month,
            now.UtcDateTime.Day,
            now.UtcDateTime.Hour,
            now.UtcDateTime.Minute,
            0,
            TimeSpan.Zero);

        var northwind = new ProviderStatusItem
        {
            Id = "northwind",
            Name = "Northwind AI",
            Mark = ArcIcons.Zap,
            Detail = "Atlas 3 Pro · Atlas 3",
            Region = "us-east-1",
            Health = step switch
            {
                <= 1 => ProviderStatusHealth.Outage,
                <= 3 => ProviderStatusHealth.Degraded,
                _ => ProviderStatusHealth.Operational,
            },
            LatencyMs = Latency(412, check, 0, step <= 1 ? 4.6 : step <= 3 ? 1.6 : 1.0),
            Days = History(
                0,
                today,
                window,
                step <= 5
                    ? (98.62, "Elevated error rates on Atlas 3 Pro since this morning.", 1, "42 min")
                    : (98.90, "Elevated error rates for 38 minutes.", 1, "38 min"),
                [
                    (6, 99.82, "Slower responses in one region.", 1, "14 min"),
                    (17, 98.40, "API errors for 52 minutes.", 2, "52 min"),
                ]),
            Incident = step > 5
                ? null
                : BuildIncident(
                    "nw-errors",
                    "Elevated error rates on Atlas 3 Pro",
                    minute.AddMinutes(-14),
                    [
                        (ProviderStatusStage.Investigating, 0, "We are seeing elevated error rates on Atlas 3 Pro and are looking into it."),
                        (ProviderStatusStage.Identified, 6, "A bad configuration change on our inference gateway is the cause. We are rolling it back."),
                        (ProviderStatusStage.Monitoring, 11, "The rollback is complete and error rates are back to normal. We are watching closely."),
                        (ProviderStatusStage.Resolved, 14, "This incident is resolved. Requests made during it can be retried safely."),
                    ],
                    step switch
                    {
                        0 => 1,
                        1 => 2,
                        <= 3 => 3,
                        _ => 4,
                    },
                    ["us-east-1", "us-west-2"]),
        };

        var contoso = new ProviderStatusItem
        {
            Id = "contoso",
            Name = "Contoso Labs",
            Mark = ArcIcons.Sparkles,
            Detail = "Atlas Vision",
            Region = "us-west-2",
            Health = step <= 1 ? ProviderStatusHealth.Degraded : ProviderStatusHealth.Operational,
            LatencyMs = Latency(620, check, 1, step <= 1 ? 3.1 : step == 2 ? 1.3 : 1.0),
            Days = History(
                1,
                today,
                window,
                (99.74, "Slower responses on Atlas Vision for about 40 minutes.", 1, "40 min"),
                [
                    (11, 99.86, "Image uploads slower than usual.", 1, "18 min"),
                    (23, 99.50, "Some requests timed out.", 1, "24 min"),
                ]),
            Incident = step > 3
                ? null
                : BuildIncident(
                    "cl-slow",
                    "Slower responses on Atlas Vision",
                    minute.AddMinutes(-9),
                    [
                        (ProviderStatusStage.Investigating, 0, "Atlas Vision is answering more slowly than usual. We are investigating."),
                        (ProviderStatusStage.Identified, 4, "A capacity shortfall in one region is the cause. More capacity is coming online."),
                        (ProviderStatusStage.Monitoring, 7, "Response times are recovering. We are monitoring."),
                        (ProviderStatusStage.Resolved, 9, "Response times have been normal for 15 minutes. This incident is resolved."),
                    ],
                    step + 1,
                    ["us-west-2"]),
        };

        bool fabrikamOpen = step is >= 6 and <= 8;
        var fabrikam = new ProviderStatusItem
        {
            Id = "fabrikam",
            Name = "Fabrikam",
            Mark = ArcIcons.Layers3,
            Detail = "Atlas Mini",
            Region = "global-edge",
            Health = step == 6 ? ProviderStatusHealth.Degraded : ProviderStatusHealth.Operational,
            LatencyMs = Latency(280, check, 2, step == 6 ? 2.2 : 1.0),
            Days = History(
                2,
                today,
                window,
                step >= 6
                    ? (99.88, "A short rise in errors on Atlas Mini.", 1, "9 min")
                    : (100.0, null, 0, null),
                [
                    (3, 99.93, null, 0, null),
                    (20, 98.70, "Streaming responses stopped early for an hour.", 1, "60 min"),
                ]),
            Incident = !fabrikamOpen
                ? null
                : BuildIncident(
                    "fb-errors",
                    "Errors on streaming responses",
                    minute.AddMinutes(-5),
                    [
                        (ProviderStatusStage.Investigating, 0, "Some streaming responses from Atlas Mini end early. We are investigating."),
                        (ProviderStatusStage.Monitoring, 3, "A fix is deployed and streams complete again. We are monitoring."),
                        (ProviderStatusStage.Resolved, 5, "This incident is resolved."),
                    ],
                    step - 5,
                    ["global-edge"]),
        };

        var northwindEu = new ProviderStatusItem
        {
            Id = "northwind-eu",
            Name = "Northwind AI EU",
            Mark = ArcIcons.Globe,
            Detail = "Atlas 3 · EU data residency",
            Region = "eu-central-1",
            Health = ProviderStatusHealth.Operational,
            LatencyMs = Latency(455, check, 3, 1.0),
            Days = History(
                3,
                today,
                window,
                (100.0, null, 0, null),
                [(9, 99.81, "Elevated latency after a network change.", 1, "16 min")]),
        };

        var batch = new ProviderStatusItem
        {
            Id = "contoso-batch",
            Name = "Contoso Labs Batch",
            Mark = ArcIcons.Server,
            Detail = "Atlas 3 Pro · batch jobs",
            Region = "us-central-1",
            Health = ProviderStatusHealth.Operational,
            LatencyMs = Latency(1340, check, 4, 1.0),
            // Monitoring started 24 days ago (in 30-day window): older days pad as No data.
            Days = History(
                4,
                today,
                window,
                (100.0, null, 0, null),
                [(14, 99.40, "Jobs queued longer than usual.", 1, "27 min")],
                startDay: Math.Min(6, window / 5)),
        };

        var edge = new ProviderStatusItem
        {
            Id = "fabrikam-edge",
            Name = "Fabrikam Edge",
            Detail = "Atlas Mini · regional fallback",
            Region = "ap-northeast-1",
            Health = ProviderStatusHealth.Operational,
            LatencyMs = Latency(190, check, 5, 1.0),
            Days = History(
                5,
                today,
                window,
                (100.0, null, 0, null),
                [(19, null, "Checks were paused for maintenance.", 0, null)]),
        };

        return [northwind, contoso, fabrikam, northwindEu, batch, edge];
    }

    private static double Latency(double baseMs, int check, int provider, double factor)
    {
        double wobble = (Noise(provider * 131 + check * 17) - 0.5) * 0.16;
        return Math.Round(baseMs * factor * (1.0 + wobble));
    }

    private static double Noise(int seed)
    {
        unchecked
        {
            uint x = (uint)seed * 2654435761u;
            x ^= x >> 15;
            x *= 2246822519u;
            x ^= x >> 13;
            return (x & 0xFFFFFF) / (double)0x1000000;
        }
    }

    private static List<ProviderStatusDay> History(
        int provider,
        DateOnly today,
        int window,
        (double? Uptime, string? Note, int Incidents, string? Duration) todayValue,
        (int Day, double? Uptime, string? Note, int Incidents, string? Duration)[] events,
        int startDay = 0)
    {
        var days = new List<ProviderStatusDay>(window);
        var first = today.AddDays(-(window - 1));
        int offset = window - ProviderStatusFormat.WindowDays;

        for (int d = startDay; d < window; d++)
        {
            double? uptime = 100.0;
            string? note = null;
            int incidents = 0;
            string? duration = null;

            double noise = Noise(provider * 977 + d * 31);
            if (noise < 0.22)
            {
                uptime = Math.Round(99.94 + noise * 0.25, 2);
            }
            else if (window > ProviderStatusFormat.WindowDays && d < offset && noise > 0.965)
            {
                uptime = Math.Round(99.55 + (noise - 0.965) * 8.0, 2);
                note = "Transient regional latency spike.";
                incidents = 1;
                duration = "12 min";
            }

            for (int e = 0; e < events.Length; e++)
            {
                int targetDay = events[e].Day + Math.Max(0, offset);
                if (targetDay == d)
                {
                    uptime = events[e].Uptime;
                    note = events[e].Note;
                    incidents = events[e].Incidents;
                    duration = events[e].Duration;
                }
            }

            if (d == window - 1)
            {
                uptime = todayValue.Uptime;
                note = todayValue.Note;
                incidents = todayValue.Incidents;
                duration = todayValue.Duration;
            }

            days.Add(new ProviderStatusDay
            {
                Date = first.AddDays(d),
                Uptime = uptime,
                Note = note,
                IncidentCount = incidents,
                IncidentDuration = duration,
            });
        }
        return days;
    }

    private static ProviderStatusIncident BuildIncident(
        string id,
        string title,
        DateTimeOffset start,
        (ProviderStatusStage Stage, int Minutes, string Message)[] script,
        int posted,
        IReadOnlyList<string>? regions)
    {
        int count = Math.Clamp(posted, 0, script.Length);
        var updates = new List<ProviderStatusUpdate>(count);
        for (int i = 0; i < count; i++)
        {
            updates.Add(new ProviderStatusUpdate
            {
                Stage = script[i].Stage,
                At = start.AddMinutes(script[i].Minutes),
                Message = script[i].Message,
            });
        }
        return new ProviderStatusIncident
        {
            Id = id,
            Title = title,
            Updates = updates,
            AffectedRegions = regions,
        };
    }
}

/// <summary>The failure of a simulated check whose step <see cref="ProviderStatusSimulationStep.Fails"/>.</summary>
internal sealed class ProviderStatusSimulationException : Exception
{
}
