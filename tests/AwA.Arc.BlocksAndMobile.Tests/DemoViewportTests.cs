using AwA.Arc.Blocks;
using AwAUI;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class DemoViewportTests : IDisposable
{
    private const string SwitchName = "AwA.Arc.PauseOffscreenDemos";
    private readonly bool _previous = AppContext.TryGetSwitch(SwitchName, out bool value) && value;

    public DemoViewportTests() => AppContext.SetSwitch(SwitchName, true);

    public void Dispose() => AppContext.SetSwitch(SwitchName, _previous);

    [Theory]
    [InlineData(true, 1800, "3 · Review inline diff", "1 · Select passage")]
    [InlineData(false, 5000, "Claire Tan", "Amina Patel")]
    public void SlowCarouselsKeepTheirSlideWhileHidden(bool launch, int interval, string initial, string next)
    {
        using var host = new BlocksAndMobileHost(1040, 300);
        host.Mount(new Div
        {
            Style = "position:absolute;top:450px;left:10px;width:1020px;",
            Children = [launch ? new AiFeatureLaunch() : new StudioPerspectives()],
        });
        void Advance(float height)
        {
            host.Pipeline.SetViewport(new Size(1040, height), 1f);
            host.Frame();
            host.Clock.Advance(TimeSpan.FromMilliseconds(interval + 20));
            host.Frame();
        }

        Advance(300);
        Assert.Contains(initial, host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Advance(1240);
        Assert.Contains(next, host.Root.RootElement.TextContent, StringComparison.Ordinal);
        var pause = host.FindButtonByText("Pause");
        Assert.NotNull(pause);
        host.Click(pause);
        Advance(300);
        Advance(1240);
        Assert.Contains(next, host.Root.RootElement.TextContent, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("globe")]
    [InlineData("galaxy")]
    [InlineData("tour")]
    public void AutoPlayWaitsForTheViewportAndSurvivesRepeatedScrolls(string scene)
    {
        using var host = new BlocksAndMobileHost(1040, 300);
        Component demo = scene switch
        {
            "globe" => new RevenueGlobe { AutoPlay = true },
            "galaxy" => new CustomerGalaxy { AutoRotate = true },
            _ => new SemanticZoom { AutoStartTour = true },
        };
        host.Mount(new Div
        {
            Style = "position:absolute;top:450px;left:10px;width:1020px;",
            Children = [demo],
        });
        for (int i = 0; i < 3; i++)
        {
            Resize(300);
            Assert.False(Running());
            Resize(1280);
            Assert.True(Running());
        }

        void Resize(float height)
        {
            host.Pipeline.SetViewport(new Size(1040, height), 1f);
            host.Frame();
            host.Clock.Advance(TimeSpan.FromMilliseconds(60));
            host.Frame();
        }

        bool Running() => demo switch
        {
            RevenueGlobe globe => globe.IsAnimationLoopActive,
            CustomerGalaxy galaxy => galaxy.IsAnimationLoopActive,
            SemanticZoom tour => tour.IsAnimationLoopActive,
            _ => throw new InvalidOperationException(),
        };
    }
}
