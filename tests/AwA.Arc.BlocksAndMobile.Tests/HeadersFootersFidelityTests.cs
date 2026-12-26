using System;
using AwA.Arc.Blocks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class HeadersFootersFidelityTests
{
    private static void AdvanceFrames(BlocksAndMobileHost host, int count, int stepMs = 16)
    {
        for (int i = 0; i < count; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(stepMs));
            host.Frame();
        }
    }

    [Fact]
    public void SiteHeader_MegaPanel_ScrollHysteresis_And_ZeroRebuildSpringMotion()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 640f);
        SiteHeader? header = null;

        host.Mount(new SiteHeader
        {
            Variant = SiteHeaderVariant.Mega,
            MotionLevel = ArcMotionLevel.Full,
            OnReady = h => header = h,
        });

        Assert.NotNull(header);
        Assert.False(header!.IsScrolled);
        Assert.Null(header.OpenItemValue);

        // Scroll hysteresis: > threshold becomes solid, must return below threshold - 4 to go transparent
        header.UpdateScrollOffset(14);
        host.Frame();
        Assert.True(header.IsScrolled);

        header.UpdateScrollOffset(6);
        host.Frame();
        Assert.True(header.IsScrolled);

        header.UpdateScrollOffset(2);
        host.Frame();
        Assert.False(header.IsScrolled);

        // Open mega panel: spring height + glide animate with 0 DOM rebuilds and settle cleanly
        header.OpenPanel("product");
        host.Frame();
        Assert.Equal("product", header.OpenItemValue);

        int buildsOpen = header.BuildCount;
        AdvanceFrames(host, 60);
        Assert.Equal(buildsOpen, header.BuildCount);
        Assert.False(header.IsAnimationLoopActive);

        // Switch panel horizontally & close
        header.OpenPanel("resources");
        host.Frame();
        Assert.Equal("resources", header.OpenItemValue);
        header.ClosePanel();
        host.Frame();
        Assert.Null(header.OpenItemValue);
    }

    [Fact]
    public void SiteFooter_LogoVariant_ArchRevealsWithZeroRebuilds_And_StopsIdleTimer()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 680f);
        SiteFooter? footer = null;

        host.Mount(new SiteFooter
        {
            Variant = SiteFooterVariant.Logo,
            MotionLevel = ArcMotionLevel.Full,
            OnReady = f => footer = f,
        });

        Assert.NotNull(footer);
        Assert.True(footer!.IsAnimationLoopActive);
        int buildsStart = footer.BuildCount;

        AdvanceFrames(host, 75);
        Assert.Equal(buildsStart, footer.BuildCount);
        Assert.False(footer.IsAnimationLoopActive);
    }

    [Fact]
    public void CtaSection_SplitSetupCompletesThreeSteps_And_BannerDismissesCleanly()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 640f);
        CtaSection? split = null;

        host.Mount(new CtaSection
        {
            Variant = CtaVariant.Split,
            MotionLevel = ArcMotionLevel.Full,
            OnReady = c => split = c,
        });

        Assert.NotNull(split);
        Assert.Equal(0, split!.CompletedSteps);

        AdvanceFrames(host, 200);
        Assert.Equal(3, split.CompletedSteps);
        Assert.False(split.IsAnimationLoopActive);

        // Replay resets cleanly to 0 and runs again
        split.ReplaySetup();
        host.Frame();
        Assert.Equal(0, split.CompletedSteps);

        // Banner variant dismisses and restores
        CtaSection? banner = null;
        bool dismissedFired = false;
        host.Mount(new CtaSection
        {
            Key = "cta-banner",
            Variant = CtaVariant.Banner,
            IsDismissible = true,
            MotionLevel = ArcMotionLevel.Full,
            OnDismiss = () => dismissedFired = true,
            OnReady = c => banner = c,
        });

        Assert.NotNull(banner);
        Assert.True(banner!.IsOpen);
        banner.Dismiss();
        AdvanceFrames(host, 50);
        Assert.False(banner.IsOpen);
        Assert.True(dismissedFired);
        Assert.False(banner.IsAnimationLoopActive);

        banner.Show();
        host.Frame();
        Assert.True(banner.IsOpen);
    }

    [Fact]
    public void NewsletterSignup_ValidatesEmail_SubscribesAndDropsUpcomingIssue_And_Resets()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 640f);
        NewsletterSignup? nl = null;
        string? subscribed = null;

        host.Mount(new NewsletterSignup
        {
            Variant = NewsletterVariant.Inline,
            MotionLevel = ArcMotionLevel.Full,
            OnSubscribed = e => subscribed = e,
            OnReady = n => nl = n,
        });

        Assert.NotNull(nl);
        Assert.Equal(NewsletterPhase.Idle, nl!.Phase);

        // Invalid email triggers error + 360ms shake, stays Idle
        nl.Submit("not-an-email");
        host.Frame();
        Assert.Equal(NewsletterPhase.Idle, nl.Phase);
        AdvanceFrames(host, 35);
        Assert.False(nl.IsAnimationLoopActive);

        // Valid email transitions Sending -> Done, drops Issue 149 with zero per-frame rebuilds during spring flight
        nl.Submit("maya@northwind.co");
        host.Frame();
        Assert.Equal(NewsletterPhase.Sending, nl.Phase);

        // Simulated 1100ms send completes
        AdvanceFrames(host, 75);
        Assert.Equal(NewsletterPhase.Done, nl.Phase);
        Assert.Equal("maya@northwind.co", nl.SubscribedEmail);
        Assert.Equal("maya@northwind.co", subscribed);

        int buildsAfterDone = nl.BuildCount;
        AdvanceFrames(host, 55);
        Assert.Equal(buildsAfterDone, nl.BuildCount);
        Assert.False(nl.IsAnimationLoopActive);

        // Reset returns cleanly to Idle
        nl.Reset();
        host.Frame();
        Assert.Equal(NewsletterPhase.Idle, nl.Phase);
        Assert.Null(nl.SubscribedEmail);
    }

    [Fact]
    public void FooterMarquee_KineticStrip_ZeroRebuilds_And_ReducedMotionZeroIdleTimers()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 640f);
        FooterMarquee? marquee = null;

        host.Mount(new FooterMarquee
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = m => marquee = m,
        });

        Assert.NotNull(marquee);
        Assert.False(marquee!.IsPaused);
        Assert.True(marquee.IsAnimationLoopActive);

        int buildsBefore = marquee.BuildCount;
        marquee.ApplyScrollDelta(450);
        AdvanceFrames(host, 60);
        Assert.Equal(buildsBefore, marquee.BuildCount);

        // Pausing settles impulses and stops the animation loop cleanly
        marquee.TogglePause();
        host.Frame();
        Assert.True(marquee.IsPaused);
        AdvanceFrames(host, 180);
        Assert.False(marquee.IsAnimationLoopActive);

        // Reduced motion never starts an idle timer
        FooterMarquee? reduced = null;
        host.Mount(new FooterMarquee
        {
            Key = "fm-reduced",
            MotionLevel = ArcMotionLevel.Reduced,
            OnReady = m => reduced = m,
        });

        Assert.NotNull(reduced);
        AdvanceFrames(host, 15);
        Assert.False(reduced!.IsAnimationLoopActive);
    }

    private static Element Trigger(BlocksAndMobileHost host, string label) =>
        host.FindAll(e => e.Tag == "button" && e.GetAttribute("aria-label") == label)[0];

    /// <summary>The panel layer that holds the given text (its nearest ancestor with a visual slot).</summary>
    private static Element Layer(BlocksAndMobileHost host, string text)
    {
        Element? el = host.FindAll(e => e.TextContent == text)[^1];
        while (el is not null && !el.HasVisualOverride) el = el.Parent;
        return el!;
    }

    private static void MovePointer(BlocksAndMobileHost host, Element target, PointerType type = PointerType.Mouse)
    {
        var r = target.GetBoundingClientRect();
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move, type, 1, new Point(r.Left + r.Width / 2, r.Top + r.Height / 2),
            PointerButtons.None, PointerButtons.None, KeyModifiers.None, host.Clock.Now));
        host.Frame();
    }

    private static void PressKey(BlocksAndMobileHost host, string key, PhysicalKey physical)
    {
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, physical, KeyModifiers.None, false, 0, host.Clock.Now, key));
        host.Frame();
    }

    [Fact]
    public void SiteHeader_SwitchingPanels_CrossFades_WithoutBlinkOrRebuild()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 640f);
        SiteHeader? header = null;
        host.Mount(new SiteHeader { MotionLevel = ArcMotionLevel.Full, OnReady = h => header = h });

        MovePointer(host, Trigger(host, "Product"));
        AdvanceFrames(host, 3);
        Assert.Null(header!.OpenItemValue); // 70ms of intent first
        AdvanceFrames(host, 60);
        Assert.Equal("product", header.OpenItemValue);

        var product = Layer(host, "Components");
        var resources = Layer(host, "Documentation");
        Assert.NotSame(product, resources);
        Assert.Equal(1f, product.VisualOverride.Opacity);
        Assert.Equal(0f, resources.VisualOverride.Opacity);

        // Crossing over fades one section into the other; something readable is always on screen
        int builds = header.BuildCount;
        MovePointer(host, Trigger(host, "Resources"));
        float dimmest = 1f;
        for (int i = 0; i < 40; i++)
        {
            AdvanceFrames(host, 1);
            dimmest = Math.Min(dimmest, Math.Max(product.VisualOverride.Opacity, resources.VisualOverride.Opacity));
        }
        Assert.True(dimmest > 0.35f, $"content dropped to {dimmest:0.00}");
        Assert.Equal(1f, resources.VisualOverride.Opacity);
        Assert.Equal(0f, resources.VisualOverride.TranslateX);
        Assert.Equal(0f, product.VisualOverride.Opacity);

        // Trembling on the edge between two triggers turns the fade around instead of restarting it
        for (int i = 0; i < 12; i++)
        {
            float before = Math.Max(product.VisualOverride.Opacity, resources.VisualOverride.Opacity);
            MovePointer(host, Trigger(host, i % 2 == 0 ? "Product" : "Resources"));
            float after = Math.Max(product.VisualOverride.Opacity, resources.VisualOverride.Opacity);
            Assert.Equal(before, after, 3);
            AdvanceFrames(host, 2);
        }
        Assert.Equal(builds, header.BuildCount);
    }

    [Fact]
    public void SiteHeader_Panel_FloatsOverThePage_And_LeavesWithAnExit()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 640f);
        SiteHeader? header = null;
        host.Mount(new Div
        {
            Children = [new SiteHeader { MotionLevel = ArcMotionLevel.Full, OnReady = h => header = h }, new AwAUI.UI.Text("Page body")],
        });
        var body = host.FindAll(e => e.TextContent == "Page body")[^1];
        float top = body.BoundingRect.Top;

        header!.OpenPanel("product");
        AdvanceFrames(host, 60);
        Assert.Equal(top, body.BoundingRect.Top);

        var panel = host.FindAll(e => e.GetAttribute("role") == "region")[0];
        Assert.Equal(1f, panel.VisualOverride.Opacity);
        Assert.InRange(panel.BoundingRect.Height, 200f, 400f); // as tall as the measured section

        header.ClosePanel();
        AdvanceFrames(host, 3);
        Assert.InRange(panel.VisualOverride.Opacity, 0.01f, 0.99f);
        AdvanceFrames(host, 20);
        Assert.Equal(0f, panel.VisualOverride.Opacity);
        Assert.False(header.IsAnimationLoopActive);
    }

    [Fact]
    public void SiteHeader_KeyboardAndOutsidePress_CloseThePanel()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 640f);
        SiteHeader? header = null;
        host.Mount(new Div
        {
            Style = "height: 640px;",
            Children = [new SiteHeader { MotionLevel = ArcMotionLevel.Off, OnReady = h => header = h }],
        });

        Trigger(host, "Product").Focus();
        PressKey(host, "ArrowDown", PhysicalKey.ArrowDown);
        Assert.Equal("product", header!.OpenItemValue);
        Assert.Contains("Components", host.Root.FocusManager.FocusedElement!.TextContent);

        PressKey(host, "Escape", PhysicalKey.Escape);
        Assert.Null(header.OpenItemValue);
        Assert.True(Trigger(host, "Product").IsFocused);

        PressKey(host, "ArrowRight", PhysicalKey.ArrowRight);
        Assert.True(Trigger(host, "Resources").IsFocused);

        header.OpenPanel("resources");
        host.Frame();
        host.ClickPoint(new Point(500, 600));
        Assert.Null(header.OpenItemValue);
    }

    [Theory]
    [InlineData(SiteHeaderVariant.Mega)]
    [InlineData(SiteHeaderVariant.Centered)]
    public void SiteHeader_CurrentIndicator_IsVisible_And_FollowsTheCurrentItem(SiteHeaderVariant variant)
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 640f);
        SiteHeader? header = null;
        host.Mount(new SiteHeader { Variant = variant, MotionLevel = ArcMotionLevel.Full, OnReady = h => header = h });

        var nav = host.FindAll(e => e.GetAttribute("role") == "navigation")[0];
        Element Indicator() => host.FindAll(e => e.HasVisualOverride && e.Parent == nav && e.Tag != "button")[^1];
        float Offset() => Indicator().GetBoundingClientRect().Left - Trigger(host, header!.Current == "product" ? "Product" : "Pricing").GetBoundingClientRect().Left;

        Assert.Equal(1f, Indicator().VisualOverride.Opacity);
        float expected = variant == SiteHeaderVariant.Centered ? 0f : 12f;
        Assert.Equal(expected, Offset(), 0.6f);

        int builds = header!.BuildCount;
        header.SetCurrent("pricing");
        AdvanceFrames(host, 60);
        Assert.Equal(expected, Offset(), 0.6f);
        Assert.Equal(builds, header.BuildCount);
        Assert.False(header.IsAnimationLoopActive);
    }

    [Fact]
    public void SiteHeader_FoldsIntoAMenuSheet_InNarrowContainers()
    {
        using var host = new BlocksAndMobileHost(width: 420f, height: 640f);
        SiteHeader? header = null;
        host.Mount(new SiteHeader { MotionLevel = ArcMotionLevel.Full, OnReady = h => header = h });
        Assert.Empty(host.FindAll(e => e.Tag == "button" && e.TextContent.Trim() == "Pricing"));

        header!.ToggleMenu();
        AdvanceFrames(host, 60);
        Assert.True(header.IsMenuOpen);
        Assert.False(header.IsAnimationLoopActive);
        Assert.Equal(1f, Layer(host, "Pricing").VisualOverride.Opacity);

        header.CloseMenu();
        AdvanceFrames(host, 60);
        Assert.Empty(host.FindAll(e => e.Tag == "button" && e.TextContent.Trim() == "Pricing"));
    }

    [Fact]
    public void SiteHeader_TurnsSolid_WhenItsScrollContainerScrolls()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 640f);
        SiteHeader? header = null;
        host.Mount(new Div
        {
            Style = "height: 400px; overflow-y: auto;",
            Children = [new SiteHeader { MotionLevel = ArcMotionLevel.Full, OnReady = h => header = h }, new Div { Style = "height: 1600px;" }],
        });
        var root = host.FindBySlot("arc-block-site-header")!;
        float top = root.GetBoundingClientRect().Top;
        root.GetScrollContainer()!.JumpTo(0, 120);
        host.Frame();
        Assert.True(header!.IsScrolled);
        Assert.Equal(top, root.GetBoundingClientRect().Top); // sticks
        root.GetScrollContainer()!.JumpTo(0, 0);
        host.Frame();
        Assert.False(header.IsScrolled);
    }

    /// <summary>
    /// The point of the slots: while these blocks move, frames only recompose. No component rebuilds, no style, layout or paint, and
    /// next to no garbage.
    /// </summary>
    [Fact]
    public void Motion_RunsOnCompositeOnlyFrames()
    {
        static void Check(string name, Func<Node> create, Action<BlocksAndMobileHost>? start, int skip, int frames)
        {
            using var host = new BlocksAndMobileHost(width: 1080f, height: 900f);
            host.Mount(create());
            start?.Invoke(host);
            AdvanceFrames(host, skip);
            long before = host.Pipeline.PureCompositeFrameCount;
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            AdvanceFrames(host, frames);
            bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
            long composite = host.Pipeline.PureCompositeFrameCount - before;
            Assert.True(composite >= frames * 0.95, $"{name}: {composite} of {frames} frames were composite-only");
            Assert.True(bytes / frames < 2048, $"{name}: {bytes / frames} B per frame");
        }

        Check("marquee", () => new FooterMarquee { MotionLevel = ArcMotionLevel.Full }, null, 20, 60);
        Check("footer arch", () => new SiteFooter { Variant = SiteFooterVariant.Logo, MotionLevel = ArcMotionLevel.Full }, null, 4, 40);
        Check("cta setup", () => new CtaSection { Variant = CtaVariant.Split, MotionLevel = ArcMotionLevel.Full }, null, 4, 120);

        SiteHeader? header = null;
        Check("header panel", () => new SiteHeader { MotionLevel = ArcMotionLevel.Full, OnReady = h => header = h }, h =>
        {
            header!.OpenPanel("product"); // mounts the sections
            AdvanceFrames(h, 40);
            header.ClosePanel();
            AdvanceFrames(h, 40);
            header.OpenPanel("product");
        }, 14, 10);
    }

    [Fact]
    public void FooterMarquee_StopsWhileOffScreen_And_ResumesInView()
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 640f);
        FooterMarquee? marquee = null;
        host.Mount(new Div
        {
            Style = "height: 600px; overflow-y: auto;",
            Children = [new Div { Style = "height: 1500px;" }, new FooterMarquee { MotionLevel = ArcMotionLevel.Full, OnReady = m => marquee = m }],
        });
        AdvanceFrames(host, 5);
        Assert.False(marquee!.IsAnimationLoopActive);

        var scroller = host.FindBySlot("arc-block-footer-marquee")!.GetScrollContainer()!;
        scroller.JumpTo(0, scroller.MaxOffset.Y);
        host.Frame();
        Assert.True(marquee.IsAnimationLoopActive);

        scroller.JumpTo(0, 0);
        host.Frame();
        Assert.False(marquee.IsAnimationLoopActive);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(33)]
    public void Motion_KeepsItsSpeed_AtAnyFrameRate(int stepMs)
    {
        using var host = new BlocksAndMobileHost(width: 1080f, height: 900f);
        SiteFooter? footer = null;
        host.Mount(new SiteFooter { Variant = SiteFooterVariant.Logo, MotionLevel = ArcMotionLevel.Full, OnReady = f => footer = f });
        // ManualUIClock hands out frames every 16ms at most, so advance real time in the given steps
        AdvanceFrames(host, 800 / stepMs, stepMs);
        Assert.True(footer!.IsAnimationLoopActive);
        AdvanceFrames(host, 200 / stepMs + 1, stepMs);
        Assert.False(footer.IsAnimationLoopActive);
    }
}
