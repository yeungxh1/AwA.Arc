using System;
using AwA.Arc.Special.Ai;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class AiPreviewVisibilityTests
{
    private static Ref<Element> MountViewport(SpecialTestHost host)
    {
        var target = new Ref<Element>();
        host.Mount(new Div
        {
            Style = "width:220px;height:100px;overflow-y:auto",
            Children =
            [
                new Div { Style = "height:100px" },
                new Div { Ref = target, Style = "height:100px" },
                new Div { Style = "height:200px" },
            ],
        });
        return target;
    }

    [Theory]
    [InlineData(25)]
    [InlineData(35)]
    public void DelaysCountOnlyVisibleTimeInsideNestedScrollContainers(int percent)
    {
        using var host = new SpecialTestHost(320, 260);
        var target = MountViewport(host);
        var scroll = target.Current!.GetScrollContainer()!;
        int completed = 0;
        using var timer = AiVisibleTimer.Schedule(host.Root, target, TimeSpan.FromMilliseconds(700),
            () => completed++, percent / 100f);
        void Scroll(float y)
        {
            scroll.JumpTo(0, y);
            host.Frame();
        }

        Scroll(percent - 1);
        host.AdvanceClock(3000);
        Assert.Equal(0, completed);
        Scroll(percent);
        host.AdvanceClock(400);
        Scroll(200);
        host.AdvanceClock(3000);
        Assert.Equal(0, completed);
        Scroll(100);
        host.AdvanceClock(299);
        Assert.Equal(0, completed);
        host.AdvanceClock(1);
        Assert.Equal(1, completed);
        Scroll(200);
        Scroll(100);
        host.AdvanceClock(3000);
        Assert.Equal(1, completed);
    }

    [Fact]
    public void WaitingFramesRespectResizeAndDispose()
    {
        using var host = new SpecialTestHost(320, 100);
        var anchor = new Ref<Element>();
        host.Mount(new Div
        {
            Children =
            [
                new Div { Style = "height:120px" },
                new Div { Ref = anchor, Style = "height:100px" },
            ],
        });
        int frames = 0;
        Assert.True(AiVisibleTimer.WaitIfHidden(anchor, () => frames++, out var pending));
        Assert.True(AiVisibleTimer.WaitIfHidden(anchor, () => frames += 100, out var cancelled));
        cancelled!.Dispose();
        host.AdvanceClock(4000);
        Assert.Equal(0, frames);
        host.Layout(320, 280);
        host.AdvanceClock(16);
        Assert.Equal(1, frames);
        Assert.False(AiVisibleTimer.WaitIfHidden(anchor, () => frames++, out _));
        host.Layout(320, 100);
        host.Layout(320, 280);
        host.AdvanceClock(600);
        Assert.Equal(1, frames);
        pending!.Dispose();
    }

    private static Action<float> MountBelowFold(SpecialTestHost host, Node preview, string slot)
    {
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
        host.Mount(new Div
        {
            Style = "height:540px;overflow-y:auto",
            Children =
            [
                new Div { Style = "height:540px" },
                preview,
                new Div { Style = "height:540px" },
            ],
        });
        var scroll = host.FindBySlot(slot)!.GetScrollContainer()!;
        return y =>
        {
            scroll.JumpTo(0, y);
            host.Frame();
        };
    }

    [Fact]
    public void ContactExtractionResumesTheRemainingReadAndStagger()
    {
        using var host = new SpecialTestHost(655, 600);
        var card = new SmartFormFill { Simulation = SmartFormFillSimulation.CreateDefault(), AutoPlay = true };
        var scroll = MountBelowFold(host, card, "arc-smart-form-fill");
        string Caption() => host.FindBySlot("arc-smart-form-fill-caption")!.TextContent;
        host.AdvanceClock(5000);
        Assert.Equal(SmartFormFillPhase.Idle, card.Phase);
        scroll(540);
        host.AdvanceClock(800);
        Assert.Equal(SmartFormFillPhase.Reading, card.Phase);
        scroll(0);
        host.AdvanceClock(5000);
        Assert.Equal(SmartFormFillPhase.Reading, card.Phase);
        scroll(540);
        host.AdvanceClock(640);
        Assert.Equal("Filling 1 of 6", Caption());
        scroll(0);
        host.AdvanceClock(5000);
        scroll(540);
        host.AdvanceClock(20);
        Assert.Equal("Filling 1 of 6", Caption());
        host.AdvanceClock(120);
        Assert.Equal("Filling 2 of 6", Caption());
        host.AdvanceClock(1100);
        Assert.Equal(SmartFormFillPhase.Filled, card.Phase);
        Assert.Equal(2, card.ReviewCount);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void QueryWaitsForThirtyFivePercentVisibilityUnlessTheUserOwnsThePrompt(bool edit)
    {
        using var host = new SpecialTestHost(599, 600);
        var query = new AskYourData { Simulation = AskYourDataSimulation.CreateWeeklySignups(), AutoRun = true };
        var scroll = MountBelowFold(host, query, "arc-ask-your-data");
        var card = host.FindBySlot("arc-ask-your-data")!;
        float threshold = MathF.Ceiling(card.GetBoundingClientRect().Height * .35f);
        scroll(threshold - 1);
        host.AdvanceClock(5200);
        Assert.Equal(AskYourDataStage.Idle, query.Stage);
        if (edit)
        {
            string? initial = query.Question;
            host.Click(host.FindBySlot("arc-ask-your-data-input")!);
            host.TypeText(" in July");
            Assert.NotEqual(initial, query.Question);
        }
        scroll(threshold);
        host.AdvanceClock(80);
        Assert.Equal(edit ? AskYourDataStage.Idle : AskYourDataStage.Writing, query.Stage);
        if (edit)
        {
            query.Ask();
            Assert.Equal(AskYourDataStage.Writing, query.Stage);
        }
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ActivityDwellCountdownExcludesTimeOutsideTheScrollViewport()
    {
        using var host = new SpecialTestHost(599, 600);
        var toast = SocialProofToast.CreateActivity();
        var scroll = MountBelowFold(host, toast, "arc-social-proof-toast");
        host.AdvanceClock(9000);
        Assert.Equal(3.2, toast.Remaining, 1);
        scroll(540);
        host.AdvanceClock(1100);
        double remaining = toast.Remaining;
        Assert.InRange(remaining, 2, 2.2);
        scroll(0);
        host.AdvanceClock(9000);
        Assert.Equal(remaining, toast.Remaining, 3);
        scroll(540);
        host.AdvanceClock(remaining * 1000 - 80);
        Assert.Equal("linear", toast.VisibleEvents[0].Id);
        host.AdvanceClock(620);
        Assert.Equal("daniel", toast.VisibleEvents[0].Id);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void AgentCursorDoesNotCatchUpAnOffscreenRunWhenScrolledBack()
    {
        using var host = new SpecialTestHost(660, 580);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
        var cursor = new AgentCursor { Simulation = AgentCursorSimulation.CreateBillingLaunch(), Loop = false };
        host.Mount(new Div
        {
            Style = "height:470px;overflow-y:auto",
            Children =
            [
                new Div { Style = "height:500px" },
                cursor,
                new Div { Style = "height:500px" },
            ],
        });
        var card = host.FindBySlot("arc-agent-cursor")!;
        var scroll = card.GetScrollContainer()!;
        host.AdvanceClock(8000);
        Assert.Equal("Reading the doc", cursor.StatusText);
        scroll.JumpTo(0, 500);
        host.Frame();
        host.AdvanceClock(16);
        Assert.Equal("Reading the doc", cursor.StatusText);
        host.AdvanceClock(1300);
        Assert.Equal("Rewriting goals", cursor.StatusText);
        scroll.JumpTo(0, 0);
        host.Frame();
        host.AdvanceClock(8000);
        Assert.Equal("Rewriting goals", cursor.StatusText);
        scroll.JumpTo(0, 500);
        host.Frame();
        host.AdvanceClock(5400);
        Assert.Equal(AgentCursorPhase.Review, cursor.Phase);
        Assert.Empty(host.Diagnostics);
    }
}
