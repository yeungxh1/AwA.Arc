using AwA.Arc.AdvancedCharts;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

[CollectionDefinition("Demo viewport", DisableParallelization = true)]
public sealed class DemoViewportCollection;

[Collection("Demo viewport")]
public sealed class DemoViewportTests : IDisposable
{
    private const string SwitchName = "AwA.Arc.PauseOffscreenDemos";
    private readonly bool _previous = AppContext.TryGetSwitch(SwitchName, out bool value) && value;

    public DemoViewportTests() => AppContext.SetSwitch(SwitchName, true);

    public void Dispose() => AppContext.SetSwitch(SwitchName, _previous);

    private static ArcTestHost BelowFold(Node child)
    {
        var host = new ArcTestHost(820, 300);
        host.Mount(new Div
        {
            Style = "position:absolute;top:480px;width:730px;",
            Children = [child],
        });
        host.AdvanceClock(80);
        return host;
    }

    [Fact]
    public void WindowRangeReport_SuspendsSyntheticDataAndRemovesItsTimerOnUnmount()
    {
        using var host = BelowFold(new Gallery.Demos.Components.WindowRangeReportView());
        host.AdvanceClock(2400);
        Assert.Equal(0, host.Clock.PendingCount);
        host.Layout(820, 1140);
        host.AdvanceClock(2500);
        Assert.True(host.Clock.PendingCount > 0);
        host.Layout(820, 300);
        host.AdvanceClock(4800);
        Assert.Equal(0, host.Clock.PendingCount);
        host.Root.Mount(new Div());
        host.Layout(820, 1140);
        Assert.Equal(0, host.Clock.PendingCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void FunnelParticlesRunOnlyWhileTheChartIsVisible()
    {
        var chart = new FunnelChart
        {
            Stages = [new FunnelStage("a", "Cart", 120), new FunnelStage("b", "Payment", 85)],
            Flow = true,
        };
        using var host = BelowFold(chart);
        Assert.False(chart.IsFlowRunning);
        host.Layout(820, 1000);
        host.AdvanceClock(40);
        Assert.True(chart.IsFlowRunning);
        host.Layout(820, 300);
        host.AdvanceClock(40);
        Assert.False(chart.IsFlowRunning);
        host.Root.Mount(new Div());
        host.Layout(820, 1000);
        Assert.False(chart.IsFlowRunning);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AutoPlayingRaceKeepsItsPositionAndRespectsPause()
    {
        var race = new RaceBarChart
        {
            AutoPlay = true,
            Items = [new RaceBarItem("a", "A"), new RaceBarItem("b", "B")],
            Frames =
            [
                new RaceBarFrame("Apr", [new RaceBarValue("a", 1), new RaceBarValue("b", 3)]),
                new RaceBarFrame("May", [new RaceBarValue("a", 4), new RaceBarValue("b", 2)]),
            ],
        };
        using var host = BelowFold(race);
        Assert.True(race.CurrentIsPlaying);
        host.AdvanceClock(1200);
        Assert.Equal(0.0, race.CurrentPosition);
        host.Layout(820, 1100);
        host.AdvanceClock(30);
        Assert.InRange(race.CurrentPosition, 0.001, 0.09);
        host.Layout(820, 300);
        host.AdvanceClock(45);
        double hidden = race.CurrentPosition;
        host.AdvanceClock(900);
        Assert.Equal(hidden, race.CurrentPosition);
        race.Pause();
        host.Layout(820, 1100);
        host.AdvanceClock(40);
        Assert.False(race.CurrentIsPlaying);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void RealtimeStream_PausesOnlyTheSampleGeneratorAndAcceptsIncomingReadings()
    {
        var chart = new RealtimeStream { AutoStart = true, IntervalMs = 100 };
        using var host = BelowFold(chart);
        Assert.False(chart.IsLoopRunning);
        long seed = chart.LastTicks;
        host.AdvanceClock(3600);
        Assert.Equal(seed, chart.LastTicks);
        host.Layout(820, 1100);
        for (int i = 0; i < 10; i++) host.AdvanceClock(16);
        Assert.True(chart.LastTicks > seed);
        host.Layout(820, 300);
        host.AdvanceClock(60);
        Assert.False(chart.IsLoopRunning);
        var incoming = new DateTimeOffset(chart.LastTicks, TimeSpan.Zero).AddMilliseconds(100);
        chart.Append(incoming, 214.0);
        chart.Append(incoming.AddMilliseconds(100), 226.0);
        host.AdvanceClock(48);
        Assert.True(chart.IsLoopRunning);
        Assert.Equal(incoming.AddMilliseconds(100).UtcTicks, chart.LastTicks);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void RotatingBoxUsesDemandFramesWhenThePlaySwitchIsToggled()
    {
        using var host = new ArcTestHost(920, 520);
        host.Mount(new Gallery.Catalog.RawViewport3DGalleryDemo());

        void CheckSpin(string expected)
        {
            var viewport = Assert.IsType<GpuViewportElement>(Assert.Single(host.FindAll(e => e is GpuViewportElement)));
            Assert.False(viewport.ContinuousRendering);
            Assert.Equal(expected, host.FindBySlot("arc-switch")!.GetAttribute("aria-checked"));
        }

        CheckSpin("true");
        host.Click(host.FindBySlot("arc-switch")!);
        CheckSpin("false");
        host.Click(host.FindBySlot("arc-switch")!);
        CheckSpin("true");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void SplashPulseFollowsVisibilityAndKeepsItsCloseDeadline()
    {
        using var host = new ArcTestHost(720, 260);
        int closed = 0;
        host.Mount(new Div
        {
            Style = "position:absolute;top:440px;width:600px;",
            Children =
            [
                new SplashScreen
                {
                    AutoCloseMs = 2500,
                    OpenChanged = open => { if (!open) closed++; },
                },
            ],
        });
        var fill = Assert.Single(host.FindBySlot("arc-splash-progress")!.Children);
        host.AdvanceClock(250);
        Assert.Equal("none", fill.GetStyleOverride("animation"));
        host.Layout(720, 1000);
        Assert.Null(fill.GetStyleOverride("animation"));
        host.Layout(720, 260);
        Assert.Equal("none", fill.GetStyleOverride("animation"));
        host.AdvanceClock(2300);
        Assert.Equal(1, closed);
        Assert.Null(host.FindBySlot("arc-splash-progress"));
        Assert.Equal(0, ArcLayoutWatch.GetWatcherCount(host.Root));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CoalescedPulsesReleaseTheirClockWhenClippedAndRejoinOnReveal()
    {
        using var host = new ArcTestHost(700, 300);
        var ring = new ProgressRing { Indeterminate = true };
        var dot = new StatusDot { Pulse = true };
        host.Mount(new Div
        {
            Style = "position:absolute;top:480px;width:280px;",
            Children = [ring, dot],
        });
        host.AdvanceClock(240);
        Assert.False(ring.IsAnimationLoopRunning);
        Assert.False(dot.IsPulseLoopRunning);
        host.Layout(700, 760);
        host.AdvanceClock(80);
        Assert.True(ring.IsAnimationLoopRunning);
        Assert.True(dot.IsPulseLoopRunning);
        host.Layout(700, 320);
        host.AdvanceClock(80);
        Assert.False(ring.IsAnimationLoopRunning);
        Assert.False(dot.IsPulseLoopRunning);
        host.Root.Mount(new Div());
        host.Layout(700, 760);
        Assert.False(ring.IsAnimationLoopRunning);
        Assert.False(dot.IsPulseLoopRunning);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AmbientClockSleepsOnlyAfterItsLastVisibleTargetDisappears()
    {
        using var host = new ArcTestHost(700, 240);
        host.Mount(new Div
        {
            Children =
            [
                new Div
                {
                    Style = "position:absolute;top:360px;width:240px;height:90px;",
                    Children = [new Progress { Indeterminate = true }],
                },
                new Div
                {
                    Style = "position:absolute;top:620px;width:240px;height:160px;",
                    Children = [new Skeleton { Lines = 3 }],
                },
            ],
        });
        host.AdvanceClock(160);
        int members = Motion.ArcAmbientMotion.GetActiveCount(host.Root);
        Assert.True(members >= 2);
        Assert.Equal(0, host.Clock.PendingCount);
        host.Layout(700, 500);
        host.AdvanceClock(80);
        Assert.Equal(1, host.Clock.PendingCount);
        host.Layout(700, 860);
        host.AdvanceClock(80);
        Assert.Equal(1, host.Clock.PendingCount);
        host.Layout(700, 240);
        host.AdvanceClock(80);
        Assert.Equal(0, host.Clock.PendingCount);
        Assert.Equal(members, Motion.ArcAmbientMotion.GetActiveCount(host.Root));
        host.Root.Mount(new Div());
        host.Layout(700, 860);
        host.AdvanceClock(80);
        Assert.Equal(0, host.Clock.PendingCount);
        Assert.Equal(0, Motion.ArcAmbientMotion.GetActiveCount(host.Root));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void OnlyFullyClippedContentCanWaitForTheNextLayout()
    {
        var clip = new Rect(10, 20, 100, 200);
        Assert.False(DemoViewport.IsOutside(Rect.Empty, clip));
        Assert.False(DemoViewport.IsOutside(clip, clip));
        Assert.False(DemoViewport.IsOutside(new Rect(109, 219, 400, 400), clip));
        Assert.True(DemoViewport.IsOutside(new Rect(110, 200, 60, 80), clip));
        Assert.True(DemoViewport.IsOutside(new Rect(40, 220, 60, 80), clip));
        Assert.True(DemoViewport.IsOutside(new Rect(0, 40, 10, 10), clip));
        Assert.True(DemoViewport.IsOutside(new Rect(40, 10, 10, 10), clip));
        Assert.True(DemoViewport.IsOutside(clip, Rect.Empty));
    }

    [Fact]
    public void ListenerWakesOnceAndCancellationUnsubscribes()
    {
        using var host = new ArcTestHost(600, 240);
        var target = new Ref<Element>();
        host.Mount(new Div { Ref = target, Style = "position:absolute;top:260px;width:200px;height:60px;" });
        int calls = 0;
        var viewport = new DemoViewport(target, () => calls++);
        Assert.True(viewport.WaitIfHidden(host.Root));
        Assert.True(viewport.WaitIfHidden(host.Root));
        host.Layout(600, 260);
        Assert.Equal(0, calls);
        host.Layout(600, 261);
        host.Layout(600, 520);
        Assert.Equal(1, calls);
        Assert.False(viewport.WaitIfHidden(host.Root));
        host.Layout(600, 240);
        Assert.True(viewport.WaitIfHidden(host.Root));
        viewport.Cancel();
        host.Layout(600, 520);
        Assert.Equal(1, calls);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void IllustrationSuspendsOnlyWhenOptedIn(bool enabled, bool animates)
    {
        AppContext.SetSwitch(SwitchName, enabled);
        using var host = new ArcTestHost(800, 240);
        var demo = new VectorSearch();
        host.Mount(new Div
        {
            Style = "position:absolute;top:400px;width:760px;",
            Children = [demo],
        });
        host.AdvanceClock(100);
        Assert.Equal(animates, demo.IsAnimating);
        Assert.True(demo.CurrentlyPlaying);
        host.Layout(800, 950);
        host.AdvanceClock(35);
        Assert.True(demo.IsAnimating);
        host.Layout(800, 240);
        host.AdvanceClock(35);
        demo.Pause();
        host.Layout(800, 950);
        Assert.False(demo.IsAnimating);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DataFlowWithAnExplicitPauseSwitchStillWaitsForTheViewport()
    {
        using var host = new ArcTestHost(800, 240);
        var demo = new DataFlow { Paused = false };
        host.Mount(new Div
        {
            Style = "position:absolute;top:400px;width:760px;",
            Children = [demo],
        });
        host.AdvanceClock(100);
        Assert.False(demo.IsAnimating);
        Assert.True(demo.CurrentlyPlaying);
        host.Layout(800, 950);
        host.AdvanceClock(35);
        Assert.True(demo.IsAnimating);
        demo.Pause();
        host.Layout(800, 240);
        host.Layout(800, 950);
        Assert.False(demo.IsAnimating);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ControlledIllustrationKeepsItsClockEvenInGallery()
    {
        using var host = new ArcTestHost(800, 240);
        var controlled = new VectorSearch { IsPlaying = true };
        host.Mount(new Div
        {
            Style = "position:absolute;top:400px;width:760px;",
            Children = [controlled],
        });
        host.AdvanceClock(100);
        Assert.True(controlled.IsAnimating);
        Assert.Empty(host.Diagnostics);
    }
}
