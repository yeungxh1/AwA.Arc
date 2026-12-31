using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Ribbon;

/// <summary>
/// A labelled group of commands on a <see cref="RibbonTab"/> (e.g. Clipboard, Font, Alignment).
/// <para>
/// Commands pack into vertical columns via <see cref="RibbonGroupLayout"/>: Large commands and <see cref="RibbonSeparator"/>s
/// take full-height columns while Medium and Small commands stack 2 or 3 high. When <see cref="Variant"/> reaches
/// <see cref="RibbonGroupVariant.Collapsed"/>, the group becomes a single dropdown button whose popup reveals the full group.
/// </para>
/// </summary>
public sealed partial class RibbonGroup : Component
{
    private readonly ControllableState<bool> _dropDownOpen = new();

    /// <summary>Unique identifier of this group.</summary>
    public string Id { get; set; } = "";

    /// <summary>Group title shown in the bottom footer row and on the collapsed dropdown button.</summary>
    public string Header { get; set; } = "";

    /// <summary>Optional icon displayed when the group collapses into a single dropdown button (defaults to ellipsis).</summary>
    public SvgDocument? Icon { get; set; }

    /// <summary>
    /// Adaptive shrink priority: higher values shrink before lower values.
    /// Groups with equal priority (default <c>0</c>) step down in turns from right to left.
    /// </summary>
    public int CollapsePriority { get; set; }

    /// <summary>Whether the group may enter <see cref="RibbonGroupVariant.Collapsed"/> as the final shrink step (default <c>true</c>).</summary>
    public bool CanCollapse { get; set; } = true;

    /// <summary>Optional callback for the small bottom-right dialog launcher button (button is shown when non-null).</summary>
    public Action? DialogLauncherCallback { get; set; }

    /// <summary>Optional Office-style KeyTip badge displayed on the group's dialog launcher button.</summary>
    public string? DialogLauncherKeyTip { get; set; }

    /// <summary>Ordered command descriptors rendered inside this group.</summary>
    public IReadOnlyList<RibbonCommandItem> Items { get; set; } = Array.Empty<RibbonCommandItem>();

    /// <summary>Active adaptive layout variant computed by <see cref="RibbonResponsiveLayout"/>.</summary>
    public RibbonGroupVariant Variant { get; set; } = RibbonGroupVariant.Large;

    /// <summary>True when <see cref="Variant"/> is <see cref="RibbonGroupVariant.Collapsed"/>.</summary>
    public bool IsCollapsed => Variant == RibbonGroupVariant.Collapsed;

    /// <summary>Optional controlled open state for the collapsed group's dropdown popup.</summary>
    public bool? IsDropDownOpen { get; set; }

    /// <summary>Callback invoked whenever the collapsed dropdown popup opens or closes.</summary>
    public Action<bool>? OnDropDownOpenChange { get; set; }

    /// <summary>Optional callback bubbling command invocations up to the owning <see cref="Ribbon"/>.</summary>
    public Action<RibbonItemInvokedEventArgs>? OnItemInvoked { get; set; }

    /// <summary>Optional callback invoked to pin or unpin a command on the Quick Access Toolbar.</summary>
    public Action<string>? OnToggleQuickAccessPin { get; set; }

    /// <summary>Optional predicate indicating whether a command key is currently pinned to Quick Access.</summary>
    public Func<string, bool>? IsPinnedToQuickAccess { get; set; }

    /// <summary>Shows <see cref="RibbonCommandItem.KeyTip"/> badges when <c>true</c>.</summary>
    public bool ShowKeyTips { get; set; }

    /// <summary>Active KeyTip prefix used to filter and highlight matching KeyTip badges.</summary>
    public string? KeyTipPrefix { get; set; }

    /// <summary>Draws a subtle trailing vertical divider between groups (default <c>true</c>).</summary>
    public bool ShowTrailingDivider { get; set; } = true;

    /// <summary>Optional layout metrics used for column packing.</summary>
    public RibbonLayoutMetrics? LayoutMetrics { get; set; }

    /// <summary>Additional Tailwind classes merged onto the group root.</summary>
    public string? Class { get; set; }

    /// <summary>Extra attributes forwarded to the group root.</summary>
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool collapsed = IsCollapsed;
        bool open = _dropDownOpen.Sync(IsDropDownOpen, false, OnDropDownOpenChange) && collapsed;

        UseEffect(() =>
        {
            if (!collapsed && IsDropDownOpen is null)
            {
                _dropDownOpen.Set(false);
            }
            return null;
        }, collapsed);

        if (!collapsed)
        {
            return BuildExpandedGroup(
                variant: Variant,
                invocationSource: "ribbon",
                showDivider: ShowTrailingDivider,
                isPopupSurface: false);
        }

        // Collapsed form: single Large-height button with group icon + title + chevron that opens a popup with full commands
        var iconDoc = Icon ?? ArcIcons.Ellipsis;
        var collapsedButton = new UIButton
        {
            Class = ArcRibbonParts.Cn(
                "relative inline-flex h-[94px] min-w-[58px] max-w-[92px] flex-col items-center justify-center gap-1.5 rounded-control border px-2 py-1.5 text-foreground transition-colors outline-none select-none cursor-pointer " +
                "focus-visible:ring-2 focus-visible:ring-focus-ring",
                open
                    ? "border-border bg-surface-muted"
                    : "border-transparent bg-transparent hover:border-border-subtle hover:bg-surface-muted/90"),
            Children =
            [
                new Span
                {
                    Class = "inline-flex size-8 items-center justify-center rounded-control border border-border-subtle bg-surface-muted/60 text-foreground",
                    Children = [ArcRibbonParts.Glyph(iconDoc, "size-4 pointer-events-none")],
                },
                new Span
                {
                    Class = "inline-flex max-w-full items-center justify-center gap-0.5",
                    Children =
                    [
                        new UIText(Header)
                        {
                            Class = "truncate text-center text-[11px] font-medium leading-tight text-foreground",
                        },
                        ArcRibbonParts.Glyph(
                            ArcIcons.ChevronDown,
                            ArcRibbonParts.Cn("size-3 shrink-0 text-muted arc-ribbon-chevron", open ? "rotate-180 text-foreground" : null)),
                    ],
                },
            ],
        };
        collapsedButton.Attributes["type"] = "button";
        collapsedButton.Attributes["aria-label"] = string.IsNullOrEmpty(Header) ? "Group commands" : Header;
        collapsedButton.Attributes["aria-haspopup"] = "true";
        collapsedButton.Attributes["aria-expanded"] = open ? "true" : "false";
        collapsedButton.Attributes["data-slot"] = "arc-ribbon-group-collapsed-trigger";
        collapsedButton.Attributes["data-state"] = open ? "open" : "closed";

        var hostChildren = new NodeList(2)
        {
            new PopoverPrimitive.Trigger
            {
                AsChild = true,
                Children = [collapsedButton],
            },
        };
        if (ShowTrailingDivider)
        {
            hostChildren.Add(BuildTrailingDivider());
        }

        var collapsedHost = ArcRibbonParts.Style(
            new Div
            {
                Role = Role.Group,
                Children = hostChildren,
            },
            "arc-ribbon-group",
            "relative inline-flex shrink-0 items-stretch",
            Class,
            Rest);
        collapsedHost.Attributes["data-group-id"] = Id;
        collapsedHost.Attributes["data-variant"] = "collapsed";
        collapsedHost.Attributes["data-state"] = open ? "open" : "closed";
        if (!string.IsNullOrEmpty(Header)) collapsedHost.Attributes["aria-label"] = Header;

        var popupAttrs = ArcRibbonParts.AttributesFor(
            "arc-ribbon-group-popup",
            ArcRibbonParts.PopupSurfaceClass,
            null,
            null);
        popupAttrs["data-group-id"] = Id;

        return new PopoverPrimitive.Root
        {
            Open = open,
            OnOpenChange = next => _dropDownOpen.Set(next),
            Children =
            [
                collapsedHost,
                new PopoverPrimitive.Portal
                {
                    Children =
                    [
                        new PopoverPrimitive.Content
                        {
                            Side = Side.Bottom,
                            Align = PopperAlign.Start,
                            SideOffset = 6f,
                            CollisionPadding = 10f,
                            Attributes = popupAttrs,
                            Children =
                            [
                                BuildExpandedGroup(
                                    variant: RibbonGroupVariant.Large,
                                    invocationSource: "group-dropdown",
                                    showDivider: false,
                                    isPopupSurface: true),
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private Node BuildExpandedGroup(
        RibbonGroupVariant variant,
        string invocationSource,
        bool showDivider,
        bool isPopupSurface)
    {
        var items = Items ?? Array.Empty<RibbonCommandItem>();
        var plan = RibbonGroupLayout.BuildColumns(items, variant, LayoutMetrics);

        var columnNodes = new NodeList(plan.Columns.Count);
        for (int c = 0; c < plan.Columns.Count; c++)
        {
            var col = plan.Columns[c];
            if (col.IsFullHeight && col.Slots.Count == 1)
            {
                var slot = col.Slots[0];
                columnNodes.Add(BuildCommandNode(slot.Item, slot.EffectiveSize, slot.ItemIndex, invocationSource, closeGroupPopup: isPopupSurface));
                continue;
            }

            var stackChildren = new NodeList(col.Slots.Count);
            for (int s = 0; s < col.Slots.Count; s++)
            {
                var slot = col.Slots[s];
                stackChildren.Add(BuildCommandNode(slot.Item, slot.EffectiveSize, slot.ItemIndex, invocationSource, closeGroupPopup: isPopupSurface));
            }

            var colNode = new Div
            {
                Key = "col-" + c.ToString(CultureInfo.InvariantCulture),
                Class = "flex h-[74px] flex-col items-stretch justify-between gap-0.5",
                Children = stackChildren,
            };
            colNode.Attributes["data-slot"] = "arc-ribbon-column";
            colNode.Attributes["data-column-index"] = c.ToString(CultureInfo.InvariantCulture);
            columnNodes.Add(colNode);
        }

        var itemsRow = new Div
        {
            Class = "flex h-[76px] items-stretch gap-1",
            Children = columnNodes,
        };
        itemsRow.Attributes["data-slot"] = "arc-ribbon-group-items";

        var headerRowChildren = new NodeList(2)
        {
            new Span(Header)
            {
                Class = "flex-1 truncate text-center text-[11px] font-medium leading-none text-muted select-none",
            },
        };

        if (DialogLauncherCallback is not null)
        {
            var launcherContent = new NodeList(2)
            {
                ArcRibbonParts.Glyph(ArcIcons.ArrowUpRight, "size-3 pointer-events-none"),
            };
            if (ShowKeyTips && ArcRibbonParts.ShouldShowKeyTip(DialogLauncherKeyTip, KeyTipPrefix))
            {
                launcherContent.Add(ArcRibbonParts.BuildKeyTipBadge(DialogLauncherKeyTip!, KeyTipPrefix));
            }

            var launcherBtn = new UIButton
            {
                Class = "relative inline-flex size-4 shrink-0 items-center justify-center rounded-[4px] border-0 bg-transparent text-muted hover:bg-surface-muted hover:text-foreground transition-colors outline-none cursor-pointer focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = e =>
                {
                    if (e.DefaultPrevented) return;
                    if (isPopupSurface) _dropDownOpen.Set(false);
                    DialogLauncherCallback.Invoke();
                },
                Children = launcherContent,
            };
            launcherBtn.Attributes["type"] = "button";
            launcherBtn.Attributes["aria-label"] = string.IsNullOrEmpty(Header) ? "Group options" : Header + " options";
            launcherBtn.Attributes["data-slot"] = "arc-ribbon-group-launcher";
            if (!string.IsNullOrEmpty(DialogLauncherKeyTip))
            {
                launcherBtn.Attributes["data-keytip"] = DialogLauncherKeyTip;
            }
            headerRowChildren.Add(ArcRibbonParts.WrapTooltip(
                launcherBtn,
                string.IsNullOrEmpty(Header) ? "More options" : Header + " settings"));
        }

        var headerRow = new Div
        {
            Class = "flex h-[18px] items-center justify-center gap-1 px-1 pt-0.5",
            Children = headerRowChildren,
        };
        headerRow.Attributes["data-slot"] = "arc-ribbon-group-header";

        var body = new Div
        {
            Class = "flex flex-col justify-between px-1.5 py-0.5",
            Children = [itemsRow, headerRow],
        };

        var rootChildren = new NodeList(2) { body };
        if (showDivider)
        {
            rootChildren.Add(BuildTrailingDivider());
        }

        var groupNode = ArcRibbonParts.Style(
            new Div
            {
                Role = Role.Group,
                Children = rootChildren,
            },
            isPopupSurface ? "arc-ribbon-group-popup-body" : "arc-ribbon-group",
            "inline-flex shrink-0 items-stretch",
            isPopupSurface ? null : Class,
            isPopupSurface ? null : Rest);

        groupNode.Attributes["data-group-id"] = Id;
        groupNode.Attributes["data-variant"] = variant.ToString().ToLowerInvariant();
        if (!string.IsNullOrEmpty(Header)) groupNode.Attributes["aria-label"] = Header;
        return groupNode;
    }

    private Node BuildCommandNode(
        RibbonCommandItem item,
        RibbonItemSize effectiveSize,
        int index,
        string invocationSource,
        bool closeGroupPopup)
    {
        string key = string.IsNullOrEmpty(item.Id)
            ? "cmd-" + index.ToString(CultureInfo.InvariantCulture)
            : item.Id;

        if (item.CustomContent is not null)
        {
            return new Div
            {
                Key = key,
                Class = "inline-flex items-center",
                Children = [item.CustomContent],
            };
        }

        if (item.Kind == RibbonCommandKind.Separator)
        {
            return new RibbonSeparator { Key = key };
        }

        string qaKey = item.EffectiveQuickAccessKey;
        bool isPinned = !string.IsNullOrEmpty(qaKey) && IsPinnedToQuickAccess?.Invoke(qaKey) == true;

        Action<RibbonItemInvokedEventArgs> handleInvoked = args =>
        {
            if (closeGroupPopup && item.Kind != RibbonCommandKind.Toggle)
            {
                _dropDownOpen.Set(false);
            }
            OnItemInvoked?.Invoke(args);
        };

        bool showCmdKeyTip = ShowKeyTips && ArcRibbonParts.ShouldShowKeyTip(item.KeyTip, KeyTipPrefix);

        return item.Kind switch
        {
            RibbonCommandKind.Toggle => new RibbonToggleButton
            {
                Key = key,
                Id = item.Id,
                Label = item.Label,
                Icon = item.Icon,
                Size = item.Size,
                MinSize = item.MinSize,
                EffectiveSize = effectiveSize,
                Tooltip = item.Tooltip,
                Description = item.Description,
                KeyTip = item.KeyTip,
                Shortcut = item.Shortcut,
                IsEnabled = item.IsEnabled,
                IsChecked = item.IsChecked,
                OnCheckedChange = item.ChangeChecked,
                OnClick = item.OnClick,
                CanPinToQuickAccess = item.CanPinToQuickAccess,
                QuickAccessKey = item.QuickAccessKey,
                ShowKeyTip = showCmdKeyTip,
                KeyTipPrefix = KeyTipPrefix,
                IsPinnedToQuickAccess = isPinned,
                OnToggleQuickAccessPin = OnToggleQuickAccessPin,
                OnInvoked = handleInvoked,
                SourceCommand = item,
                InvocationSource = invocationSource,
            },

            RibbonCommandKind.DropDown => new RibbonDropDownButton
            {
                Key = key,
                Id = item.Id,
                Label = item.Label,
                Icon = item.Icon,
                Size = item.Size,
                MinSize = item.MinSize,
                EffectiveSize = effectiveSize,
                Tooltip = item.Tooltip,
                Description = item.Description,
                KeyTip = item.KeyTip,
                Shortcut = item.Shortcut,
                IsEnabled = item.IsEnabled,
                OnClick = item.OnClick,
                MenuItems = item.MenuItems ?? Array.Empty<RibbonMenuItem>(),
                OnSelectItem = item.OnSelectItem,
                CanPinToQuickAccess = item.CanPinToQuickAccess,
                QuickAccessKey = item.QuickAccessKey,
                ShowKeyTip = showCmdKeyTip,
                KeyTipPrefix = KeyTipPrefix,
                IsPinnedToQuickAccess = isPinned,
                OnToggleQuickAccessPin = OnToggleQuickAccessPin,
                OnInvoked = handleInvoked,
                SourceCommand = item,
                InvocationSource = invocationSource,
            },

            RibbonCommandKind.Split => new RibbonSplitButton
            {
                Key = key,
                Id = item.Id,
                Label = item.Label,
                Icon = item.Icon,
                Size = item.Size,
                MinSize = item.MinSize,
                EffectiveSize = effectiveSize,
                Tooltip = item.Tooltip,
                Description = item.Description,
                KeyTip = item.KeyTip,
                Shortcut = item.Shortcut,
                IsEnabled = item.IsEnabled,
                OnClick = item.OnClick,
                MenuItems = item.MenuItems ?? Array.Empty<RibbonMenuItem>(),
                OnSelectItem = item.OnSelectItem,
                CanPinToQuickAccess = item.CanPinToQuickAccess,
                QuickAccessKey = item.QuickAccessKey,
                ShowKeyTip = showCmdKeyTip,
                KeyTipPrefix = KeyTipPrefix,
                IsPinnedToQuickAccess = isPinned,
                OnToggleQuickAccessPin = OnToggleQuickAccessPin,
                OnInvoked = handleInvoked,
                SourceCommand = item,
                InvocationSource = invocationSource,
            },

            _ => new RibbonButton
            {
                Key = key,
                Id = item.Id,
                Label = item.Label,
                Icon = item.Icon,
                Size = item.Size,
                MinSize = item.MinSize,
                EffectiveSize = effectiveSize,
                Tooltip = item.Tooltip,
                Description = item.Description,
                KeyTip = item.KeyTip,
                Shortcut = item.Shortcut,
                IsEnabled = item.IsEnabled,
                OnClick = item.OnClick,
                CanPinToQuickAccess = item.CanPinToQuickAccess,
                QuickAccessKey = item.QuickAccessKey,
                ShowKeyTip = showCmdKeyTip,
                KeyTipPrefix = KeyTipPrefix,
                IsPinnedToQuickAccess = isPinned,
                OnToggleQuickAccessPin = OnToggleQuickAccessPin,
                OnInvoked = handleInvoked,
                SourceCommand = item,
                InvocationSource = invocationSource,
            },
        };
    }

    private static Node BuildTrailingDivider()
    {
        var sep = new Div
        {
            Role = Role.Separator,
            Class = "ml-1 my-2 w-px self-stretch shrink-0 bg-border-subtle",
        };
        sep.Attributes["aria-orientation"] = "vertical";
        sep.Attributes["data-slot"] = "arc-ribbon-group-divider";
        return sep;
    }
}
