using AwA.Arc.Ribbon;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Productivity.Tests;

[Collection("ProductivityTheme")]
public sealed class RibbonTests
{
    private static List<RibbonTab> CreateSampleTabs(Action<string>? onInvoke = null)
    {
        RibbonCommandItem Cmd(string id, string label, RibbonItemSize size, RibbonCommandKind kind = RibbonCommandKind.Button) => new()
        {
            Id = id,
            Label = label,
            Icon = ArcIcons.File,
            Size = size,
            Kind = kind,
            OnClick = () => onInvoke?.Invoke(id),
        };

        var clipboardGroup = new RibbonGroup
        {
            Id = "clipboard",
            Header = "Clipboard",
            Icon = ArcIcons.Copy,
            CollapsePriority = 1,
            Items =
            [
                Cmd("paste", "Paste", RibbonItemSize.Large, RibbonCommandKind.Split),
                Cmd("cut", "Cut", RibbonItemSize.Medium),
                Cmd("copy", "Copy", RibbonItemSize.Medium),
                Cmd("format", "Format Painter", RibbonItemSize.Medium),
            ],
        };

        var fontGroup = new RibbonGroup
        {
            Id = "font",
            Header = "Font",
            Icon = ArcIcons.Bold,
            CollapsePriority = 2,
            Items =
            [
                Cmd("bold", "Bold", RibbonItemSize.Medium, RibbonCommandKind.Toggle),
                Cmd("italic", "Italic", RibbonItemSize.Medium, RibbonCommandKind.Toggle),
                RibbonCommandItem.Separator("sep-1"),
                Cmd("color", "Font Color", RibbonItemSize.Medium, RibbonCommandKind.DropDown),
            ],
        };

        var stylesGroup = new RibbonGroup
        {
            Id = "styles",
            Header = "Styles",
            Icon = ArcIcons.BookOpen,
            CollapsePriority = 5,
            Items =
            [
                Cmd("heading1", "Heading 1", RibbonItemSize.Large),
                Cmd("heading2", "Heading 2", RibbonItemSize.Large),
                Cmd("normal", "Normal", RibbonItemSize.Large),
            ],
        };

        var homeTab = new RibbonTab
        {
            Id = "home",
            Header = "Home",
            Groups = [clipboardGroup, fontGroup, stylesGroup],
        };

        var insertTab = new RibbonTab
        {
            Id = "insert",
            Header = "Insert",
            Groups =
            [
                new RibbonGroup
                {
                    Id = "tables",
                    Header = "Tables",
                    Icon = ArcIcons.Database,
                    Items = [Cmd("table", "Table", RibbonItemSize.Large)],
                },
            ],
        };

        var designTab = new RibbonTab
        {
            Id = "design",
            Header = "Table Design",
            ContextualGroup = "Table Tools",
            ContextualAccent = "#2563eb",
            Groups =
            [
                new RibbonGroup
                {
                    Id = "table-style",
                    Header = "Table Styles",
                    Icon = ArcIcons.Box,
                    Items = [Cmd("header-row", "Header Row", RibbonItemSize.Medium, RibbonCommandKind.Toggle)],
                },
            ],
        };

        return [homeTab, insertTab, designTab];
    }

    [Fact]
    public void RibbonGroupLayout_PacksLargeAndStackedMediumItemsIntoColumns()
    {
        var tabs = CreateSampleTabs();
        var clipboard = tabs[0].Groups[0];

        var largePlan = RibbonGroupLayout.BuildColumns(clipboard.Items, RibbonGroupVariant.Large);
        Assert.Equal(2, largePlan.Columns.Count); // Paste (large col) + 3 stacked medium buttons
        Assert.Single(largePlan.Columns[0].Slots);
        Assert.Equal(RibbonItemSize.Large, largePlan.Columns[0].Slots[0].EffectiveSize);
        Assert.Equal(3, largePlan.Columns[1].Slots.Count);

        var styles = tabs[0].Groups[2]; // 3 Large buttons -> 1 Medium column -> 1 Small column
        var measurement = RibbonGroupLayout.MeasureGroup(styles);
        Assert.True(measurement.LargeWidth > measurement.MediumWidth);
        Assert.True(measurement.MediumWidth > measurement.SmallWidth);
        Assert.True(measurement.CollapsedWidth > 0);
    }

    [Fact]
    public void RibbonResponsiveLayout_ProgressivelyShrinksAndCollapsesByPriority()
    {
        var tabs = CreateSampleTabs();
        var groups = tabs[0].Groups;

        // Wide container -> all groups Large
        var wide = RibbonResponsiveLayout.Solve(groups, availableWidth: 1400);
        Assert.Equal(RibbonGroupVariant.Large, wide.GetVariant("clipboard"));
        Assert.Equal(RibbonGroupVariant.Large, wide.GetVariant("font"));
        Assert.Equal(RibbonGroupVariant.Large, wide.GetVariant("styles"));

        // Narrower container -> highest CollapsePriority ("styles", priority 5) shrinks first
        double totalLarge = wide.TotalWidth;
        var mid = RibbonResponsiveLayout.Solve(groups, availableWidth: totalLarge - 40);
        Assert.NotEqual(RibbonGroupVariant.Large, mid.GetVariant("styles"));

        // Very narrow container -> groups collapse into dropdowns
        var tight = RibbonResponsiveLayout.Solve(groups, availableWidth: 260);
        Assert.Contains(tight.Assignments, a => a.Variant == RibbonGroupVariant.Collapsed);
        Assert.True(tight.TotalWidth < totalLarge);
    }

    [Fact]
    public void QuickAccessToolBar_PinUnpinAndPlacementHelpersWork()
    {
        IReadOnlyList<string> pinned = ["copy"];
        Assert.True(QuickAccessToolBar.IsPinned(pinned, "copy"));
        Assert.False(QuickAccessToolBar.IsPinned(pinned, "paste"));

        pinned = QuickAccessToolBar.PinCommand(pinned, "paste");
        Assert.Equal(2, pinned.Count);
        Assert.True(QuickAccessToolBar.IsPinned(pinned, "paste"));

        // Duplicate pin is idempotent
        var dup = QuickAccessToolBar.PinCommand(pinned, "paste");
        Assert.Equal(2, dup.Count);

        pinned = QuickAccessToolBar.UnpinCommand(pinned, "copy");
        Assert.Single(pinned);
        Assert.False(QuickAccessToolBar.IsPinned(pinned, "copy"));

        pinned = QuickAccessToolBar.TogglePinnedCommand(pinned, "paste");
        Assert.Empty(pinned);
    }

    [Fact]
    public void Ribbon_HeadlessSoftwareRender_WideAndNarrowAndMinimized()
    {
        using var host = new ProductivityHost(1100, 320);
        var invoked = new List<string>();
        var tabs = CreateSampleTabs(id => invoked.Add(id));

        var ribbon = new AwA.Arc.Ribbon.Ribbon
        {
            Tabs = tabs,
            ApplicationButtonLabel = "File",
            DefaultPinnedCommandIds = ["paste", "copy"],
            AvailableWidth = 1040,
        };
        host.Mount(new Div { Class = "w-[1100px] p-2", Children = [ribbon] });

        using var wideBmp = host.RenderBitmap(Color.White);
        Assert.True(ProductivityHost.CountNonColorPixels(wideBmp, Color.White) > 3000);

        // Narrow width triggers collapsed dropdown group buttons
        host.Mount(new Div
        {
            Class = "w-[360px] p-2",
            Children =
            [
                new AwA.Arc.Ribbon.Ribbon
                {
                    Tabs = tabs,
                    AvailableWidth = 320,
                    DefaultPinnedCommandIds = ["paste"],
                },
            ],
        });
        using var narrowBmp = host.RenderBitmap(Color.White);
        Assert.True(ProductivityHost.CountNonColorPixels(narrowBmp, Color.White) > 1000);

        // Minimized ribbon still renders header strip
        host.Mount(new Div
        {
            Class = "w-[900px] p-2",
            Children =
            [
                new AwA.Arc.Ribbon.Ribbon
                {
                    Tabs = tabs,
                    IsMinimized = true,
                    AvailableWidth = 860,
                },
            ],
        });
        using var minBmp = host.RenderBitmap(Color.White);
        Assert.True(ProductivityHost.CountNonColorPixels(minBmp, Color.White) > 500);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Toggle_KeyTipAndMouseShareCheckedState(bool controlled)
    {
        using var host = new ProductivityHost(1100, 320);
        int clicks = 0;
        var command = new RibbonCommandItem
        {
            Id = "bold", Label = "Bold", KeyTip = "B", Kind = RibbonCommandKind.Toggle,
            OnClick = () => clicks++,
        };
        var changes = new List<bool>();
        if (controlled) command.OnCheckedChange = value => { changes.Add(value); command.IsChecked = value; };
        var ribbon = new AwA.Arc.Ribbon.Ribbon
        {
            Tabs = [new RibbonTab
            {
                Id = "home", Header = "Home", KeyTip = "H",
                Groups = [new RibbonGroup { Id = "font", Header = "Font", Items = [command] }],
            }],
            AvailableWidth = 1040,
        };
        host.Mount(ribbon);
        Element Toggle() => host.FindBySlot("arc-ribbon-toggle-button")!;
        Assert.Equal("false", Toggle().GetAttribute("aria-pressed"));
        ribbon.EnterKeyTipMode();
        host.Frame();
        Assert.True(ribbon.ProcessKeyTipKey("H"));
        host.Frame();
        Assert.True(ribbon.ProcessKeyTipKey("B"));
        host.Frame();
        Assert.Equal("true", Toggle().GetAttribute("aria-pressed"));
        host.Click(Toggle());
        Assert.Equal("false", Toggle().GetAttribute("aria-pressed"));
        Assert.Equal(2, clicks);
        if (controlled) Assert.Equal([true, false], changes);
    }
}
