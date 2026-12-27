using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Demos.Components;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity &amp; extreme-performance verification suite for <see cref="WaffleChart"/> against official
/// <c>TKCode.Arc/Charts/WaffleChart</c>:
/// default tokens, exact Hamilton largest-remainder allocation, AccentKey / NoAccent OKLCH/OKLab palette &amp;
/// Square/Round/Framed color-free shape channel, configurable fill orientations, staggered spring entrance wave,
/// persistent cell reassignment with travel-and-dip morphs + rolling Smooth-spring legend percentages,
/// hover spotlighting &amp; sibling dimming (0.26), spring-gliding floating tooltip, click-to-pin across grid &amp;
/// legend, full keyboard navigation (Arrows, PageUp/PageDown, Home/End, Enter/Space, Escape), Full/Reduced/Off
/// motion compliance, Light/Dark theme rendering, empty state, clean OnUnmount clock stop, Gallery registration,
/// and ZERO per-frame DOM rebuilds (<see cref="WaffleChart.BuildCount"/> strictly constant across all animations
/// and interactions).
/// </summary>
[Collection("ArcTheme")]
public sealed partial class WaffleChartFidelityTests
{
    static WaffleChartFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    private static WaffleChart CreateOfficialEnergyChart(bool animateOnMount = false) => new()
    {
        Label = "Energy",
        Unit = "TWh",
        AnimateOnMount = animateOnMount,
        Categories =
        [
            new("coal", "Coal", 35),
            new("gas", "Gas", 22),
            new("wind", "Wind", 13),
            new("other", "Other", 30),
        ],
    };

    [Fact]
    public void Defaults_LargestRemainder_PaletteAccent_ShapeChannel_AndOrientations_MatchTkCodeArc1To1()
    {
        // 1. Defaults match TKCode.Arc 1:1
        var defaults = new WaffleChart();
        Assert.Equal(10, defaults.Rows);
        Assert.Equal(10, defaults.Columns);
        Assert.Equal(3f, defaults.CellGap);
        Assert.True(defaults.ShowLegend);
        Assert.True(defaults.IsLegendVisible);
        Assert.True(defaults.ShowShapeChannel);
        Assert.Equal(0, defaults.Decimals);
        Assert.Equal("No data", defaults.EmptyLabel);
        Assert.Equal(WaffleFillOrientation.ColumnBottomUp, defaults.FillOrientation);
        Assert.Equal("", WaffleChart.NoAccent);

        // 2. Hamilton largest-remainder allocation matches TKCode.Arc WaffleChartTests 1:1
        var thirds = WaffleAllocator.Allocate([1, 1, 1], 100);
        Assert.Equal([34, 33, 33], thirds);
        Assert.Equal(100, thirds.Sum());

        var negative = WaffleAllocator.Allocate([-5, 5], 100);
        Assert.Equal([0, 100], negative);

        // 3. First category takes Series1 + Square; non-accent categories take Series2..4 and cycle Square/Round/Framed
        using (var host = new ArcTestHost(width: 640f, height: 340f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var tokens = ArcThemeManager.Tokens;

            var accentState = new State<string?>((string?)null);
            WaffleChart? chartRef = null;

            host.Mount(new TestShell(() =>
            {
                var next = new WaffleChart
                {
                    Label = "Energy",
                    Unit = "TWh",
                    AnimateOnMount = false,
                    AccentKey = accentState.Value,
                    Categories =
                    [
                        new("coal", "Coal", 35),
                        new("gas", "Gas", 22),
                        new("wind", "Wind", 13),
                        new("other", "Other", 30),
                        new("hydro", "Hydro", 0),
                    ],
                };
                chartRef ??= next;
                return next;
            }));

            Assert.Equal([35, 22, 13, 30, 0], chartRef!.CellCounts);
            Assert.Equal(tokens.Series1, chartRef.ColorOf("coal"));
            Assert.Equal(tokens.Series2, chartRef.ColorOf("gas"));
            Assert.Equal(tokens.Series3, chartRef.ColorOf("wind"));
            Assert.Equal(tokens.Series4, chartRef.ColorOf("other"));
            // 5th category uses neutral OKLab shade (40% foreground into surface)
            Assert.Equal(WaffleChartMath.MixIn(tokens.Foreground, 0.40, tokens.Surface), chartRef.ColorOf("hydro"));

            Assert.Equal(WaffleSwatchShape.Square, chartRef.ShapeOf("coal"));
            Assert.Equal(WaffleSwatchShape.Square, chartRef.ShapeOf("gas"));
            Assert.Equal(WaffleSwatchShape.Round, chartRef.ShapeOf("wind"));
            Assert.Equal(WaffleSwatchShape.Framed, chartRef.ShapeOf("other"));

            Assert.Equal("Energy. Coal 35%, Gas 22%, Wind 13%, Other 30%, Hydro 0%.", chartRef.Summary);

            // Switch to NoAccent: Coal moves to Series2 (rank 0 neutral)
            accentState.Value = WaffleChart.NoAccent;
            host.Frame();
            Assert.Equal(tokens.Series2, chartRef.ColorOf("coal"));
            Assert.Equal(tokens.Series3, chartRef.ColorOf("gas"));
            Assert.Empty(host.Diagnostics);
        }

        // 4. All 4 FillOrientations map round-trip accurately
        foreach (var orient in new[]
        {
            WaffleFillOrientation.ColumnBottomUp,
            WaffleFillOrientation.RowBottomUp,
            WaffleFillOrientation.RowTopDown,
            WaffleFillOrientation.ColumnTopDown,
        })
        {
            for (int slot = 0; slot < 50; slot++)
            {
                var (col, vRow) = WaffleChartMath.SlotToGrid(slot, 10, 5, orient);
                int back = WaffleChartMath.GridToSlot((int)col, (int)vRow, 10, 5, orient);
                Assert.Equal(slot, back);
            }
        }
        // ColumnBottomUp slot 0 is bottom-left (col=0, visualRow=9), slot 1 is directly above (col=0, visualRow=8)
        Assert.Equal((0.0, 9.0), WaffleChartMath.SlotToGrid(0, 10, 10, WaffleFillOrientation.ColumnBottomUp));
        Assert.Equal((0.0, 8.0), WaffleChartMath.SlotToGrid(1, 10, 10, WaffleFillOrientation.ColumnBottomUp));
        Assert.Equal((1.0, 9.0), WaffleChartMath.SlotToGrid(10, 10, 10, WaffleFillOrientation.ColumnBottomUp));
    }

    [Fact]
    public void StaggeredWaveReveal_HoverSpotlight_FloatingTooltip_LegendPin_AndZeroPerFrameDomRebuilds()
    {
        using var host = new ArcTestHost(width: 680f, height: 360f);
        ArcThemeManager.Apply(ArcThemeState.Default);

        string? pinnedKey = null;
        var chart = CreateOfficialEnergyChart(animateOnMount: true);
        chart.OnActiveChanged = (k, _) => pinnedKey = k;
        host.Mount(chart);

        int buildsAfterMount = chart.BuildCount;
        int paintsBefore = chart.PaintCount;

        // 1. Mount wave reveal: active under Full motion, staggered across slots with ZERO DOM rebuilds!
        Assert.True(chart.IsAnimating, "Mount wave reveal should be animating under Full motion.");
        var firstAtStart = chart.GetCellSnapshot(0);
        Assert.True(firstAtStart.Scale < 0.55, $"Expected cell 0 to start near 0.4 scale, got {firstAtStart.Scale:F3}");

        // Advance ~96ms (6 frames): early slots lead late slots due to stagger; ZERO DOM rebuilds!
        for (int f = 0; f < 6; f++) host.AdvanceClock(16);
        var slot0Mid = FindBySlot(chart, 0);
        var slot99Mid = FindBySlot(chart, 99);
        Assert.True(slot0Mid.Opacity > slot99Mid.Opacity, $"Expected staggered reveal (slot 0 opacity {slot0Mid.Opacity:F3} > slot 99 {slot99Mid.Opacity:F3}).");
        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.True(chart.PaintCount > paintsBefore);

        // Settle mount wave completely (~900ms): all cells full scale/opacity, clock stops immediately, ZERO DOM rebuilds!
        for (int f = 0; f < 60; f++) host.AdvanceClock(16);
        Assert.False(chart.IsAnimating, "Animation clock must stop immediately after mount wave settles.");
        Assert.Equal(1.0, FindBySlot(chart, 0).Opacity, 3);
        Assert.Equal(1.0, FindBySlot(chart, 99).Opacity, 3);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 2. Hover bottom-left cell (slot 0 = Coal) -> tooltip opens, siblings dim to 0.26, ZERO DOM rebuilds!
        var gridEl = host.FindBySlot("arc-waffle-grid");
        Assert.NotNull(gridEl);
        var gridBox = gridEl!.GetBoundingClientRect();

        var slot0Local = chart.GetSlotCenterLocal(0);
        var slot0Screen = new Point(gridBox.X + slot0Local.X, gridBox.Y + slot0Local.Y);
        host.MoveTo(slot0Screen);

        Assert.Equal("coal", chart.PointerKey);
        Assert.Equal(0, chart.PointerSlot);
        Assert.Equal("Coal, 35%, 35 TWh", chart.Reading);
        Assert.True(chart.IsTooltipOpen);
        Assert.True(chart.IsAnimating);

        // Advance ~128ms -> dim & tooltip presence animate smoothly with ZERO DOM rebuilds!
        for (int f = 0; f < 8; f++) host.AdvanceClock(16);
        Assert.True(chart.GetCategoryDim("gas") > 0.3, $"Expected Gas dim rising, got {chart.GetCategoryDim("gas"):F3}");
        Assert.Equal(0.0, chart.GetCategoryDim("coal"), 3);
        Assert.True(chart.TooltipPresence > 0.5);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // Settle hover (~400ms) -> clock stops, ZERO DOM rebuilds!
        for (int f = 0; f < 30; f++) host.AdvanceClock(16);
        Assert.Equal(1.0, chart.GetCategoryDim("gas"), 2);
        Assert.Equal(1.0, chart.TooltipPresence, 2);
        Assert.False(chart.IsAnimating);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 3. Glide pointer to slot 40 (Gas) -> tooltip glides on Spring(520, 44), ZERO DOM rebuilds!
        var tipPosBefore = chart.TooltipPosition;
        var slot40Local = chart.GetSlotCenterLocal(40);
        var slot40Screen = new Point(gridBox.X + slot40Local.X, gridBox.Y + slot40Local.Y);
        host.MoveTo(slot40Screen);
        Assert.Equal("gas", chart.PointerKey);
        Assert.True(chart.IsAnimating);
        for (int f = 0; f < 35; f++) host.AdvanceClock(16);
        Assert.NotEqual(tipPosBefore, chart.TooltipPosition);
        Assert.False(chart.IsAnimating);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 4. Click grid cell (slot 40 = Gas) -> pins Gas, fires OnActiveChanged, ZERO DOM rebuilds!
        host.PointerDown(slot40Screen);
        host.PointerUp(slot40Screen);
        Assert.Equal("gas", chart.CurrentActiveKey);
        Assert.Equal("gas", pinnedKey);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // Leave grid -> tooltip closes, Gas stays pinned as CurrentFocusKey, ZERO DOM rebuilds!
        host.MoveTo(new Point(2f, 2f));
        Assert.Null(chart.PointerKey);
        Assert.Equal("gas", chart.CurrentFocusKey);
        for (int f = 0; f < 30; f++) host.AdvanceClock(16);
        Assert.False(chart.IsTooltipOpen);
        Assert.Equal(0.0, chart.TooltipPresence, 2);
        Assert.False(chart.IsAnimating);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 5. Click Wind legend button -> pins Wind (aria-pressed updated imperatively), ZERO DOM rebuilds!
        var windBtn = host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("Wind", StringComparison.Ordinal)).First();
        host.Click(windBtn);
        Assert.Equal("wind", chart.CurrentActiveKey);
        Assert.Equal("wind", pinnedKey);
        Assert.Equal("true", windBtn.GetAttribute("aria-pressed"));
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // Click Wind again -> unpins cleanly, ZERO DOM rebuilds!
        host.Click(windBtn);
        Assert.Null(chart.CurrentActiveKey);
        Assert.Null(pinnedKey);
        Assert.Equal("false", windBtn.GetAttribute("aria-pressed"));
        for (int f = 0; f < 35; f++) host.AdvanceClock(16);
        Assert.False(chart.IsAnimating);
        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PersistentCellMorphWithDip_AndRollingLegendShares_ZeroPerFrameDomRebuilds()
    {
        using var host = new ArcTestHost(width: 680f, height: 360f);
        ArcThemeManager.Apply(ArcThemeState.Default);

        var dataState = new State<IReadOnlyList<WaffleCategory>>(WaffleChartDemo.Electricity2023);
        WaffleChart? chartRef = null;

        host.Mount(new TestShell(() =>
        {
            var next = new WaffleChart
            {
                Label = "Energy",
                Unit = "TWh",
                AnimateOnMount = false,
                Categories = dataState.Value,
            };
            chartRef ??= next;
            return next;
        }));

        Assert.Equal([35, 22, 13, 30], chartRef!.CellCounts);
        Assert.Equal(13.0, chartRef.GetLegendRollingShare("wind"), 3);

        // Swap to 2030 target (Coal 35->14, Gas 22->19, Wind 13->38, Other 30->29)
        dataState.Value = WaffleChartDemo.Electricity2030;
        host.Frame();

        int buildsAfterSwap = chartRef.BuildCount;
        Assert.Equal([14, 19, 38, 29], chartRef.CellCounts);
        Assert.True(chartRef.IsAnimating, "Dataset swap must animate cell flight + rolling shares under Full motion.");

        // Advance ~240ms (15 frames): travelling cells dip below 1.0 scale AND legend Wind share rolls smoothly toward 38!
        for (int f = 0; f < 15; f++) host.AdvanceClock(16);

        bool foundDippingCell = false;
        for (int id = 0; id < 100; id++)
        {
            var snap = chartRef.GetCellSnapshot(id);
            if (snap.Scale < 0.90)
            {
                foundDippingCell = true;
                break;
            }
        }
        Assert.True(foundDippingCell, "Expected at least one travelling cell to exhibit the mid-flight dip ([1, 0.62, 1]).");

        double midWindShare = chartRef.GetLegendRollingShare("wind");
        Assert.True(midWindShare > 15.0 && midWindShare < 37.5, $"Expected Wind share rolling between 13 and 38, got {midWindShare:F2}");
        Assert.Equal(buildsAfterSwap, chartRef.BuildCount);

        // Settle completely (~1.3s): all cells at scale 1.0, rolling shares exact, clock stops, ZERO extra DOM rebuilds!
        for (int f = 0; f < 90; f++) host.AdvanceClock(16);
        Assert.False(chartRef.IsAnimating);
        Assert.Equal(38.0, chartRef.GetLegendRollingShare("wind"), 2);
        Assert.Equal(14.0, chartRef.GetLegendRollingShare("coal"), 2);
        Assert.Equal(1.0, chartRef.GetCellSnapshot(0).Scale, 2);
        Assert.Equal(buildsAfterSwap, chartRef.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void KeyboardNavigation_WalksGridCells_JumpsCategories_PinsWithEnterSpace_AndClearsWithEscape()
    {
        using var host = new ArcTestHost(width: 680f, height: 360f);
        ArcThemeManager.Apply(ArcThemeState.Default);

        string? activeChangedKey = "unset";
        var chart = CreateOfficialEnergyChart(animateOnMount: false);
        chart.OnActiveChanged = (k, _) => activeChangedKey = k;
        host.Mount(chart);

        int buildsBefore = chart.BuildCount;
        var grid = host.FindBySlot("arc-waffle-grid")!;
        grid.Focus();
        host.Frame();

        // Exact TKCode.Arc WaffleChartTests sequence:
        // Focus -> slot 0 ("Coal, 35%, 35 TWh")
        Assert.Equal(0, chart.PointerSlot);
        Assert.Equal("Coal, 35%, 35 TWh", chart.Reading);

        // ArrowUp -> slot 1
        host.KeyDown(grid, PhysicalKey.ArrowUp, "ArrowUp");
        Assert.Equal(1, chart.PointerSlot);

        // ArrowRight -> slot 11
        host.KeyDown(grid, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(11, chart.PointerSlot);

        // ArrowDown -> slot 10, ArrowLeft -> slot 0
        host.KeyDown(grid, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal(10, chart.PointerSlot);
        host.KeyDown(grid, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(0, chart.PointerSlot);

        // PageDown -> jumps to Gas block start (slot 35)
        host.KeyDown(grid, PhysicalKey.PageDown, "PageDown");
        Assert.Equal(35, chart.PointerSlot);
        Assert.Equal("gas", chart.PointerKey);

        // Enter pins Gas
        host.KeyDown(grid, PhysicalKey.Enter, "Enter");
        Assert.Equal("gas", chart.CurrentActiveKey);
        Assert.Equal("gas", activeChangedKey);

        // PageUp -> jumps back to Coal block start (slot 0)
        host.KeyDown(grid, PhysicalKey.PageUp, "PageUp");
        Assert.Equal(0, chart.PointerSlot);
        Assert.Equal("coal", chart.PointerKey);

        // End -> slot 99 ("other"), Home -> slot 0 ("coal")
        host.KeyDown(grid, PhysicalKey.End, "End");
        Assert.Equal(99, chart.PointerSlot);
        Assert.Equal("other", chart.PointerKey);

        host.KeyDown(grid, PhysicalKey.Home, "Home");
        Assert.Equal(0, chart.PointerSlot);

        // Escape clears pointer slot first, then second Escape clears pinned ActiveKey
        host.KeyDown(grid, PhysicalKey.Escape, "Escape");
        Assert.Null(chart.PointerSlot);
        Assert.Equal("gas", chart.CurrentActiveKey);

        host.KeyDown(grid, PhysicalKey.Escape, "Escape");
        Assert.Null(chart.CurrentActiveKey);
        Assert.Null(activeChangedKey);

        // Legend keyboard navigation: focus Gas button, Enter pins, Space unpins, ArrowDown moves focus
        var gasBtn = host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("Gas", StringComparison.Ordinal)).First();
        gasBtn.Focus();
        host.Frame();
        Assert.Equal("gas", chart.CurrentFocusKey);
        host.KeyDown(gasBtn, PhysicalKey.Enter, "Enter");
        Assert.Equal("gas", chart.CurrentActiveKey);
        host.KeyDown(gasBtn, PhysicalKey.Space, " ");
        Assert.Null(chart.CurrentActiveKey);

        host.KeyDown(gasBtn, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal("wind", chart.CurrentFocusKey);

        Assert.Equal(buildsBefore, chart.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MotionCompliance_LightDarkThemes_EmptyState_UnmountCleanup_AndGalleryRegistration()
    {
        // 1. Off motion: jumps immediately with zero running clock
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
        try
        {
            using var host = new ArcTestHost(width: 680f, height: 340f, resetTheme: false);
            var chart = CreateOfficialEnergyChart(animateOnMount: true);
            host.Mount(chart);
            Assert.False(chart.IsAnimating);
            Assert.Equal(1.0, FindBySlot(chart, 0).Opacity, 3);
            Assert.Equal(1.0, FindBySlot(chart, 99).Opacity, 3);

            chart.Select("wind");
            Assert.False(chart.IsAnimating);
            Assert.Equal(1.0, chart.GetCategoryDim("coal"), 3);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // 2. Reduced motion: opacity fades smoothly without spatial scale bounce
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
        try
        {
            using var host = new ArcTestHost(width: 680f, height: 340f, resetTheme: false);
            var chart = CreateOfficialEnergyChart(animateOnMount: true);
            host.Mount(chart);
            Assert.True(chart.IsAnimating);
            // Scale stays strictly 1.0 under Reduced motion (fade-only, no bounce!)
            Assert.Equal(1.0, FindBySlot(chart, 0).Scale, 3);
            for (int f = 0; f < 25; f++) host.AdvanceClock(16);
            Assert.False(chart.IsAnimating);
            Assert.Equal(1.0, FindBySlot(chart, 0).Opacity, 3);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // 3. Light & Dark themes render distinct pixel bitmaps + clean OnUnmount stops animation loop
        using (var host = new ArcTestHost(width: 680f, height: 340f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Light, MotionLevel = ArcMotionLevel.Full });
            var show = new State<bool>(true);
            WaffleChart? chart = null;
            host.Mount(new TestShell(() =>
            {
                if (!show.Value) return new Div();
                chart ??= CreateOfficialEnergyChart(animateOnMount: false);
                return chart;
            }));
            using var lightBmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);

            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark, MotionLevel = ArcMotionLevel.Full });
            try
            {
                host.Frame();
                using var darkBmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);

                Assert.True(CountDifferentPixels(lightBmp, darkBmp) > 5000, "Light and Dark theme renders must be visually distinct.");

                // Start an animation then unmount -> clock must stop immediately with zero leaks!
                chart!.PlayReveal();
                Assert.True(chart.IsAnimating);
                show.Value = false;
                host.Frame();
                for (int f = 0; f < 10; f++) host.AdvanceClock(16);
                Assert.Empty(host.Diagnostics);
            }
            finally
            {
                ArcThemeManager.Apply(ArcThemeState.Default);
            }
        }

        // 4. Empty state: non-focusable grid, no legend buttons, exact Summary
        using (var host = new ArcTestHost(width: 480f, height: 280f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var empty = new WaffleChart { Label = "Answers" };
            host.Mount(empty);
            Assert.True(empty.IsEmpty);
            Assert.Equal("Answers. No data.", empty.Summary);
            var grid = host.FindBySlot("arc-waffle-grid")!;
            Assert.Null(grid.GetAttribute("tabindex"));
            Assert.Empty(host.FindAll(e => e.Tag == "button"));
        }

        // 5. Gallery demo registration resolves WaffleChartDemo via ComponentDemoRegistry
        var entry = GalleryCatalog.FindBySlug("waffle-chart");
        Assert.NotNull(entry);
        var spec = ComponentDemoRegistry.Get(entry!);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 4);
        Assert.Equal("Electricity generation mix", spec.Examples[0].Title);
        Assert.Contains(spec.Examples, s => s.IsHero && s.Playground is not null);

        using (var host = new ArcTestHost(width: 900f, height: 600f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            host.Mount(spec.Examples[0].CreatePreview(new ToastStore()));
            Assert.NotNull(host.FindBySlot("arc-waffle-chart"));
            Assert.NotNull(host.FindBySlot("arc-waffle-grid"));
            Assert.NotNull(host.FindBySlot("arc-waffle-legend"));
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void Issue71_FloatColorChannels_KeepExpectedAlphaInWithAlphaAndLerpSrgb()
    {
        var baseColor = Color.FromRgb(186, 37, 125);
        var dimmed = WaffleChartMath.WithAlpha(baseColor, 0.45);
        Assert.InRange(dimmed.A, 0.44f, 0.46f);
        Assert.InRange(dimmed.R, baseColor.R - 0.01f, baseColor.R + 0.01f);

        var halfAlpha = new Color(0.5f, 0.25f, 0.75f, 0.5f);
        var scaled = WaffleChartMath.WithAlpha(halfAlpha, 0.5);
        Assert.InRange(scaled.A, 0.24f, 0.26f);

        var a = Color.FromRgb(200, 40, 100);
        var b = Color.FromRgb(20, 140, 200);
        var mid = WaffleChartMath.LerpSrgb(a, b, 0.5);
        Assert.InRange(mid.A, 0.99f, 1.0f);
        Assert.InRange(mid.R, 110f / 255f - 0.01f, 110f / 255f + 0.01f);
        Assert.InRange(mid.G, 90f / 255f - 0.01f, 90f / 255f + 0.01f);
        Assert.InRange(mid.B, 150f / 255f - 0.01f, 150f / 255f + 0.01f);
    }

    private static WaffleCellSnapshot FindBySlot(WaffleChart chart, int slot)
    {
        for (int id = 0; id < chart.CellCount; id++)
        {
            var snap = chart.GetCellSnapshot(id);
            if (snap.Slot == slot) return snap;
        }
        throw new InvalidOperationException($"Slot {slot} not found.");
    }

    private static int CountDifferentPixels(Bitmap a, Bitmap b)
    {
        int w = Math.Min(a.Width, b.Width);
        int h = Math.Min(a.Height, b.Height);
        int diff = 0;
        for (int y = 0; y < h; y++)
        {
            var rowA = a.GetRow(y);
            var rowB = b.GetRow(y);
            for (int x = 0; x < w; x++)
            {
                int i = x * 4;
                if (Math.Abs(rowA[i] - rowB[i]) > 3
                    || Math.Abs(rowA[i + 1] - rowB[i + 1]) > 3
                    || Math.Abs(rowA[i + 2] - rowB[i + 2]) > 3)
                {
                    diff++;
                }
            }
        }
        return diff;
    }

    private sealed partial class TestShell : Component
    {
        private readonly Func<Node> _factory;
        public TestShell(Func<Node> factory) => _factory = factory;
        protected override Node Build() => _factory();
    }
}
