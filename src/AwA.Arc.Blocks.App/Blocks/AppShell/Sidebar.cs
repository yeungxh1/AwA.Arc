using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using ArcSelect = AwA.Arc.Select;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Workspace navigation sidebar with customizable header/footer slots, sections, nested pages and unread counts.
/// Springs to a 64px icon rail from the toggle or the <c>[</c> key, where counts become dots, rows get tooltips,
/// and clicking a parent item with nested pages opens a floating submenu popover beside the rail.
/// </summary>
public sealed partial class Sidebar : Component
{
    public sealed record SidebarSection(string Title, IReadOnlyList<BlockNavItem> Items);

    private readonly State<string> _workspace = new("acme");
    private readonly State<string> _activeId = new("dashboard");
    private readonly SidebarFold _fold = new();
    private readonly State<HashSet<string>> _expandedIds = new(new HashSet<string>(StringComparer.Ordinal) { "projects" });
    private readonly State<string?> _collapsedMenuId = new((string?)null);

    public IReadOnlyList<SelectOption> Workspaces { get; set; } =
    [
        new("acme", "Acme Studio", "Pro · 14 seats"),
        new("northstar", "Northstar Labs", "Enterprise · 48 seats"),
        new("sandbox", "Personal Sandbox", "Free · 1 seat"),
    ];

    public IReadOnlyList<SidebarSection> Sections { get; set; } = DefaultSections();
    /// <summary>Optional custom header node replacing the default workspace switcher.</summary>
    public Node? Header { get; set; }
    /// <summary>Optional collapsed-aware header renderer (<c>bool collapsed =&gt; Node?</c>) replacing the default workspace switcher.</summary>
    public Func<bool, Node?>? RenderHeader { get; set; }
    /// <summary>Optional custom footer node replacing the default user profile bar.</summary>
    public Node? Footer { get; set; }
    /// <summary>Optional collapsed-aware footer renderer (<c>bool collapsed =&gt; Node?</c>) replacing the default user profile bar.</summary>
    public Func<bool, Node?>? RenderFooter { get; set; }
    /// <summary>Whether to show the built-in collapse/expand toggle button in the top bar (default <c>true</c>).</summary>
    public bool ShowCollapseToggle { get; set; } = true;
    /// <summary>Optional controlled active navigation item id.</summary>
    public string? ActiveId { get; set; }
    /// <summary>Whether the <c>[</c> key folds and unfolds the sidebar. Turn it off when the app uses that key itself.</summary>
    public bool IsShortcutEnabled { get; set; } = true;
    public Action<string>? ItemSelected { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static IReadOnlyList<SidebarSection> DefaultSections() =>
    [
        new("Workspace",
        [
            new("dashboard", "Home", ArcIcons.House),
            new("inbox", "Inbox", ArcIcons.Inbox, "7"),
            new("projects", "Projects", ArcIcons.Folder, Children:
            [
                new("proj-arc", "Arc UI v2.4"),
                new("proj-api", "Edge API"),
                new("proj-mobile", "Mobile Sync"),
            ]),
            new("analytics", "Analytics", ArcIcons.ChartBar),
        ]),
        new("Organization",
        [
            new("team", "Team members", ArcIcons.Users, "14"),
            new("billing", "Billing", ArcIcons.CreditCard),
            new("developer", "Developer", ArcIcons.Terminal),
            new("settings", "Settings", ArcIcons.Settings),
        ]),
    ];

    protected override Node Build()
    {
        var root = Root;
        _fold.IsShortcutEnabled = IsShortcutEnabled;
        UseEffect(() => _fold.Attach(root), root);

        bool collapsed = _fold.Collapsed.Value;
        UseEffect(() =>
        {
            if (!collapsed && _collapsedMenuId.Peek() is not null)
            {
                _collapsedMenuId.Value = null;
            }
            return null;
        }, collapsed);

        string activeId = ActiveId ?? _activeId.Value;
        var expanded = _expandedIds.Value;
        string? collapsedMenuId = collapsed ? _collapsedMenuId.Value : null;

        Node headerBar = BuildHeader(collapsed);

        var navList = new NodeList();
        bool first = true;
        foreach (var section in Sections ?? Array.Empty<SidebarSection>())
        {
            navList.Add(SidebarParts.Heading(section.Title, collapsed, first));
            first = false;
            foreach (var item in section.Items)
            {
                navList.Add(RenderItem(item, activeId, collapsed, expanded, collapsedMenuId));
            }
        }

        Node? footerNode = BuildFooter(collapsed);

        var shellChildren = new NodeList
        {
            headerBar,
            new Div { Class = "flex flex-col gap-0.5 p-2 flex-1", Children = navList },
        };
        if (footerNode is not null)
        {
            shellChildren.Add(footerNode);
        }
        shellChildren.Add(new BlockAnnouncer { Message = "Selected navigation item: " + activeId });

        var shell = BlockParts.Shell(
            "arc-block-sidebar",
            Class,
            Rest,
            shellChildren,
            "w-64");
        shell.Ref = _fold.RootRef;
        shell.Style = _fold.RootStyle;
        shell.Attributes["data-state"] = collapsed ? "collapsed" : "expanded";
        return shell;
    }

    private Node BuildHeader(bool collapsed)
    {
        var topChildren = new NodeList(2);

        if (RenderHeader is not null)
        {
            if (RenderHeader(collapsed) is { } customRendered)
            {
                var slot = new Div { Class = "min-w-0 flex-1", Children = [customRendered] };
                slot.Attributes["data-slot"] = "arc-sidebar-header-content";
                topChildren.Add(slot);
            }
        }
        else if (Header is not null)
        {
            var customWrap = new Div
            {
                Class = BlockParts.Cn("arc-app-fold-fade min-w-0 flex-1 overflow-hidden", collapsed ? "opacity-0" : "opacity-100"),
                Children = [new Div { Class = "flex pr-2", Children = [Header] }],
            };
            customWrap.Attributes["aria-hidden"] = collapsed ? "true" : null;
            customWrap.Attributes["data-slot"] = "arc-sidebar-header-content";
            topChildren.Add(customWrap);
        }
        else
        {
            // The switcher clips away as the pane narrows; the toggle rides the right edge and lands on the rail's center.
            var switcher = new Div
            {
                Class = BlockParts.Cn("arc-app-fold-fade min-w-0 flex-1 overflow-hidden", collapsed ? "opacity-0" : "opacity-100"),
                Children =
                [
                    new Div
                    {
                        Class = "flex pr-2",
                        Children =
                        [
                            new ArcSelect
                            {
                                Options = Workspaces ?? Array.Empty<SelectOption>(),
                                Value = _workspace.Value,
                                ValueChanged = v => _workspace.Value = v,
                                Size = ControlSize.Small,
                                Disabled = collapsed,
                                Class = "flex-1 min-w-0",
                            },
                        ],
                    },
                ],
            };
            switcher.Attributes["aria-hidden"] = collapsed ? "true" : null;
            switcher.Attributes["data-slot"] = "arc-sidebar-header-content";
            topChildren.Add(switcher);
        }

        if (ShowCollapseToggle)
        {
            topChildren.Add(SidebarParts.Toggle(_fold, collapsed));
        }

        var topBar = new Div
        {
            Class = "flex items-center border-b border-border-subtle px-2.5 py-3",
            Children = topChildren,
        };
        topBar.Attributes["data-slot"] = "arc-sidebar-header";
        return topBar;
    }

    private Node? BuildFooter(bool collapsed)
    {
        if (RenderFooter is not null)
        {
            var rendered = RenderFooter(collapsed);
            if (rendered is null) return null;
            var wrap = new Div
            {
                Class = "border-t border-border-subtle",
                Children = [rendered],
            };
            wrap.Attributes["data-slot"] = "arc-sidebar-footer";
            return wrap;
        }

        if (Footer is not null)
        {
            var wrap = new Div
            {
                Class = "border-t border-border-subtle px-2.5 py-3",
                Children = [Footer],
            };
            wrap.Attributes["data-slot"] = "arc-sidebar-footer";
            return wrap;
        }

        var footer = new Div
        {
            Class = "flex items-center overflow-hidden border-t border-border-subtle bg-surface-muted/30 px-[15px] py-3",
            Children =
            [
                new Avatar { Name = "Maya Lin", Size = ControlSize.Small, Status = PresenceStatus.Online, Class = "shrink-0" },
                new Div
                {
                    Class = BlockParts.Cn("arc-app-fold-fade min-w-0 flex-1 overflow-hidden", collapsed ? "opacity-0" : "opacity-100"),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col pl-2.5",
                            Children =
                            [
                                new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText("Maya Lin")] },
                                new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText("maya@acme.dev")] },
                            ],
                        },
                    ],
                },
            ],
        };
        footer.Attributes["data-slot"] = "arc-sidebar-footer";
        return footer;
    }

    private Node RenderItem(BlockNavItem item, string activeId, bool collapsed, HashSet<string> expanded, string? collapsedMenuId)
    {
        bool active = string.Equals(item.Id, activeId, StringComparison.Ordinal);
        bool hasChildren = item.Children is { Count: > 0 };
        bool open = hasChildren && !collapsed && expanded.Contains(item.Id);
        bool flyoutOpen = hasChildren && collapsed && string.Equals(collapsedMenuId, item.Id, StringComparison.Ordinal);
        // While the selected page is folded away, its parent carries the highlight.
        bool holdsActive = !open && hasChildren && item.Children!.Any(c => string.Equals(c.Id, activeId, StringComparison.Ordinal));

        var row = SidebarParts.Row(
            item.Icon is null ? new Fragment() : SidebarParts.Icon(item.Icon, active || holdsActive),
            item.Label,
            item.Badge,
            active || holdsActive || flyoutOpen,
            active ? "page" : holdsActive ? "true" : "false",
            collapsed,
            () =>
            {
                if (hasChildren && collapsed)
                {
                    _collapsedMenuId.Value = string.Equals(_collapsedMenuId.Peek(), item.Id, StringComparison.Ordinal)
                        ? null
                        : item.Id;
                    return;
                }
                if (hasChildren && !collapsed)
                {
                    _expandedIds.Value = SidebarParts.Toggled(expanded, item.Id);
                }
                Select(item.Id);
            },
            hasChildren ? open : null);

        if (!hasChildren)
        {
            return row;
        }

        var pages = new NodeList();
        foreach (var child in item.Children!)
        {
            pages.Add(RenderChild(child, string.Equals(child.Id, activeId, StringComparison.Ordinal)));
        }

        var flyoutItems = new NodeList(item.Children!.Count + 1);
        flyoutItems.Add(new Div
        {
            Class = "px-2.5 py-1.5 text-[11px] font-semibold uppercase tracking-wide text-muted",
            Children = [new UIText(item.Label)],
        });
        foreach (var child in item.Children!)
        {
            var capturedChild = child;
            bool childActive = string.Equals(capturedChild.Id, activeId, StringComparison.Ordinal);
            flyoutItems.Add(RenderChild(
                capturedChild,
                childActive,
                onClick: () =>
                {
                    _collapsedMenuId.Value = null;
                    Select(capturedChild.Id);
                },
                paddingClass: "px-2.5"));
        }

        var contentAttrs = new AttributeDictionary
        {
            ["data-slot"] = "arc-sidebar-submenu-popover",
            ["data-parent-id"] = item.Id,
        };

        var groupBox = new Div
        {
            Class = "flex flex-col",
            Children =
            [
                new PopoverPrimitive.Anchor { AsChild = true, Children = [row] },
                new ArcSpringDisclosure
                {
                    IsOpen = open,
                    Spring = ArcSpring.Quick,
                    Children = [new Div { Class = "flex flex-col gap-0.5 pt-0.5", Children = pages }],
                },
            ],
        };
        groupBox.Attributes["data-sidebar-group-id"] = item.Id;

        return new PopoverPrimitive.Root
        {
            Open = flyoutOpen,
            OnOpenChange = nextOpen =>
            {
                if (nextOpen && collapsed)
                {
                    _collapsedMenuId.Value = item.Id;
                }
                else if (!nextOpen && string.Equals(_collapsedMenuId.Peek(), item.Id, StringComparison.Ordinal))
                {
                    _collapsedMenuId.Value = null;
                }
            },
            Children =
            [
                groupBox,
                new PopoverPrimitive.Portal
                {
                    Children =
                    [
                        new PopoverPrimitive.Content
                        {
                            Side = Side.Right,
                            Align = PopperAlign.Start,
                            SideOffset = 8,
                            Class = "z-50 min-w-[180px] rounded-panel border border-border bg-surface-raised p-1.5 text-foreground shadow-floating outline-none animate-arc-menu-in",
                            Attributes = contentAttrs,
                            OnInteractOutside = e =>
                            {
                                for (var el = e.Target; el is not null; el = el.Parent)
                                {
                                    if (string.Equals(el.GetAttribute("data-sidebar-group-id"), item.Id, StringComparison.Ordinal))
                                    {
                                        e.PreventDefault();
                                        break;
                                    }
                                }
                            },
                            Children = [new Div { Class = "flex flex-col gap-0.5", Children = flyoutItems }],
                        },
                    ],
                },
            ],
        };
    }

    private Node RenderChild(BlockNavItem item, bool active, Action? onClick = null, string paddingClass = "pl-[41px] pr-[15px]")
    {
        var children = new NodeList
        {
            new Span { Class = "min-w-0 flex-1 truncate text-left", Children = [new UIText(item.Label)] },
        };
        if (!string.IsNullOrEmpty(item.Badge))
        {
            children.Add(new Span
            {
                Class = "shrink-0 rounded-pill bg-surface-muted px-1.5 py-0.5 text-[11px] font-semibold tabular-nums text-secondary",
                Children = [new UIText(item.Badge)],
            });
        }
        return SidebarParts.RowButton(children, active, active ? "page" : "false", onClick ?? (() => Select(item.Id)), paddingClass);
    }

    private void Select(string id)
    {
        if (ActiveId is null)
        {
            _activeId.Value = id;
        }
        ItemSelected?.Invoke(id);
    }
}
