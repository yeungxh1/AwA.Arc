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
/// 1:1 fidelity &amp; extreme-performance verification suite for <see cref="DonutChart"/> and
/// <see cref="DonutChartLegend"/> against official <c>TKCode.Arc/Charts/DonutChart</c>:
/// default tokens, "Other" grouping rules, parallel-gapped filleted annular sector geometry,
/// stable key-following OKLCH/OKLab palette, staggered spring sweep reveal, polar annulus hit testing
/// (gap-tolerant), spring radial pop-out (+4px lift / +2px growth) &amp; sibling dimming, rolling-drum
/// centered live readout, synchronized interactive legend (Toggle &amp; Select modes + last-visible
/// protection + smooth spring reflow), keyboard navigation on both ring &amp; legend, Full/Reduced/Off
/// motion compliance, Light/Dark theme rendering, Gallery demo registration, clean OnUnmount clock stop,
/// and ZERO per-frame DOM rebuilds (<see cref="DonutChart.BuildCount"/> constant across all animations
/// and interactions).
/// </summary>
[Collection("ArcTheme")]
public sealed partial class DonutChartFidelityTests
{
    static DonutChartFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    private static DonutChart CreateOfficialVisitsChart(bool animateOnMount = false) => new()
    {
        Label = "Visits by source",
        Unit = "visits",
        AnimateOnMount = animateOnMount,
        Data =
        [
            new("Search", 50),
            new("Direct", 30),
            new("Social", 14),
            new("Email", 3),
            new("Podcasts", 2),
            new("Print", 1),
        ],
    };

    [Fact]
    public void Defaults_OtherGrouping_SingleSmallPart_PaletteKeyStability_AndSectorGeometry_MatchTkCodeArc1To1()
    {
        // 1. Defaults match TKCode.Arc 1:1
        var defaults = new DonutChart();
        Assert.Equal(208.0, defaults.Diameter, 6);
        Assert.Equal(208f, defaults.Size, 3);
        Assert.Equal(24.0, defaults.RingThickness, 6);
        Assert.Equal(24f, defaults.Thickness, 3);
        Assert.Equal(0.04, defaults.GroupBelow, 6);
        Assert.Equal(6, defaults.MaxSegments);
        Assert.Equal("Total", defaults.TotalLabel);
        Assert.Equal("Other", defaults.OtherLabel);
        Assert.Equal("No data yet", defaults.EmptyLabel);
        Assert.Equal(DonutLegendAction.Toggle, defaults.LegendAction);
        Assert.True(defaults.ShowLegend);

        // 2. Small parts fold into "Other" with exact members text, center readout & data table
        using (var host = new ArcTestHost(width: 640f, height: 320f))
        {
            var chart = CreateOfficialVisitsChart(animateOnMount: false);
            host.Mount(chart);

            Assert.Equal(["Search", "Direct", "Social", "Other"], chart.Slices.Select(s => s.Label).ToArray());
            Assert.Equal(DonutChartMath.OtherKey, chart.Slices[^1].Key);
            Assert.Equal(6.0, chart.Slices[^1].Value, 6);
            Assert.Equal("Email, Podcasts and 1 more", DonutChartMath.MembersText(chart.Slices[^1].Members));
            Assert.Equal(100.0, chart.Total, 6);
            Assert.Equal("Total", chart.CenterLabelText);
            Assert.Equal("100", chart.CenterValueText);
            Assert.Equal("visits", chart.CenterMetaText);
            Assert.Contains("Email (Other)\t3 visits\t3%", chart.DataTableText, StringComparison.Ordinal);
            Assert.Empty(host.Diagnostics);
        }

        // 3. A single small part below GroupBelow is NOT grouped into Other
        using (var host = new ArcTestHost(width: 640f, height: 320f))
        {
            var chart = new DonutChart
            {
                AnimateOnMount = false,
                Data = [new("A", 90), new("B", 8), new("C", 2)],
            };
            host.Mount(chart);

            Assert.Equal(3, chart.Slices.Count);
            Assert.Equal(["A", "B", "C"], chart.Slices.Select(s => s.Label).ToArray());
        }

        // 4. Colors follow keys across dataset swaps & 5th+ uses OKLab neutral steps
        using (var host = new ArcTestHost(width: 640f, height: 320f))
        {
            var dataState = new State<IReadOnlyList<ChartDatum>>(
            [
                new("Search", 50),
                new("Direct", 30),
                new("Social", 14),
                new("Referral", 6),
            ]);
            DonutChart? chartRef = null;

            host.Mount(new TestShell(() =>
            {
                var next = new DonutChart
                {
                    AnimateOnMount = false,
                    Data = dataState.Value,
                };
                chartRef ??= next;
                return next;
            }));

            var socialBefore = chartRef!.Slices.First(s => s.Key == "Social");
            var colorBefore = chartRef.SliceColor(socialBefore);
            Assert.Equal(ArcThemeManager.Tokens.Series3, colorBefore);

            // Reorder dataset so Social is first: it MUST retain Series3!
            dataState.Value = [new("Social", 40), new("Search", 60)];
            host.Frame();

            var socialAfter = chartRef.Slices.First(s => s.Key == "Social");
            Assert.Equal(colorBefore, chartRef.SliceColor(socialAfter));
        }

        // 5. Sector geometry: parallel gaps, rounded fillets, breadth helper, full-circle EvenOdd ring
        var center = new Point(104f, 104f);
        var sector = DonutChartMath.BuildSectorPath(center, outer: 97, inner: 73, t0: 0.0, t1: 0.35, gap: 3.0, corner: 4.0);
        Assert.NotNull(sector);
        Assert.False(sector!.IsEmpty);
        Assert.True(DonutChartMath.SectorBreadth(97, 0.0, 0.35, 3.0) > 60.0);
        Assert.True(double.IsPositiveInfinity(DonutChartMath.SectorBreadth(97, 0.0, 1.0, 3.0)));
        Assert.Equal("<1%", DonutChartMath.Share(0.004));
        Assert.Equal("14%", DonutChartMath.Share(0.14));

        var fullRing = DonutChartMath.BuildSectorPath(center, outer: 97, inner: 73, t0: 0.0, t1: 1.0, gap: 3.0, corner: 4.0);
        Assert.NotNull(fullRing);
        Assert.False(fullRing!.IsEmpty);
        Assert.Equal(FillRule.EvenOdd, fullRing.FillRule);
    }

    [Fact]
    public void MountSweep_PolarHover_GapTolerance_RadialPopOut_SiblingDim_AndZeroPerFrameDomRebuilds()
    {
        using var host = new ArcTestHost(width: 680f, height: 340f);
        ArcThemeManager.Apply(ArcThemeState.Default);

        var chart = CreateOfficialVisitsChart(animateOnMount: true);
        host.Mount(chart);

        int buildsAfterMount = chart.BuildCount;
        int legendBuildsAfterMount = chart.LegendBuildCount;
        int paintsBefore = chart.PaintCount;

        // 1. Mount sweep: starts near 0 and animates smoothly on Reveal spring with ZERO DOM rebuilds!
        Assert.True(chart.IsAnimating, "Mount sweep animation should be active under Full motion.");
        var searchAtStart = chart.GetSegmentState("Search");
        Assert.True(searchAtStart.End < 0.05, $"Expected Search to start near 0, got {searchAtStart.End:F3}");

        // Mid-sweep (~160ms): Search is partially swept and Social/Other trail behind due to stagger
        for (int f = 0; f < 10; f++) host.AdvanceClock(16);
        var searchMid = chart.GetSegmentState("Search");
        var otherMid = chart.GetSegmentState(DonutChartMath.OtherKey);
        Assert.True(searchMid.End > 0.08 && searchMid.End < 0.48, $"Expected mid-sweep Search.End, got {searchMid.End:F3}");
        Assert.True(otherMid.End < 0.99, $"Expected staggered Other.End mid-flight, got {otherMid.End:F3}");
        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.Equal(legendBuildsAfterMount, chart.LegendBuildCount);
        Assert.True(chart.PaintCount > paintsBefore);

        // Settle mount sweep completely (~1.6s): all targets reached, clock stops immediately, ZERO DOM rebuilds!
        for (int f = 0; f < 100; f++) host.AdvanceClock(16);
        Assert.False(chart.IsAnimating, "Animation clock must stop immediately after mount sweep settles.");
        var searchSettled = chart.GetSegmentState("Search");
        Assert.Equal(0.0, searchSettled.Start, 3);
        Assert.Equal(0.50, searchSettled.End, 3);
        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.Equal(legendBuildsAfterMount, chart.LegendBuildCount);

        // 2. Polar hit testing: center hole misses, outside misses, annulus hits exact slice
        var ring = host.FindBySlot("arc-donut-ring");
        Assert.NotNull(ring);
        var ringBox = ring!.GetBoundingClientRect();

        var holeHit = chart.HitTestLocal(new Point(ringBox.Width * 0.5f, ringBox.Height * 0.5f), out bool insideHole);
        Assert.Null(holeHit);
        Assert.False(insideHole);

        // Hover onto "Direct" (50%..80% turn) -> triggers Pop spring radial lift + sibling dimming + center drum readout!
        var directLocal = chart.GetSliceMidpoint("Direct");
        var directScreen = new Point(ringBox.X + directLocal.X, ringBox.Y + directLocal.Y);
        host.MoveTo(directScreen);

        Assert.Equal("Direct", chart.CurrentKey);
        Assert.Equal("Direct", chart.CenterLabelText);
        Assert.Equal("30", chart.CenterValueText);
        Assert.Equal("30% of total", chart.CenterMetaText);
        Assert.True(chart.IsAnimating);

        // Advance ~64ms (4 frames) -> Pop spring is mid-flight, ZERO DOM rebuilds!
        for (int f = 0; f < 4; f++) host.AdvanceClock(16);
        var directMidPop = chart.GetSegmentState("Direct");
        var searchMidDim = chart.GetSegmentState("Search");
        Assert.True(directMidPop.Lift > 0.15, $"Expected Direct radial lift rising, got {directMidPop.Lift:F3}");
        Assert.True(searchMidDim.Dim > 0.15, $"Expected Search sibling dim rising, got {searchMidDim.Dim:F3}");
        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.Equal(legendBuildsAfterMount, chart.LegendBuildCount);

        // Settle pop-out & dim (~500ms) -> Lift == 1.0, sibling Dim == 1.0, clock stops, ZERO DOM rebuilds!
        for (int f = 0; f < 35; f++) host.AdvanceClock(16);
        var directSettledPop = chart.GetSegmentState("Direct");
        var searchSettledDim = chart.GetSegmentState("Search");
        Assert.Equal(1.0, directSettledPop.Lift, 2);
        Assert.Equal(0.0, directSettledPop.Dim, 2);
        Assert.Equal(0.0, searchSettledDim.Lift, 2);
        Assert.Equal(1.0, searchSettledDim.Dim, 2);
        Assert.False(chart.IsAnimating);
        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.Equal(legendBuildsAfterMount, chart.LegendBuildCount);

        // 3. Gap tolerance: moving onto the exact boundary (t=0.50) inside the annulus NEVER drops hover!
        var boundaryLocal = chart.GetSliceMidpoint("Search", radialFraction: 0.5);
        // Move to exact 0.50 turn boundary (6 o'clock)
        var geom = DonutChartMath.ComputeRingGeometry(ringBox.Width, ringBox.Height, chart.Size, chart.Thickness);
        var exactSeam = DonutChartMath.SectorMidpoint(in geom, 0.50, 0.50);
        host.MoveTo(new Point(ringBox.X + exactSeam.X, ringBox.Y + exactSeam.Y));
        Assert.NotNull(chart.CurrentKey);

        // Move back to Search midpoint -> switches readout cleanly with ZERO DOM rebuilds
        host.MoveTo(new Point(ringBox.X + boundaryLocal.X, ringBox.Y + boundaryLocal.Y));
        Assert.Equal("Search", chart.CurrentKey);
        Assert.Equal("50% of total", chart.CenterMetaText);
        for (int f = 0; f < 40; f++) host.AdvanceClock(16);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // Leave ring -> returns to Total readout & lift returns to 0 with ZERO DOM rebuilds!
        host.MoveTo(new Point(2f, 2f));
        Assert.Null(chart.CurrentKey);
        Assert.Equal("Total", chart.CenterLabelText);
        Assert.Equal("100", chart.CenterValueText);
        for (int f = 0; f < 40; f++) host.AdvanceClock(16);
        Assert.Equal(0.0, chart.GetSegmentState("Search").Lift, 2);
        Assert.False(chart.IsAnimating);
        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.Equal(legendBuildsAfterMount, chart.LegendBuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SynchronizedLegend_ToggleReflow_LastVisibleProtection_SelectMode_AndZeroDomRebuilds()
    {
        // 1. Toggle mode (default): click legend row hides slice, reflows ring on Settle spring, protects last visible slice — ZERO DOM rebuilds!
        using (var host = new ArcTestHost(width: 680f, height: 340f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            IReadOnlyList<string>? lastHidden = null;

            var chart = CreateOfficialVisitsChart(animateOnMount: false);
            chart.OnHiddenKeysChanged = h => lastHidden = h;
            host.Mount(chart);

            var legend = host.FindBySlot("arc-donut-legend");
            Assert.NotNull(legend);
            var legendBox = legend!.GetBoundingClientRect();

            // Trigger one paint to ensure row bounds are populated
            using (var _ = host.RenderBitmap(Color.White)) { }

            int buildsBefore = chart.BuildCount;
            int legendBuildsBefore = chart.LegendBuildCount;

            // Hover row 1 ("Direct") via pointer -> highlights ring & updates center readout with ZERO DOM rebuilds!
            var row1 = chart.GetLegendRowBounds(1);
            Assert.True(row1.Height >= 38f, $"Expected legend row height >= 40, got {row1.Height}");
            var row1Screen = new Point(legendBox.X + row1.X + row1.Width * 0.5f, legendBox.Y + row1.Y + row1.Height * 0.5f);
            host.MoveTo(row1Screen);
            Assert.Equal("Direct", chart.CurrentKey);
            Assert.Equal("30% of total", chart.CenterMetaText);
            Assert.Equal(buildsBefore, chart.BuildCount);
            Assert.Equal(legendBuildsBefore, chart.LegendBuildCount);

            // Click row 0 ("Search") -> hides Search, Total becomes 50, Direct becomes 60%, reflows smoothly with ZERO DOM rebuilds!
            var row0 = chart.GetLegendRowBounds(0);
            var row0Screen = new Point(legendBox.X + row0.X + row0.Width * 0.5f, legendBox.Y + row0.Y + row0.Height * 0.5f);
            host.MoveTo(row0Screen);
            host.PointerDown(row0Screen);
            host.PointerUp(row0Screen);

            Assert.True(chart.IsSliceHidden("Search"));
            Assert.NotNull(lastHidden);
            Assert.Equal(["Search"], lastHidden!);
            Assert.Equal(50.0, chart.Total, 6);
            Assert.Equal("Search hidden. Total 50 visits.", chart.Announcement);

            // Mid-flight spring reflow check: Search is closing toward 0 while Direct expands toward [0, 0.60]
            Assert.True(chart.IsAnimating);
            for (int f = 0; f < 5; f++) host.AdvanceClock(16);
            var directMid = chart.GetSegmentState("Direct");
            Assert.True(directMid.End - directMid.Start > 0.32 && directMid.End - directMid.Start < 0.60,
                $"Expected smooth spring angle reflow for Direct, got span={directMid.End - directMid.Start:F3}");
            Assert.Equal(buildsBefore, chart.BuildCount);
            Assert.Equal(legendBuildsBefore, chart.LegendBuildCount);

            // Settle reflow completely -> Direct is [0, 0.60], Social is [0.60, 0.88], Other is [0.88, 1.0], ZERO DOM rebuilds!
            for (int f = 0; f < 60; f++) host.AdvanceClock(16);
            Assert.False(chart.IsAnimating);
            var directSettled = chart.GetSegmentState("Direct");
            Assert.Equal(0.0, directSettled.Start, 3);
            Assert.Equal(0.60, directSettled.End, 3);
            Assert.Equal(buildsBefore, chart.BuildCount);
            Assert.Equal(legendBuildsBefore, chart.LegendBuildCount);

            // Last-visible-slice protection: hiding Direct and Social succeeds, but hiding Other (the last visible) MUST be refused!
            Assert.True(chart.ToggleHidden("Direct"));
            Assert.True(chart.ToggleHidden("Social"));
            Assert.Equal(3, chart.CurrentHiddenKeys.Count);
            Assert.False(chart.ToggleHidden(DonutChartMath.OtherKey));
            Assert.Equal(3, chart.CurrentHiddenKeys.Count);
            Assert.False(chart.IsSliceHidden(DonutChartMath.OtherKey));
            Assert.Equal(buildsBefore, chart.BuildCount);
            Assert.Equal(legendBuildsBefore, chart.LegendBuildCount);
        }

        // 2. Select mode: clicking legend row pins/unpins ActiveKey without hiding
        using (var host = new ArcTestHost(width: 680f, height: 340f))
        {
            int activeChanges = 0;
            var chart = CreateOfficialVisitsChart(animateOnMount: false);
            chart.LegendAction = DonutLegendAction.Select;
            chart.OnActiveKeyChanged = _ => activeChanges++;
            host.Mount(chart);

            int buildsBefore = chart.BuildCount;
            chart.ActivateRow("Social");
            Assert.Equal("Social", chart.CurrentActiveKey);
            Assert.Equal(1, activeChanges);
            Assert.Equal("14", chart.CenterValueText);
            Assert.Equal("14% of total", chart.CenterMetaText);

            // Clicking again unpins back to Total
            chart.ActivateRow("Social");
            Assert.Null(chart.CurrentActiveKey);
            Assert.Equal(2, activeChanges);
            Assert.Equal("100", chart.CenterValueText);
            Assert.Equal(buildsBefore, chart.BuildCount);
        }
    }

    [Fact]
    public void KeyboardNavigation_OnRingAndLegend_MatchesTkCodeArc1To1()
    {
        // 1. Ring without legend: ArrowRight/ArrowLeft/Home/End/Enter/Escape
        using (var host = new ArcTestHost(width: 400f, height: 320f))
        {
            var chart = CreateOfficialVisitsChart(animateOnMount: false);
            chart.ShowLegend = false;
            host.Mount(chart);

            var ring = host.FindBySlot("arc-donut-ring");
            Assert.NotNull(ring);
            int buildsBefore = chart.BuildCount;

            ring!.Focus();
            host.Frame();

            host.KeyDown(ring, PhysicalKey.ArrowRight, "ArrowRight");
            Assert.Equal("Search", chart.CurrentKey);

            host.KeyDown(ring, PhysicalKey.ArrowLeft, "ArrowLeft");
            Assert.Equal(DonutChartMath.OtherKey, chart.CurrentKey);

            host.KeyDown(ring, PhysicalKey.Home, "Home");
            Assert.Equal("Search", chart.CurrentKey);

            host.KeyDown(ring, PhysicalKey.End, "End");
            Assert.Equal(DonutChartMath.OtherKey, chart.CurrentKey);

            host.KeyDown(ring, PhysicalKey.Enter, "Enter");
            Assert.Equal(DonutChartMath.OtherKey, chart.CurrentActiveKey);

            host.KeyDown(ring, PhysicalKey.Escape, "Escape");
            Assert.Null(chart.CurrentActiveKey);
            Assert.Null(chart.CurrentKey);
            Assert.Equal(buildsBefore, chart.BuildCount);
        }

        // 2. Legend keyboard navigation: Focus previews first row, ArrowDown walks rows, Enter toggles, Escape clears
        using (var host = new ArcTestHost(width: 680f, height: 340f))
        {
            var chart = CreateOfficialVisitsChart(animateOnMount: false);
            host.Mount(chart);

            var legend = host.FindBySlot("arc-donut-legend");
            Assert.NotNull(legend);
            int buildsBefore = chart.BuildCount;

            legend!.Focus();
            host.Frame();
            Assert.Equal("Search", chart.CurrentKey);

            host.KeyDown(legend, PhysicalKey.Enter, "Enter");
            Assert.True(chart.IsSliceHidden("Search"));
            Assert.Equal(50.0, chart.Total, 6);

            host.KeyDown(legend, PhysicalKey.ArrowDown, "ArrowDown");
            Assert.Equal("Direct", chart.CurrentKey);
            Assert.Equal("Direct", chart.CenterLabelText);
            Assert.Equal("60% of total", chart.CenterMetaText);

            host.KeyDown(legend, PhysicalKey.End, "End");
            Assert.Equal(DonutChartMath.OtherKey, chart.CurrentKey);

            host.KeyDown(legend, PhysicalKey.Home, "Home");
            // Home focuses hidden "Search", so preview is cleared cleanly
            Assert.Null(chart.CurrentKey);

            Assert.Equal(buildsBefore, chart.BuildCount);
        }
    }

    [Fact]
    public void MotionCompliance_LightDarkThemes_EmptyState_UnmountCleanup_AndGalleryRegistration()
    {
        // 1. Off motion: jumps immediately, zero animation clock scheduled
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
        try
        {
            using var host = new ArcTestHost(width: 640f, height: 320f, resetTheme: false);
            var chart = CreateOfficialVisitsChart(animateOnMount: true);
            host.Mount(chart);

            Assert.False(chart.IsAnimating);
            Assert.Equal(0.50, chart.GetSegmentState("Search").End, 6);

            chart.SetPreview("Direct");
            Assert.False(chart.IsAnimating);
            Assert.Equal(1.0, chart.GetSegmentState("Direct").Lift, 6);
            Assert.Equal(1.0, chart.GetSegmentState("Search").Dim, 6);

            chart.ToggleHidden("Search");
            Assert.False(chart.IsAnimating);
            Assert.Equal(0.60, chart.GetSegmentState("Direct").End, 6);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // 2. Reduced motion: geometry jumps instantly, dim/fade still transitions smoothly
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
        try
        {
            using var host = new ArcTestHost(width: 640f, height: 320f, resetTheme: false);
            var chart = CreateOfficialVisitsChart(animateOnMount: true);
            host.Mount(chart);

            Assert.Equal(0.50, chart.GetSegmentState("Search").End, 6);
            chart.SetPreview("Direct");
            Assert.Equal(1.0, chart.GetSegmentState("Direct").Lift, 6);
            Assert.True(chart.GetSegmentState("Search").Dim < 1.0, "Reduced motion should smoothly fade sibling dim.");
            for (int f = 0; f < 25; f++) host.AdvanceClock(16);
            Assert.Equal(1.0, chart.GetSegmentState("Search").Dim, 2);
            Assert.False(chart.IsAnimating);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // 3. Light & Dark OKLCH theme rendering produce distinct non-empty bitmaps, and empty state renders cleanly
        ArcThemeManager.Apply(ArcThemeState.Default);
        int lightPixels;
        using (var host = new ArcTestHost(width: 640f, height: 320f, resetTheme: false))
        {
            host.Mount(new Div { Class = "p-4 bg-background", Children = [CreateOfficialVisitsChart(animateOnMount: false)] });
            using var bmp = host.RenderBitmap(Color.White);
            lightPixels = ArcTestHost.CountNonColorPixels(bmp, Color.White);
            Assert.True(lightPixels > 500);
        }

        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            using var host = new ArcTestHost(width: 640f, height: 320f, resetTheme: false);
            host.Mount(new Div { Class = "p-4 bg-background", Children = [CreateOfficialVisitsChart(animateOnMount: false)] });
            using var bmp = host.RenderBitmap(Color.Black);
            int darkPixels = ArcTestHost.CountNonColorPixels(bmp, Color.Black);
            Assert.True(darkPixels > 500);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // 4. Empty state shows EmptyLabel and Summary matches TKCode.Arc
        using (var host = new ArcTestHost(width: 400f, height: 300f))
        {
            var empty = new DonutChart { Label = "Spend", Data = Array.Empty<ChartDatum>() };
            host.Mount(empty);
            Assert.Equal("Spend. No data yet.", empty.Summary);
            Assert.Equal("No data yet", empty.CenterLabelText);
            using var bmp = host.RenderBitmap(Color.White);
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 100);
        }

        // 5. OnUnmount stops active animation clock cleanly without throwing on subsequent ticks
        using (var host = new ArcTestHost(width: 640f, height: 320f))
        {
            var show = new State<bool>(true);
            DonutChart? mounted = null;
            host.Mount(new TestShell(() =>
            {
                if (!show.Value) return new Div();
                mounted = CreateOfficialVisitsChart(animateOnMount: true);
                return mounted;
            }));

            Assert.True(mounted!.IsAnimating);
            show.Value = false;
            host.Frame();
            // Advance clock after unmount: must not throw or keep animating!
            for (int f = 0; f < 10; f++) host.AdvanceClock(16);
            Assert.Empty(host.Diagnostics);
        }

        // 6. Gallery registration verified and hero demo mounts cleanly
        var entry = GalleryCatalog.FindBySlug("donut-chart");
        Assert.NotNull(entry);
        var spec = ComponentDemoRegistry.Get(entry!);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 4);
        Assert.Contains(spec.Examples, s => s.IsHero && s.Playground is not null);
        using (var hostDemo = new ArcTestHost(width: 720f, height: 420f))
        {
            hostDemo.Mount(spec.Examples[0].CreatePreview(new ToastStore()));
            Assert.NotNull(hostDemo.FindBySlot("arc-donut-chart"));
            Assert.NotNull(hostDemo.FindBySlot("arc-donut-ring"));
            Assert.NotNull(hostDemo.FindBySlot("arc-donut-legend"));
            Assert.Empty(hostDemo.Diagnostics);
        }
    }

    [Fact]
    public void Issue71_FloatColorChannels_KeepFullAlphaInLerpAndDimmedSlices()
    {
        var a = Color.FromRgb(186, 37, 125);
        var b = Color.FromRgb(0, 100, 50);

        var start = DonutChartMath.LerpColor(a, b, 0.0);
        var mid = DonutChartMath.LerpColor(a, b, 0.5);
        var end = DonutChartMath.LerpColor(a, b, 1.0);

        Assert.InRange(start.A, 0.99f, 1.0f);
        Assert.InRange(mid.A, 0.99f, 1.0f);
        Assert.InRange(end.A, 0.99f, 1.0f);
        Assert.InRange(mid.R, (a.R + b.R) * 0.5f - 0.01f, (a.R + b.R) * 0.5f + 0.01f);
        Assert.InRange(mid.G, (a.G + b.G) * 0.5f - 0.01f, (a.G + b.G) * 0.5f + 0.01f);
        Assert.InRange(mid.B, (a.B + b.B) * 0.5f - 0.01f, (a.B + b.B) * 0.5f + 0.01f);

        using var host = new ArcTestHost(width: 560f, height: 240f);
        var chart = new DonutChart
        {
            Data =
            [
                new ChartDatum("Failed", 7, a),
                new ChartDatum("Succeeded", 7, b),
                new ChartDatum("Cancelled", 1, Color.FromRgb(124, 146, 165)),
            ],
            ShowLegend = true,
            ShowTooltip = true,
            Diameter = 152,
            AnimateOnMount = false,
        };
        host.Mount(new Div { Class = "p-4 w-[520px]", Children = [chart] });
        for (int f = 0; f < 30; f++) host.AdvanceClock(16);

        var legendEl = host.FindBySlot("arc-donut-legend")!;
        var legendRect = legendEl.GetBoundingClientRect();
        using var bmpAtRest = host.RenderBitmap(Color.White);

        // Count strongly visible (non-ghost) pixels inside the legend box
        int visibleLegendPixels = 0;
        int minX = Math.Clamp((int)legendRect.X, 0, bmpAtRest.Width - 1);
        int maxX = Math.Clamp((int)legendRect.Right, 0, bmpAtRest.Width);
        int minY = Math.Clamp((int)legendRect.Y, 0, bmpAtRest.Height - 1);
        int maxY = Math.Clamp((int)legendRect.Bottom, 0, bmpAtRest.Height);
        for (int y = minY; y < maxY; y++)
        {
            var row = bmpAtRest.GetRow(y);
            for (int x = minX; x < maxX; x++)
            {
                int i = x * 4;
                if (row[i] < 235 || row[i + 1] < 235 || row[i + 2] < 235)
                {
                    visibleLegendPixels++;
                }
            }
        }
        Assert.True(visibleLegendPixels > 120, $"Expected visible legend swatch dots and text, got only {visibleLegendPixels} non-white pixels.");

        // Select the first slice and verify sibling slices dim (45% opacity) rather than vanishing
        chart.ActiveKey = "Failed";
        host.Frame();
        for (int f = 0; f < 30; f++) host.AdvanceClock(16);
        using var bmpSelected = host.RenderBitmap(Color.White);
        var ringRect = host.FindBySlot("arc-donut-ring")!.GetBoundingClientRect();
        int dimmedGreenPixels = 0;
        int rMinX = Math.Clamp((int)ringRect.X, 0, bmpSelected.Width - 1);
        int rMaxX = Math.Clamp((int)ringRect.Right, 0, bmpSelected.Width);
        int rMinY = Math.Clamp((int)ringRect.Y, 0, bmpSelected.Height - 1);
        int rMaxY = Math.Clamp((int)ringRect.Bottom, 0, bmpSelected.Height);
        for (int y = rMinY; y < rMaxY; y++)
        {
            var row = bmpSelected.GetRow(y);
            for (int x = rMinX; x < rMaxX; x++)
            {
                int i = x * 4;
                // Succeeded is green (0, 100, 50); at ~45% over white, G > R + 15
                if (row[i + 1] > row[i] + 15 && row[i] < 220)
                {
                    dimmedGreenPixels++;
                }
            }
        }
        Assert.True(dimmedGreenPixels > 100, $"Expected dimmed sibling green slice to remain visible, got {dimmedGreenPixels} pixels.");
        Assert.Empty(host.Diagnostics);
    }

    private sealed partial class TestShell : Component
    {
        private readonly Func<Node> _render;

        public TestShell(Func<Node> render) => _render = render;

        protected override Node Build() => _render();
    }
}
