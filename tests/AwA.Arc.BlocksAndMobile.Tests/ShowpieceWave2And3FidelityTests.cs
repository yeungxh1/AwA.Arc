using System;
using AwA.Arc.Blocks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class ShowpieceWave2And3FidelityTests
{
    [Fact]
    public void ShowpieceNumbers_WorkWithOrWithoutNamedCultures()
    {
        Assert.Equal("12,345", ShowpieceFormat.Grouped(12345));
        Assert.Equal("+12.5%", ShowpieceFormat.Percent(0.125, 1, signed: true));
        Assert.Equal("$2.50M", ShowpieceFormat.CompactCurrency(2500000));
        Assert.Equal("—", ShowpieceFormat.Grouped(double.NaN));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    public void ActivityTerrain_InitialMetricAndSwitch_RenderWithoutDiagnostics(int? initialIndex)
    {
        using var host = new BlocksAndMobileHost(width: 960f, height: 640f);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;
        var terrain = new ActivityTerrain();
        if (initialIndex is int index) terrain.InitialMetricId = terrain.Metrics[index].Id;

        host.Mount(terrain);
        Assert.Empty(diagnostics);
        AssertSelected(initialIndex ?? 0);

        int nextIndex = initialIndex.HasValue ? 0 : 1;
        terrain.SetMetric(terrain.Metrics[nextIndex].Id);
        host.Frame();
        Assert.Empty(diagnostics);
        AssertSelected(nextIndex);

        void AssertSelected(int index)
        {
            var metric = terrain.Metrics[index];
            Assert.Equal(metric.Id, terrain.ActiveMetricId);
            var segment = Assert.Single(host.FindAllBySlot("arc-segmented-item"), e => e.TextContent == metric.Label);
            Assert.Equal("true", segment.GetAttribute("aria-checked"));
        }
    }

    [Fact]
    public void ActivityTerrain_PreMountSelectionTakesPrecedenceOverInitialMetric()
    {
        using var host = new BlocksAndMobileHost();
        var terrain = new ActivityTerrain();
        terrain.InitialMetricId = terrain.Metrics[0].Id;
        terrain.SetMetric(terrain.Metrics[1].Id);

        host.Mount(terrain);

        Assert.Equal(terrain.Metrics[1].Id, terrain.ActiveMetricId);
    }

    [Fact]
    public void ActivityTerrain_SpringOrbit_ZeroDomRebuilds_And_ZeroIdleTimers()
    {
        using var host = new BlocksAndMobileHost(width: 960f, height: 640f);
        ActivityTerrain? terrain = null;

        host.Mount(new ActivityTerrain
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = t => terrain = t,
        });

        Assert.NotNull(terrain);
        Assert.False(terrain!.IsAnimationLoopActive);

        terrain.SetOrbit(-30);
        host.Frame();
        Assert.True(terrain.IsAnimationLoopActive);

        int buildsAfter = terrain.BuildCount;
        int paintsBefore = terrain.PaintCount;
        for (int i = 0; i < 45; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(buildsAfter, terrain.BuildCount);
        Assert.True(terrain.PaintCount > paintsBefore);

        for (int i = 0; i < 80; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.False(terrain.IsAnimationLoopActive);
    }

    [Fact]
    public void OfficesMap_SelectionPulse_ZeroDomRebuilds_And_ZeroIdleTimers()
    {
        using var host = new BlocksAndMobileHost(width: 960f, height: 560f);
        OfficesMap? map = null;

        host.Mount(new OfficesMap
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = m => map = m,
        });

        Assert.NotNull(map);
        Assert.False(map!.IsAnimationLoopActive);

        map.SelectOffice("tyo");
        host.Frame();
        Assert.Equal("tyo", map.ActiveOfficeId);
        Assert.True(map.IsAnimationLoopActive);

        int buildsAfter = map.BuildCount;
        int paintsBefore = map.PaintCount;
        for (int i = 0; i < 20; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(buildsAfter, map.BuildCount);
        Assert.True(map.PaintCount > paintsBefore);

        for (int i = 0; i < 40; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.False(map.IsAnimationLoopActive);
    }

    [Fact]
    public void SemanticZoom_And_ManifestoScroll_UseRetainedDrawingSurface()
    {
        using var host = new BlocksAndMobileHost(width: 960f, height: 1100f);
        var zoom = new SemanticZoom();
        host.Mount(zoom);
        Assert.True(zoom.MinimapPaintCount > 0);
        Assert.Equal(0, CountPaintTags(host.Root.RootElement));

        using var host2 = new BlocksAndMobileHost(width: 960f, height: 1100f);
        var manifesto = new ManifestoScroll();
        host2.Mount(manifesto);
        Assert.True(manifesto.SignaturePaintCount > 0);
        Assert.Equal(0, CountPaintTags(host2.Root.RootElement));
    }

    [Fact]
    public void MarketTerminal_CandleHoverScrub_TriggersZeroDomRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1120f, height: 760f);
        var terminal = new MarketTerminal();
        host.Mount(terminal);

        int buildsBefore = terminal.BuildCount;
        int paintsBefore = terminal.ChartPaintCount;

        for (int i = 0; i < 16; i++)
        {
            terminal.SetHoveredCandleImperative(i);
            host.Frame();
        }

        Assert.Equal(buildsBefore, terminal.BuildCount);
        Assert.True(terminal.ChartPaintCount > paintsBefore);
        Assert.Equal(15, terminal.HoveredCandleIndex);
        Assert.Equal(0, CountPaintTags(host.Root.RootElement));
    }

    private static int CountPaintTags(Element root)
    {
        int count = string.Equals(root.Tag, "paint", StringComparison.Ordinal) ? 1 : 0;
        for (int i = 0; i < root.Children.Count; i++)
        {
            if (root.Children[i] is Element child) count += CountPaintTags(child);
        }
        return count;
    }
}
