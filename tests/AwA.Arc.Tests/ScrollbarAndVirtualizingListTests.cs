using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Layout;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed partial class ScrollbarAndVirtualizingListTests
{
    [Fact]
    public void Issue72_DesignTokens_EmitScrollbarCssVariablesAcrossLightDarkAndHighContrast()
    {
        var light = ArcThemeState.Default.ResolveTokens().ToCssVariables();
        var dark = (ArcThemeState.Default with { Appearance = ArcAppearance.Dark }).ResolveTokens().ToCssVariables();
        var compactSharp = (ArcThemeState.Default with { Density = ArcDensity.Compact, CornerFactor = 0 }).ResolveTokens().ToCssVariables();
        var hc = (ArcThemeState.Default with { ContrastMode = ArcContrastMode.High }).ResolveTokens().ToCssVariables();

        string[] expectedKeys =
        [
            "--arc-scrollbar-track",
            "--arc-scrollbar-thumb",
            "--arc-scrollbar-thumb-hover",
            "--arc-scrollbar-thumb-active",
            "--arc-scrollbar-size",
            "--arc-scrollbar-radius",
        ];

        foreach (string key in expectedKeys)
        {
            Assert.True(light.ContainsKey(key), $"Missing {key} in light tokens");
            Assert.True(dark.ContainsKey(key), $"Missing {key} in dark tokens");
            Assert.True(hc.ContainsKey(key), $"Missing {key} in high-contrast tokens");
        }

        Assert.NotEqual(light["--arc-scrollbar-thumb"], dark["--arc-scrollbar-thumb"]);
        Assert.NotEqual(light["--arc-scrollbar-thumb"], hc["--arc-scrollbar-thumb"]);
        Assert.Equal("10px", light["--arc-scrollbar-size"]);
        Assert.Equal("8px", compactSharp["--arc-scrollbar-size"]);
        Assert.Equal("0px", compactSharp["--arc-scrollbar-radius"]);
        Assert.Equal("9999px", light["--arc-scrollbar-radius"]);
    }

    [Fact]
    public void Issue72_ScrollAreaAndScrollbar_DragThumb_TouchSize_VisibilityAndStandalone()
    {
        var scroller = new ScrollController();
        var area = new ScrollArea
        {
            ScrollController = scroller,
            ScrollbarSize = ScrollbarSize.Touch,
            Scrollbars = ScrollbarVisibility.Auto,
            Rest = new AttributeDictionary { ["style"] = "height: 200px; width: 240px;" },
            Children =
            [
                new Div { Style = "height: 1200px; width: 200px;", Children = [new Text("Tall content")] },
            ],
        };

        using var host = new ArcTestHost(width: 400f, height: 320f);
        host.Mount(area);
        host.Frame();

        var track = host.FindBySlot("arc-scrollbar");
        var thumb = host.FindBySlot("arc-scrollbar-thumb");
        Assert.NotNull(track);
        Assert.NotNull(thumb);
        Assert.Equal("visible", track!.GetAttribute("data-state"));
        Assert.Equal("touch", track.GetAttribute("data-size"));
        Assert.Equal("vertical", track.GetAttribute("data-orientation"));
        Assert.Equal(18f, track.GetBoundingClientRect().Width, 0.5f);
        Assert.True(thumb!.GetBoundingClientRect().Height >= 43.5f, $"Touch thumb should be >= 44px, got {thumb.GetBoundingClientRect().Height}");

        int buildsBefore = area.BuildCount;
        var thumbRect = thumb.GetBoundingClientRect();
        var startPt = thumbRect.Center;
        host.PointerDown(startPt);
        Assert.Equal("true", track.GetAttribute("data-dragging"));
        host.PointerMove(new Point(startPt.X, startPt.Y + 80f));
        host.PointerUp(new Point(startPt.X, startPt.Y + 80f));
        Assert.Equal("false", track.GetAttribute("data-dragging"));
        Assert.True(scroller.OffsetY > 200.0, $"Expected drag to scroll content, got OffsetY={scroller.OffsetY}");
        Assert.Equal(buildsBefore, area.BuildCount);

        // Hidden mode suppresses custom overlay scrollbar
        host.Mount(new ScrollArea
        {
            Scrollbars = ScrollbarVisibility.Hidden,
            Rest = new AttributeDictionary { ["style"] = "height: 200px; width: 240px;" },
            Children = [new Div { Style = "height: 800px;" }],
        });
        Assert.Null(host.FindBySlot("arc-scrollbar"));

        // Standalone Scrollbar bound to an external ScrollController in RTL horizontal mode
        var rtlScroller = new ScrollController();
        host.Mount(new Div
        {
            Class = "relative",
            Style = "height: 120px; width: 240px;",
            Children =
            [
                new Div
                {
                    ScrollController = rtlScroller,
                    Class = "size-full overflow-x-auto overflow-y-hidden scrollbar-none",
                    Style = "direction: rtl;",
                    Children = [new Div { Style = "width: 1000px; height: 80px;" }],
                },
                new Scrollbar
                {
                    Orientation = ScrollOrientation.Horizontal,
                    ScrollController = rtlScroller,
                    Dir = Direction.Rtl,
                    Visibility = ScrollbarVisibility.Auto,
                },
            ],
        });
        host.Frame();
        var hTrack = host.FindBySlot("arc-scrollbar");
        Assert.NotNull(hTrack);
        Assert.Equal("horizontal", hTrack!.GetAttribute("data-orientation"));
        Assert.Equal("visible", hTrack.GetAttribute("data-state"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void Issue73_VirtualizingList_VariableHeightMeasureOnRealize_DynamicResize_AndKeyboardScroll()
    {
        var expanded = new State<bool>(false);
        var controller = new VirtualizingListController();
        var scroller = new ScrollController();
        int measuredEvents = 0;

        static int RowHeightFor(int index, bool expandedZero)
        {
            if (index == 0 && expandedZero) return 180;
            return (index % 3) switch
            {
                0 => 36,
                1 => 72,
                _ => 112,
            };
        }

        using var host = new ArcTestHost(width: 420f, height: 340f);
        host.Mount(() => new VirtualizingList
        {
            ItemCount = 200,
            EstimatedItemHeight = 50,
            EstimateItemHeight = i => (i % 3) == 2 ? 100 : 48,
            Overscan = 2,
            RowGap = 4,
            ScrollController = scroller,
            Controller = controller,
            ItemMeasured = (_, _) => measuredEvents++,
            Class = "border border-border rounded-panel",
            Rest = new AttributeDictionary { ["style"] = "height: 240px; width: 360px;" },
            ItemBuilder = i =>
            {
                int h = RowHeightFor(i, expanded.Value);
                return new Div
                {
                    Style = FormattableString.Invariant($"height: {h}px;"),
                    Children = [new Text($"Row #{i} ({h}px)")],
                };
            },
        });
        host.Frame();

        // Only a small window around the 240px viewport is realized (far fewer than 200)
        var realized = host.FindAllBySlot("arc-virtualizing-list-item");
        Assert.InRange(realized.Count, 3, 18);
        Assert.True(measuredEvents > 0);
        Assert.True(controller.IsItemMeasured(0));
        Assert.Equal(36.0, controller.GetItemSize(0), 1.0);
        Assert.Equal(72.0, controller.GetItemSize(1), 1.0);
        Assert.Equal(112.0, controller.GetItemSize(2), 1.0);

        // Verify themed Scrollbar is integrated inside VirtualizingList
        Assert.NotNull(host.FindBySlot("arc-scrollbar"));

        // Dynamic row height change: expanding row 0 from 36px -> 180px is re-measured automatically
        double totalBeforeExpand = controller.TotalSize;
        expanded.Value = true;
        host.Frame();
        Assert.Equal(180.0, controller.GetItemSize(0), 1.0);
        Assert.True(controller.TotalSize > totalBeforeExpand + 130.0,
            $"TotalSize should grow by ~144px after row 0 expands: before={totalBeforeExpand}, after={controller.TotalSize}");

        // Programmatic jump to row 120 mounts row 120 and measures it
        controller.JumpToIndex(120, ScrollAlignment.Start);
        host.Frame();
        var afterJump = host.FindAllBySlot("arc-virtualizing-list-item");
        Assert.Contains(afterJump, e => e.GetAttribute("data-index") == "120");
        Assert.True(controller.IsItemMeasured(120));
        Assert.Equal(RowHeightFor(120, true), controller.GetItemSize(120), 1.0);

        // Keyboard Home jumps back to top via ScrollController
        var viewport = host.FindBySlot("arc-virtualizing-list-viewport")!;
        viewport.Focus();
        host.Frame();
        host.KeyDown(viewport, PhysicalKey.Home, "Home");
        host.Frame();
        Assert.Equal(0.0, scroller.OffsetY, 1.0);
        Assert.Empty(host.Diagnostics);
    }
}
