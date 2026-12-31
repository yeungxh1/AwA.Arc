using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme performance test suite for <see cref="GenerationStats"/> against official
/// <c>TKCode.Arc.Special.Ai/Ai/GenerationStats</c>:
/// <list type="bullet">
///   <item>Exact formatting parity (Latency, Speed, Tokens, Cost, Price, DeriveSpeed, CostRows, TotalTokens, EMA Smooth, 48-cap pairwise compression, AOT-safe JSON).</item>
///   <item>Deterministic <see cref="GenerationStatsSimulation"/> (Idle -> Waiting -> 4+ token chunks -> Done, Hold while expanded, FailAtTokens + Retry recovery).</item>
///   <item>Live host-fed streaming (Waiting live TTFT, Streaming speed/sparkline/cost, Done exact settle + single announcement, Stopped + new request reset, Error row + Retry).</item>
///   <item>Details toggle (click, Enter, Space, code-only IsExpanded without event), Copy JSON, responsive breakpoints (&lt;600px 2×2 grid, &lt;440px icon-only Details &amp; hidden Rate column), Inline variant, custom labels, custom SVG mark vs monogram.</item>
///   <item>Extreme performance: 0 per-frame DOM rebuilds (<c>BuildCount</c> strictly constant across 180+ streaming frames, even with Breakdown open), zero idle timers once settled/paused/idle/Off/unmounted, Light &amp; Dark OKLCH rasterization, and 100% backward compatibility with legacy <see cref="GenerationStats"/> API.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class GenerationStatsFidelityTests
{
    [Fact]
    public void Example_ShowsFourPricedResponsesAndRecoversAtTheRecordedToken()
    {
        var simulation = GenerationStatsSimulation.CreateTour();
        string[] names = ["Claude Sonnet 5.5", "GPT-6.1 Sol", "Gemini 3.8 Flash", "Mistral Large 4"];
        int[] totals = [6498, 4490, 9058, 4476];
        int[] times = [3400, 3600, 2960, 3320];
        string[] prices = ["$0.0077", "$0.0106", "$0.0025", "$0.0104"];
        int failed = 0;
        for (int turn = 0; turn < 8; turn++)
        {
            int index = turn % 4;
            for (int i = 0; i < 360; i++)
            {
                simulation.Advance(.04);
                if (simulation.Status == GenerationStatus.Error)
                {
                    Assert.Equal(3, index);
                    Assert.Equal(131L, simulation.Usage.OutputTokens);
                    failed++;
                    simulation.Retry();
                }
                if (simulation.Index == index && simulation.Status == GenerationStatus.Done) break;
            }
            Assert.Equal(names[index], simulation.Run.Model!.Name);
            Assert.Equal(times[index], simulation.Usage.Duration!.Value.TotalMilliseconds);
            Assert.Equal(totals[index], GenerationStatsFormat.TotalTokens(simulation.Usage));
            Assert.Equal(prices[index], GenerationStatsFormat.CostText(
                GenerationStatsFormat.TotalCost(simulation.Usage, simulation.Run.Pricing)!.Value, "$"));
            Assert.False(simulation.ShowDetails);
            simulation.Advance(1);
            Assert.True(simulation.ShowDetails);
        }
        Assert.Equal(2, failed);
    }

    [Fact]
    public void Tour_ReflowsMetricsAndHeaderAtTheContentBoxBoundaries()
    {
        using var host = new SpecialTestHost(width: 640, height: 700);
        var stats = GenerationStats.CreateExample();
        stats.MotionLevelOverride = ArcMotionLevel.Off;
        host.Mount(stats);

        foreach (int width in new[] { 640, 603, 602, 599, 443, 442, 353, 352, 304, 353, 443, 603 })
        {
            host.Layout(width, 700);
            var card = host.FindBySlot("arc-generation-stats")!.BoundingRect;
            var toggle = host.FindBySlot("arc-generation-stats-toggle")!.BoundingRect;
            var first = host.FindBySlot("arc-generation-stats-cell-ttft")!.BoundingRect;
            var output = host.FindBySlot("arc-generation-stats-cell-output")!.BoundingRect;
            Assert.Equal(width <= 602, stats.IsNarrow);
            Assert.Equal(width <= 442, stats.IsCompact);
            Assert.Equal(width <= 352 ? 180f : width <= 602 ? 172f : 116f, card.Height);
            Assert.Equal(width <= 602 ? 56f : 0f, output.Y - first.Y);
            Assert.Equal(32f, toggle.Height);
            Assert.Equal(width <= 442, toggle.Width == 32f);
        }
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Tour_SamplesRecentThroughputButDisplaysTheWholeRunAverage()
    {
        using var host = new SpecialTestHost(width: 599, height: 660);
        var stats = GenerationStats.CreateExample();
        stats.MotionLevelOverride = ArcMotionLevel.Full;
        host.Mount(stats);
        for (int i = 0; i < 100; i++) host.AdvanceClock(40);
        var samples = stats.SparklineEngine.Samples;
        Assert.InRange(samples.Count, 16, 19);
        Assert.Contains(samples.Zip(samples.Skip(1)), pair => pair.Second < pair.First);
        Assert.Equal("95", stats.SpeedNumber.DisplayText);
        Assert.Equal(GenerationStatus.Done, stats.DisplayedStatus);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Example_AutoDetailsYieldToManualExpansion()
    {
        using var host = new SpecialTestHost(width: 599, height: 660);
        var stats = GenerationStats.CreateExample();
        stats.MotionLevelOverride = ArcMotionLevel.Full;
        host.Mount(stats);
        host.AdvanceClock(3950);
        Assert.False(stats.IsExpanded);
        Assert.Equal(GenerationStatus.Done, stats.DisplayedStatus);
        host.AdvanceClock(1060);
        Assert.True(stats.IsExpanded);
        host.AdvanceClock(3400);
        Assert.False(stats.IsExpanded);
        host.Click(host.FindAllBySlot("arc-generation-stats-toggle")[0]);
        host.AdvanceClock(7200);
        Assert.True(stats.IsExpanded);
        Assert.Equal("GPT-6.1 Sol", stats.Read().Model?.Name);
        Assert.False(stats.IsClockActive);
        Assert.Empty(host.Diagnostics);
    }

    private static readonly DateTimeOffset T0 = new(2026, 10, 29, 12, 0, 0, TimeSpan.Zero);
    private static readonly GenerationModel Sonnet = new("Atlas 3 Pro", "anthropic", "atlas-3-pro");
    private static readonly GenerationPricing Prices = new(3.0, 15.0, 0.3);

    private sealed class TestClock
    {
        public DateTimeOffset Now { get; set; } = T0;
    }

    private static (SpecialTestHost Host, GenerationStats Stats, TestClock Clock) MountStats(
        Action<GenerationStats>? setup = null,
        ArcMotionLevel level = ArcMotionLevel.Off,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 760f,
        float height = 720f)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        var clock = new TestClock();
        GenerationStats? mounted = null;
        var stats = new GenerationStats
        {
            Clock = () => clock.Now,
            Simulation = null,
            OnReady = s => mounted = s,
        };
        setup?.Invoke(stats);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [stats],
        });
        Assert.NotNull(mounted);
        return (host, mounted!, clock);
    }

    private static void ConfigureDone(GenerationStats stats)
    {
        stats.Model = Sonnet;
        stats.Pricing = Prices;
        stats.StartedAt = T0;
        stats.Usage = new GenerationUsage
        {
            InputTokens = 3_682,
            CachedTokens = 2_816,
            OutputTokens = 284,
            Ttft = TimeSpan.FromMilliseconds(412),
            Duration = TimeSpan.FromMilliseconds(4_180),
        };
        stats.Status = GenerationStatus.Done;
    }

    // ---- 1. Pure format & algorithm 1:1 parity tests ----

    [Fact]
    public void Latency_Reads_Milliseconds_Then_Seconds()
    {
        Assert.Equal("412ms", GenerationStatsFormat.LatencyText(412));
        Assert.Equal("0ms", GenerationStatsFormat.LatencyText(0));
        Assert.Equal("999ms", GenerationStatsFormat.LatencyText(999.4));
        Assert.Equal("1.00s", GenerationStatsFormat.LatencyText(999.6));
        Assert.Equal("1.90s", GenerationStatsFormat.LatencyText(1_900));
        Assert.Equal("4.18s", GenerationStatsFormat.LatencyText(4_180));
        Assert.Equal("125s", GenerationStatsFormat.LatencyText(125_400));
        Assert.Equal(new GenerationNumber(412, 0, null, "ms"), GenerationStatsFormat.Latency(412));
        Assert.Equal(new GenerationNumber(4.18, 2, null, "s"), GenerationStatsFormat.Latency(4_180));
    }

    [Fact]
    public void Speed_Tokens_Prices_And_Costs_Are_Written_In_Tabular_Invariant_Form()
    {
        Assert.Equal("88", GenerationStatsFormat.SpeedText(87.6));
        Assert.Equal("88 tok/s", GenerationStatsFormat.Speed(87.5, " tok/s").Text);
        Assert.Equal("284", GenerationStatsFormat.TokensText(284));
        Assert.Equal("12,840", GenerationStatsFormat.TokensText(12_840));
        Assert.Equal("$0.0077", GenerationStatsFormat.CostText(0.0077031, "$"));
        Assert.Equal("$0.0001", GenerationStatsFormat.CostText(0.00005, "$"));
        Assert.Equal("$1.23", GenerationStatsFormat.CostText(1.2345, "$"));
        Assert.Equal(4, GenerationStatsFormat.CostDecimals(0.5));
        Assert.Equal(2, GenerationStatsFormat.CostDecimals(2));
        Assert.Equal("$3.00", GenerationStatsFormat.PriceText(3, "$"));
        Assert.Equal("$0.30", GenerationStatsFormat.PriceText(0.3, "$"));
        Assert.Equal("$0.075", GenerationStatsFormat.PriceText(0.075, "$"));
    }

    [Fact]
    public void Speed_Is_Output_Over_The_Generation_Time()
    {
        Assert.InRange(Math.Abs(GenerationStatsFormat.DeriveSpeed(284, 412, 3_640)!.Value - 87.98), 0, 0.01);
        Assert.InRange(Math.Abs(GenerationStatsFormat.DeriveSpeed(284, null, 2_000)!.Value - 142.0), 0, 0.001);
        Assert.Null(GenerationStatsFormat.DeriveSpeed(null, 412, 3_640));
        Assert.Null(GenerationStatsFormat.DeriveSpeed(10, 400, 420));
    }

    [Fact]
    public void Cost_Bills_Each_Row_At_Its_Rate()
    {
        var usage = new GenerationUsage { InputTokens = 3_682, CachedTokens = 2_816, OutputTokens = 284, ReasoningTokens = 100 };
        var rows = GenerationStatsFormat.CostRows(usage, Prices);
        Assert.InRange(Math.Abs(rows.Input!.Value - 866 * 3 / 1e6), 0, 1e-12);
        Assert.InRange(Math.Abs(rows.Cached!.Value - 2_816 * 0.3 / 1e6), 0, 1e-12);
        Assert.InRange(Math.Abs(rows.Output!.Value - 284 * 15 / 1e6), 0, 1e-12);
        Assert.InRange(Math.Abs(rows.Reasoning!.Value - 100 * 15 / 1e6), 0, 1e-12);
        Assert.InRange(Math.Abs(rows.Total!.Value - (rows.Input.Value + rows.Cached.Value + rows.Output.Value + rows.Reasoning.Value)), 0, 1e-12);

        // Cached input defaults to input rate when unset.
        Assert.InRange(Math.Abs(GenerationStatsFormat.CostRows(usage, new GenerationPricing(3, 15)).Cached!.Value - 2_816 * 3 / 1e6), 0, 1e-12);

        // Without prices nothing is billed; reported cost wins.
        Assert.Null(GenerationStatsFormat.CostRows(usage, null).Total);
        Assert.Equal(0.02, GenerationStatsFormat.TotalCost(usage with { CostUsd = 0.02 }, Prices));
        Assert.Equal(3_682 + 284 + 100, GenerationStatsFormat.TotalTokens(usage));
        Assert.Null(GenerationStatsFormat.TotalTokens(new GenerationUsage()));
    }

    [Fact]
    public void Speed_Series_Is_Smoothed_And_Compressed_At_Its_Cap()
    {
        Assert.Equal(80.0, GenerationStatsFormat.Smooth(null, 80.0));
        Assert.InRange(Math.Abs(GenerationStatsFormat.Smooth(80.0, 100.0) - 87.0), 0, 1e-9);

        var samples = new List<double>();
        for (int i = 0; i < GenerationStatsFormat.MaxSpeedSamples - 1; i++)
        {
            Assert.False(GenerationStatsFormat.AddSample(samples, i));
        }
        Assert.True(GenerationStatsFormat.AddSample(samples, 47));
        Assert.Equal(24, samples.Count);
        Assert.Equal(0.5, samples[0]);
        Assert.Equal(46.5, samples[^1]);
    }

    [Fact]
    public void Json_Holds_The_Model_The_Usage_And_The_Times()
    {
        var usage = new GenerationUsage { InputTokens = 3_682, CachedTokens = 2_816, OutputTokens = 284, Ttft = TimeSpan.FromMilliseconds(412) };
        string json = GenerationStatsFormat.Json(Sonnet, GenerationStatus.Done, usage, Prices, 412, 4_180, 75.37, 0.0077031, null);
        Assert.Contains("\"name\": \"Atlas 3 Pro\"", json, StringComparison.Ordinal);
        Assert.Contains("\"id\": \"atlas-3-pro\"", json, StringComparison.Ordinal);
        Assert.Contains("\"provider\": \"anthropic\"", json, StringComparison.Ordinal);
        Assert.Contains("\"status\": \"done\"", json, StringComparison.Ordinal);
        Assert.Contains("\"outputTokens\": 284", json, StringComparison.Ordinal);
        Assert.Contains("\"ttftMs\": 412", json, StringComparison.Ordinal);
        Assert.Contains("\"durationMs\": 4180", json, StringComparison.Ordinal);
        Assert.Contains("\"tokensPerSecond\": 75.4", json, StringComparison.Ordinal);
        Assert.Contains("\"cachedInput\": 0.3", json, StringComparison.Ordinal);
        Assert.DoesNotContain("reasoningTokens", json, StringComparison.Ordinal);
        Assert.DoesNotContain("error", json, StringComparison.Ordinal);

        Assert.Contains("\"provider\": \"my-gateway\"",
            GenerationStatsFormat.Json(new GenerationModel("Atlas 3 Pro", "my-gateway"), GenerationStatus.Done, usage, null, null, null, null, null, null),
            StringComparison.Ordinal);
        Assert.DoesNotContain("provider",
            GenerationStatsFormat.Json(new GenerationModel("Atlas 3 Pro"), GenerationStatus.Done, usage, null, null, null, null, null, null),
            StringComparison.Ordinal);
    }

    // ---- 2. Simulation 1:1 parity tests ----

    [Fact]
    public void Simulation_Waits_Streams_In_Chunks_And_Settles()
    {
        var sim = new GenerationStatsSimulation { Runs = GenerationStatsSimulation.DefaultRuns, Loop = false };
        int changes = 0;
        sim.Changed += () => changes++;
        Assert.Equal(GenerationStatus.Idle, sim.Status);

        sim.Advance(GenerationStatsSimulation.FirstDelaySeconds + 0.04);
        Assert.Equal(GenerationStatus.Waiting, sim.Status);
        Assert.Equal("Atlas 3 Pro", sim.Run.Model!.Name);

        sim.Advance(0.44);
        Assert.Equal(GenerationStatus.Streaming, sim.Status);
        Assert.True(sim.Usage.Ttft!.Value.TotalMilliseconds >= 412);

        var seen = new List<long>();
        sim.Changed += () => seen.Add(sim.Usage.OutputTokens ?? 0);
        for (int i = 0; i < 200 && sim.Status == GenerationStatus.Streaming; i++)
        {
            sim.Advance(0.04);
        }
        Assert.Equal(GenerationStatus.Done, sim.Status);
        Assert.Equal(284, sim.Usage.OutputTokens);
        Assert.NotNull(sim.Usage.Duration);
        for (int i = 1; i < seen.Count - 1; i++)
        {
            Assert.True(seen[i] - seen[i - 1] >= 4, "Chunks should emit 4 or more tokens at a time.");
        }
        Assert.True(changes > 10);
    }

    [Fact]
    public void Simulation_Holds_Settled_Run_And_Fourth_Run_Fails_Once_Then_Recovers()
    {
        var sim = GenerationStatsSimulation.CreateDefault();
        sim.Settle();
        sim.Hold = true;
        sim.Advance(GenerationStatsSimulation.SettledSeconds + 1.0);
        Assert.Equal(0, sim.Index);

        sim.Hold = false;
        sim.Advance(GenerationStatsSimulation.SettledSeconds + 0.1);
        Assert.Equal(1, sim.Index);

        for (int i = 0; i < 4000 && sim.Index != 3; i++)
        {
            sim.Advance(0.04);
        }
        Assert.Equal("Atlas Vision", sim.Run.Model!.Name);

        for (int i = 0; i < 400 && sim.Status != GenerationStatus.Error; i++)
        {
            sim.Advance(0.04);
        }
        Assert.Equal(GenerationStatus.Error, sim.Status);
        Assert.Equal(120, sim.Usage.OutputTokens);
        Assert.False(string.IsNullOrEmpty(sim.Error));

        sim.Retry();
        Assert.Equal(GenerationStatus.Waiting, sim.Status);
        for (int i = 0; i < 400 && sim.Status != GenerationStatus.Done; i++)
        {
            sim.Advance(0.04);
        }
        Assert.Equal(GenerationStatus.Done, sim.Status);
        Assert.Equal(318, sim.Usage.OutputTokens);
    }

    [Fact]
    public void Empty_Simulation_Stays_Idle()
    {
        var sim = new GenerationStatsSimulation();
        sim.Advance(5.0);
        sim.Settle();
        Assert.Equal(GenerationStatus.Idle, sim.Status);
        Assert.Null(sim.Usage.OutputTokens);
    }

    // ---- 3. Strip behavior 1:1 parity tests ----

    [Fact]
    public void With_No_Status_And_No_Simulation_The_Strip_Is_Idle_With_Zero_Timers()
    {
        var (host, stats, _) = MountStats(level: ArcMotionLevel.Full);
        using (host)
        {
            Assert.False(stats.IsSample);
            Assert.Equal(GenerationStatus.Idle, stats.DisplayedStatus);
            Assert.Equal("Idle", stats.HeaderEngine.CurrentStatusText);
            Assert.Equal("–", stats.TtftNumber.DisplayText);
            Assert.Equal("–", stats.OutputNumber.DisplayText);
            Assert.Equal("–", stats.CostNumber.DisplayText);
            Assert.Equal("Model stats", host.FindBySlot("arc-generation-stats")!.GetAttribute("aria-label"));
            Assert.False(stats.IsClockActive);
            Assert.Empty(stats.AnnouncementHistory);

            stats.Step(2.0);
            Assert.Equal(GenerationStatus.Idle, stats.DisplayedStatus);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void Simulation_Plays_Under_Full_Motion_And_Settles_Under_Off_Motion()
    {
        // Full motion plays the runs
        var sim = GenerationStatsSimulation.CreateDefault();
        var (host, stats, _) = MountStats(s => s.Simulation = sim, level: ArcMotionLevel.Full);
        using (host)
        {
            Assert.True(stats.IsSample);
            Assert.True(stats.IsClockActive);
            stats.Step(GenerationStatsSimulation.FirstDelaySeconds + 0.04);
            Assert.Equal(GenerationStatus.Waiting, stats.DisplayedStatus);
            Assert.Equal("Waiting", stats.HeaderEngine.CurrentStatusText);
            Assert.Equal("Atlas 3 Pro stats", host.FindBySlot("arc-generation-stats")!.GetAttribute("aria-label"));

            for (int i = 0; i < 20 && stats.DisplayedStatus != GenerationStatus.Streaming; i++)
            {
                stats.Step(0.04);
            }
            Assert.Equal(GenerationStatus.Streaming, stats.DisplayedStatus);

            for (int i = 0; i < 40; i++)
            {
                stats.Step(0.04);
            }
            Assert.True(stats.OutputNumber.Target!.Value.Value > 0);
        }

        // Motion Off settles immediately with zero idle timers
        var (hostOff, statsOff, _) = MountStats(s => s.Simulation = GenerationStatsSimulation.CreateDefault(), level: ArcMotionLevel.Off);
        using (hostOff)
        {
            Assert.True(statsOff.IsSample);
            Assert.Equal(GenerationStatus.Done, statsOff.DisplayedStatus);
            Assert.StartsWith("Done in ", statsOff.HeaderEngine.CurrentStatusText, StringComparison.Ordinal);
            Assert.Equal("284", statsOff.OutputNumber.DisplayText);
            Assert.StartsWith("$0.0", statsOff.CostNumber.DisplayText, StringComparison.Ordinal);
            Assert.Equal("412ms", statsOff.TtftNumber.DisplayText);
            Assert.Equal(["Generation stats preview. The runs shown are simulated."], statsOff.AnnouncementHistory);
            Assert.False(statsOff.IsClockActive);
        }
    }

    [Fact]
    public void App_Status_Wins_Over_Simulation_And_Clearing_Hands_Back()
    {
        var sim = GenerationStatsSimulation.CreateDefault();
        var (host, stats, _) = MountStats(s =>
        {
            s.Simulation = sim;
            ConfigureDone(s);
            s.Model = new GenerationModel("Own model");
        }, level: ArcMotionLevel.Full);
        using (host)
        {
            Assert.False(stats.IsSample);
            Assert.Equal(GenerationStatus.Done, stats.DisplayedStatus);
            Assert.Equal("284", stats.OutputNumber.DisplayText);
            Assert.Equal("Own model stats", host.FindBySlot("arc-generation-stats")!.GetAttribute("aria-label"));

            var before = sim.Now;
            stats.Step(2.0);
            Assert.Equal(before, sim.Now);
            Assert.Equal(GenerationStatus.Idle, sim.Status);

            stats.Status = null;
            Assert.True(stats.IsSample);
            stats.Step(GenerationStatsSimulation.FirstDelaySeconds + 0.04);
            Assert.Equal(GenerationStatus.Waiting, stats.DisplayedStatus);
            Assert.Equal("Atlas 3 Pro stats", host.FindBySlot("arc-generation-stats")!.GetAttribute("aria-label"));
        }
    }

    [Fact]
    public void Waiting_Counts_TTFT_Live_And_Streaming_Measures_Speed_Sparkline_And_Cost()
    {
        var (host, stats, clock) = MountStats(s =>
        {
            s.Model = Sonnet;
            s.Pricing = Prices;
            s.StartedAt = T0;
            s.Status = GenerationStatus.Waiting;
        }, level: ArcMotionLevel.Off);
        using (host)
        {
            Assert.Equal("Waiting", stats.HeaderEngine.CurrentStatusText);
            Assert.Equal(GenerationStatus.Waiting, stats.HeaderEngine.CurrentGlyph.Status);

            clock.Now = T0.AddMilliseconds(640);
            stats.Step(0.016);
            Assert.Equal("640ms", stats.TtftNumber.DisplayText);

            clock.Now = T0.AddMilliseconds(1_250);
            stats.Step(0.016);
            Assert.Equal("1.25s", stats.TtftNumber.DisplayText);
            Assert.Equal("–", stats.OutputNumber.DisplayText);
            Assert.Equal("–", stats.SpeedNumber.DisplayText);
            Assert.Equal("First token, 1.25s", host.FindBySlot("arc-generation-stats-cell-ttft")!.GetAttribute("aria-label"));
            Assert.Empty(stats.AnnouncementHistory);

            // First token arrives -> Streaming
            var usage = new GenerationUsage { InputTokens = 3_682, CachedTokens = 2_816, Ttft = TimeSpan.FromMilliseconds(412), OutputTokens = 0 };
            clock.Now = T0.AddMilliseconds(412);
            stats.Usage = usage;
            stats.Status = GenerationStatus.Streaming;
            Assert.Equal("412ms", stats.TtftNumber.DisplayText);
            Assert.Equal("Streaming", stats.HeaderEngine.CurrentStatusText);

            clock.Now = T0.AddMilliseconds(912);
            stats.Usage = usage with { OutputTokens = 44 };
            Assert.Equal("44", stats.OutputNumber.DisplayText);
            Assert.Equal("88 tok/s", stats.SpeedNumber.DisplayText);

            // Between chunks speed holds still; 160ms sample records 1 point; no growth -> no extra point
            clock.Now = T0.AddMilliseconds(1_200);
            stats.Step(0.16);
            Assert.Equal("88 tok/s", stats.SpeedNumber.DisplayText);
            Assert.Single(stats.DisplayedSamples);
            Assert.InRange(Math.Abs(stats.DisplayedSamples[0] - 88.0), 0, 0.01);

            stats.Step(0.16);
            Assert.Single(stats.DisplayedSamples);
            Assert.Equal("$0.0041", stats.CostNumber.DisplayText);
        }
    }

    [Fact]
    public void Done_Settles_Exact_Values_And_Announces_Once_Then_Stopped_And_Reset()
    {
        var (host, stats, _) = MountStats(ConfigureDone);
        using (host)
        {
            Assert.Equal("Done in 4.18s", stats.HeaderEngine.CurrentStatusText);
            Assert.Equal(GenerationStatus.Done, stats.HeaderEngine.CurrentGlyph.Status);
            Assert.Equal("412ms", stats.TtftNumber.DisplayText);
            Assert.Equal("75 tok/s", stats.SpeedNumber.DisplayText);
            Assert.Equal("284", stats.OutputNumber.DisplayText);
            Assert.Equal("$0.0077", stats.CostNumber.DisplayText);
            Assert.False(stats.IsErrorVisible);
            Assert.Equal("Atlas 3 Pro done in 4.18s, 284 output tokens at 75 tokens per second, $0.0077", stats.LastAnnouncement);
            Assert.False(stats.IsClockActive);

            // Updating usage on same settled run must not double-announce
            stats.Usage = stats.Usage! with { CostUsd = 0.0077 };
            Assert.Single(stats.AnnouncementHistory);

            // Stopped + new request drops cleanly without gliding
            stats.Usage = new GenerationUsage { OutputTokens = 120, Ttft = TimeSpan.FromMilliseconds(400), Duration = TimeSpan.FromMilliseconds(1_900) };
            stats.Status = GenerationStatus.Stopped;
            Assert.Equal("Stopped at 1.90s", stats.HeaderEngine.CurrentStatusText);
            Assert.Equal("Atlas 3 Pro stopped at 1.90s", stats.LastAnnouncement);

            stats.Usage = new GenerationUsage();
            stats.Status = GenerationStatus.Waiting;
            Assert.Equal("–", stats.OutputNumber.DisplayText);
            Assert.False(stats.OutputNumber.IsGliding);
        }
    }

    [Fact]
    public void Failed_Request_Shows_Error_Row_And_Retry_Fires_Events()
    {
        var (host, stats, _) = MountStats(s =>
        {
            s.Model = Sonnet;
            s.StartedAt = T0;
            s.Usage = new GenerationUsage { OutputTokens = 120, Ttft = TimeSpan.FromMilliseconds(500) };
            s.ErrorText = "The provider closed the stream.";
            s.Status = GenerationStatus.Error;
        });
        using (host)
        {
            int retryEvents = 0;
            int retryCallbacks = 0;
            stats.RetryRequested += (_, _) => retryEvents++;
            stats.OnRetry = () => retryCallbacks++;

            Assert.Equal("Failed", stats.HeaderEngine.CurrentStatusText);
            Assert.Equal(GenerationStatus.Error, stats.HeaderEngine.CurrentGlyph.Status);
            Assert.True(stats.IsErrorVisible);
            Assert.Equal("true", host.FindBySlot("arc-generation-stats")!.GetAttribute("data-error"));
            Assert.Equal("Atlas 3 Pro failed: The provider closed the stream.", stats.LastAnnouncement);

            var retryBtn = host.FindBySlot("arc-generation-stats-replay");
            Assert.NotNull(retryBtn);
            host.Click(retryBtn!);
            Assert.Equal(1, retryEvents);
            Assert.Equal(1, retryCallbacks);

            // Enter activates Retry too
            host.KeyDown(retryBtn, PhysicalKey.Enter);
            Assert.Equal(2, retryEvents);

            // AllowsRetry = false hides Retry button
            stats.AllowsRetry = false;
            host.Frame();
            Assert.Null(host.FindBySlot("arc-generation-stats-replay"));
            Assert.NotNull(host.FindBySlot("arc-generation-stats-error"));
        }
    }

    [Fact]
    public void Details_Toggles_Breakdown_With_Click_Enter_Space_And_Copy_Json_Works()
    {
        var (host, stats, _) = MountStats(ConfigureDone);
        using (host)
        {
            var toggles = new List<bool>();
            var callbackToggles = new List<bool>();
            string? copiedPayload = null;
            stats.DetailsToggled += (_, e) => toggles.Add(e.IsExpanded);
            stats.OnDetailsToggled = v => callbackToggles.Add(v);
            stats.OnCopyJson = json => copiedPayload = json;

            var details = host.FindBySlot("arc-generation-stats-toggle")!;
            Assert.Equal("Show details", details.GetAttribute("aria-label"));
            Assert.Equal("false", details.GetAttribute("aria-expanded"));

            // Enter opens breakdown
            host.KeyDown(details, PhysicalKey.Enter);
            Assert.True(stats.IsExpanded);
            Assert.Equal([true], toggles);
            Assert.Equal([true], callbackToggles);
            Assert.Equal("Hide details", details.GetAttribute("aria-label"));
            Assert.Equal("true", details.GetAttribute("aria-expanded"));
            Assert.NotNull(host.FindBySlot("arc-generation-stats-breakdown"));

            // Verify latency legend & 6 table rows
            Assert.Equal("First token 412ms", stats.BreakdownEngine.LatencyFirstText);
            Assert.Equal("Generation 3.77s", stats.BreakdownEngine.LatencyGenerationText);
            Assert.Equal("Total 4.18s", stats.BreakdownEngine.LatencyTotalText);

            var rows = stats.TableRows;
            Assert.Equal("Type", rows[0].Label);
            Assert.Equal("Input", rows[1].Label);
            Assert.Equal("866", rows[1].Tokens);
            Assert.Equal("$3.00 / M", rows[1].Rate);
            Assert.Equal("$0.0026", rows[1].Cost);
            Assert.Equal("2,816", rows[2].Tokens);
            Assert.Equal("$0.30 / M", rows[2].Rate);
            Assert.Equal("284", rows[3].Tokens);
            Assert.Equal("–", rows[4].Tokens);
            Assert.Equal("Total", rows[5].Label);
            Assert.Equal("3,966", rows[5].Tokens);
            Assert.Equal("$0.0077", rows[5].Cost);
            Assert.True(rows[1].ShowsRate);
            Assert.Equal("Input: Tokens 866, Rate $3.00 per million tokens, Cost $0.0026", rows[1].AccessibleName);

            // Copy JSON
            var copyBtn = host.FindBySlot("arc-generation-stats-copy");
            Assert.NotNull(copyBtn);
            Assert.Equal("Copy stats as JSON", copyBtn!.GetAttribute("aria-label"));
            host.Click(copyBtn);
            Assert.NotNull(copiedPayload);
            Assert.Contains("\"outputTokens\": 284", copiedPayload!, StringComparison.Ordinal);

            // Space closes breakdown
            host.KeyDown(host.FindBySlot("arc-generation-stats-toggle")!, PhysicalKey.Space);
            Assert.False(stats.IsExpanded);
            Assert.Equal([true, false], toggles);

            // Programmatic IsExpanded opens without raising user event
            stats.IsExpanded = true;
            host.Frame();
            Assert.NotNull(host.FindBySlot("arc-generation-stats-breakdown"));
            Assert.Equal(2, toggles.Count);
        }
    }

    [Fact]
    public void Without_Prices_Rate_Column_Hides_And_Reported_Cost_Shows()
    {
        var (host, stats, _) = MountStats(s =>
        {
            ConfigureDone(s);
            s.Pricing = null;
            s.Usage = s.Usage! with { CostUsd = 0.012 };
            s.IsExpanded = true;
        });
        using (host)
        {
            Assert.Equal("$0.0120", stats.CostNumber.DisplayText);
            Assert.False(stats.TableRows[1].ShowsRate);
            Assert.Equal("–", stats.TableRows[1].Cost);
            Assert.Equal("$0.0120", stats.TableRows[5].Cost);
        }
    }

    [Fact]
    public void Responsive_Breakpoints_Switch_Grid_Compact_Details_And_Rate_Column()
    {
        var (host, stats, _) = MountStats(s =>
        {
            ConfigureDone(s);
            s.ContainerWidthOverride = 720.0;
            s.IsExpanded = true;
        });
        using (host)
        {
            Assert.False(stats.IsNarrow);
            Assert.False(stats.IsCompact);
            Assert.False(stats.CellLinesEngine.IsGrid);
            Assert.False(stats.DetailsButtonEngine.IsCompact);
            Assert.True(stats.TableRows[1].ShowsRate);

            stats.ContainerWidthOverride = 520.0;
            host.Frame();
            Assert.True(stats.IsNarrow);
            Assert.False(stats.IsCompact);
            Assert.True(stats.CellLinesEngine.IsGrid);
            Assert.False(stats.DetailsButtonEngine.IsCompact);
            Assert.True(stats.TableRows[1].ShowsRate);

            stats.ContainerWidthOverride = 400.0;
            host.Frame();
            Assert.True(stats.IsNarrow);
            Assert.True(stats.IsCompact);
            Assert.True(stats.DetailsButtonEngine.IsCompact);
            Assert.False(stats.TableRows[1].ShowsRate);
            Assert.Equal("Hide details", host.FindBySlot("arc-generation-stats-toggle")!.GetAttribute("aria-label"));
        }
    }

    [Fact]
    public void Inline_Variant_Labels_Mark_And_Explicit_SpeedSamples_Work()
    {
        Assert.Equal("A", GenerationStatsMarkHelper.LetterOf("Atlas 3 Pro"));
        Assert.Equal("4", GenerationStatsMarkHelper.LetterOf(" 4o mini"));
        Assert.Equal("?", GenerationStatsMarkHelper.LetterOf(null));

        var (host, stats, _) = MountStats(s =>
        {
            ConfigureDone(s);
            s.Variant = GenerationStatsVariant.Inline;
            s.Model = new GenerationModel("Atlas") { Mark = ArcIcons.Sparkles };
            s.SpeedSamples = [40, 80, 96, 90];
            s.Labels = new GenerationStatsLabels
            {
                DoneIn = time => $"Fertig in {time}",
                FirstToken = "Erstes Token",
                Details = "Einzelheiten",
                SpeedUnit = " T/s",
                Group = model => $"Statistik {model}",
            };
        });
        using (host)
        {
            Assert.NotNull(host.FindBySlot("arc-generation-stats-inline"));
            Assert.Equal("Fertig in 4.18s", stats.HeaderEngine.CurrentStatusText);
            Assert.Equal("Einzelheiten", stats.DetailsButtonEngine.Text);
            Assert.Equal("75 T/s", stats.SpeedNumber.DisplayText);
            Assert.Equal("Statistik Atlas", host.FindBySlot("arc-generation-stats")!.GetAttribute("aria-label"));
            Assert.Equal([40.0, 80.0, 96.0, 90.0], stats.SparklineEngine.Samples);

            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(SpecialTestHost.CountNonColorPixels(bmp, Color.White) > 100);
            Assert.Empty(host.Diagnostics);
        }
    }

    // ---- 4. EXTREME PERFORMANCE TESTS (0 per-frame DOM rebuilds + 0 idle timers + Light/Dark OKLCH) ----

    [Fact]
    public void ExtremePerformance_ZeroPerFrameDomRebuilds_Across180StreamingFrames_WithBreakdownOpen()
    {
        // Use a single long streaming run so we drive 180+ frames continuously through Waiting -> Streaming -> Done
        var longRun = new GenerationStatsRun
        {
            Model = Sonnet,
            Pricing = Prices,
            InputTokens = 4_200,
            CachedTokens = 3_100,
            OutputTokens = 640,
            ReasoningTokens = 160,
            TimeToFirstToken = TimeSpan.FromMilliseconds(320),
            PeakTokensPerSecond = 110,
        };
        var sim = new GenerationStatsSimulation { Runs = [longRun], Loop = false };

        var (host, stats, _) = MountStats(s =>
        {
            s.Simulation = sim;
            s.IsExpanded = true; // Even with Breakdown open (live latency bar + live token table!)
        }, level: ArcMotionLevel.Full);
        using (host)
        {
            int initialBuilds = stats.BuildCount;
            Assert.True(stats.IsClockActive);

            // Advance 200 frames (~3.2 seconds at 16ms/frame) through Pausing -> Waiting -> Streaming
            for (int f = 0; f < 200; f++)
            {
                host.AdvanceClock(16.0);
            }

            // ZERO DOM rebuilds across all 200 streaming frames!
            Assert.Equal(initialBuilds, stats.BuildCount);
            Assert.True(stats.SparklineEngine.Samples.Count >= 4, $"Expected live sparkline samples, got {stats.SparklineEngine.Samples.Count}.");
            Assert.True(stats.OutputNumber.Target is { Value: > 0 });

            // Advance remaining frames until the single non-looping run settles completely + glides/check finish
            for (int f = 0; f < 400; f++)
            {
                host.AdvanceClock(16.0);
            }

            Assert.Equal(GenerationStatus.Done, stats.DisplayedStatus);
            Assert.Equal(initialBuilds, stats.BuildCount); // STILL ZERO DOM REBUILDS!
            Assert.False(stats.IsClockActive); // ZERO IDLE TIMERS ONCE SETTLED!

            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(SpecialTestHost.CountNonColorPixels(bmp, Color.White) > 500);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void ZeroIdleTimers_WhenPaused_ReducedMotion_Settled_OrUnmounted()
    {
        var (host, stats, _) = MountStats(s =>
        {
            s.Simulation = GenerationStatsSimulation.CreateDefault();
        }, level: ArcMotionLevel.Full);
        using (host)
        {
            Assert.True(stats.IsClockActive);

            // Pausing stops the timer immediately
            stats.IsPaused = true;
            Assert.False(stats.IsClockActive);

            stats.IsPaused = false;
            Assert.True(stats.IsClockActive);

            // Switching to Reduced motion settles simulation & stops timers
            stats.MotionLevelOverride = ArcMotionLevel.Reduced;
            Assert.Equal(GenerationStatus.Done, stats.DisplayedStatus);
            Assert.False(stats.IsClockActive);

            // Switching to Off motion keeps zero timers
            stats.MotionLevelOverride = ArcMotionLevel.Off;
            Assert.False(stats.IsClockActive);

            // Switching back to Full restarts
            stats.MotionLevelOverride = ArcMotionLevel.Full;
            Assert.True(stats.IsClockActive);
        }

        // Unmounted via host.Dispose() -> timer disposed
        Assert.False(stats.IsClockActive);
    }

    [Fact]
    public void MotionCompliance_ReducedBreathesSpinner_OffParksSpinner()
    {
        var (host, stats, _) = MountStats(s =>
        {
            s.Model = Sonnet;
            s.StartedAt = T0;
            s.Status = GenerationStatus.Streaming;
        }, level: ArcMotionLevel.Reduced);
        using (host)
        {
            Assert.False(stats.HeaderEngine.CurrentGlyph.IsSpinning(ArcMotionLevel.Reduced));
            Assert.True(stats.HeaderEngine.CurrentGlyph.IsPulsing(ArcMotionLevel.Reduced));
            double angleBefore = stats.HeaderEngine.CurrentGlyph.SpinAngleDegrees;
            stats.Step(0.2);
            Assert.Equal(angleBefore, stats.HeaderEngine.CurrentGlyph.SpinAngleDegrees);

            // Off parks it completely
            stats.MotionLevelOverride = ArcMotionLevel.Off;
            Assert.False(stats.HeaderEngine.CurrentGlyph.IsSpinning(ArcMotionLevel.Off));
            Assert.False(stats.HeaderEngine.CurrentGlyph.IsPulsing(ArcMotionLevel.Off));
            Assert.False(stats.HeaderEngine.CurrentGlyph.IsAnimating(ArcMotionLevel.Off));
        }
    }

    [Theory]
    [InlineData(ArcAppearance.Light)]
    [InlineData(ArcAppearance.Dark)]
    public void LightAndDark_OKLCH_RasterizeCleanly_CardAndInline(ArcAppearance appearance)
    {
        Color bg = appearance == ArcAppearance.Dark ? Color.FromRgb(12, 12, 14) : Color.White;
        var (host, _, _) = MountStats(s =>
        {
            ConfigureDone(s);
            s.SpeedSamples = [42, 60, 74, 88, 95, 91, 86, 94];
            s.IsExpanded = true;
        }, level: ArcMotionLevel.Full, appearance: appearance);
        using (host)
        {
            using var bmp = host.RenderBitmap(bg);
            int painted = SpecialTestHost.CountNonColorPixels(bmp, bg);
            Assert.True(painted > 800, $"Expected rich {appearance} OKLCH rendering, got {painted} pixels.");
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void BackwardCompatibility_LegacyApi_CompleteAlias_PositionalUsage_And_PricingAliases()
    {
        // Legacy GenerationStatus.Complete alias & legacy positional GenerationUsage + legacy Pricing aliases
        var legacyUsage = new GenerationUsage(3_420, 1_840, 648, 210, 310, 6_840);
        var (inTok, cachedTok, outTok, reasonTok, ttftMs, durMs) = legacyUsage;
        Assert.Equal(3_420, inTok);
        Assert.Equal(1_840, cachedTok);
        Assert.Equal(648, outTok);
        Assert.Equal(210, reasonTok);
        Assert.Equal(310, ttftMs);
        Assert.Equal(6_840, durMs);

        var legacyPricing = new GenerationPricing { InputPerMillion = 3.0, CachedInputPerMillion = 0.3, OutputPerMillion = 15.0 };
        Assert.Equal(3.0, legacyPricing.Input);
        Assert.Equal(0.3, legacyPricing.CachedInput);
        Assert.Equal(15.0, legacyPricing.Output);

        var (host, stats, _) = MountStats(s =>
        {
            s.Status = GenerationStatus.Complete;
            s.ModelName = "Claude Sonnet 4";
            s.Usage = legacyUsage;
            s.Pricing = legacyPricing;
            s.SpeedSamples = [34, 48, 62, 74, 86, 92, 95, 91];
            s.IsExpanded = true;
        });
        using (host)
        {
            Assert.Equal(GenerationStatus.Done, stats.DisplayedStatus);
            Assert.Equal("Claude Sonnet 4", stats.ModelName);
            Assert.Equal("310ms", stats.TtftNumber.DisplayText);
            Assert.Equal("648", stats.OutputNumber.DisplayText);
            Assert.NotNull(host.FindBySlot("arc-generation-stats"));
            Assert.NotNull(host.FindBySlot("arc-generation-stats-sparkline"));
            Assert.NotNull(host.FindBySlot("arc-generation-stats-toggle"));
            Assert.NotNull(host.FindBySlot("arc-generation-stats-breakdown"));
            Assert.Empty(host.Diagnostics);
        }
    }
}
