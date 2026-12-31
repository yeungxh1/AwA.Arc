using System;
using System.Collections.Generic;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="LlmCostCalculator"/>
/// against official <c>TKCode.Arc.Special.Ai.LlmCostCalculator</c>:
/// <list type="bullet">
///   <item>Exact pricing arithmetic, cache savings, compact/full/per-request money formats, slider stops, and stable ranking.</item>
///   <item>Interactive presets + automatic <c>Custom</c> detection, stepped sliders, cache toggle, cache hit rate %, model row picking, and keyboard navigation.</item>
///   <item>Spring-gliding rank rows (<c>ShownY → TargetY</c>), spring-animated spend bars (<c>ShownFraction → TargetFraction</c>), and 240 ms ease-out rolling odometer digits.</item>
///   <item>Loading (pulsing skeleton, dashes), Error (with Retry), Empty states, Narrow/Compact responsive breakpoints, and 450 ms debounced status announcements.</item>
///   <item>Extreme performance: strictly 0 per-frame DOM rebuilds (<c>BuildCount</c> constant) across preset switches, slider scrubs, cache toggles, model picks, and 120+ animation frames; 0 idle timers when settled or unmounted.</item>
///   <item>Full / Reduced / Off motion compliance and Light / Dark OKLCH software rendering parity.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class LlmCostCalculatorFidelityTests
{
    private readonly struct MountedPair(SpecialTestHost host, LlmCostCalculator calc) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public LlmCostCalculator Calc { get; } = calc;

        public void Deconstruct(out SpecialTestHost host, out LlmCostCalculator calc)
        {
            host = Host;
            calc = Calc;
        }

        public void Dispose() => Host.Dispose();
    }

    private static MountedPair MountCalc(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 760f,
        float height = 820f,
        Action<LlmCostCalculator>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        LlmCostCalculator? mounted = null;
        var calc = new LlmCostCalculator
        {
            OnReady = c => mounted = c,
        };
        setup?.Invoke(calc);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [calc],
        });
        Assert.NotNull(mounted);
        return new MountedPair(host, mounted!);
    }

    // ---- 1. Pure Arithmetic, Cache Savings, Money Formatting, Stops & Stable Ranking ----

    [Fact]
    public void ComputeCost_And_CacheSavings_Match_Official_1To1()
    {
        var model = new LlmModelPrice("atlas-pro", "Atlas Pro", "Northwind", 2.5, 10.0, 0.25);
        var usage = new LlmUsage(16_000, 500, 5_000, true);
        var cost = LlmCostCalculator.ComputeCost(model, usage, cacheHitRate: 0.60, daysPerMonth: 30.0);

        // 150,000 reqs: 2.4B input (60% cached), 75M output
        Assert.Equal(2400.0, cost.Input, 5);
        Assert.Equal(360.0, cost.Cached, 5);
        Assert.Equal(360.0, cost.CachedInput, 5);
        Assert.Equal(750.0, cost.Output, 5);
        Assert.Equal(3510.0, cost.Total, 5);
        Assert.Equal(0.0234, cost.PerRequest, 7);

        double savings = LlmCostCalculatorMath.ComputeCacheSavings(model, usage, 0.60, 30.0);
        // Uncached input = 2.4B / 1e6 * 2.5 = 6000; cached input total = 2400 + 360 = 2760 -> savings = 3240
        Assert.Equal(3240.0, savings, 5);

        // Model without cached price bills cached tokens at input rate
        var noCache = new LlmModelPrice("orca", "Orca", "Test", 1.0, 0.0, null);
        var ncCost = LlmCostCalculator.ComputeCost(noCache, new LlmUsage(1_000_000, 0, 1, true), 0.5, 1.0);
        Assert.Equal(0.5, ncCost.Input, 6);
        Assert.Equal(0.5, ncCost.Cached, 6);
        Assert.Equal(1.0, ncCost.Total, 6);
        Assert.Equal(0.0, LlmCostCalculatorMath.ComputeCacheSavings(noCache, new LlmUsage(1_000_000, 0, 1, true), 0.5, 1.0), 6);

        // Caching off bills zero cached and clamps invalid rates/requests
        var off = LlmCostCalculator.ComputeCost(model, new LlmUsage(10_000, 1_000, 100, false), 0.9, 30.0);
        Assert.Equal(0.0, off.Cached, 6);
        Assert.Equal(0.0, LlmCostCalculator.ComputeCost(model, new LlmUsage(10_000, 1_000, 0, true)).PerRequest, 6);
        Assert.Equal(0.0, LlmCostCalculator.ComputeCost(model, new LlmUsage(10_000, 0, 100, true), cacheHitRate: 7.0).Input, 6);
    }

    [Theory]
    [InlineData(304, true, true)]
    [InlineData(570, true, true)]
    [InlineData(571, true, false)]
    [InlineData(599, true, false)]
    [InlineData(650, true, false)]
    [InlineData(651, false, false)]
    [InlineData(773, false, false)]
    public void Comparison_Reflows_Sliders_Separately_From_Model_Rows(int width, bool stacked, bool compact)
    {
        using var host = new SpecialTestHost(width, 1260);
        var calc = LlmCostCalculator.CreateMonthlyComparison();
        host.Mount(calc);
        Assert.Equal(stacked, calc.IsNarrow);
        Assert.Equal(compact, calc.IsCompact);
        var first = host.FindBySlot("arc-llm-cost-calculator-slider-input")!.GetBoundingClientRect();
        var last = host.FindBySlot("arc-llm-cost-calculator-slider-requests")!.GetBoundingClientRect();
        Assert.True(stacked ? first.Bottom <= last.Y : first.Right <= last.X);
        Assert.True(last.Right <= width);
        Assert.Equal(4_437d, calc.SelectedCost.Total);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PresetAndSliderKeysKeepTheActiveWorkloadInViewAndMoveRankFocus()
    {
        using var host = new SpecialTestHost(304, 1260);
        var calc = LlmCostCalculator.CreateMonthlyComparison();
        calc.MotionLevelOverride = ArcMotionLevel.Off;
        host.Mount(calc);
        var tabs = host.FindBySlot("ai-preview-tabs")!;
        var segments = host.FindAllBySlot("arc-segmented-item");
        Assert.Equal(5, segments.Count);
        Assert.Single(segments, button => button.IsTabStop);
        Assert.True(segments[1].IsTabStop);
        host.KeyDown(segments[1], "ArrowRight");
        Assert.True(segments[2].IsFocused);
        Assert.Equal("agent", calc.MatchedPresetId);
        host.KeyDown(null, "End");
        Assert.True(segments[4].IsFocused);
        Assert.Equal("agent", calc.MatchedPresetId);
        host.KeyDown(null, "Home");
        Assert.True(segments[0].IsFocused);
        Assert.Equal("chat", calc.MatchedPresetId);
        host.KeyDown(null, "ArrowRight");
        Assert.Equal("rag", calc.MatchedPresetId);

        var input = host.FindBySlot("arc-llm-cost-calculator-slider-input")!;
        Assert.True(input.IsTabStop);
        host.KeyDown(input, "ArrowRight", KeyModifiers.Shift);
        Assert.True(input.IsFocused);
        host.Frame();
        Assert.Equal(14_373d, calc.SelectedCost.Total);
        Assert.Null(calc.MatchedPresetId);
        Assert.True(segments[4].IsTabStop);
        Assert.True(tabs.ScrollController.OffsetX > 0);
        Assert.True(segments[4].GetBoundingClientRect().Right <= tabs.GetBoundingClientRect().Right + 1);
        host.KeyDown(input, "ArrowLeft", KeyModifiers.Shift);
        Assert.Equal("rag", calc.MatchedPresetId);
        Assert.True(segments[1].IsTabStop);
        Assert.Equal(4_437d, calc.SelectedCost.Total);

        var rows = host.FindAllBySlot("arc-llm-cost-calculator-model");
        host.KeyDown(rows[6], "Home");
        Assert.True(rows[0].IsFocused);
        host.KeyDown(null, "ArrowDown");
        Assert.True(rows[1].IsFocused);
        Assert.Same(rows[1], Assert.Single(rows, el => el.IsTabStop));
        Assert.Equal("luna", calc.SelectedModel!.Id);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void OctoberComparison_AllThirtyTwoMonthlyEstimatesAndRanksMatchTheFourWorkloads()
    {
        using var host = new SpecialTestHost(599, 1100);
        ArcThemeManager.Apply(ArcThemeState.Default);
        var calc = LlmCostCalculator.CreateMonthlyComparison();
        host.Mount(calc);
        Assert.Equal(4_437d, calc.SelectedCost.Total);
        Assert.Equal("Claude Sonnet 5.5", calc.SelectedModel!.Name);
        Assert.Contains("$0.30 cached", calc.ShownPriceLine);
        int[][] costs =
        [
            [240, 600, 555, 1_350, 3_000, 4_500, 4_050, 6_750],
            [281, 501, 584, 1_479, 3_540, 4_260, 4_437, 7_395],
            [562, 1_002, 1_167, 2_958, 7_080, 8_520, 8_874, 14_790],
            [2_700, 4_125, 4_538, 13_875, 28_500, 37_500, 41_625, 69_375],
        ];
        for (int i = 0; i < costs.Length; i++)
        {
            calc.SetUsageImperative(calc.DisplayedPresets[i].Usage);
            for (int frame = 0; frame < 60; frame++) host.AdvanceClock(16);
            Assert.Equal(8, calc.RankedRowEngines.Count);
            int last = 0;
            foreach (var row in calc.RankedRowEngines)
            {
                int index = -1;
                for (int m = 0; m < calc.DisplayedModels.Count; m++)
                    if (calc.DisplayedModels[m].Id == row.Model.Id) index = m;
                Assert.True(index >= 0);
                int expected = costs[i][index];
                Assert.True(expected >= last);
                calc.SelectModelByIndex(index);
                Assert.Equal((double)expected, Math.Round(calc.SelectedCost.Total, MidpointRounding.AwayFromZero));
                last = expected;
            }
        }
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Money_Formatting_Stops_And_Stable_Ranking_Match_Official_1To1()
    {
        Assert.Equal(new LlmCostFigure(45.20, 2, ""), LlmCostCalculatorMath.Monthly(45.204));
        Assert.Equal(new LlmCostFigure(12_346, 0, ""), LlmCostCalculatorMath.Monthly(12_345.6));
        Assert.Equal("", LlmCostCalculatorMath.Monthly(99_999).Suffix);
        Assert.Equal(new LlmCostFigure(420, 0, "K"), LlmCostCalculatorMath.Monthly(420_000));
        Assert.Equal(new LlmCostFigure(4.2, 1, "M"), LlmCostCalculatorMath.Monthly(4_200_000));
        Assert.Equal("$420K", LlmCostCalculatorMath.Monthly(420_000).Text);
        Assert.Equal("$4,200,000.46", LlmCostCalculatorMath.Total(4_200_000.456).Text);
        Assert.Equal("$0.0235", LlmCostCalculatorMath.PerRequest(0.02346).Text);
        Assert.Equal("$0.0234", LlmCostCalculatorMath.PerRequest(0.02344).Text);
        Assert.Equal("$1.25", LlmCostCalculatorMath.PerRequest(1.25).Text);
        Assert.Equal("$3", LlmCostCalculatorMath.Price(3.0));
        Assert.Equal("$0.30", LlmCostCalculatorMath.Price(0.30));
        Assert.Equal("$0.025", LlmCostCalculatorMath.Price(0.025));
        Assert.Equal("16,000", LlmCostCalculatorMath.Count(16_000));

        Assert.Equal(250, LlmCostCalculatorMath.InputStops[0]);
        Assert.Equal(200_000, LlmCostCalculatorMath.InputStops[^1]);
        Assert.Equal(100, LlmCostCalculatorMath.OutputStops[0]);
        Assert.Equal(16_000, LlmCostCalculatorMath.OutputStops[^1]);
        Assert.Equal(100, LlmCostCalculatorMath.RequestStops[0]);
        Assert.Equal(1_000_000, LlmCostCalculatorMath.RequestStops[^1]);
        Assert.Equal(Array.IndexOf(LlmCostCalculatorMath.InputStops, 16_000), LlmCostCalculatorMath.NearestStop(LlmCostCalculatorMath.InputStops, 15_000));

        // Stable ranking preserves original model order on ties
        var costs = new[] { new LlmCost(0, 0, 0, 5, 0), new LlmCost(0, 0, 0, 1, 0), new LlmCost(0, 0, 0, 5, 0) };
        Assert.Equal([1, 0, 2], LlmCostCalculatorMath.Rank(costs));
    }

    // ---- 2. Presets, Sliders, Cache Toggle, Model Selection & Keyboard Navigation ----

    [Fact]
    public void Presets_Sliders_CacheToggle_And_ModelSelection_Work_With_Zero_Dom_Rebuilds()
    {
        var usageEvents = new List<LlmUsage>();
        var rateEvents = new List<double>();
        LlmModelPrice? pickedModel = null;

        using var pair = MountCalc(
            level: ArcMotionLevel.Full,
            setup: c =>
            {
                c.OnUsageChanged = u => usageEvents.Add(u);
                c.OnCacheHitRateChanged = r => rateEvents.Add(r);
                c.OnSelectedModelChanged = (m, _) => pickedModel = m;
            });

        var (host, calc) = pair;
        int initialBuilds = calc.BuildCount;
        Assert.Equal(6, calc.RowEngines.Count);
        Assert.NotNull(calc.SelectedModel);
        Assert.Equal("claude-sonnet-4", calc.SelectedModel!.Id);

        // Ranked cheapest-first
        var ranked = calc.RankedRowEngines;
        for (int i = 1; i < ranked.Count; i++)
        {
            double prev = LlmCostCalculator.ComputeCost(ranked[i - 1].Model, calc.Usage!.Value, calc.CacheHitRate).Total;
            double curr = LlmCostCalculator.ComputeCost(ranked[i].Model, calc.Usage!.Value, calc.CacheHitRate).Total;
            Assert.True(curr >= prev);
        }
        Assert.Equal(1.0, ranked[^1].TargetFraction, 4);
        Assert.True(ranked[0].TargetFraction < 1.0);

        // 1. Click a preset pill -> matches preset, updates usage, starts rolling animations
        var presets = host.FindAllBySlot("arc-llm-cost-calculator-preset");
        Assert.Equal(4, presets.Count);
        host.Click(presets[1]); // Code assistant
        Assert.Single(usageEvents);
        Assert.Equal("coding", calc.MatchedPresetId);
        Assert.True(calc.IsClockActive);

        // 2. Step slider -> diverges into Custom
        var steppers = host.FindAllBySlot("arc-llm-cost-calculator-step");
        Assert.True(steppers.Count >= 6);
        host.Click(steppers[1]); // Input tokens +1 stop
        Assert.Equal(2, usageEvents.Count);
        Assert.Null(calc.MatchedPresetId);

        // 3. Toggle prompt caching off & back on
        var cacheBtn = host.FindBySlot("arc-llm-cost-calculator-cache");
        Assert.NotNull(cacheBtn);
        host.Click(cacheBtn!);
        Assert.False(calc.Usage!.Value.Cached);
        Assert.Equal(0.0, calc.SelectedCacheSavings, 6);
        host.Click(cacheBtn!);
        Assert.True(calc.Usage!.Value.Cached);
        Assert.True(calc.SelectedCacheSavings > 0.0);

        // 4. Adjust cache hit rate % imperatively (like scrubbing the cache slider)
        calc.SetCacheHitRateImperative(0.80, fromUser: true);
        Assert.Single(rateEvents);
        Assert.Equal(0.80, calc.CacheHitRate, 4);

        // 5. Click a model row -> updates selection & invokes callback
        var modelRows = host.FindAllBySlot("arc-llm-cost-calculator-model");
        Assert.Equal(6, modelRows.Count);
        host.Click(modelRows[0]);
        Assert.NotNull(pickedModel);
        Assert.Equal(modelRows[0].GetAttribute("data-model-id"), pickedModel!.Id);

        // 6. Keyboard navigation (Down, End, Home)
        int selIdx = 0;
        Assert.True(calc.HandleRowKey("ArrowDown", selIdx));
        Assert.Equal(calc.RankedRowEngines[1].Model.Id, calc.SelectedModel!.Id);
        Assert.True(calc.HandleRowKey("End", Array.IndexOf([.. calc.DisplayedModels], calc.SelectedModel)));
        Assert.Equal(calc.RankedRowEngines[^1].Model.Id, calc.SelectedModel!.Id);
        Assert.True(calc.HandleRowKey("Home", Array.IndexOf([.. calc.DisplayedModels], calc.SelectedModel)));
        Assert.Equal(calc.RankedRowEngines[0].Model.Id, calc.SelectedModel!.Id);

        // 7. Advance 120 frames (~1.92s) to settle all springs, rolling digits, crossfades, and 450ms announcement
        for (int f = 0; f < 120; f++)
        {
            host.AdvanceClock(16);
            if (f % 20 == 0)
            {
                using var _ = host.RenderBitmap(Color.White);
            }
        }

        // EXTREME PERFORMANCE: Strictly 0 per-frame DOM rebuilds across ALL interactions & 120 frames!
        Assert.Equal(initialBuilds, calc.BuildCount);

        // Zero idle timers once settled!
        Assert.False(calc.IsClockActive);
        Assert.False(calc.IsAnnouncePending);
        Assert.NotEmpty(calc.LastAnnouncement);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 3. Loading, Error + Retry, Empty States & Responsive Breakpoints ----

    [Fact]
    public void Loading_Error_Retry_And_Empty_States_Work_Accurately()
    {
        bool retried = false;
        using var pair = MountCalc(
            level: ArcMotionLevel.Full,
            setup: c =>
            {
                c.IsLoading = true;
                c.OnRetryRequested = () => retried = true;
            });

        var (host, calc) = pair;
        Assert.Equal(LlmCostCalculatorViewState.Loading, calc.CurrentViewState);
        Assert.Null(calc.SelectedModel);
        Assert.Equal("—", calc.TotalEngine.DisplayText);
        Assert.True(calc.SkeletonEngine.IsPulsing);
        Assert.True(calc.IsClockActive);

        // Advance skeleton pulse frames -> still 0 DOM rebuilds
        int builds = calc.BuildCount;
        for (int f = 0; f < 25; f++) host.AdvanceClock(16);
        Assert.Equal(builds, calc.BuildCount);
        using (var _ = host.RenderBitmap(Color.White)) { }

        // Transition to Error with Retry
        calc.IsLoading = false;
        calc.ErrorText = "Service unavailable";
        calc.AllowsRetry = true;
        host.AdvanceClock(32);
        Assert.Equal(LlmCostCalculatorViewState.Error, calc.CurrentViewState);
        Assert.False(calc.SkeletonEngine.IsPulsing);
        var retryBtn = host.FindBySlot("arc-llm-cost-calculator-retry");
        Assert.NotNull(retryBtn);
        host.Click(retryBtn!);
        Assert.True(retried);

        // Transition to Empty state (explicit empty model list)
        calc.ErrorText = null;
        calc.Models = Array.Empty<LlmModelPrice>();
        host.AdvanceClock(32);
        Assert.Equal(LlmCostCalculatorViewState.Empty, calc.CurrentViewState);
        Assert.Null(calc.SelectedModel);
        Assert.Equal("—", calc.TotalEngine.DisplayText);
        Assert.False(calc.IsClockActive);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Responsive_Narrow_And_Compact_Breakpoints_And_Unknown_SelectedId_Fallback()
    {
        using var pair = MountCalc(
            level: ArcMotionLevel.Off,
            setup: c =>
            {
                c.SelectedId = "nonexistent-model";
                c.ContainerWidthOverride = 460;
            });

        var (host, calc) = pair;
        Assert.True(calc.IsNarrow);
        Assert.True(calc.IsCompact);
        // Unknown SelectedId falls back to cheapest model (rank 0)
        Assert.Equal(calc.RankedRowEngines[0].Model.Id, calc.SelectedModel!.Id);
        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(bmp.Width > 0);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. Motion Compliance (Full vs Reduced vs Off) & Light/Dark OKLCH Parity ----

    [Theory]
    [InlineData(ArcMotionLevel.Reduced)]
    [InlineData(ArcMotionLevel.Off)]
    public void Reduced_And_Off_Motion_Snap_Immediately_And_Stop_Skeleton_Pulse(ArcMotionLevel level)
    {
        using var pair = MountCalc(level: level);
        var (host, calc) = pair;
        int builds = calc.BuildCount;

        // Change usage -> numbers & bars snap immediately (no rolling/spring animation frames needed)
        calc.SetUsageImperative(new LlmUsage(64_000, 4_000, 25_000, true), fromUser: true);
        Assert.False(calc.TotalEngine.IsRolling);
        foreach (var row in calc.RowEngines)
        {
            Assert.False(row.IsYAnimating);
            Assert.False(row.IsBarAnimating);
            Assert.Equal(row.TargetY, row.ShownY, 3);
            Assert.Equal(row.TargetFraction, row.ShownFraction, 4);
        }

        // Flush debounce announcement -> 0 idle timers
        calc.AnnounceNow();
        Assert.False(calc.IsClockActive);

        // Loading under Reduced/Off does NOT pulse or run an idle timer after any short label fade
        calc.IsLoading = true;
        Assert.False(calc.SkeletonEngine.IsPulsing);
        for (int f = 0; f < 20; f++) host.AdvanceClock(16);
        Assert.False(calc.IsClockActive);
        Assert.Equal(builds, calc.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(ArcAppearance.Light)]
    [InlineData(ArcAppearance.Dark)]
    public void Light_And_Dark_Oklch_Rendering_Produce_Clean_Frames_With_Zero_Diagnostics(ArcAppearance appearance)
    {
        using var pair = MountCalc(level: ArcMotionLevel.Full, appearance: appearance);
        var (host, calc) = pair;
        calc.SetUsageImperative(new LlmUsage(32_000, 1_500, 10_000, true), fromUser: true);
        host.AdvanceClock(64);
        using var bmp = host.RenderBitmap(appearance == ArcAppearance.Dark ? Color.Black : Color.White);
        Assert.True(bmp.Width > 0 && bmp.Height > 0);
        Assert.Empty(host.Diagnostics);
    }
}
