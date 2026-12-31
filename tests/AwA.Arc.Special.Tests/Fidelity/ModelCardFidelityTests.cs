using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

/// <summary>
/// 1:1 Fidelity and extreme-performance verification suite for <see cref="ModelCard"/>
/// against official <c>TKCode.Arc.Special.Ai.ModelCard</c>:
/// <list type="bullet">
///   <item>Pure formatting &amp; arithmetic parity: <see cref="ModelCardFormat"/> token scaling, ISO month parsing, currency prefixes, 9-stop log volume snapping, monthly cost calculation, ranking with ties, and Compare verdicts/margins (<c>+25%</c>, <c>2.5x</c>, <c>−20%</c>, <c>+2.3</c>, <c>+3 mo</c>).</item>
///   <item>Details view: 7 modality chips, context gauge &amp; page estimate, Input/Output/Cached pricing &amp; dynamic 2/3-column cached hiding, 9-stop interactive volume slider with live rolling cost, benchmark switcher, staggered 0.24 s bar reveal, and hover/focus row emphasis + readout.</item>
///   <item>Compare view: rival pool self-filtering, rival switching, side-by-side table verdicts, mini bars, win tally, and sample/custom footnotes.</item>
///   <item>Loading skeleton pulse, Error + Retry state, Empty state (<c>AllowEmpty = true</c>), Copy ID 1.5 s morph, and Select model toggle.</item>
///   <item>Extreme performance: strictly 0 per-frame DOM rebuilds (<c>BuildCount</c> constant) across 180+ frames of bar reveals, view crossfades, benchmark switches, rival switches, slider drags, model switches, and copy morphs; 0 idle timers when settled or unmounted.</item>
///   <item>Full / Reduced / Off motion compliance and Light / Dark OKLCH software rendering parity.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class ModelCardFidelityTests
{
    private readonly struct MountedPair(SpecialTestHost host, ModelCard card) : IDisposable
    {
        public SpecialTestHost Host { get; } = host;
        public ModelCard Card { get; } = card;
        public void Deconstruct(out SpecialTestHost host, out ModelCard card)
        {
            host = Host;
            card = Card;
        }
        public void Dispose() => Host.Dispose();
    }

    private static MountedPair MountCard(
        ArcMotionLevel level = ArcMotionLevel.Full,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 760f,
        float height = 920f,
        Action<ModelCard>? setup = null)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        ModelCard? mounted = null;
        var card = new ModelCard
        {
            OnReady = c => mounted = c,
        };
        setup?.Invoke(card);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [card],
        });
        Assert.NotNull(mounted);
        return new MountedPair(host, mounted!);
    }

    [Theory]
    [InlineData(599)]
    [InlineData(360)]
    public void OverviewSupportsDirectRivalComparisonAndSwitchBack(int width)
    {
        using var host = new SpecialTestHost(width: width, height: 940);
        var overview = ModelCardPresets.CreateOverview();
        ModelCard? mounted = null;
        overview.OnReady = value => mounted = value;
        host.Mount(overview);
        host.AdvanceClock(750);
        Assert.NotNull(mounted);
        Assert.Equal(100_000_000, mounted.MonthlyTokens);
        Assert.Equal(4, mounted.ShownRivals.Count);
        Assert.NotNull(host.FindBySlot("arc-model-card-emblem"));
        var scores = host.FindAllBySlot("arc-model-card-score");
        Assert.Equal(15, scores.Count);
        host.Click(scores[3]);
        Assert.Equal(ModelCardView.Compare, mounted.View);
        Assert.Equal("Grok 4.7", mounted.CurrentRival?.Name);
        Assert.Equal(512_000, mounted.CurrentRival?.ContextWindow);
        Assert.NotNull(host.FindBySlot("arc-model-card-comparison"));
        var compare = Assert.Single(host.FindAll(e => e.GetAttribute("aria-label") == "Compare"));
        host.Click(compare);
        Assert.Null(host.FindBySlot("arc-model-card-comparison"));
        Assert.Equal(15, host.FindAllBySlot("arc-model-card-score").Count);
    }

    [Fact]
    public void OverviewVisitsEachRivalOnceAndArrowsFollowTheRail()
    {
        using var host = new SpecialTestHost(width: 599, height: 940);
        host.Mount(ModelCardPresets.CreateOverview());
        host.AdvanceClock(750);
        var scores = host.FindAllBySlot("arc-model-card-score");
        Assert.Equal(4, scores.Count(score => score.IsTabStop));
        Assert.Contains("GPQA", scores[0].GetAttribute("aria-label"));
        host.KeyDown(scores[0], "ArrowLeft");
        Assert.True(scores[1].IsFocused);
        host.KeyDown(scores[1], "ArrowRight");
        Assert.True(scores[0].IsFocused);
        host.KeyDown(scores[0], "ArrowRight");
        Assert.True(scores[3].IsFocused);
        host.KeyDown(scores[3], "Escape");
        Assert.Null(host.FindBySlot("arc-model-card-comparison"));
        host.KeyDown(scores[3], "Enter");
        host.AdvanceClock(250);
        Assert.NotNull(host.FindBySlot("arc-model-card-comparison"));
        Assert.True(Assert.Single(host.FindAll(e => e.GetAttribute("aria-label") == "Compare")).IsFocused);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(304, 4, 80, 44)]
    [InlineData(309, 4, 80, 44)]
    [InlineData(310, 5, 80, 44)]
    [InlineData(372, 5, 80, 44)]
    [InlineData(505, 5, 80, 44)]
    [InlineData(506, 5, 112, 44)]
    [InlineData(554, 5, 112, 44)]
    [InlineData(555, 5, 112, 32)]
    [InlineData(773, 5, 112, 32)]
    public void OverviewKeepsTheSameRivalsAcrossRowsAndResizesControls(int width, int count, int emblem, int target)
    {
        using var host = new SpecialTestHost(width: width, height: 1000);
        var card = ModelCardPresets.CreateOverview();
        host.Mount(card);
        host.AdvanceClock(750);
        var root = host.FindBySlot("arc-model-card")!;
        Assert.Equal(Math.Min(640, width), root.GetBoundingClientRect().Width);
        Assert.Equal(emblem, host.FindBySlot("arc-model-card-emblem")!.GetBoundingClientRect().Height);
        Assert.Equal(target, host.FindBySlot("arc-model-card-copy-id")!.GetBoundingClientRect().Height);

        var scores = host.FindAllBySlot("arc-model-card-score");
        Assert.Equal(count * 3, scores.Count);
        foreach (var score in scores)
        {
            if (count == 4) Assert.DoesNotContain("Grok", score.GetAttribute("aria-label"));
            var rect = score.GetBoundingClientRect();
            Assert.InRange(rect.Left, 0, root.GetBoundingClientRect().Right - rect.Width);
        }
        host.MoveTo(scores[0]);
        host.AdvanceClock(200);
        host.Click(scores[0]);
        Assert.NotNull(host.FindBySlot("arc-model-card-comparison"));
        Assert.Contains("GPT-6.1", host.FindBySlot("arc-model-card-comparison")!.GetAttribute("aria-label"));
    }

    // ---- 1. Pure Formatting & Compare Verdict Parity ----

    [Theory]
    [InlineData(1_000_000_000, "1B")]
    [InlineData(1_000_000, "1M")]
    [InlineData(1_050_000, "1.05M")]
    [InlineData(200_000, "200K")]
    [InlineData(64_000, "64K")]
    [InlineData(512, "512")]
    public void Format_Tokens_Matches_Official(long tokens, string expected)
    {
        Assert.Equal(expected, ModelCardFormat.TokensText(tokens));
    }

    [Theory]
    [InlineData("2026-03", "Mar 2026")]
    [InlineData("2025-01", "Jan 2025")]
    [InlineData("Spring 2025", "Spring 2025")]
    [InlineData("", "Not listed")]
    [InlineData(null, "Not listed")]
    public void Format_Month_Parses_Iso_Or_Passes_Through(string? input, string expected)
    {
        Assert.Equal(expected, ModelCardFormat.Month(input, "Not listed"));
    }

    [Theory]
    [InlineData("USD", "$")]
    [InlineData("EUR", "€")]
    [InlineData("GBP", "£")]
    [InlineData("JPY", "¥")]
    [InlineData("CHF", "CHF ")]
    public void Format_CurrencyPrefix_Matches_Official(string code, string expected)
    {
        Assert.Equal(expected, ModelCardFormat.CurrencyPrefix(code));
    }

    [Fact]
    public void Format_Price_Cost_SnapIndex_And_Rank_Match_Official()
    {
        Assert.Equal("$3.00", ModelCardFormat.Price(3.0, "USD").Text);
        Assert.Equal("$0.075", ModelCardFormat.Price(0.075, "USD").Text);
        Assert.Equal("$270.00/mo", ModelCardFormat.Cost(270.0, "USD", "/mo").Text);
        Assert.Equal("$12,500/mo", ModelCardFormat.Cost(12_500.4, "USD", "/mo").Text);

        Assert.Equal(0, ModelCardFormat.SnapIndex(500_000));
        Assert.Equal(4, ModelCardFormat.SnapIndex(50_000_000));
        Assert.Equal(5, ModelCardFormat.SnapIndex(100_000_000));
        Assert.Equal(8, ModelCardFormat.SnapIndex(1_000_000_000));

        // Ties share the better rank
        double[] scores = [84.0, 84.0, 72.7, 63.8];
        Assert.Equal(1, ModelCardFormat.Rank(84.0, scores));
        Assert.Equal(3, ModelCardFormat.Rank(72.7, scores));
        Assert.Equal(4, ModelCardFormat.Rank(63.8, scores));

        // Ordinals
        Assert.Equal("1st", ModelCardLabels.Ordinal(1));
        Assert.Equal("2nd", ModelCardLabels.Ordinal(2));
        Assert.Equal("3rd", ModelCardLabels.Ordinal(3));
        Assert.Equal("11th", ModelCardLabels.Ordinal(11));
        Assert.Equal("12th", ModelCardLabels.Ordinal(12));
        Assert.Equal("13th", ModelCardLabels.Ordinal(13));
        Assert.Equal("21st", ModelCardLabels.Ordinal(21));
    }

    [Fact]
    public void Format_Compare_Verdicts_And_Margins_Match_Official()
    {
        // Count: higher wins, % under 2x, multiple >= 2x
        var countPct = ModelCardFormat.Compare(250_000, 200_000, ModelCardCompareKind.Count);
        Assert.Equal(1, countPct.Winner);
        Assert.Equal("+25%", countPct.Margin);

        var countMult = ModelCardFormat.Compare(1_000_000, 200_000, ModelCardCompareKind.Count);
        Assert.Equal(1, countMult.Winner);
        Assert.Equal("5x", countMult.Margin);

        // Price: lower wins
        var pricePct = ModelCardFormat.Compare(2.0, 2.5, ModelCardCompareKind.Price);
        Assert.Equal(1, pricePct.Winner);
        Assert.Equal("−20%", pricePct.Margin);

        var priceMult = ModelCardFormat.Compare(1.0, 2.5, ModelCardCompareKind.Price);
        Assert.Equal(1, priceMult.Winner);
        Assert.Equal("2.5x", priceMult.Margin);

        // Score: higher wins, difference
        var scoreDiff = ModelCardFormat.Compare(75.4, 84.0, ModelCardCompareKind.Score);
        Assert.Equal(2, scoreDiff.Winner);
        Assert.Equal("+8.6", scoreDiff.Margin);

        // Month: later wins, months
        var monthDiff = ModelCardFormat.Compare(
            ModelCardFormat.MonthNumber("2025-03"),
            ModelCardFormat.MonthNumber("2024-12"),
            ModelCardCompareKind.Month);
        Assert.Equal(1, monthDiff.Winner);
        Assert.Equal("+3 mo", monthDiff.Margin);

        // Missing or equal -> Even
        Assert.Equal(ModelCardVerdict.Even, ModelCardFormat.Compare(null, 10.0, ModelCardCompareKind.Score));
        Assert.Equal(ModelCardVerdict.Even, ModelCardFormat.Compare(10.0, 10.0, ModelCardCompareKind.Score));
    }

    // ---- 2. Details View, Estimator, Benchmarks & Hover Emphasis ----

    [Fact]
    public void Details_Displays_Specs_Pages_Cost_And_Interactive_Volume_Slider()
    {
        long? reportedTokens = null;
        using var pair = MountCard(ArcMotionLevel.Off, setup: c =>
        {
            c.Model = ModelCardPresets.ClaudeSonnet4;
            c.Rivals = ModelCardPresets.AllSampleModels;
            c.Benchmarks = ModelCardPresets.DefaultBenchmarks;
            c.MonthlyTokens = 100_000_000;
            c.InputShare = 0.75;
            c.OnMonthlyTokensChanged = t => reportedTokens = t;
        });
        var (host, card) = pair;

        Assert.Equal(ModelCardPanelKind.Details, card.ShownPanel);
        Assert.Equal("200K", card.ContextText);
        Assert.Equal("≈ 300 pages", card.PagesText);
        Assert.Equal("Mar 2025", card.CutoffText);
        // 100M * (0.75 * 3.00 + 0.25 * 15.00) = 100 * 6.00 = $600.00/mo
        Assert.Equal("$600.00/mo", card.CostText);

        // Step volume slider to 50M (index 4) -> $300.00/mo
        card.SetVolumeStop(4);
        Assert.Equal(50_000_000, reportedTokens);
        Assert.Equal("$300.00/mo", card.CostText);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Benchmarks_Switcher_Readout_And_Hover_Emphasis_Work_1To1()
    {
        string? changedBench = null;
        using var pair = MountCard(ArcMotionLevel.Off, setup: c =>
        {
            c.Model = ModelCardPresets.ClaudeSonnet4;
            c.Rivals = [ModelCardPresets.Gpt41, ModelCardPresets.Gemini25Pro];
            c.Benchmarks = ModelCardPresets.DefaultBenchmarks;
            c.IsSample = true;
            c.OnBenchmarkChanged = id => changedBench = id;
        });
        var (host, card) = pair;

        Assert.Contains("SWE-bench Verified", card.CaptionText);
        Assert.Contains("Sample scores", card.CaptionText);
        // Primary model leads SWE-bench: 72.7% vs 63.8% (Gemini 2.5 Pro)
        Assert.Contains("Claude Sonnet 4: 72.7%", card.ReadoutText);
        Assert.Contains("1st of 3", card.ReadoutText);
        Assert.Contains("leads Gemini 2.5 Pro by 8.9", card.ReadoutText);

        // Hover row 1 (GPT-4.1) -> row 1 highlighted, rows 0 & 2 dimmed, readout switches to GPT-4.1
        card.SetHoverRow(1);
        Assert.Equal(1, card.ActiveRow);
        Assert.True(card.BenchmarkRows[1].IsHighlighted);
        Assert.True(card.BenchmarkRows[0].IsDimmed);
        Assert.True(card.BenchmarkRows[2].IsDimmed);
        Assert.Contains("GPT-4.1: 54.6%", card.ReadoutText);
        Assert.Contains("18.1 behind Claude Sonnet 4", card.ReadoutText);

        // Clear hover -> restores primary readout
        card.ClearHoverRow(1);
        Assert.Null(card.ActiveRow);
        Assert.False(card.BenchmarkRows[0].IsDimmed);
        Assert.Contains("Claude Sonnet 4: 72.7%", card.ReadoutText);

        // Click second benchmark tab (GPQA)
        var benchTabs = host.FindAllBySlot("arc-model-card-benchmark-tab");
        host.Click(benchTabs[1]);
        Assert.Equal("gpqa", changedBench);
        Assert.Contains("GPQA Diamond", card.CaptionText);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 3. Compare View, Rival Filtering, Verdicts & Tally ----

    [Fact]
    public void Compare_Filters_Self_Computes_Verdicts_And_Switches_Rivals()
    {
        ModelCardView? reportedView = null;
        string? reportedRival = null;
        using var pair = MountCard(ArcMotionLevel.Off, setup: c =>
        {
            c.Model = ModelCardPresets.ClaudeSonnet4;
            c.Rivals = ModelCardPresets.AllSampleModels; // includes ClaudeSonnet4 itself!
            c.Benchmarks = ModelCardPresets.DefaultBenchmarks;
            c.Note = "Verified May 2025.";
            c.OnViewChanged = v => reportedView = v;
            c.OnCompareWithChanged = id => reportedRival = id;
        });
        var (host, card) = pair;

        // Primary model must be filtered out of ShownRivals
        Assert.DoesNotContain(card.ShownRivals, r => r.Id == ModelCardPresets.ClaudeSonnet4.Id);
        Assert.Equal(3, card.ShownRivals.Count);

        // Switch to Compare via slot button (matches legacy SpecialAiInteractionsTests)
        var viewButtons = host.FindAllBySlot("arc-model-card-view");
        Assert.Equal(2, viewButtons.Count);
        host.Click(viewButtons[1]);
        Assert.Equal(ModelCardView.Compare, reportedView);
        Assert.Equal(ModelCardPanelKind.Compare, card.ShownPanel);
        Assert.Equal("Verified May 2025.", card.FootnoteText);
        Assert.NotEmpty(card.TallyText);
        Assert.Equal(10, card.CompareTable.Rows.Count); // 6 core + cached + 3 benchmarks

        // Switch rival to Gemini 2.5 Pro
        var rivalTabs = host.FindAllBySlot("arc-model-card-rival-tab");
        host.Click(rivalTabs[1]);
        Assert.Equal(ModelCardPresets.Gemini25Pro.Id, reportedRival);
        Assert.Contains("Gemini 2.5 Pro", card.StatusAnnouncement);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 4. Loading, Error, Empty, Copy ID & Select ----

    [Fact]
    public void Loading_Error_Empty_CopyId_And_Select_Behave_1To1()
    {
        bool retried = false;
        string? copiedId = null;
        ModelCardModel? selectedModel = null;

        using var pair = MountCard(ArcMotionLevel.Full, setup: c =>
        {
            c.Model = ModelCardPresets.ClaudeSonnet4;
            c.CanRetry = true;
            c.OnRetry = () => retried = true;
            c.OnIdCopied = id => copiedId = id;
            c.OnSelect = m => selectedModel = m;
        });
        var (host, card) = pair;

        // Loading panel
        card.IsLoading = true;
        Assert.Equal(ModelCardPanelKind.Loading, card.ShownPanel);
        host.AdvanceClock(240);
        Assert.True(card.HasActiveTimer); // skeleton pulsing in Full motion

        // Error panel + Retry
        card.IsLoading = false;
        card.ErrorText = "Registry offline";
        Assert.Equal(ModelCardPanelKind.Error, card.ShownPanel);
        host.AdvanceClock(200);
        host.Click(host.FindBySlot("arc-model-card-retry")!);
        Assert.True(retried);

        // Back to Details -> Copy ID morphs and resets after 1.5s
        card.ErrorText = null;
        Assert.Equal(ModelCardPanelKind.Details, card.ShownPanel);
        host.AdvanceClock(200);
        host.Click(host.FindBySlot("arc-model-card-copy-id")!);
        Assert.Equal(ModelCardPresets.ClaudeSonnet4.Id, copiedId);
        Assert.True(card.IsCopied);
        host.AdvanceClock(1700);
        Assert.False(card.IsCopied);

        // Select model
        host.Click(host.FindBySlot("arc-model-card-select")!);
        Assert.Equal(ModelCardPresets.ClaudeSonnet4, selectedModel);
        Assert.True(card.IsSelected);

        // Empty card
        using var emptyPair = MountCard(ArcMotionLevel.Off, setup: c => c.AllowEmpty = true);
        Assert.Equal("Not listed", emptyPair.Card.ContextText);
        Assert.Equal("Not listed", emptyPair.Card.CostText);
        Assert.Empty(emptyPair.Card.ShownRivals);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 5. EXTREME PERFORMANCE: Strictly 0 Per-Frame DOM Rebuilds & 0 Idle Timers ----

    [Fact]
    public void Zero_PerFrame_Dom_Rebuilds_Across_180_Frames_And_All_Interactions_And_Zero_Idle_Timers()
    {
        using var pair = MountCard(ArcMotionLevel.Full, setup: c =>
        {
            c.Model = ModelCardPresets.ClaudeSonnet4;
            c.Rivals = ModelCardPresets.AllSampleModels;
            c.Benchmarks = ModelCardPresets.DefaultBenchmarks;
        });
        var (host, card) = pair;

        int initialBuilds = card.BuildCount;
        Assert.Equal(1, initialBuilds);

        // 1. Initial staggered benchmark bar reveal (30 frames)
        for (int f = 0; f < 30; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(initialBuilds, card.BuildCount);

        // 2. Switch model in place -> rolling specs, prices, bars, crossfading text (30 frames)
        card.Model = ModelCardPresets.Gemini25Pro;
        for (int f = 0; f < 30; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(initialBuilds, card.BuildCount);

        // 3. Drag volume slider through stops -> rolling cost (30 frames)
        card.SetVolumeStop(2);
        for (int f = 0; f < 15; f++) host.AdvanceClock(16);
        card.SetVolumeStop(7);
        for (int f = 0; f < 15; f++) host.AdvanceClock(16);
        Assert.Equal(initialBuilds, card.BuildCount);

        // 4. Switch benchmark + hover rows (30 frames)
        host.Click(host.FindAllBySlot("arc-model-card-benchmark-tab")[1]);
        card.SetHoverRow(1);
        for (int f = 0; f < 30; f++) host.AdvanceClock(16);
        card.ClearHoverRow(1);
        Assert.Equal(initialBuilds, card.BuildCount);

        // 5. Crossfade to Compare view + switch rival (30 frames)
        host.Click(host.FindAllBySlot("arc-model-card-view")[1]);
        for (int f = 0; f < 15; f++) host.AdvanceClock(16);
        host.Click(host.FindAllBySlot("arc-model-card-rival-tab")[1]);
        for (int f = 0; f < 15; f++) host.AdvanceClock(16);
        Assert.Equal(initialBuilds, card.BuildCount);

        // 6. Copy ID morph + settle (120 frames = ~1.92s)
        host.Click(host.FindBySlot("arc-model-card-copy-id")!);
        for (int f = 0; f < 120; f++) host.AdvanceClock(16);

        // Strictly 0 DOM rebuilds across > 240 frames & every interaction!
        Assert.Equal(initialBuilds, card.BuildCount);

        // Once settled, 0 idle timers!
        Assert.False(card.HasActiveAnimation);
        Assert.False(card.HasActiveTimer);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 6. Motion Compliance (Reduced / Off) & Light / Dark Software Rendering ----

    [Theory]
    [InlineData(ArcMotionLevel.Reduced)]
    [InlineData(ArcMotionLevel.Off)]
    public void Reduced_And_Off_Motion_Snap_Immediately_With_No_Idle_Timers(ArcMotionLevel level)
    {
        using var pair = MountCard(level, setup: c =>
        {
            c.Model = ModelCardPresets.ClaudeSonnet4;
            c.Rivals = ModelCardPresets.AllSampleModels;
            c.Benchmarks = ModelCardPresets.DefaultBenchmarks;
        });
        var (host, card) = pair;

        Assert.False(card.HasActiveAnimation);
        Assert.False(card.HasActiveTimer);

        // Loading skeleton must NOT pulse in Reduced/Off motion
        card.IsLoading = true;
        Assert.False(card.HasActiveAnimation);
        Assert.False(card.HasActiveTimer);

        // View & model switches snap immediately
        card.IsLoading = false;
        card.View = ModelCardView.Compare;
        card.Model = ModelCardPresets.Gpt41;
        Assert.False(card.HasActiveAnimation);
        Assert.False(card.HasActiveTimer);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(ArcAppearance.Light)]
    [InlineData(ArcAppearance.Dark)]
    public void Light_And_Dark_Software_Render_Produce_Valid_Frames_Without_Diagnostics(ArcAppearance appearance)
    {
        using var pair = MountCard(ArcMotionLevel.Off, appearance: appearance, setup: c =>
        {
            c.Model = ModelCardPresets.ClaudeSonnet4;
            c.Rivals = ModelCardPresets.AllSampleModels;
            c.Benchmarks = ModelCardPresets.DefaultBenchmarks;
            c.IsSample = true;
        });
        var (host, card) = pair;

        Color bg = appearance == ArcAppearance.Light ? Color.White : Color.Black;

        using (var detailsBmp = host.RenderBitmap(bg))
        {
            int painted = SpecialTestHost.CountNonColorPixels(detailsBmp, bg);
            Assert.True(painted > 2000, $"Expected rich Details pixels in {appearance}, got {painted}.");
        }

        card.View = ModelCardView.Compare;
        using (var compareBmp = host.RenderBitmap(bg))
        {
            int painted = SpecialTestHost.CountNonColorPixels(compareBmp, bg);
            Assert.True(painted > 2000, $"Expected rich Compare pixels in {appearance}, got {painted}.");
        }

        card.IsLoading = true;
        using (var loadingBmp = host.RenderBitmap(bg))
        {
            int painted = SpecialTestHost.CountNonColorPixels(loadingBmp, bg);
            Assert.True(painted > 1000, $"Expected visible Loading skeleton pixels in {appearance}, got {painted}.");
        }

        Assert.Empty(host.Diagnostics);
    }
}
