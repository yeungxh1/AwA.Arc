using System;
using System.Collections.Generic;
using System.IO;
using AwA.Arc.Fonts;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Shell;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Imaging;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

[Collection("ArcTheme")]
public sealed class GalleryScrollFidelityTests
{
    static GalleryScrollFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void GalleryShell_PlaygroundKeepsLongChoicesInsideTheCard()
    {
        using var host = new ArcTestHost(width: 1552, height: 856);
        host.Mount(new GalleryShell { InitialPage = "agent-timeline" });
        host.AdvanceClock(150);
        var playgroundButton = host.FindAll(e => e.Tag == "button" && e.GetAttribute("aria-label") == "Playground").FirstOrDefault();
        if (playgroundButton is not null)
        {
            host.Click(playgroundButton);
            host.AdvanceClock(800);
        }
        var panel = host.FindBySlot("gallery-playground-panel");
        Assert.NotNull(panel);
        var trigger = Assert.Single(host.FindAllBySlot("arc-select-trigger"),
            e => e.GetAttribute("aria-label") == "Scenario");
        Assert.Contains("Incident triage", trigger.TextContent);
        Assert.True(trigger.BoundingRect.Right <= panel.BoundingRect.Right);
        Assert.Contains(host.FindAllBySlot("arc-segmented-control"),
            e => e.TextContent.Contains("1x", StringComparison.Ordinal) && e.TextContent.Contains("4x", StringComparison.Ordinal));

        host.KeyDown(trigger, "ArrowDown");
        host.AdvanceClock(300);
        var list = host.FindBySlot("arc-select-list");
        Assert.NotNull(list);
        host.KeyDown(list, "ArrowDown");
        host.KeyDown(list, "Enter");
        host.AdvanceClock(300);
        var changed = Assert.Single(host.FindAllBySlot("arc-select-trigger"),
            e => e.GetAttribute("aria-label") == "Scenario");
        Assert.Contains("Refund summary", changed.TextContent);
        Assert.Empty(host.Diagnostics);
    }


    [Fact]
    public void GalleryShell_NavigationExposesOneAccessibleNamePerButton()
    {
        using var host = new ArcTestHost(width: 1552, height: 856);
        host.Mount(new GalleryShell { InitialPage = "button" });
        host.AdvanceClock(500);
        var tree = host.Root.Accessibility;
        var gettingStarted = Assert.Single(tree.Nodes, n => n.Role == "button" && n.Name == "Getting started");
        Assert.Empty(gettingStarted.Children);
        var usage = Assert.Single(tree.Nodes, n => n.Role == "button" && n.Name == "Usage");
        Assert.Empty(usage.Children);
        var docs = Assert.Single(tree.Nodes, n => n.Role == "button" && n.Name == "Docs 5");
        Assert.True(docs.Expanded);
        Assert.Empty(docs.Children);
        host.Click(docs.Element);
        host.AdvanceClock(2000);
        Assert.False(Assert.Single(tree.Nodes, n => n.Element == docs.Element).Expanded);
        Assert.DoesNotContain(tree.Nodes, n => n.Role == "button" && n.Name == "Getting started");
        host.Click(docs.Element);
        host.AdvanceClock(850);
        Assert.True(Assert.Single(tree.Nodes, n => n.Element == docs.Element).Expanded);
        Assert.Contains(tree.Nodes, n => n.Role == "button" && n.Name == "Getting started");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GalleryShell_HistoryCanRestoreHomeAndTheInitialPage()
    {
        using var host = new ArcTestHost(width: 1552, height: 856);
        var shell = new GalleryShell { InitialPage = "agent-run" };
        host.Mount(shell);
        host.AdvanceClock(500);
        int RetryButtons() => host.FindAll(e => e.Tag == "button" && e.TextContent == "Retry").Count();
        Assert.Equal(1, RetryButtons());
        shell.RestorePage(null);
        host.AdvanceClock(500);
        Assert.Equal(0, RetryButtons());
        shell.RestorePage("agent-run");
        host.AdvanceClock(500);
        Assert.Equal(1, RetryButtons());
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GalleryShell_AgentRun_TocFollowsScrollWithoutReplacingThePreview()
    {
        using var host = new ArcTestHost(width: 1552, height: 856);
        host.Mount(new GalleryShell { InitialPage = "agent-run" });
        host.AdvanceClock(500);
        Element Current() => Assert.Single(host.FindAll(e => e.Tag == "button" && e.GetAttribute("aria-current") == "location"));
        var preview = Current();
        Assert.Equal("Preview", preview.TextContent);
        var usage = Assert.Single(host.FindAll(e => e.Tag == "button" && e.TextContent == "Usage"));
        var retry = Assert.Single(host.FindAll(e => e.Tag == "button" && e.TextContent == "Retry"));
        var start = retry.GetBoundingClientRect().Top;
        host.Click(usage);
        host.AdvanceClock(500);
        Assert.Equal("Usage", Current().TextContent);
        Assert.Same(retry, Assert.Single(host.FindAll(e => e.Tag == "button" && e.TextContent == "Retry")));
        Assert.True(retry.GetBoundingClientRect().Top < start);
        host.Click(Assert.Single(host.FindAll(e => e.Tag == "button" && e.TextContent == "Back to top")));
        host.AdvanceClock(500);
        Assert.Equal("Preview", Current().TextContent);
        Assert.Equal(start, retry.GetBoundingClientRect().Top, 1);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(1380)]
    [InlineData(1100)]
    public void GalleryShell_ButtonPlayground_WheelReachesSizeControlAt860px(int width)
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var pipeline = new RenderPipeline(new DefaultTextEngine(fonts)) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(width, 860f), 1f);
        var clock = new ManualUIClock();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcThemeManager.Apply(ArcThemeState.Default);
        ArcTheme.Attach(root);
        try
        {
            root.Mount(new GalleryShell { InitialPage = "button" });
            RunFrames(root);
            var panel = Find(root.RootElement, e => e.GetAttribute("data-slot") == "gallery-playground-panel");
            Assert.NotNull(panel);
            var large = Find(panel, e => e.Tag == "button" && e.TextContent == "Large");
            Assert.NotNull(large);
            var before = large.GetBoundingClientRect().Center;
            if (width == 1100) Assert.True(before.Y > pipeline.Viewport.Height);

            // Scroll over the document, away from the sidebar and the nested snippet box.
            for (int step = 0; step < 3; step++)
            {
                root.Input.DispatchPointer(new RawPointerEvent(
                    RawPointerEventType.Wheel, PointerType.Mouse, 1, new Point(width / 2f, 440f),
                    PointerButtons.None, PointerButtons.None, KeyModifiers.None,
                    TimeSpan.FromMilliseconds(16 + step * 200), wheelDeltaY: -140f, preciseWheel: true));
                for (int frame = 0; frame < 12; frame++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    RunFrames(root);
                }
            }

            var target = large.GetBoundingClientRect().Center;
            Assert.True(target.Y < before.Y);
            Assert.InRange(target.Y, 0f, pipeline.Viewport.Height);
            Assert.Equal(0f, root.RootElement.ScrollController.OffsetY);
            root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, target, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(620)));
            root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, target, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(636)));
            root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, target, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(652)));
            RunFrames(root);
            Assert.Contains("ControlSize.Large", panel.TextContent, StringComparison.Ordinal);
            Assert.Contains("· 1", panel.TextContent, StringComparison.Ordinal);
        }
        finally
        {
            root.Unmount();
        }

        static Element? Find(Element element, Predicate<Element> match)
        {
            if (match(element)) return element;
            foreach (var child in element.Children)
                if (Find(child, match) is { } found) return found;
            return null;
        }
    }

    [Fact]
    public void GalleryShell_ScreenCommerce_ScrollingDoesNotScrollRootOrClipViewport()
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        ArcControls.Register();
        ArcTheme.Register();
        ArcThemeManager.Apply(ArcThemeState.Default);

        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(1440f, 900f), 1f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        root.Mount(new GalleryShell { InitialPage = "screens-screen-commerce" });
        RunFrames(root);

        var rootEl = root.RootElement;
        var rootScroll = rootEl.ScrollController;
        var shellDiv = rootEl.Children.Count > 0 ? rootEl.Children[0] : null;

        var info = $"Root: rect={rootEl.BoundingRect}, children={rootEl.Children.Count}, scrollMaxY={rootScroll.MaxOffset.Y:0.0}, contentH={rootScroll.ContentSize.Height:0.0}, vpH={rootScroll.ViewportSize.Height:0.0}\n";
        for (int i = 0; i < rootEl.Children.Count; i++)
        {
            var ch = rootEl.Children[i];
            info += $"  RootChild[{i}] <{ch.Tag} class=\"{ch.GetAttribute("class")}\"> rect={ch.BoundingRect}\n";
        }

        var scrollables = new List<string>();
        CollectScrollables(rootEl, 0, scrollables);
        info += "Before scrollables:\n" + string.Join("\n", scrollables);

        // Dispatch large wheel scroll past the bottom of BOTH main content and sidebar to verify
        // RootElement never scrolls and GalleryTopBar + GallerySidebar stay pinned at y=0..900.
        for (int step = 0; step < 5; step++)
        {
            root.Input.DispatchPointer(new RawPointerEvent(
                RawPointerEventType.Wheel,
                PointerType.Mouse,
                1,
                new Point(800f, 500f),
                PointerButtons.None,
                PointerButtons.None,
                KeyModifiers.None,
                TimeSpan.FromMilliseconds(16 + step * 32),
                wheelDeltaY: -800f,
                preciseWheel: true));
            for (int i = 0; i < 12; i++)
            {
                clock.Advance(TimeSpan.FromMilliseconds(16));
                RunFrames(root);
            }
        }
        // Also overscroll the sidebar
        for (int step = 0; step < 5; step++)
        {
            root.Input.DispatchPointer(new RawPointerEvent(
                RawPointerEventType.Wheel,
                PointerType.Mouse,
                1,
                new Point(120f, 400f),
                PointerButtons.None,
                PointerButtons.None,
                KeyModifiers.None,
                TimeSpan.FromMilliseconds(200 + step * 32),
                wheelDeltaY: -800f,
                preciseWheel: true));
            for (int i = 0; i < 12; i++)
            {
                clock.Advance(TimeSpan.FromMilliseconds(16));
                RunFrames(root);
            }
        }

        info += $"\nAfter wheel: Root.OffsetY={rootScroll.OffsetY:0.0}, Root.MaxOffsetY={rootScroll.MaxOffset.Y:0.0}";
        var afterScrollables = new List<string>();
        CollectScrollables(rootEl, 0, afterScrollables);
        info += "\nAfter scrollables:\n" + string.Join("\n", afterScrollables);

        string? outDir = Environment.GetEnvironmentVariable("AWA_SCROLL_DEBUG_DIR");
        if (!string.IsNullOrEmpty(outDir))
        {
            Directory.CreateDirectory(outDir);
            File.WriteAllText(Path.Combine(outDir, "scroll-debug.txt"), info);
            var px = PixelSize.FromSize(pipeline.Viewport, pipeline.Scale);
            using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, pipeline.Scale);
            target.Render(pipeline.Frame, new RenderOptions(Color.White));
            File.WriteAllBytes(Path.Combine(outDir, "commerce-scrolled.png"), PngCodec.Encode(target.Bitmap));
        }

        Assert.True(rootScroll.MaxOffset.Y <= 1f, $"RootElement should not overflow vertically! Diagnostics:\n{info}");
        Assert.True(rootScroll.OffsetY <= 1f, $"RootElement should not scroll! Diagnostics:\n{info}");

        root.Unmount();
    }

    [Fact]
    public void GalleryShell_PageSwitch_LeftSidebarScrollsImmediatelyAndFast()
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        ArcControls.Register();
        ArcTheme.Register();
        ArcThemeManager.Apply(ArcThemeState.Default);

        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(1440f, 900f), 1f);
        var clock = new ManualUIClock();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        root.Mount(new GalleryShell { InitialPage = "activity-heatmap" });
        RunFrames(root);

        static Element? FindSidebarScroll(Element e)
        {
            string cls = e.GetAttribute("class") ?? "";
            if (cls.Contains("overflow-y-auto", StringComparison.Ordinal) &&
                cls.Contains("pb-7", StringComparison.Ordinal))
            {
                return e;
            }
            for (int i = 0; i < e.Children.Count; i++)
            {
                if (FindSidebarScroll(e.Children[i]) is { } found) return found;
            }
            return null;
        }

        static Element? FindButtonByText(Element e, string text)
        {
            if (e.Tag == "button" && string.Equals((e.TextContent ?? "").Trim(), text, StringComparison.Ordinal))
                return e;
            for (int i = 0; i < e.Children.Count; i++)
            {
                if (FindButtonByText(e.Children[i], text) is { } found) return found;
            }
            return null;
        }

        // Scroll right pane with trackpad (phase = Began -> Changed -> Ended, NO momentum!)
        var sidebarScroll = FindSidebarScroll(root.RootElement);
        Assert.NotNull(sidebarScroll);
        var sc = sidebarScroll!.ScrollController;

        root.Input.DispatchPointer(RawPointerEvent.CreateWheel(
            new Point(800f, 450f), 0f, -120f, WheelDeltaMode.Pixel, true,
            ScrollPhase.Began, ScrollPhase.None, PointerButtons.None, KeyModifiers.None,
            TimeSpan.FromMilliseconds(16), PointerType.Touch));
        RunFrames(root);
        root.Input.DispatchPointer(RawPointerEvent.CreateWheel(
            new Point(800f, 450f), 0f, -80f, WheelDeltaMode.Pixel, true,
            ScrollPhase.Changed, ScrollPhase.None, PointerButtons.None, KeyModifiers.None,
            TimeSpan.FromMilliseconds(32), PointerType.Touch));
        RunFrames(root);
        root.Input.DispatchPointer(RawPointerEvent.CreateWheel(
            new Point(800f, 450f), 0f, 0f, WheelDeltaMode.Pixel, true,
            ScrollPhase.Ended, ScrollPhase.None, PointerButtons.None, KeyModifiers.None,
            TimeSpan.FromMilliseconds(48), PointerType.Touch));
        RunFrames(root);

        // Now click "Brush chart" in the left sidebar to switch pages (scroll sidebar down first so Brush chart is in viewport)
        var brushBtn = FindButtonByText(sidebarScroll, "Brush chart");
        Assert.NotNull(brushBtn);
        var br = brushBtn!.BoundingRect;
        if (br.Bottom > sidebarScroll.BoundingRect.Bottom)
        {
            sc.JumpTo(0, Math.Min(sc.MaxOffset.Y, br.Top - sidebarScroll.BoundingRect.Top - 100));
            RunFrames(root);
            br = brushBtn.BoundingRect;
        }
        var clickPt = new Point(br.Left + br.Width * 0.5f, br.Top + br.Height * 0.5f);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, clickPt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(64)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, clickPt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(80)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, clickPt, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(96)));
        RunFrames(root);
        sw.Stop();
        var switchTimings = pipeline.LastTimings;

        // Verify sidebarScroll is the SAME element instance and still has valid metrics
        var sidebarScrollAfter = FindSidebarScroll(root.RootElement);
        Assert.Same(sidebarScroll, sidebarScrollAfter);
        Assert.True(sc.MaxOffset.Y > 20f, $"Sidebar should still overflow after switching pages: maxY={sc.MaxOffset.Y:0.0}, vpH={sc.ViewportSize.Height:0.0}, contentH={sc.ContentSize.Height:0.0}");

        // Test 1: Immediately wheel-scroll the left sidebar with a trackpad gesture
        double beforeY = sc.OffsetY;
        var sbRect = sidebarScroll.BoundingRect;
        var sidebarPt = new Point(sbRect.Left + 120f, sbRect.Top + 200f);
        var hitBeforeWheel = pipeline.HitTest(sidebarPt);
        Assert.NotNull(hitBeforeWheel);

        // Scenario A: Trackpad scroll with ScrollPhase.Changed right after page switch (e.g. if Began had 0 delta or was missed)
        root.Input.DispatchPointer(RawPointerEvent.CreateWheel(
            sidebarPt, 0f, -60f, WheelDeltaMode.Pixel, true,
            ScrollPhase.Began, ScrollPhase.None, PointerButtons.None, KeyModifiers.None,
            TimeSpan.FromMilliseconds(112), PointerType.Touch));
        RunFrames(root);
        double afterWheelY = sc.OffsetY;
        Assert.True(afterWheelY > beforeY + 10.0,
            $"Sidebar should scroll immediately after page switch! before={beforeY:0.0}, after={afterWheelY:0.0}, maxY={sc.MaxOffset.Y:0.0}, switchMs={sw.Elapsed.TotalMilliseconds:0.1}ms ({switchTimings}), hit={hitBeforeWheel?.Tag}");

        // Scenario B: Drag the LEFT SIDEBAR SCROLLBAR THUMB immediately after switching to Ridgeline!
        var ridgeBtn = FindButtonByText(sidebarScroll, "Ridgeline");
        Assert.NotNull(ridgeBtn);
        var rr = ridgeBtn!.BoundingRect;
        var ridgePt = new Point(rr.Left + rr.Width * 0.5f, rr.Top + rr.Height * 0.5f);
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, ridgePt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(130)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, ridgePt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(146)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, ridgePt, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(162)));
        RunFrames(root);

        // Compute exact thumb position on right edge of sidebarScroll
        float trackH = sbRect.Height;
        float contentH = sc.ContentSize.Height;
        float vpH = sc.ViewportSize.Height;
        float thumbLen = Math.Min(trackH, Math.Max(20f, trackH * vpH / Math.Max(1f, contentH)));
        float frac = sc.MaxOffset.Y > 0 ? (float)(sc.OffsetY / sc.MaxOffset.Y) : 0f;
        float thumbY = sbRect.Top + (trackH - thumbLen) * frac + thumbLen * 0.5f;
        var thumbCenter = new Point(sbRect.Right - 4f, thumbY);

        // Hover over thumb center -> Down -> Drag UP by 120px -> Up
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, thumbCenter, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(180)));
        RunFrames(root);
        var hitAtThumb = pipeline.HitTest(thumbCenter);
        double beforeDrag = sc.OffsetY;
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, thumbCenter, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(196)));
        RunFrames(root);
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(thumbCenter.X, thumbCenter.Y - 120f), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(212)));
        RunFrames(root);
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, new Point(thumbCenter.X, thumbCenter.Y - 120f), PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(228)));
        RunFrames(root);
        double afterDrag = sc.OffsetY;
        Assert.True(beforeDrag - afterDrag > 50.0,
            $"Sidebar scrollbar thumb drag should work immediately after page switch! before={beforeDrag:0.0}, after={afterDrag:0.0}, maxY={sc.MaxOffset.Y:0.0}, thumbCenter={thumbCenter}, hitAtThumb=<{hitAtThumb?.Tag} class=\"{hitAtThumb?.GetAttribute("class")}\">");

        // Scenario C: Overlay scrollbar fades out after idle (>1.5s), then user switches pages and
        // immediately grabs & drags the left scrollbar thumb WITHOUT waiting for a hover repaint frame.
        clock.Advance(TimeSpan.FromMilliseconds(1800));
        RunFrames(root);

        var streamBtn = FindButtonByText(sidebarScroll, "Streamgraph");
        Assert.NotNull(streamBtn);
        var sr = streamBtn!.BoundingRect;
        if (sr.Top < sbRect.Top + 4 || sr.Bottom > sbRect.Bottom - 4)
        {
            sc.JumpTo(0, Math.Clamp(sc.OffsetY + (sr.Top - sbRect.Top) - 120, 0, sc.MaxOffset.Y));
            RunFrames(root);
            sr = streamBtn.BoundingRect;
        }
        var streamPt = new Point(sr.Left + sr.Width * 0.5f, sr.Top + sr.Height * 0.5f);
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, streamPt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(2100)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, streamPt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(2116)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, streamPt, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(2132)));
        RunFrames(root);

        // Immediately press Down on the faded overlay scrollbar thumb (no prior Move/Frame over track!)
        float frac2 = sc.MaxOffset.Y > 0 ? (float)(sc.OffsetY / sc.MaxOffset.Y) : 0f;
        float thumbY2 = sbRect.Top + (trackH - thumbLen) * frac2 + thumbLen * 0.5f;
        var fadedThumbCenter = new Point(sbRect.Right - 4f, thumbY2);
        double beforeFadedDrag = sc.OffsetY;
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, fadedThumbCenter, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(2148)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(fadedThumbCenter.X, fadedThumbCenter.Y - 100f), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(2164)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, new Point(fadedThumbCenter.X, fadedThumbCenter.Y - 100f), PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(2180)));
        RunFrames(root);
        double afterFadedDrag = sc.OffsetY;
        Assert.True(beforeFadedDrag - afterFadedDrag > 30.0,
            $"Faded overlay scrollbar thumb drag should work on first click after page switch! before={beforeFadedDrag:0.0}, after={afterFadedDrag:0.0}");

        // Scenario D: Trailing momentum from right pane must NOT hijack or block left sidebar scrolling
        root.Input.DispatchPointer(RawPointerEvent.CreateWheel(
            sidebarPt, 0f, -80f, WheelDeltaMode.Pixel, true,
            ScrollPhase.None, ScrollPhase.Changed, PointerButtons.None, KeyModifiers.None,
            TimeSpan.FromMilliseconds(2200), PointerType.Touch));
        RunFrames(root);
        Assert.Equal(afterFadedDrag, sc.OffsetY, 1);

        // Fresh user trackpad gesture on sidebar scrolls immediately even if first event is Changed
        root.Input.DispatchPointer(RawPointerEvent.CreateWheel(
            sidebarPt, 0f, -60f, WheelDeltaMode.Pixel, true,
            ScrollPhase.Changed, ScrollPhase.None, PointerButtons.None, KeyModifiers.None,
            TimeSpan.FromMilliseconds(2216), PointerType.Touch));
        RunFrames(root);
        Assert.True(sc.OffsetY > afterFadedDrag + 20.0,
            $"Sidebar should scroll immediately on fresh trackpad gesture! before={afterFadedDrag:0.0}, after={sc.OffsetY:0.0}");

        // Scenario E: Click a sidebar page switch AND immediately scroll on the EXACT SAME frame (before RunFrame!)
        // so the right pane runs layout while the left sidebar scrolls — sidebar item geometry MUST move immediately!
        var waffleBtn = FindButtonByText(sidebarScroll, "Waffle chart");
        Assert.NotNull(waffleBtn);
        var wr = waffleBtn!.BoundingRect;
        if (wr.Top < sbRect.Top + 4 || wr.Bottom > sbRect.Bottom - 4)
        {
            sc.JumpTo(0, Math.Clamp(sc.OffsetY + (wr.Top - sbRect.Top) - 120, 0, sc.MaxOffset.Y));
            RunFrames(root);
            wr = waffleBtn.BoundingRect;
        }
        var wafflePt = new Point(wr.Left + wr.Width * 0.5f, wr.Top + wr.Height * 0.5f);
        float waffleTopBefore = wr.Top;
        double offsetBeforeSameFrame = sc.OffsetY;
        // Dispatch click (schedules page switch rebuild + layout) AND wheel scroll BEFORE the next RunFrame!
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, wafflePt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(2300)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, wafflePt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(2316)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, wafflePt, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(2332)));
        root.Input.DispatchPointer(RawPointerEvent.CreateWheel(
            sidebarPt, 0f, 80f, WheelDeltaMode.Pixel, true,
            ScrollPhase.Began, ScrollPhase.None, PointerButtons.None, KeyModifiers.None,
            TimeSpan.FromMilliseconds(2336), PointerType.Touch));
        root.RunFrame();
        Assert.True(offsetBeforeSameFrame - sc.OffsetY >= 70.0, $"Expected sidebar offset to scroll up by ~80px: {offsetBeforeSameFrame:0.0} -> {sc.OffsetY:0.0}");
        Assert.True(waffleBtn.BoundingRect.Top - waffleTopBefore >= 70f,
            $"Sidebar item visual geometry MUST move on the exact same frame as a page switch! topBefore={waffleTopBefore:0.0}, topAfter={waffleBtn.BoundingRect.Top:0.0}");

        root.Unmount();
    }

    private static void CollectScrollables(Element e, int depth, List<string> lines)
    {
        var sc = e.ScrollController;
        if (sc.MaxOffset.Y > 0.5f || sc.OffsetY > 0.5)
        {
            string cls = e.GetAttribute("class") ?? "";
            if (cls.Length > 80) cls = cls[..80] + "...";
            lines.Add($"{new string(' ', depth * 2)}<{e.Tag} class=\"{cls}\"> rect={e.BoundingRect} vpH={sc.ViewportSize.Height:0.0} contentH={sc.ContentSize.Height:0.0} offY={sc.OffsetY:0.0} maxY={sc.MaxOffset.Y:0.0}");
        }
        for (int i = 0; i < e.Children.Count; i++)
        {
            CollectScrollables(e.Children[i], depth + 1, lines);
        }
    }

    private static void RunFrames(UIRoot root)
    {
        for (int i = 0; i < 20; i++)
        {
            root.RunFrame();
            if (!root.NeedsFrame) return;
        }
    }
}
