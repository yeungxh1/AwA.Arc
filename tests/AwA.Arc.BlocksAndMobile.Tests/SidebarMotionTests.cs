using AwA.Arc.Blocks;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.BlocksAndMobile.Tests;

/// <summary>Folding, disclosure, shortcut and accessibility behavior of the three AppShell sidebars.</summary>
[Collection("BlocksAndMobile")]
public sealed class SidebarMotionTests
{
    public static IEnumerable<object[]> FoldableSidebars() =>
    [
        [nameof(Sidebar), "arc-block-sidebar"],
        [nameof(InboxSidebar), "arc-block-inbox-sidebar"],
    ];

    [Theory]
    [MemberData(nameof(FoldableSidebars))]
    public void Toggle_SpringsWidthToRailAndBack_WithoutMovingIcons(string name, string slot)
    {
        using var host = Mount(BlockRegistry.Create(name));
        var pane = host.FindBySlot(slot)!;
        var icon = FirstRow(host).Children.OfType<Element>().First();
        float iconX = Left(icon);
        Assert.Equal(256f, Width(pane), 0.5f);

        host.Click(Toggle(host));
        var widths = Sample(host, () => Width(pane), () => Assert.Equal(iconX, Left(icon), 0.6f));

        Assert.True(widths[0] > 250f, $"The fold must start from the open width, got {widths[0]}.");
        Assert.True(widths.Count(w => w is > 66f and < 250f) >= 6, "The width must pass through intermediate frames.");
        Assert.True(widths.Zip(widths.Skip(1)).All(p => p.Second <= p.First + 0.05f), "The fold must not bounce.");
        Assert.Equal(64f, widths[^1], 0.1f);
        Assert.Null(pane.GetStyleOverride("width"));
        Assert.Equal("collapsed", pane.GetAttribute("data-state"));

        host.Click(Toggle(host));
        widths = Sample(host, () => Width(pane));
        Assert.True(widths[0] < 70f);
        Assert.Equal(256f, widths[^1], 0.1f);
        Assert.Null(pane.GetStyleOverride("width"));
    }

    [Fact]
    public void Toggle_ReversedMidFold_ContinuesFromCurrentWidth()
    {
        using var host = Mount(new Sidebar());
        var pane = host.FindBySlot("arc-block-sidebar")!;
        host.Click(Toggle(host));
        Advance(host, 6);
        float mid = Width(pane);
        Assert.InRange(mid, 70f, 245f);

        PressBracket(host);
        Assert.Equal(mid, Width(pane), 25f);
        Settle(host);
        Assert.Equal(256f, Width(pane), 0.1f);
    }

    [Fact]
    public void Toggle_KeepsConsumerWidthClass_WhenOpen()
    {
        using var host = Mount(new Sidebar { Class = "w-72" });
        var pane = host.FindBySlot("arc-block-sidebar")!;
        Assert.Equal(288f, Width(pane), 0.5f);
        PressBracket(host);
        Settle(host);
        Assert.Equal(64f, Width(pane), 0.1f);
        PressBracket(host);
        Settle(host);
        Assert.Equal(288f, Width(pane), 0.5f);
    }

    [Theory]
    [InlineData(ArcMotionLevel.Reduced)]
    [InlineData(ArcMotionLevel.Off)]
    public void ReducedMotion_FoldsAndOpensGroupsAtOnce(ArcMotionLevel level)
    {
        using var host = Mount(new Sidebar());
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = level });
        host.Frame();

        host.Click(host.FindButtonByText("Projects")!);
        Assert.Null(host.FindButtonByText("Edge API"));
        PressBracket(host);
        Assert.Equal(64f, Width(host.FindBySlot("arc-block-sidebar")!), 0.1f);
    }

    [Fact]
    public void Bracket_IsIgnored_WhileTypingOrWithModifiers()
    {
        using var host = Mount(new Div { Children = [new Input(), new Sidebar()] });
        var pane = host.FindBySlot("arc-block-sidebar")!;
        host.Click(host.FindAll(e => e.Tag == "input").First());
        PressBracket(host);
        Assert.Equal("expanded", pane.GetAttribute("data-state"));

        host.Click(host.FindButtonByText("Analytics")!);
        PressBracket(host, KeyModifiers.Meta);
        Assert.Equal("expanded", pane.GetAttribute("data-state"));
        PressBracket(host);
        Assert.Equal("collapsed", pane.GetAttribute("data-state"));
    }

    [Theory]
    [MemberData(nameof(FoldableSidebars))]
    public void Bracket_CanBeTurnedOff_WithoutLosingTheToggle(string name, string slot)
    {
        using var host = Mount(name == nameof(Sidebar) ? new Sidebar { IsShortcutEnabled = false } : new InboxSidebar { IsShortcutEnabled = false });
        var pane = host.FindBySlot(slot)!;
        var toggle = host.FindAll(e => e.GetAttribute("aria-label") == "Collapse sidebar").Single();
        Assert.Null(toggle.GetAttribute("aria-keyshortcuts"));

        PressBracket(host);
        Assert.Equal("expanded", pane.GetAttribute("data-state"));
        host.Click(toggle);
        Assert.Equal("collapsed", pane.GetAttribute("data-state"));
    }

    [Fact]
    public void Bracket_FollowsTheSwitch_WhileMounted()
    {
        var enabled = new State<bool>(false);
        using var host = Mount(new SwitchHost { Enabled = enabled });
        var pane = host.FindBySlot("arc-block-sidebar")!;
        PressBracket(host);
        Assert.Equal("expanded", pane.GetAttribute("data-state"));
        enabled.Value = true;
        host.Frame();
        PressBracket(host);
        Assert.Equal("collapsed", pane.GetAttribute("data-state"));
    }

    [Fact]
    public void Bracket_StopsListening_AfterUnmount()
    {
        using var host = Mount(new Sidebar());
        int selected = 0;
        host.Mount(new Sidebar { Key = "second", ItemSelected = _ => selected++ });
        PressBracket(host);
        Assert.Equal("collapsed", host.FindBySlot("arc-block-sidebar")!.GetAttribute("data-state"));
        Assert.Equal(0, selected);
    }

    [Fact]
    public void Group_OpensAndClosesByHeight_AndParentHoldsTheHiddenSelection()
    {
        using var host = Mount(new Sidebar());
        host.Click(host.FindButtonByText("Edge API")!);
        Settle(host);
        var parent = host.FindButtonByText("Projects")!;
        Assert.Equal("true", parent.GetAttribute("aria-expanded"));
        Assert.Equal("false", parent.GetAttribute("aria-current"));

        // Closing also selects the parent, so read the hidden-selection state from the rail instead.
        PressBracket(host);
        Settle(host);
        Assert.Null(host.FindButtonByText("Edge API"));
        parent = host.FindButtonByText("Projects")!;
        Assert.Null(parent.GetAttribute("aria-expanded"));
        Assert.Equal("true", parent.GetAttribute("aria-current"));
        PressBracket(host);
        Settle(host);
        Assert.Equal("page", host.FindButtonByText("Edge API")!.GetAttribute("aria-current"));

        float open = Top(host.FindButtonByText("Analytics")!);
        host.Click(parent);
        var tops = Sample(host, () => Top(host.FindButtonByText("Analytics")!));
        Assert.Equal("false", host.FindButtonByText("Projects")!.GetAttribute("aria-expanded"));
        Assert.True(tops.Count(t => t > tops[^1] + 2f && t < open - 2f) >= 5, "Rows below must glide, not jump.");
        Assert.Equal(open - 102f, tops[^1], 1.5f);
        Assert.Null(host.FindButtonByText("Edge API"));
    }

    [Fact]
    public void Rail_ShowsTooltipAndCountDot()
    {
        using var host = Mount(new Sidebar());
        Assert.All(host.FindAll(e => e.Role == Role.Tooltip), t => Assert.Equal("", t.TextContent));
        PressBracket(host);
        Settle(host);

        var inbox = host.FindButtonByText("Inbox")!;
        Assert.Equal(6f, host.FindBySlot("arc-sidebar-count-dot")!.GetBoundingClientRect().Width, 0.2f);
        host.Hover(inbox);
        Settle(host);
        Assert.Contains(host.FindAll(e => e.Role == Role.Tooltip), t => t.TextContent == "Inbox · 7");
    }

    [Theory]
    [MemberData(nameof(FoldableSidebars))]
    public void Toggle_ExposesNameStateAndShortcut(string name, string slot)
    {
        using var host = Mount(BlockRegistry.Create(name));
        Assert.Equal("Collapse sidebar", Toggle(host).GetAttribute("aria-label"));
        Assert.Equal("true", Toggle(host).GetAttribute("aria-expanded"));
        PressBracket(host);
        Settle(host);
        Assert.Equal("Expand sidebar", Toggle(host).GetAttribute("aria-label"));
        Assert.Equal("false", Toggle(host).GetAttribute("aria-expanded"));
        Assert.NotNull(host.FindBySlot(slot));
    }

    [Fact]
    public void InboxRail_CentersComposeIcon()
    {
        using var host = Mount(new InboxSidebar());
        PressBracket(host);
        Settle(host);
        var compose = host.FindAll(e => e.Tag == "button" && e.GetAttribute("aria-label") == "Compose").Single();
        var icon = host.FindAll(e => e.Tag == "svg" && compose.IsInclusiveAncestorOf(e)).First().GetBoundingClientRect();
        Assert.Equal(32f, icon.Left + icon.Width * 0.5f, 0.75f);
    }

    [Fact]
    public void DocsSidebar_SectionsOpenByHeight_AndActivePageHasNoSideBorder()
    {
        using var host = Mount(new DocsSidebar());
        var active = host.FindAll(e => e.GetAttribute("aria-current") == "page").Single();
        Assert.DoesNotContain("border-l", active.GetAttribute("class") ?? "", StringComparison.Ordinal);

        var header = host.FindButtonByText("Getting started")!;
        Assert.Equal("true", header.GetAttribute("aria-expanded"));
        float before = Top(host.FindButtonByText("Core concepts")!);
        host.Click(header);
        var tops = Sample(host, () => Top(host.FindButtonByText("Core concepts")!));
        Assert.Equal("false", host.FindButtonByText("Getting started")!.GetAttribute("aria-expanded"));
        Assert.True(tops.Count(t => t > tops[^1] + 2f && t < before - 2f) >= 5, "The next section must glide, not jump.");
        Assert.Null(host.FindButtonByText("Installation"));
    }

    [Fact]
    public void Issue66_CollapsedSidebar_OpensSubmenuPopoverOnClick_AndSupportsCustomHeaderFooter()
    {
        string? selected = null;
        using var host = Mount(new Sidebar
        {
            Header = new Span { Class = "text-xs font-semibold", Children = [new AwAUI.UI.Text("Custom Brand")] },
            Footer = new Span { Class = "text-xs text-muted", Children = [new AwAUI.UI.Text("Custom Footer Slot")] },
            ItemSelected = id => selected = id,
        });

        Assert.Contains("Custom Brand", host.FindBySlot("arc-sidebar-header")!.TextContent, StringComparison.Ordinal);
        Assert.Contains("Custom Footer Slot", host.FindBySlot("arc-sidebar-footer")!.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("Maya Lin", host.FindBySlot("arc-sidebar-footer")!.TextContent, StringComparison.Ordinal);

        // Collapse sidebar to icon rail
        PressBracket(host);
        Settle(host);
        Assert.Equal("collapsed", host.FindBySlot("arc-block-sidebar")!.GetAttribute("data-state"));
        Assert.Null(host.FindBySlot("arc-sidebar-submenu-popover"));

        // Clicking Projects while collapsed opens the submenu popover beside the rail
        host.Click(host.FindButtonByText("Projects")!);
        Settle(host);
        var popover = host.FindBySlot("arc-sidebar-submenu-popover");
        Assert.NotNull(popover);
        Assert.Contains("Edge API", popover!.TextContent, StringComparison.Ordinal);

        // Clicking a child item selects it and closes the popover
        var edgeBtn = host.FindAll(e => e.Tag == "button" && popover.IsInclusiveAncestorOf(e) && e.TextContent.Contains("Edge API", StringComparison.Ordinal)).Single();
        host.Click(edgeBtn);
        Settle(host);
        Assert.Equal("proj-api", selected);
        Assert.Null(host.FindBySlot("arc-sidebar-submenu-popover"));
    }

    private static BlocksAndMobileHost Mount(Node node)
    {
        var host = new BlocksAndMobileHost(width: 700f, height: 800f);
        host.Mount(node);
        Settle(host);
        return host;
    }

    private static Element Toggle(BlocksAndMobileHost host) => host.FindAll(e => e.GetAttribute("aria-keyshortcuts") == "[").Single();

    private static Element FirstRow(BlocksAndMobileHost host) => host.FindAll(e => e.GetAttribute("aria-current") is not null).First();

    private static float Width(Element e) => e.GetBoundingClientRect().Width;

    private static float Left(Element e) => e.GetBoundingClientRect().Left;

    private static float Top(Element e) => e.GetBoundingClientRect().Top;

    private static List<float> Sample(BlocksAndMobileHost host, Func<float> read, Action? eachFrame = null)
    {
        var values = new List<float> { read() };
        for (int i = 0; i < 45; i++)
        {
            Advance(host, 1);
            values.Add(read());
            eachFrame?.Invoke();
        }
        return values;
    }

    private static void Settle(BlocksAndMobileHost host) => Advance(host, 60);

    private static void Advance(BlocksAndMobileHost host, int frames)
    {
        for (int i = 0; i < frames; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
    }

    private static void PressBracket(BlocksAndMobileHost host, KeyModifiers modifiers = KeyModifiers.None)
    {
        host.Root.Input.DispatchKey(new RawKeyEvent(
            RawKeyEventType.Down, PhysicalKey.BracketLeft, modifiers, isRepeat: false, nativeCode: 0, host.Clock.Now, "["));
        host.Frame();
    }
}

internal sealed partial class SwitchHost : Component
{
    public State<bool>? Enabled { get; set; }

    protected override Node Build() => new Sidebar { IsShortcutEnabled = Enabled!.Value };
}
