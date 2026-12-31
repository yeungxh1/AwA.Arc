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
/// 1:1 Fidelity and extreme performance test suite for <see cref="ContextWindow"/> against official
/// <c>TKCode.Arc.Special.Ai/Ai/ContextWindow</c>:
/// <list type="bullet">
///   <item>Exact formatting parity (<c>ContextWindowFormat</c>: half-away-from-zero tokens, display keys, legend % &lt;10% 1dp / ≥10% integer, header % overflow).</item>
///   <item>Exact budget arithmetic (<c>ContextWindowBudget</c>: 200-cell cumulative rounding, reserve from end, Free vs FreeAfter, 85% warning, 100% over, 6% summary clamped 4K..24K, keep newest N, sample rhythm).</item>
///   <item>OKLab premultiplied cell ink interpolation (<c>ContextWindowOklab</c>, <c>ContextWindowCellInk</c>).</item>
///   <item>Exact wave motion (Append 9 ms, Insert 3 ms, Relayout 1.4 ms, 240 ms recolor), 720 ms fold sweep (1→0.35→0.5), 400 ms CubicEaseOut number rolls, 160 ms legend/cell hover dimming.</item>
///   <item>Interactive flows: empty card, Send/Attach/AddItem/Compact/TrimOldest/Clear/Reset, auto-compaction delays (540 ms threshold, 600 ms model switch, 700 ms summarizing), model dropdown + keyboard wrap, focus retention, floating cell tooltip &amp; click-to-pin isolation, breakpoints (640/420 px), custom labels, Reduced/Off motion.</item>
///   <item>Extreme performance: 0 per-frame DOM rebuilds (<c>BuildCount</c> strictly constant across 180+ frames of animations, hover, tooltip, compact, and model switches), 0 idle timers when settled/unmounted, Light &amp; Dark OKLCH rasterization, and 100% backward compatibility with legacy <see cref="ContextWindow"/> API.</item>
/// </list>
/// </summary>
[Collection("SpecialTheme")]
public sealed partial class ContextWindowFidelityTests
{
    private sealed class DeterministicTimers : IContextWindowTimers
    {
        private readonly List<Shot> _shots = [];

        public double Now { get; private set; }
        public List<double> Requested { get; } = [];
        public int Pending => _shots.Count(s => !s.Done);

        public IDisposable Start(TimeSpan delay, Action callback)
        {
            Requested.Add(delay.TotalMilliseconds);
            var shot = new Shot(Now + delay.TotalMilliseconds, callback);
            _shots.Add(shot);
            return shot;
        }

        public void Advance(double milliseconds)
        {
            double end = Now + milliseconds;
            while (true)
            {
                var next = _shots.Where(s => !s.Done && s.Due <= end).OrderBy(s => s.Due).FirstOrDefault();
                if (next is null) break;
                Now = Math.Max(Now, next.Due);
                next.Fire();
            }
            Now = end;
        }

        private sealed class Shot(double due, Action callback) : IDisposable
        {
            public double Due { get; } = due;
            public bool Done { get; private set; }

            public void Fire()
            {
                if (Done) return;
                Done = true;
                callback();
            }

            public void Dispose() => Done = true;
        }
    }

    private sealed record MountedCard(SpecialTestHost Host, ContextWindow Card, DeterministicTimers Timers) : IDisposable
    {
        public void Dispose() => Host.Dispose();
    }

    private static MountedCard MountCard(
        Action<ContextWindow>? setup = null,
        ArcMotionLevel level = ArcMotionLevel.Off,
        ArcAppearance appearance = ArcAppearance.Light,
        float width = 820f,
        float height = 760f)
    {
        var host = new SpecialTestHost(width: width, height: height);
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, MotionLevel = level });
        var timers = new DeterministicTimers();
        ContextWindow? mounted = null;
        var card = new ContextWindow
        {
            Timers = timers,
            OnReady = c => mounted = c,
        };
        setup?.Invoke(card);
        host.Mount(new Div
        {
            Class = "p-4 flex items-start justify-center bg-background",
            Children = [card],
        });
        Assert.NotNull(mounted);
        return new MountedCard(host, mounted!, timers);
    }

    private static ContextWindowLayout Layout(long window, long reserve, params long[] tokens)
        => ContextWindowBudget.Compute(window, reserve, 0.8, tokens);

    // ---- 1. Pure formatting 1:1 parity (TKCode.Arc ContextWindowBudgetTests) ----

    [Theory]
    [InlineData(996, "996")]
    [InlineData(900, "900")]
    [InlineData(509, "509")]
    [InlineData(0, "0")]
    [InlineData(-5, "0")]
    [InlineData(4_100, "4.1K")]
    [InlineData(5_300, "5.3K")]
    [InlineData(8_700, "8.7K")]
    [InlineData(2_560, "2.6K")]
    [InlineData(2_000, "2K")]
    [InlineData(4_000, "4K")]
    [InlineData(10_000, "10K")]
    [InlineData(16_000, "16K")]
    [InlineData(16_740, "17K")]
    [InlineData(24_400, "24K")]
    [InlineData(509_000, "509K")]
    [InlineData(508_900, "509K")]
    [InlineData(1_000_000, "1M")]
    [InlineData(1_200_000, "1.2M")]
    [InlineData(999.5, "1K")]
    [InlineData(9_960, "10K")]
    [InlineData(999_600, "1M")]
    public void Format_Tokens_Matches_Reference_1To1(double value, string expected)
    {
        Assert.Equal(expected, ContextWindowFormat.Tokens(value));
    }

    [Theory]
    [InlineData(304, true, true)]
    [InlineData(372, true, true)]
    [InlineData(599, true, false)]
    [InlineData(744, false, false)]
    public void Billing_Preview_Preserves_Grid_And_Controls_At_Actual_Widths(int width, bool stacked, bool compact)
    {
        using var host = new SpecialTestHost(width: width, height: 900f);
        var card = ContextWindowPresets.CreateBilling();
        host.Mount(card);
        Assert.Equal(stacked, card.IsStacked);
        Assert.Equal(compact, card.IsCompactHeader);
        var grid = host.FindBySlot("arc-context-window-grid")!.GetBoundingClientRect();
        var legend = host.FindBySlot("arc-context-window-legend")!.GetBoundingClientRect();
        Assert.True(grid.Width >= 260f);
        Assert.True(legend.Right <= width);
        Assert.True(stacked ? legend.Y >= grid.Bottom : legend.X >= grid.Right);
        var send = host.FindBySlot("arc-context-window-add-turn")!;
        var compactButton = host.FindBySlot("arc-context-window-compact")!;
        var compactBounds = compactButton.GetBoundingClientRect();
        Assert.True(compactBounds.Right <= width);
        Assert.True(compactBounds.Y >= send.GetBoundingClientRect().Y);
        host.Click(send);
        Assert.Equal("459K", ContextWindowFormat.Tokens(card.UsedTokens));
        host.Click(host.FindBySlot("arc-context-window-pill")!);
        var menu = host.FindBySlot("arc-context-window-menu")!.GetBoundingClientRect();
        Assert.InRange(menu.X, 0, width - menu.Width);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Billing_Window_Updates_Readout_And_Compacts_Older_Messages()
    {
        using var host = new SpecialTestHost(width: 599f, height: 900f);
        var timers = new DeterministicTimers();
        var card = ContextWindowPresets.CreateBilling();
        card.Timers = timers;
        card.MotionLevelOverride = ArcMotionLevel.Off;
        host.Mount(card);
        Assert.Equal("Claude Opus 5.5", card.ActiveModel?.Name);
        Assert.Equal("427K", ContextWindowFormat.Tokens(card.UsedTokens));
        Assert.Equal("509K", ContextWindowFormat.Tokens(card.FreeTokens));
        Assert.False(card.ShowBudgetBar);
        card.Send();
        Assert.Equal("459K", ContextWindowFormat.Tokens(card.UsedTokens));
        card.Attach();
        Assert.Equal("523K", ContextWindowFormat.Tokens(card.UsedTokens));
        card.Compact();
        timers.Advance(700);
        Assert.Equal("261K", ContextWindowFormat.Tokens(card.UsedTokens));
        Assert.Equal("675K", ContextWindowFormat.Tokens(card.FreeTokens));
        Assert.Equal("Compacted 278K of messages into a 17K summary", card.StatusText);
    }

    [Fact]
    public void Format_TokensKey_Matches_Text_Equality_Exactly()
    {
        double[] values = [0, 1, 999, 999.4, 999.5, 1000, 4049, 4050, 4100, 9949, 9950, 10_000, 10_499, 10_500, 509_000, 999_499, 999_500, 1_000_000, 1_049_999, 1_050_000];
        foreach (double a in values)
        {
            foreach (double b in values)
            {
                bool keyEq = ContextWindowFormat.TokensKey(a) == ContextWindowFormat.TokensKey(b);
                bool txtEq = ContextWindowFormat.Tokens(a) == ContextWindowFormat.Tokens(b);
                Assert.Equal(txtEq, keyEq);
            }
        }
    }

    [Theory]
    [InlineData(4_100, 1_000_000, "0.4%")]
    [InlineData(4_100, 400_000, "1.0%")]
    [InlineData(32_000, 400_000, "8.0%")]
    [InlineData(64_000, 1_000_000, "6.4%")]
    [InlineData(32_000, 1_000_000, "3.2%")]
    [InlineData(100_000, 1_000_000, "10%")]
    [InlineData(291_000, 1_000_000, "29%")]
    [InlineData(373_000, 400_000, "93%")]
    [InlineData(24_400, 400_000, "6.1%")]
    [InlineData(9_960, 100_000, "10%")]
    [InlineData(0, 1_000_000, "0.0%")]
    public void Format_LegendPercent_OneDecimalBelowTen_WholeAbove(double tokens, double window, string expected)
    {
        Assert.Equal(expected, ContextWindowFormat.LegendPercent(tokens, window));
    }

    [Theory]
    [InlineData(427_100, 1_000_000, 43)]
    [InlineData(449_700, 400_000, 112)]
    [InlineData(686_000, 1_000_000, 69)]
    [InlineData(176_520, 512_000, 34)]
    [InlineData(0, 1_000_000, 0)]
    public void Format_HeaderPercent_WholeAndCanExceed100(double used, double window, long expected)
    {
        Assert.Equal(expected, ContextWindowFormat.HeaderPercent(used, window));
    }

    // ---- 2. Pure budget arithmetic 1:1 parity ----

    [Fact]
    public void Budget_Layouts_1M_512K_400K_And_Overflow_Match_Reference()
    {
        var l1m = Layout(1_000_000, 64_000, 4_100, 32_000, 100_000, 0, 291_000);
        Assert.Equal([1, 6, 20, 0, 58], l1m.CategoryCells);
        Assert.Equal(102, l1m.FreeCells);
        Assert.Equal(13, l1m.ReserveCells);
        Assert.Equal(5_000, l1m.PerCell);
        Assert.Equal(427_100, l1m.Used);
        Assert.Equal(508_900, l1m.Free);
        Assert.Equal(27, l1m.MessageStart);
        Assert.Equal(58, l1m.MessageCells);
        Assert.Equal(ContextWindowCellKind.Messages, l1m.Kinds[84]);
        Assert.Equal(ContextWindowCellKind.Free, l1m.Kinds[85]);
        Assert.Equal(ContextWindowCellKind.Free, l1m.Kinds[159]);
        Assert.Equal(ContextWindowCellKind.FreeAfter, l1m.Kinds[160]);
        Assert.Equal(ContextWindowCellKind.FreeAfter, l1m.Kinds[186]);
        Assert.Equal(ContextWindowCellKind.Reserve, l1m.Kinds[187]);

        var l512 = Layout(512_000, 32_000, 4_100, 32_000, 100_000, 0, 291_000);
        Assert.Equal([2, 12, 39, 0, 114], l512.CategoryCells);
        Assert.Equal(20, l512.FreeCells);
        Assert.Equal(13, l512.ReserveCells);
        Assert.Equal("2.6K", ContextWindowFormat.Tokens(l512.PerCell));

        var l400 = Layout(400_000, 32_000, 4_100, 32_000, 100_000, 16_000, 24_400);
        Assert.Equal([2, 16, 50, 8, 12], l400.CategoryCells);
        Assert.Equal(96, l400.FreeCells);
        Assert.Equal(16, l400.ReserveCells);

        // Overflow stops cleanly before Reserve
        var overflow = Layout(400_000, 32_000, 4_100, 32_000, 373_000, 16_000, 24_400);
        Assert.Equal(184, overflow.ReserveStart);
        Assert.Equal(184, overflow.UsedCells);
        Assert.Equal([2, 16, 166, 0, 0], overflow.CategoryCells);
        Assert.Equal(0, overflow.FreeCells);
        Assert.Equal(0, overflow.Free);
        Assert.Equal(112, ContextWindowFormat.HeaderPercent(overflow.Used, overflow.Window));
        for (int i = 184; i < 200; i++)
        {
            Assert.Equal(ContextWindowCellKind.Reserve, overflow.Kinds[i]);
        }
    }

    [Fact]
    public void Budget_Warning_Over_Summary_And_Compaction_Match_Reference()
    {
        Assert.False(ContextWindowBudget.IsWarning(677_000, 1_000_000, 0.8));
        Assert.True(ContextWindowBudget.IsWarning(680_000, 1_000_000, 0.8));
        Assert.False(ContextWindowBudget.IsWarning(271_600, 400_000, 0.8));
        Assert.True(ContextWindowBudget.IsWarning(272_000, 400_000, 0.8));
        Assert.True(ContextWindowBudget.IsOver(800_000, 1_000_000, 0.8));
        Assert.False(ContextWindowBudget.IsOver(799_999, 1_000_000, 0.8));

        Assert.Equal("24K", ContextWindowFormat.Tokens(ContextWindowBudget.DefaultSummary(601_000)));
        Assert.Equal("16K", ContextWindowFormat.Tokens(ContextWindowBudget.DefaultSummary(267_000)));
        Assert.Equal("17K", ContextWindowFormat.Tokens(ContextWindowBudget.DefaultSummary(278_000)));
        Assert.Equal("4K", ContextWindowFormat.Tokens(ContextWindowBudget.DefaultSummary(12_000)));

        var items = ContextWindowPresets.CreateItems();
        Assert.Equal([3_800, 30_200, 98_000, 0, 304_000], ContextWindowBudget.Sum(items));

        var first = ContextWindowBudget.Compact(items, 2, null, "Summary")!;
        Assert.Equal(22, first.Folded.Count);
        Assert.Equal(279_000, first.FoldedTokens);
        Assert.Equal(16_740, first.SummaryTokens);
        Assert.Equal(436_000, first.Before);
        Assert.Equal(173_740, first.After);

        // Second compaction merges into existing summary
        var nextItems = first.Items.ToList();
        nextItems.Add(new ContextWindowItem(ContextWindowCategory.Messages, "One more", 30_600));
        var second = ContextWindowBudget.Compact(nextItems, 2, null, "Summary")!;
        Assert.Single(second.Folded);
        Assert.Equal(4_000, second.SummaryTokens);
        Assert.Equal(16_740 + 4_000, second.Summary!.Tokens);
        Assert.Null(ContextWindowBudget.Compact(second.Items, 2, null, "Summary"));

        // Custom summarizer
        var custom = ContextWindowBudget.Compact(items, 2, _ => 1_234, "Summary")!;
        Assert.Equal(1_234, custom.SummaryTokens);
    }

    // ---- 3. OKLab & Wave/Fold motion math 1:1 parity ----

    [Fact]
    public void Oklab_RoundTrips_And_Premultiplied_Lerp_Avoids_Black_Through_Transparent()
    {
        var blue = new Color(0x1F / 255f, 0x7D / 255f, 0xCF / 255f, 1f);
        var (l, a, b) = ContextWindowOklab.FromColor(blue);
        var back = ContextWindowOklab.ToColor(l, a, b);
        Assert.InRange(MathF.Abs(back.R - blue.R), 0f, 0.01f);
        Assert.InRange(MathF.Abs(back.G - blue.G), 0f, 0.01f);
        Assert.InRange(MathF.Abs(back.B - blue.B), 0f, 0.01f);

        var filled = ContextWindowCellInk.Fill(blue);
        var reserve = ContextWindowCellInk.Outlined(new Color(0xF8 / 255f, 0xF8 / 255f, 0xF8 / 255f, 1f));
        var mid = ContextWindowCellInk.Lerp(filled, reserve, 0.5);
        Assert.InRange(mid.Alpha, 0.49f, 0.51f);
        Assert.InRange(mid.Outline, 0.49f, 0.51f);
        // Premultiplied lerp keeps the filled color's chroma instead of darkening toward black
        var midRgb = mid.ToRgb();
        Assert.InRange(MathF.Abs(midRgb.B - blue.B), 0f, 0.02f);
    }

    [Fact]
    public void Wave_Delays_And_Fold_Keyframes_Match_Reference_1To1()
    {
        Assert.Equal(0.0, ContextWindowGridEngine.Delay(ContextWindowWave.Append, 87, 87), 9);
        Assert.Equal(0.0, ContextWindowGridEngine.Delay(ContextWindowWave.Append, 80, 87), 9);
        Assert.Equal(0.063, ContextWindowGridEngine.Delay(ContextWindowWave.Append, 94, 87), 9);
        Assert.Equal(0.36, ContextWindowGridEngine.Delay(ContextWindowWave.Append, 87 + 50, 87), 9);
        Assert.Equal(0.06, ContextWindowGridEngine.Delay(ContextWindowWave.Insert, 46, 26), 9);
        Assert.Equal(0.36, ContextWindowGridEngine.Delay(ContextWindowWave.Insert, 26 + 121, 26), 9);
        Assert.Equal(0.2786, ContextWindowGridEngine.Delay(ContextWindowWave.Relayout, 199, 0), 9);
        Assert.Equal(0.0, ContextWindowGridEngine.Delay(ContextWindowWave.None, 199, 0), 9);

        Assert.Equal(1.0, ContextWindowGridEngine.FoldOpacity(-0.1), 9);
        Assert.Equal(1.0, ContextWindowGridEngine.FoldOpacity(0.0), 9);
        Assert.InRange(ContextWindowGridEngine.FoldOpacity(0.72 * 0.55), 0.349, 0.351);
        Assert.Equal(0.5, ContextWindowGridEngine.FoldOpacity(0.72), 9);
        Assert.Equal(0.5, ContextWindowGridEngine.FoldOpacity(5.0), 9);
        Assert.True(ContextWindowGridEngine.FoldOpacity(0.72 * 0.55 * 0.2) < 0.7);
    }

    // ---- 4. Mounted control lifecycle, empty card, default session & interactive actions ----

    [Fact]
    public void Empty_Card_Hides_Pill_And_Empty_Actions()
    {
        using var ctx = MountCard(c =>
        {
            c.Models = Array.Empty<ContextWindowModel>();
            c.Items = Array.Empty<ContextWindowItem>();
            c.Turns = Array.Empty<ContextWindowTurn>();
            c.Files = Array.Empty<ContextWindowTurn>();
        });
        var card = ctx.Card;
        Assert.Null(card.EffectiveModel);
        Assert.Empty(card.EffectiveModels);
        Assert.Equal(0, card.UsedTokens);
        Assert.Equal(0, card.FreeTokens);
        Assert.False(card.CanCompact);
        Assert.Empty(ctx.Host.Diagnostics);
    }

    [Fact]
    public void Default_Session_Opens_At_436K_With_Exact_Readout_Legend_And_Aria()
    {
        using var ctx = MountCard();
        var card = ctx.Card;

        Assert.Equal(32, card.EffectiveItems.Count);
        Assert.Equal("Atlas 1", card.EffectiveModel!.Name);
        Assert.Equal(436_000, card.UsedTokens);
        Assert.Equal(500_000, card.FreeTokens);
        Assert.Equal(ContextWindowPhase.Idle, card.Phase);
        Assert.True(card.CanCompact);

        Assert.Equal("436K", card.ReadoutEngine.NumberText);
        Assert.Equal("44%", card.ReadoutEngine.PercentText);
        Assert.Equal("of 1M tokens", card.ReadoutEngine.OfText);
        Assert.Equal("500K free", card.ReadoutEngine.FreeText);
        Assert.Equal("Each cell is 5K tokens", card.GridEngine.CellCaptionText);
        Assert.Equal("Compacts at 80%", card.GridEngine.ThresholdCaptionText);
        Assert.Equal("Auto-compacts at 80%", card.StatusText);
        Assert.Equal(ContextWindowTone.Info, card.StatusTone);

        Assert.Equal("3.8K", card.LegendEngine.TokensTextOf(ContextWindowPart.System));
        Assert.Equal("0.4%", card.LegendEngine.PercentTextOf(ContextWindowPart.System));
        Assert.Equal("9.8%", card.LegendEngine.PercentTextOf(ContextWindowPart.Files));
        Assert.Equal("304K", card.LegendEngine.TokensTextOf(ContextWindowPart.Messages));
        Assert.Equal("30%", card.LegendEngine.PercentTextOf(ContextWindowPart.Messages));
        Assert.True(card.LegendEngine.IsEmpty(ContextWindowPart.Summary));
        Assert.Equal("No summary yet", card.LegendEngine.TokensTextOf(ContextWindowPart.Summary));
        Assert.Equal(string.Empty, card.LegendEngine.PercentTextOf(ContextWindowPart.Summary));
        Assert.Equal("64K", card.LegendEngine.TokensTextOf(ContextWindowPart.Reserve));
        Assert.Equal("6.4%", card.LegendEngine.PercentTextOf(ContextWindowPart.Reserve));
        Assert.Equal([1, 6, 19, 0, 61], card.CurrentLayout!.CategoryCells);
        Assert.Empty(card.Announcements);
        Assert.Empty(ctx.Host.Diagnostics);
    }

    [Fact]
    public void Send_Warning_And_AutoCompaction_Follow_540ms_And_700ms_Timings()
    {
        using var ctx = MountCard(level: ArcMotionLevel.Full);
        var card = ctx.Card;
        var timers = ctx.Timers;
        var compactions = new List<ContextWindowCompactedEventArgs>();
        long legacySaved = 0;
        card.Compacted += (_, e) => compactions.Add(e);
        card.OnCompacted = saved => legacySaved = saved;

        for (int i = 0; i < 8; i++) card.Send();
        Assert.Equal(665_800, card.UsedTokens);
        Assert.False(card.IsWarning);

        // 9th send crosses 85% of 80% threshold
        card.Send();
        Assert.Equal(690_600, card.UsedTokens);
        Assert.True(card.IsWarning);
        Assert.False(card.IsOver);
        Assert.Equal(ContextWindowTone.Warning, card.StatusTone);
        Assert.Equal("Added “Rename the queue metrics to snake_case” (+25K) · compacts at 80%", card.StatusText);

        // 13th send crosses 80% threshold -> schedules 540ms compaction
        for (int i = 0; i < 4; i++) card.Send();
        Assert.Equal(802_400, card.UsedTokens);
        Assert.True(card.IsOver);
        Assert.Equal("Added “Why does the nightly sync time out?” (+35K) · past 80%", card.StatusText);
        Assert.Equal(540.0, timers.Requested[^1]);

        timers.Advance(539);
        Assert.Equal(ContextWindowPhase.Idle, card.Phase);
        timers.Advance(1);
        Assert.Equal(ContextWindowPhase.Summarizing, card.Phase);
        Assert.Equal("Past 80%: folding 35 earlier messages…", card.StatusText);
        Assert.Equal(ContextWindowTone.Working, card.StatusTone);
        Assert.True(card.GridEngine.IsFolding);
        Assert.Equal(700.0, timers.Requested[^1]);

        timers.Advance(699);
        Assert.Equal(ContextWindowPhase.Summarizing, card.Phase);
        timers.Advance(1);
        Assert.Equal(ContextWindowPhase.Idle, card.Phase);
        Assert.False(card.GridEngine.IsFolding);
        Assert.Single(compactions);
        Assert.Equal(35, compactions[0].FoldedCount);
        Assert.Equal(607_800, compactions[0].FoldedTokens);
        Assert.Equal(24_000, compactions[0].SummaryTokens);
        Assert.Equal(ContextWindowCompactReason.Threshold, compactions[0].Reason);
        Assert.True(compactions[0].IsAutomatic);
        Assert.Equal(607_800 - 24_000, legacySaved);
        Assert.Equal(218_600, card.UsedTokens);
        Assert.Equal("Folded 608K into a 24K summary", card.StatusText);
        Assert.Equal(ContextWindowTone.Success, card.StatusTone);
        Assert.False(card.CanCompact);
    }

    [Fact]
    public void Smaller_Model_Switch_Relayouts_And_AutoCompacts_After_600ms()
    {
        using var ctx = MountCard(level: ArcMotionLevel.Full);
        var card = ctx.Card;
        var timers = ctx.Timers;
        var modelEvents = new List<ContextWindowModelChangedEventArgs>();
        var compactions = new List<ContextWindowCompactedEventArgs>();
        card.ModelChanged += (_, e) => modelEvents.Add(e);
        card.Compacted += (_, e) => compactions.Add(e);

        double t0 = card.GridEngine.Now;
        var cirrus = card.EffectiveModels[1];
        card.SelectedModel = cirrus;

        Assert.Single(modelEvents);
        Assert.Same(cirrus, modelEvents[0].NewModel);
        Assert.Equal("Atlas 1", modelEvents[0].OldModel!.Name);
        Assert.Equal("Each cell is 2.6K tokens", card.GridEngine.CellCaptionText);
        Assert.Equal("of 512K tokens", card.ReadoutEngine.OfText);
        Assert.Equal("436K is over 80% of Cirrus M", card.StatusText);
        Assert.Equal(ContextWindowTone.Warning, card.StatusTone);
        Assert.Equal(t0 + 0.0098, card.GridEngine.StartOf(7), 9);
        Assert.Equal(600.0, timers.Requested[^1]);

        timers.Advance(600);
        Assert.Equal("Too full for Cirrus M: folding 22 earlier messages…", card.StatusText);
        timers.Advance(700);
        Assert.Single(compactions);
        Assert.Equal(ContextWindowCompactReason.ModelSwitch, compactions[0].Reason);
        Assert.Equal("Folded 279K into a 17K summary", card.StatusText);

        // Switching back to Atlas 1 shows switch note and cancels timers
        card.SelectedModel = card.EffectiveModels[0];
        Assert.Equal("Now on Atlas 1 (1M window)", card.StatusText);
        Assert.Equal(ContextWindowTone.Info, card.StatusTone);
        Assert.Equal(0, timers.Pending);
    }

    [Fact]
    public void Full_Motion_Waves_Rolling_Numbers_Fold_Sweep_And_Hover_Dim_Animate_Precisely()
    {
        using var ctx = MountCard(level: ArcMotionLevel.Full);
        var card = ctx.Card;
        var grid = card.GridEngine;

        // 1. Append wave (9ms/cell) + 400ms CubicEaseOut number roll
        double t0 = grid.Now;
        card.Send();
        Assert.Equal(ContextWindowCellKind.Messages, grid.KindAt(87));
        Assert.Equal(ContextWindowCellKind.Messages, grid.KindAt(92));
        Assert.Equal(t0, grid.StartOf(87), 9);
        Assert.Equal(t0 + 0.009, grid.StartOf(88), 9);
        Assert.Equal(t0 + 0.045, grid.StartOf(92), 9);
        Assert.Equal("436K", card.ReadoutEngine.NumberText);
        Assert.Equal("469K free", card.ReadoutEngine.FreeText);

        card.AdvanceAnimation(1.0 / 60.0);
        Assert.Equal("440K", card.ReadoutEngine.NumberText);
        card.AdvanceAnimation(11.0 / 60.0);
        Assert.Equal("463K", card.ReadoutEngine.NumberText);
        card.AdvanceAnimation(0.25);
        Assert.Equal("467K", card.ReadoutEngine.NumberText);
        Assert.Equal("47%", card.ReadoutEngine.PercentText);

        // 2. Hover dims other cells to 0.28 and other legend rows to 0.45 in 160ms
        card.SetHover(ContextWindowPart.Files);
        Assert.Equal(1.0, grid.OpacityAt(0), 6);
        card.AdvanceAnimation(0.06);
        Assert.InRange(grid.OpacityAt(0), 0.29, 0.99);
        card.AdvanceAnimation(0.14);
        Assert.Equal(0.28, grid.OpacityAt(0), 6);
        Assert.Equal(1.0, grid.OpacityAt(10), 6);
        Assert.True(card.LegendEngine.IsDimmed(ContextWindowPart.System));
        Assert.False(card.LegendEngine.IsDimmed(ContextWindowPart.Files));

        card.SetHover(null);
        card.AdvanceAnimation(0.20);
        Assert.Equal(1.0, grid.OpacityAt(0), 6);
        Assert.False(card.LegendEngine.IsDimmed(ContextWindowPart.System));
    }

    [Fact]
    public void Pointer_Hover_And_Click_On_Grid_And_Legend_Show_Tooltip_And_Pin_Isolation()
    {
        using var ctx = MountCard(level: ArcMotionLevel.Off);
        var host = ctx.Host;
        var card = ctx.Card;

        // Hover a Files cell on the grid surface -> shows floating tooltip & highlights Files
        var gridEl = host.FindBySlot("arc-context-window-grid")!;
        var gridRect = gridEl.GetBoundingClientRect();
        var cellRect = card.GridEngine.CellRect(10, gridRect.Width); // cell 10 is Files
        var cellScreen = new Point(gridRect.X + cellRect.X + cellRect.Width * 0.5f, gridRect.Y + cellRect.Y + cellRect.Height * 0.5f);

        host.MoveTo(cellScreen);
        Assert.Equal(10, card.GridEngine.HoveredCell);
        Assert.Equal(ContextWindowPart.Files, card.HoveredPart);
        Assert.Equal(0.28, card.GridEngine.OpacityAt(0), 6);

        // Click cell to pin isolation
        host.ClickAt(cellScreen);
        Assert.Equal(ContextWindowPart.Files, card.PinnedPart);

        // Move away: pinned isolation remains active
        host.MoveTo(new Point(2f, 2f));
        Assert.Equal(ContextWindowPart.Files, card.PinnedPart);
        Assert.Equal(0.28, card.GridEngine.OpacityAt(0), 6);

        // Escape clears pinned isolation
        host.KeyDown(host.FindBySlot("arc-context-window"), PhysicalKey.Escape, "Escape");
        Assert.Null(card.PinnedPart);
        Assert.Equal(1.0, card.GridEngine.OpacityAt(0), 6);

        // Click legend row 0 (System prompt) to pin System
        var legendEl = host.FindBySlot("arc-context-window-legend")!;
        var legendRect = legendEl.GetBoundingClientRect();
        host.ClickAt(new Point(legendRect.X + 40f, legendRect.Y + 17f));
        Assert.Equal(ContextWindowPart.System, card.PinnedPart);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Trim_Clear_Reset_And_Model_Dropdown_Keyboard_Work_Cleanly()
    {
        using var ctx = MountCard(c =>
        {
            c.ShowTrimAction = true;
            c.ShowClearAction = true;
        });
        var host = ctx.Host;
        var card = ctx.Card;

        int beforeCount = card.EffectiveItems.Count;
        host.Click(host.FindBySlot("arc-context-window-trim")!);
        Assert.Equal(beforeCount - 1, card.EffectiveItems.Count);
        Assert.Contains("Trimmed", card.StatusText, StringComparison.Ordinal);

        host.Click(host.FindBySlot("arc-context-window-clear")!);
        Assert.Equal(0, card.EffectiveItems.Count(i => i.Category is ContextWindowCategory.Messages or ContextWindowCategory.Summary));
        Assert.Equal(ContextWindowTone.Success, card.StatusTone);

        card.Reset();
        Assert.Equal(32, card.EffectiveItems.Count);
        Assert.Equal(436_000, card.UsedTokens);

        // Model dropdown keyboard navigation & wrap
        var pill = host.FindBySlot("arc-context-window-pill")!;
        host.KeyDown(pill, PhysicalKey.Enter, "Enter");
        Assert.True(card.IsMenuOpen);
        Assert.Equal(0, card.MenuHighlightIndex);

        var opt0 = host.FindAllBySlot("arc-context-window-model")[0];
        host.KeyDown(opt0, PhysicalKey.ArrowUp, "ArrowUp");
        Assert.Equal(2, card.MenuHighlightIndex); // wraps to Kestrel S

        var opt2 = host.FindAllBySlot("arc-context-window-model")[2];
        host.KeyDown(opt2, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal(0, card.MenuHighlightIndex); // wraps back to Atlas 1

        host.KeyDown(opt0, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal(1, card.MenuHighlightIndex); // Cirrus M
        var opt1 = host.FindAllBySlot("arc-context-window-model")[1];
        host.KeyDown(opt1, PhysicalKey.Enter, "Enter");
        Assert.False(card.IsMenuOpen);
        Assert.Equal("Cirrus M", card.EffectiveModel!.Name);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(688, true, false)]
    [InlineData(690, false, false)]
    [InlineData(472, true, false)]
    [InlineData(468, true, true)]
    public void Breakpoints_Follow_Content_Width_1To1(double width, bool expectedStacked, bool expectedCompactHeader)
    {
        using var ctx = MountCard(c => c.ContainerWidthOverride = width, width: 900f);
        var card = ctx.Card;
        Assert.Equal(expectedStacked, card.IsStacked);
        Assert.Equal(expectedCompactHeader, card.IsCompactHeader);
        Assert.Equal(expectedStacked ? 2f : 3f, card.GridEngine.CellGap);
        Assert.Equal(expectedStacked ? 2f : 3f, card.GridEngine.CellRadius);
    }

    [Fact]
    public void Custom_Threshold_And_Labels_And_Reduced_Motion_Work_1To1()
    {
        using var ctx = MountCard(c =>
        {
            c.Threshold = 0.5;
            c.Labels = new ContextWindowLabels
            {
                Send = "Envoyer",
                Messages = "Messages",
                Idle = p => $"Compactage auto à {p} %",
                OfTokens = w => $"sur {w}",
            };
        }, level: ArcMotionLevel.Reduced);

        var card = ctx.Card;
        Assert.Equal(5, card.CurrentLayout!.ThresholdRow);
        Assert.Equal("Compacts at 50%", card.GridEngine.ThresholdCaptionText);
        Assert.Equal("Compactage auto à 80 %".Replace("80", "50"), card.StatusText);
        Assert.Equal("sur 1M", card.ReadoutEngine.OfText);
        Assert.Equal("Messages", card.LegendEngine.LabelOf(ContextWindowPart.Messages));
        Assert.True(card.IsWarning);
        Assert.False(card.IsOver);

        // Reduced motion lands Send + Compact immediately
        card.Send();
        Assert.Equal("467K", card.ReadoutEngine.NumberText);
        Assert.False(card.GridEngine.IsMoving);
        card.Compact();
        Assert.False(card.GridEngine.IsFolding);
        ctx.Timers.Advance(0);
        Assert.Equal(ContextWindowPhase.Idle, card.Phase);
        Assert.False(card.HasActiveFrameLoop);
    }

    // ---- 5. EXTREME PERFORMANCE: 0 per-frame DOM rebuilds & 0 idle timers ----

    [Fact]
    public void ExtremePerf_ZeroPerFrameDomRebuilds_Across_180_Frames_And_Zero_Idle_Timers()
    {
        using var ctx = MountCard(c =>
        {
            c.ShowTrimAction = true;
            c.ShowClearAction = true;
            c.AutoCompact = false;
        }, level: ArcMotionLevel.Full);
        var host = ctx.Host;
        var card = ctx.Card;

        // Capture BuildCount immediately after initial mount
        int initialBuilds = card.BuildCount;
        Assert.Equal(1, initialBuilds);

        // Trigger Send (Append wave + 400ms number roll + status crossfade)
        card.Send();
        Assert.True(card.HasActiveFrameLoop);
        for (int f = 0; f < 40; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(initialBuilds, card.BuildCount);

        // Trigger Attach (Insert wave + rolling counters)
        card.Attach();
        for (int f = 0; f < 40; f++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(initialBuilds, card.BuildCount);

        // Trigger Legend Hover + Grid Cell Hover + Pin + Unpin
        card.SetHover(ContextWindowPart.Files);
        for (int f = 0; f < 15; f++) host.AdvanceClock(16);
        card.TogglePin(ContextWindowPart.Messages);
        for (int f = 0; f < 15; f++) host.AdvanceClock(16);
        card.ClearIsolation();
        for (int f = 0; f < 15; f++) host.AdvanceClock(16);
        Assert.Equal(initialBuilds, card.BuildCount);

        // Trigger Model Switch (Relayout wave + pill chevron toggle)
        card.ToggleMenu();
        for (int f = 0; f < 10; f++) host.AdvanceClock(16);
        card.SelectModel(card.EffectiveModels[1]);
        for (int f = 0; f < 40; f++) host.AdvanceClock(16);
        Assert.Equal(initialBuilds, card.BuildCount);

        // Trigger Manual Compact + Fold Sweep + Land + Insert wave
        card.Compact();
        for (int f = 0; f < 30; f++) host.AdvanceClock(16);
        ctx.Timers.Advance(700);
        for (int f = 0; f < 45; f++) host.AdvanceClock(16);
        Assert.Equal(initialBuilds, card.BuildCount);

        // Trigger Trim + Clear
        card.TrimOldest();
        for (int f = 0; f < 25; f++) host.AdvanceClock(16);
        card.Clear();
        for (int f = 0; f < 35; f++) host.AdvanceClock(16);

        // 260+ animation/interaction frames total -> STRICTLY 0 DOM rebuilds!
        Assert.Equal(initialBuilds, card.BuildCount);

        // Once settled, frame loop timer MUST stop completely (0 idle timers!)
        host.AdvanceClock(600);
        Assert.False(card.HasActiveFrameLoop);
        Assert.False(card.HasPendingActionTimers);
        Assert.Empty(host.Diagnostics);
    }

    // ---- 6. Light & Dark OKLCH Rasterization + Legacy Backward Compatibility ----

    [Theory]
    [InlineData(ArcAppearance.Light)]
    [InlineData(ArcAppearance.Dark)]
    public void SoftwareRender_Produces_Rich_Pixels_In_Light_And_Dark_Modes(ArcAppearance appearance)
    {
        using var ctx = MountCard(c =>
        {
            c.ShowTrimAction = true;
            c.ShowClearAction = true;
        }, level: ArcMotionLevel.Full, appearance: appearance);

        var host = ctx.Host;
        var card = ctx.Card;

        // Hover a cell so tooltip + spotlight also rasterize
        var gridEl = host.FindBySlot("arc-context-window-grid")!;
        var rect = gridEl.GetBoundingClientRect();
        var cellRect = card.GridEngine.CellRect(35, rect.Width);
        host.MoveTo(new Point(rect.X + cellRect.X + cellRect.Width * 0.5f, rect.Y + cellRect.Y + cellRect.Height * 0.5f));
        host.AdvanceClock(180);

        Color bg = appearance == ArcAppearance.Dark ? Color.Black : Color.White;
        using var bmp = host.RenderBitmap(bg);
        int painted = SpecialTestHost.CountNonColorPixels(bmp, bg);
        Assert.True(painted > 2_000, $"{appearance}: expected rich rasterized pixels, got {painted}.");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Legacy_AwA_Arc_Public_Api_Remains_100Percent_Compatible()
    {
        using var host = new SpecialTestHost(width: 900f, height: 760f);
        ContextWindowModel? switched = null;
        long savedTokens = -1;

        var customModels = new ContextWindowModel[]
        {
            new("sonnet", "Claude Sonnet · 200K", 200_000, 16_000),
            new("gpt4o", "GPT-4o · 128K", 128_000, 12_000),
        };
        var customItems = new ContextWindowItem[]
        {
            new("sys", "System prompt", ContextWindowCategory.System, 6_400),
            new("tools", "18 MCP tool schemas", ContextWindowCategory.Tools, 14_200),
            new("f1", "architecture.md", ContextWindowCategory.Files, 18_500),
            new("m1", "Turn 1", ContextWindowCategory.Messages, 12_400),
            new("m2", "Turn 2", ContextWindowCategory.Messages, 16_800),
            new("m3", "Turn 3", ContextWindowCategory.Messages, 19_200),
        };

        host.Mount(new ContextWindow
        {
            Models = customModels,
            InitialItems = customItems,
            Threshold = 0.80,
            KeepRecentMessages = 1,
            OnModelChanged = m => switched = m,
            OnCompacted = s => savedTokens = s,
            Class = "custom-cw-class",
        });

        Assert.NotNull(host.FindBySlot("arc-context-window"));
        Assert.NotNull(host.FindBySlot("arc-context-window-grid"));
        Assert.NotNull(host.FindBySlot("arc-context-window-add-turn"));
        Assert.NotNull(host.FindBySlot("arc-context-window-add-file"));
        Assert.NotNull(host.FindBySlot("arc-context-window-compact"));
        Assert.Equal(2, host.FindAllBySlot("arc-context-window-model").Count);

        // Open pill & click second model
        host.Click(host.FindBySlot("arc-context-window-pill")!);
        host.Click(host.FindAllBySlot("arc-context-window-model")[1]);
        Assert.Equal("gpt4o", switched?.Id);

        // Add turn, attach file, compact
        host.Click(host.FindBySlot("arc-context-window-add-turn")!);
        host.Click(host.FindBySlot("arc-context-window-add-file")!);
        host.Click(host.FindBySlot("arc-context-window-compact")!);
        host.AdvanceClock(900);
        Assert.True(savedTokens > 0);
        Assert.Empty(host.Diagnostics);
    }
}
