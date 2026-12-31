using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using Button = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class ContextMenuAndDropdownMenuSubmenuTests
{
    private static List<Element> FindMenuLevels(ArcTestHost host)
        => host.FindAllBySlot("arc-menu-content");

    private static Element? FindMenuLevel(ArcTestHost host, int depth)
        => host.FindAll(e =>
            string.Equals(e.GetAttribute("data-slot"), "arc-menu-content", StringComparison.Ordinal) &&
            string.Equals(e.GetAttribute("data-level"), depth.ToString(System.Globalization.CultureInfo.InvariantCulture), StringComparison.Ordinal))
            .FirstOrDefault();

    private static List<Element> FindItemsInMenu(Element menu)
    {
        var result = new List<Element>();
        var stack = new Stack<Element>();
        stack.Push(menu);
        while (stack.Count > 0)
        {
            var e = stack.Pop();
            if (string.Equals(e.GetAttribute("data-slot"), "arc-menu-item", StringComparison.Ordinal))
            {
                result.Add(e);
            }
            for (int i = e.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(e.Children[i]);
            }
        }
        return result;
    }

    private static Element FindItemByLabel(Element menu, string label)
    {
        foreach (var item in FindItemsInMenu(menu))
        {
            foreach (var child in item.Children)
            {
                if (string.Equals(child.TextContent, label, StringComparison.Ordinal))
                {
                    return item;
                }
            }
        }
        throw new InvalidOperationException($"Menu item with label '{label}' not found.");
    }

    private static bool HasChevron(Element menuItem)
    {
        var stack = new Stack<Element>();
        stack.Push(menuItem);
        while (stack.Count > 0)
        {
            var e = stack.Pop();
            if (string.Equals(e.GetAttribute("data-slot"), "arc-menu-chevron", StringComparison.Ordinal))
            {
                return true;
            }
            for (int i = e.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(e.Children[i]);
            }
        }
        return false;
    }

    private static void RightClick(ArcTestHost host, Point point)
    {
        host.PointerDown(point, PointerButtons.Right);
        host.PointerUp(point, PointerButtons.Right);
    }

    private static IReadOnlyList<ArcMenuItem> CreateRecursiveFileMenu(Action<string> onInvoke) =>
    [
        new ArcMenuItem(Id: "new", Label: "New File", Shortcut: "⌘N", Icon: ArcIcons.File, OnClick: () => onInvoke("new")),
        ArcMenuItem.Submenu(
            label: "File",
            id: "file",
            icon: ArcIcons.Folder,
            children:
            [
                new ArcMenuItem(Id: "open", Label: "Open...", OnClick: () => onInvoke("open")),
                ArcMenuItem.Separator("file-sep"),
                new ArcMenuItem(Id: "disabled-child", Label: "Archived", IsEnabled: false, OnClick: () => onInvoke("archived")),
                ArcMenuItem.Submenu(
                    label: "Recent Projects",
                    id: "recent",
                    children:
                    [
                        new ArcMenuItem(Id: "p1", Label: "Project 1", OnClick: () => onInvoke("project-1")),
                        new ArcMenuItem(Id: "p2", Label: "Project 2", OnClick: () => onInvoke("project-2")),
                        ArcMenuItem.Submenu(
                            label: "More Projects",
                            id: "more",
                            children:
                            [
                                new ArcMenuItem(Id: "p3", Label: "Project 3", Danger: true, OnClick: () => onInvoke("project-3")),
                            ]),
                    ]),
            ]),
        ArcMenuItem.Submenu(
            label: "Share",
            id: "share",
            children:
            [
                new ArcMenuItem(Id: "copy-link", Label: "Copy Link", OnClick: () => onInvoke("copy-link")),
                new ArcMenuItem(Id: "email", Label: "Email Invite", OnClick: () => onInvoke("email")),
            ]),
        ArcMenuItem.Submenu(
            label: "Locked Submenu",
            id: "locked",
            isEnabled: false,
            children:
            [
                new ArcMenuItem(Id: "secret", Label: "Secret Action", OnClick: () => onInvoke("secret")),
            ]),
        ArcMenuItem.Separator("root-sep"),
        new ArcMenuItem(Id: "delete", Label: "Delete", Danger: true, Shortcut: "⌫", OnClick: () => onInvoke("delete")),
    ];

    [Fact]
    public void DropdownMenu_RecursiveSubmenus_HoverOpen_SiblingSwitch_AndLeafClickClosesTree()
    {
        using var host = new ArcTestHost(width: 1100f, height: 760f);
        string? invoked = null;

        host.Mount(new Div
        {
            Class = "p-12",
            Children =
            [
                new DropdownMenu
                {
                    Trigger = new Button { Children = [new UIText("Menu")] },
                    Items = CreateRecursiveFileMenu(id => invoked = id),
                },
            ],
        });

        var trigger = host.FindAll(e => e.Tag == "button" && string.Equals(e.TextContent, "Menu", StringComparison.Ordinal)).Single();
        host.Click(trigger);

        var level0 = FindMenuLevel(host, 0);
        Assert.NotNull(level0);
        Assert.Equal(Role.Menu, level0.Role);
        Assert.Single(FindMenuLevels(host));

        // Verify chevron and ARIA on parent vs leaf items
        var newItem = FindItemByLabel(level0, "New File");
        var fileItem = FindItemByLabel(level0, "File");
        var shareItem = FindItemByLabel(level0, "Share");

        Assert.Equal(Role.MenuItem, newItem.Role);
        Assert.False(HasChevron(newItem));
        Assert.Null(newItem.GetAttribute("aria-haspopup"));
        Assert.Null(newItem.GetAttribute("aria-expanded"));

        Assert.Equal(Role.MenuItem, fileItem.Role);
        Assert.True(HasChevron(fileItem));
        Assert.Equal("menu", fileItem.GetAttribute("aria-haspopup"));
        Assert.Equal("false", fileItem.GetAttribute("aria-expanded"));

        // Hover "File" -> opens depth 1 to the right
        host.MoveTo(fileItem);
        host.AdvanceClock(650);
        var level1 = FindMenuLevel(host, 1);
        Assert.NotNull(level1);
        Assert.Equal(Role.Menu, level1.Role);
        Assert.Equal("true", fileItem.GetAttribute("aria-expanded"));
        Assert.Equal(level1.Id, fileItem.GetAttribute("aria-controls"));
        Assert.Equal("right", level1.GetAttribute("data-side"));
        Assert.True(level1.GetBoundingClientRect().Left >= fileItem.GetBoundingClientRect().Right - 1f);

        // Hover "Recent Projects" inside depth 1 -> opens depth 2
        var recentItem = FindItemByLabel(level1, "Recent Projects");
        Assert.True(HasChevron(recentItem));
        host.MoveTo(recentItem);
        var level2 = FindMenuLevel(host, 2);
        Assert.NotNull(level2);
        Assert.Equal("true", recentItem.GetAttribute("aria-expanded"));
        Assert.Equal(3, FindMenuLevels(host).Count);

        // Hover "More Projects" inside depth 2 -> opens depth 3 (3+ recursive levels)
        var moreItem = FindItemByLabel(level2, "More Projects");
        host.MoveTo(moreItem);
        var level3 = FindMenuLevel(host, 3);
        Assert.NotNull(level3);
        Assert.Equal(4, FindMenuLevels(host).Count);

        // Switch sibling at root: hover "Share" -> closes File/Recent/More cleanly and opens Share
        host.MoveTo(shareItem);
        Assert.Equal(2, FindMenuLevels(host).Count);
        Assert.Null(FindMenuLevel(host, 2));
        Assert.Null(FindMenuLevel(host, 3));
        Assert.Equal("false", fileItem.GetAttribute("aria-expanded"));
        Assert.Equal("true", shareItem.GetAttribute("aria-expanded"));
        var shareSubmenu = FindMenuLevel(host, 1);
        Assert.NotNull(shareSubmenu);
        Assert.Contains("Copy Link", shareSubmenu.TextContent, StringComparison.Ordinal);

        // Hover a leaf item at root -> closes sibling submenu
        host.MoveTo(newItem);
        Assert.Single(FindMenuLevels(host));
        Assert.Null(FindMenuLevel(host, 1));
        Assert.Equal("false", shareItem.GetAttribute("aria-expanded"));

        // Re-open 3 levels deep and click leaf "Project 3" -> executes callback and closes entire tree
        host.MoveTo(fileItem);
        host.MoveTo(FindItemByLabel(FindMenuLevel(host, 1)!, "Recent Projects"));
        host.MoveTo(FindItemByLabel(FindMenuLevel(host, 2)!, "More Projects"));
        var project3 = FindItemByLabel(FindMenuLevel(host, 3)!, "Project 3");
        host.Click(project3);
        host.AdvanceClock(400);

        Assert.Equal("project-3", invoked);
        Assert.Empty(FindMenuLevels(host));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ContextMenu_RecursiveSubmenus_RightClick_HoverAndLeafClickClosesTree()
    {
        using var host = new ArcTestHost(width: 1100f, height: 760f);
        string? invoked = null;

        host.Mount(new ContextMenu
        {
            Items = CreateRecursiveFileMenu(id => invoked = id),
            Children =
            [
                new Div
                {
                    Style = "width: 600px; height: 400px;",
                    Class = "bg-surface-muted",
                    Children = [new UIText("Right click area")],
                },
            ],
        });

        Assert.Empty(FindMenuLevels(host));

        // Open ContextMenu via right-click
        RightClick(host, new Point(120f, 120f));
        var level0 = FindMenuLevel(host, 0);
        Assert.NotNull(level0);
        Assert.Equal(Role.Menu, level0.Role);

        // Hover File -> Recent Projects -> click Project 2 (verifies modal ContextMenu allows pointer events in submenus)
        var fileItem = FindItemByLabel(level0, "File");
        host.MoveTo(fileItem);
        var level1 = FindMenuLevel(host, 1);
        Assert.NotNull(level1);

        var recentItem = FindItemByLabel(level1, "Recent Projects");
        host.MoveTo(recentItem);
        var level2 = FindMenuLevel(host, 2);
        Assert.NotNull(level2);

        var project2 = FindItemByLabel(level2, "Project 2");
        host.Click(project2);
        host.AdvanceClock(400);

        Assert.Equal("project-2", invoked);
        Assert.Empty(FindMenuLevels(host));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DropdownMenu_And_ContextMenu_DisabledSubmenuParent_IsIgnored()
    {
        using var host = new ArcTestHost(width: 960f, height: 720f);
        int secretCalls = 0;

        var items = new ArcMenuItem[]
        {
            new("a", "Enabled Leaf"),
            ArcMenuItem.Submenu(
                label: "Disabled Group",
                id: "disabled-group",
                isEnabled: false,
                children:
                [
                    new ArcMenuItem("secret", "Secret", OnClick: () => secretCalls++),
                ]),
            new("b", "After Disabled"),
        };

        // 1. DropdownMenu
        host.Mount(new Div
        {
            Class = "p-10",
            Children =
            [
                new DropdownMenu
                {
                    Trigger = new Button { Children = [new UIText("Open")] },
                    Items = items,
                },
            ],
        });

        host.Click(host.FindAll(e => e.Tag == "button" && string.Equals(e.TextContent, "Open", StringComparison.Ordinal)).Single());
        var root = FindMenuLevel(host, 0)!;
        var disabledParent = FindItemByLabel(root, "Disabled Group");
        Assert.True(disabledParent.IsDisabled);
        Assert.Equal("menu", disabledParent.GetAttribute("aria-haspopup"));
        Assert.Equal("false", disabledParent.GetAttribute("aria-expanded"));

        host.MoveTo(disabledParent);
        Assert.Null(FindMenuLevel(host, 1));

        host.Click(disabledParent);
        Assert.Null(FindMenuLevel(host, 1));
        Assert.Equal(0, secretCalls);

        // ArrowDown from "Enabled Leaf" skips "Disabled Group" straight to "After Disabled"
        var enabledLeaf = FindItemByLabel(root, "Enabled Leaf");
        var afterDisabled = FindItemByLabel(root, "After Disabled");
        host.KeyDown(enabledLeaf, "ArrowDown");
        Assert.Same(afterDisabled, host.Focused);
        Assert.Null(FindMenuLevel(host, 1));

        // 2. ContextMenu
        host.Mount(new ContextMenu
        {
            Items = items,
            Children = [new Div { Style = "width: 400px; height: 300px;" }],
        });

        RightClick(host, new Point(100f, 100f));
        var ctxRoot = FindMenuLevel(host, 0)!;
        var ctxDisabled = FindItemByLabel(ctxRoot, "Disabled Group");
        host.MoveTo(ctxDisabled);
        host.Click(ctxDisabled);
        Assert.Null(FindMenuLevel(host, 1));
        Assert.Equal(0, secretCalls);
    }

    [Fact]
    public void DropdownMenu_KeyboardNavigation_Arrows_Enter_Space_And_LevelScopedEscape()
    {
        using var host = new ArcTestHost(width: 1100f, height: 760f);
        string? invoked = null;

        var items = new ArcMenuItem[]
        {
            new("first", "First", OnClick: () => invoked = "first"),
            ArcMenuItem.Separator("s1"),
            new("disabled", "Disabled Leaf", IsEnabled: false),
            ArcMenuItem.Submenu(
                label: "File",
                id: "file",
                children:
                [
                    ArcMenuItem.Separator("sub-s0"),
                    new ArcMenuItem("sub-dis", "Unavailable", IsEnabled: false),
                    new ArcMenuItem("sub-open", "Open File", OnClick: () => invoked = "sub-open"),
                    ArcMenuItem.Submenu(
                        label: "Recent",
                        id: "recent",
                        children:
                        [
                            new ArcMenuItem("p1", "Project One", OnClick: () => invoked = "p1"),
                            new ArcMenuItem("p2", "Project Two", OnClick: () => invoked = "p2"),
                        ]),
                ]),
            new("last", "Last", OnClick: () => invoked = "last"),
        };

        host.Mount(new Div
        {
            Class = "p-12",
            Children =
            [
                new DropdownMenu
                {
                    Trigger = new Button { Children = [new UIText("Actions")] },
                    Items = items,
                },
            ],
        });

        host.Click(host.FindAll(e => e.Tag == "button" && string.Equals(e.TextContent, "Actions", StringComparison.Ordinal)).Single());
        var level0 = FindMenuLevel(host, 0)!;
        var firstItem = FindItemByLabel(level0, "First");
        var fileItem = FindItemByLabel(level0, "File");
        var lastItem = FindItemByLabel(level0, "Last");

        // ArrowDown skips separator and disabled item to land on "File"
        host.KeyDown(firstItem, "ArrowDown");
        Assert.Same(fileItem, host.Focused);

        // ArrowUp skips back over separator and disabled item to "First"
        host.KeyDown(fileItem, "ArrowUp");
        Assert.Same(firstItem, host.Focused);

        // ArrowUp from first wraps to "Last"
        host.KeyDown(firstItem, "ArrowUp");
        Assert.Same(lastItem, host.Focused);

        // ArrowDown from last wraps to "First"
        host.KeyDown(lastItem, "ArrowDown");
        Assert.Same(firstItem, host.Focused);

        // ArrowLeft at root level does NOT close the menu
        host.KeyDown(firstItem, "ArrowLeft");
        Assert.NotNull(FindMenuLevel(host, 0));

        // Move to "File" and press ArrowRight -> opens depth 1 and focuses first enabled item ("Open File", skipping leading separator & disabled child)
        host.KeyDown(firstItem, "ArrowDown");
        Assert.Same(fileItem, host.Focused);

        host.KeyDown(fileItem, "ArrowRight");
        var level1 = FindMenuLevel(host, 1);
        Assert.NotNull(level1);
        var openFileItem = FindItemByLabel(level1, "Open File");
        Assert.Same(openFileItem, host.Focused);

        // ArrowDown to "Recent" and press Space -> opens depth 2 and focuses "Project One"
        var recentItem = FindItemByLabel(level1, "Recent");
        host.KeyDown(openFileItem, "ArrowDown");
        Assert.Same(recentItem, host.Focused);

        host.KeyDown(recentItem, " ");
        var level2 = FindMenuLevel(host, 2);
        Assert.NotNull(level2);
        var projectOne = FindItemByLabel(level2, "Project One");
        var projectTwo = FindItemByLabel(level2, "Project Two");
        Assert.Same(projectOne, host.Focused);

        // ArrowLeft closes ONLY depth 2 and returns focus to "Recent"
        host.KeyDown(projectOne, "ArrowLeft");
        Assert.Null(FindMenuLevel(host, 2));
        Assert.NotNull(FindMenuLevel(host, 1));
        Assert.NotNull(FindMenuLevel(host, 0));
        Assert.Same(recentItem, host.Focused);

        // Enter on submenu parent "Recent" re-opens depth 2 and focuses "Project One"
        host.KeyDown(recentItem, "Enter");
        level2 = FindMenuLevel(host, 2);
        Assert.NotNull(level2);
        projectOne = FindItemByLabel(level2, "Project One");
        Assert.Same(projectOne, host.Focused);

        // Escape closes ONLY depth 2 and returns focus to "Recent"
        host.KeyDown(projectOne, "Escape");
        Assert.Null(FindMenuLevel(host, 2));
        Assert.NotNull(FindMenuLevel(host, 1));
        Assert.Same(recentItem, host.Focused);

        // Second Escape closes ONLY depth 1 and returns focus to "File"
        host.KeyDown(recentItem, "Escape");
        Assert.Null(FindMenuLevel(host, 1));
        Assert.NotNull(FindMenuLevel(host, 0));
        Assert.Same(fileItem, host.Focused);

        // Third Escape at root level closes the whole menu
        host.KeyDown(fileItem, "Escape");
        host.AdvanceClock(400);
        Assert.Empty(FindMenuLevels(host));

        // Reopen, navigate via keyboard to depth 2 -> "Project Two" -> Enter invokes callback and closes full hierarchy
        host.Click(host.FindAll(e => e.Tag == "button" && string.Equals(e.TextContent, "Actions", StringComparison.Ordinal)).Single());
        level0 = FindMenuLevel(host, 0)!;
        host.KeyDown(FindItemByLabel(level0, "First"), "ArrowDown");
        host.KeyDown(FindItemByLabel(level0, "File"), "ArrowRight");
        level1 = FindMenuLevel(host, 1)!;
        host.KeyDown(FindItemByLabel(level1, "Open File"), "ArrowDown");
        host.KeyDown(FindItemByLabel(level1, "Recent"), "Enter");
        level2 = FindMenuLevel(host, 2)!;
        projectOne = FindItemByLabel(level2, "Project One");
        projectTwo = FindItemByLabel(level2, "Project Two");
        host.KeyDown(projectOne, "ArrowDown");
        Assert.Same(projectTwo, host.Focused);

        host.KeyDown(projectTwo, "Enter");
        host.AdvanceClock(400);
        Assert.Equal("p2", invoked);
        Assert.Empty(FindMenuLevels(host));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ContextMenu_KeyboardNavigation_ArrowRight_ArrowLeft_And_EscapeLevels()
    {
        using var host = new ArcTestHost(width: 1100f, height: 760f);
        string? invoked = null;

        host.Mount(new ContextMenu
        {
            Items = CreateRecursiveFileMenu(id => invoked = id),
            Children = [new Div { Style = "width: 600px; height: 400px;" }],
        });

        RightClick(host, new Point(120f, 120f));
        var level0 = FindMenuLevel(host, 0)!;
        var fileItem = FindItemByLabel(level0, "File");

        host.KeyDown(FindItemByLabel(level0, "New File"), "ArrowDown");
        Assert.Same(fileItem, host.Focused);

        // Open depth 1 via ArrowRight
        host.KeyDown(fileItem, "ArrowRight");
        var level1 = FindMenuLevel(host, 1)!;
        var openItem = FindItemByLabel(level1, "Open...");
        Assert.Same(openItem, host.Focused);

        // ArrowDown skips separator and disabled "Archived" -> lands on "Recent Projects"
        var recentItem = FindItemByLabel(level1, "Recent Projects");
        host.KeyDown(openItem, "ArrowDown");
        Assert.Same(recentItem, host.Focused);

        // Open depth 2 via ArrowRight
        host.KeyDown(recentItem, "ArrowRight");
        var level2 = FindMenuLevel(host, 2)!;
        var project1 = FindItemByLabel(level2, "Project 1");
        Assert.Same(project1, host.Focused);

        // Escape closes ONLY depth 2 -> focus returns to "Recent Projects"
        host.KeyDown(project1, "Escape");
        Assert.Null(FindMenuLevel(host, 2));
        Assert.NotNull(FindMenuLevel(host, 1));
        Assert.Same(recentItem, host.Focused);

        // ArrowLeft closes ONLY depth 1 -> focus returns to "File"
        host.KeyDown(recentItem, "ArrowLeft");
        Assert.Null(FindMenuLevel(host, 1));
        Assert.NotNull(FindMenuLevel(host, 0));
        Assert.Same(fileItem, host.Focused);

        // Escape at root closes whole ContextMenu
        host.KeyDown(fileItem, "Escape");
        host.AdvanceClock(400);
        Assert.Empty(FindMenuLevels(host));
        Assert.Null(invoked);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DropdownMenu_Submenu_FlipsToLeftNearRightViewportEdge_AndClampsVertically()
    {
        const float viewportWidth = 640f;
        const float viewportHeight = 360f;
        using var host = new ArcTestHost(width: viewportWidth, height: viewportHeight);

        var tallSubmenuChildren = new List<ArcMenuItem>();
        for (int i = 1; i <= 8; i++)
        {
            tallSubmenuChildren.Add(new ArcMenuItem($"sub-{i}", $"Submenu Option {i}"));
        }

        host.Mount(new Div
        {
            Class = "w-full h-full relative",
            Children =
            [
                new Div
                {
                    Style = "position: absolute; left: 430px; top: 180px;",
                    Children =
                    [
                        new DropdownMenu
                        {
                            Trigger = new Button { Children = [new UIText("Edge")] },
                            Items =
                            [
                                new ArcMenuItem("top", "Top Action"),
                                ArcMenuItem.Submenu("Overflow Submenu", tallSubmenuChildren, id: "overflow"),
                            ],
                        },
                    ],
                },
            ],
        });

        host.Click(host.FindAll(e => e.Tag == "button" && string.Equals(e.TextContent, "Edge", StringComparison.Ordinal)).Single());
        host.AdvanceClock(650);
        var level0 = FindMenuLevel(host, 0)!;
        var parentItem = FindItemByLabel(level0, "Overflow Submenu");
        host.MoveTo(parentItem);
        host.AdvanceClock(650);

        var level1 = FindMenuLevel(host, 1);
        Assert.NotNull(level1);

        var parentRect = parentItem.GetBoundingClientRect();
        var subRect = level1.GetBoundingClientRect();

        // Insufficient space on the right: submenu must flip to the left of the parent item.
        Assert.Equal("left", level1.GetAttribute("data-side"));
        Assert.True(subRect.Right <= parentRect.Left + 1f, $"Expected submenu to flip left (subRight={subRect.Right}, parentLeft={parentRect.Left})");
        Assert.True(subRect.Left >= 0f, $"Submenu overflowed left edge (left={subRect.Left})");

        // Vertically clamped within viewport bounds (shifted upward since parent is near bottom half).
        Assert.True(subRect.Top >= 0f, $"Submenu overflowed top edge (top={subRect.Top})");
        Assert.True(subRect.Top < parentRect.Top, $"Expected tall submenu to clamp upward (subTop={subRect.Top}, parentTop={parentRect.Top})");
        Assert.True(subRect.Bottom <= viewportHeight + 1f, $"Submenu overflowed bottom edge (bottom={subRect.Bottom}, viewportHeight={viewportHeight})");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ContextMenu_Submenu_FlipsToLeftNearRightViewportEdge()
    {
        const float viewportWidth = 520f;
        const float viewportHeight = 400f;
        using var host = new ArcTestHost(width: viewportWidth, height: viewportHeight);

        host.Mount(new ContextMenu
        {
            Items =
            [
                ArcMenuItem.Submenu(
                    "Export As",
                    [
                        new ArcMenuItem("pdf", "PDF Document"),
                        new ArcMenuItem("png", "PNG Image"),
                    ],
                    id: "export"),
            ],
            Children = [new Div { Style = "width: 520px; height: 400px;" }],
        });

        // Right-click near the right edge so root menu sits on the right side of the viewport
        RightClick(host, new Point(460f, 80f));
        host.AdvanceClock(650);
        var level0 = FindMenuLevel(host, 0)!;
        var exportItem = FindItemByLabel(level0, "Export As");
        host.MoveTo(exportItem);
        host.AdvanceClock(650);

        var level1 = FindMenuLevel(host, 1);
        Assert.NotNull(level1);

        var parentRect = exportItem.GetBoundingClientRect();
        var subRect = level1.GetBoundingClientRect();
        Assert.Equal("left", level1.GetAttribute("data-side"));
        Assert.True(subRect.Right <= parentRect.Left + 1f, $"Expected ContextMenu submenu to flip left (subRight={subRect.Right}, parentLeft={parentRect.Left})");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DropdownMenu_And_ContextMenu_OutsideClick_ClosesFullMenuHierarchy()
    {
        using var host = new ArcTestHost(width: 1000f, height: 700f);

        // 1. DropdownMenu
        host.Mount(new Div
        {
            Class = "w-full h-full p-10",
            Children =
            [
                new DropdownMenu
                {
                    Trigger = new Button { Children = [new UIText("Actions")] },
                    Items = CreateRecursiveFileMenu(_ => { }),
                },
            ],
        });

        host.Click(host.FindAll(e => e.Tag == "button" && string.Equals(e.TextContent, "Actions", StringComparison.Ordinal)).Single());
        host.MoveTo(FindItemByLabel(FindMenuLevel(host, 0)!, "File"));
        host.MoveTo(FindItemByLabel(FindMenuLevel(host, 1)!, "Recent Projects"));
        Assert.Equal(3, FindMenuLevels(host).Count);

        // Click far outside all open menu surfaces
        host.ClickAt(new Point(950f, 650f));
        host.AdvanceClock(400);
        Assert.Empty(FindMenuLevels(host));

        // 2. ContextMenu
        host.Mount(new ContextMenu
        {
            Items = CreateRecursiveFileMenu(_ => { }),
            Children = [new Div { Style = "width: 1000px; height: 700px;" }],
        });

        RightClick(host, new Point(100f, 100f));
        host.MoveTo(FindItemByLabel(FindMenuLevel(host, 0)!, "File"));
        Assert.Equal(2, FindMenuLevels(host).Count);

        host.ClickAt(new Point(950f, 650f));
        host.AdvanceClock(400);
        Assert.Empty(FindMenuLevels(host));
    }

    [Fact]
    public void DropdownMenu_And_ContextMenu_FlatMenu_BackwardCompatibility()
    {
        using var host = new ArcTestHost(width: 800f, height: 600f);
        int dupCalls = 0;
        int delCalls = 0;

        var flatItems = new ArcMenuItem[]
        {
            new(Id: "dup", Label: "Duplicate", Shortcut: "⌘D", Icon: ArcIcons.Copy, OnClick: () => dupCalls++),
            ArcMenuItem.Separator("sep"),
            new(Id: "disabled", Label: "Locked", IsEnabled: false),
            new(Id: "del", Label: "Delete", Danger: true, Shortcut: "⌫", OnClick: () => delCalls++),
        };

        // DropdownMenu flat list
        host.Mount(new Div
        {
            Class = "p-10",
            Children =
            [
                new DropdownMenu
                {
                    Trigger = new Button { Children = [new UIText("Flat")] },
                    Items = flatItems,
                },
            ],
        });

        host.Click(host.FindAll(e => e.Tag == "button" && string.Equals(e.TextContent, "Flat", StringComparison.Ordinal)).Single());
        var menu = FindMenuLevel(host, 0)!;
        var items = FindItemsInMenu(menu);
        Assert.Equal(3, items.Count);
        Assert.Single(host.FindAllBySlot("arc-menu-separator"));
        Assert.All(items, item =>
        {
            Assert.False(HasChevron(item));
            Assert.Null(item.GetAttribute("aria-haspopup"));
        });
        Assert.Equal("true", items[2].GetAttribute("data-danger"));
        Assert.True(items[1].IsDisabled);

        host.Click(items[0]);
        host.AdvanceClock(400);
        Assert.Equal(1, dupCalls);
        Assert.Empty(FindMenuLevels(host));

        // ContextMenu flat list
        host.Mount(new ContextMenu
        {
            Items = flatItems,
            Children = [new Div { Style = "width: 600px; height: 400px;" }],
        });

        RightClick(host, new Point(100f, 100f));
        var ctxMenu = FindMenuLevel(host, 0)!;
        var ctxItems = FindItemsInMenu(ctxMenu);
        Assert.Equal(3, ctxItems.Count);
        host.Click(ctxItems[2]);
        host.AdvanceClock(400);
        Assert.Equal(1, delCalls);
        Assert.Empty(FindMenuLevels(host));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DropdownMenu_ClickingSubmenuParent_OpensSubmenuWithoutClosingRoot()
    {
        using var host = new ArcTestHost(width: 960f, height: 720f);
        string? invoked = null;

        host.Mount(new Div
        {
            Class = "p-12",
            Children =
            [
                new DropdownMenu
                {
                    Trigger = new Button { Children = [new UIText("ClickSub")] },
                    Items = CreateRecursiveFileMenu(id => invoked = id),
                },
            ],
        });

        host.Click(host.FindAll(e => e.Tag == "button" && string.Equals(e.TextContent, "ClickSub", StringComparison.Ordinal)).Single());
        var level0 = FindMenuLevel(host, 0)!;
        var shareItem = FindItemByLabel(level0, "Share");

        host.Click(shareItem);
        Assert.NotNull(FindMenuLevel(host, 0));
        var level1 = FindMenuLevel(host, 1);
        Assert.NotNull(level1);
        Assert.Null(invoked);

        host.Click(FindItemByLabel(level1, "Email Invite"));
        host.AdvanceClock(400);
        Assert.Equal("email", invoked);
        Assert.Empty(FindMenuLevels(host));
    }
}
