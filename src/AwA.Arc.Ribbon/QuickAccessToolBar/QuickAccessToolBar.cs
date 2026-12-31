using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Ribbon;

/// <summary>
/// Compact toolbar of pinned commands that stays visible regardless of the active <see cref="RibbonTab"/>.
/// Supports static commands, pinned command IDs, pin/unpin APIs, and a customization menu popup to toggle
/// pinned commands and move the toolbar above or below the ribbon.
/// </summary>
public sealed partial class QuickAccessToolBar : Component
{
    private readonly State<IReadOnlyList<string>?> _localPinned = new((IReadOnlyList<string>?)null);
    private readonly State<RibbonQuickAccessPlacement?> _localPlacement = new((RibbonQuickAccessPlacement?)null);
    private readonly State<bool> _customizeOpen = new(false);

    /// <summary>Controlled list of pinned command IDs / Quick Access keys.</summary>
    public IReadOnlyList<string>? PinnedCommandIds { get; set; }

    /// <summary>Initial uncontrolled pinned command IDs.</summary>
    public IReadOnlyList<string>? DefaultPinnedCommandIds { get; set; }

    /// <summary>Catalog of commands available to resolve pinned IDs and display in the customization menu.</summary>
    public IReadOnlyList<RibbonCommandItem> AvailableCommands { get; set; } = Array.Empty<RibbonCommandItem>();

    /// <summary>Toolbar's own always-visible commands rendered before pinned commands.</summary>
    public IReadOnlyList<RibbonCommandItem> StaticItems { get; set; } = Array.Empty<RibbonCommandItem>();

    /// <summary>Controlled placement relative to the ribbon (<see cref="RibbonQuickAccessPlacement.Above"/> or <see cref="RibbonQuickAccessPlacement.Below"/>).</summary>
    public RibbonQuickAccessPlacement? Placement { get; set; }

    /// <summary>Initial uncontrolled placement (default <see cref="RibbonQuickAccessPlacement.Above"/>).</summary>
    public RibbonQuickAccessPlacement DefaultPlacement { get; set; } = RibbonQuickAccessPlacement.Above;

    /// <summary>Shows the customization chevron button at the trailing end of the toolbar (default <c>true</c>).</summary>
    public bool IsCustomizeButtonVisible { get; set; } = true;

    /// <summary>Invoked whenever the pinned command ID list changes.</summary>
    public Action<IReadOnlyList<string>>? OnPinnedCommandIdsChange { get; set; }

    /// <summary>Invoked whenever the user switches placement between Above and Below the ribbon.</summary>
    public Action<RibbonQuickAccessPlacement>? OnPlacementChange { get; set; }

    /// <summary>Invoked whenever a command on the Quick Access Toolbar is activated.</summary>
    public Action<RibbonItemInvokedEventArgs>? OnItemInvoked { get; set; }

    /// <summary>Additional Tailwind classes merged onto the toolbar root.</summary>
    public string? Class { get; set; }

    /// <summary>Extra attributes forwarded to the toolbar root.</summary>
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Returns a new list with <paramref name="commandId"/> pinned at the end if not already present.</summary>
    public static IReadOnlyList<string> PinCommand(IReadOnlyList<string>? currentIds, string commandId)
    {
        if (string.IsNullOrWhiteSpace(commandId))
        {
            return currentIds ?? Array.Empty<string>();
        }

        var list = currentIds is { Count: > 0 } ? new List<string>(currentIds) : new List<string>(1);
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i], commandId, StringComparison.Ordinal))
            {
                return list;
            }
        }
        list.Add(commandId);
        return list;
    }

    /// <summary>Returns a new list with <paramref name="commandId"/> removed if present.</summary>
    public static IReadOnlyList<string> UnpinCommand(IReadOnlyList<string>? currentIds, string commandId)
    {
        if (currentIds is not { Count: > 0 } || string.IsNullOrWhiteSpace(commandId))
        {
            return currentIds ?? Array.Empty<string>();
        }

        var list = new List<string>(currentIds.Count);
        for (int i = 0; i < currentIds.Count; i++)
        {
            if (!string.Equals(currentIds[i], commandId, StringComparison.Ordinal))
            {
                list.Add(currentIds[i]);
            }
        }
        return list;
    }

    /// <summary>Toggles <paramref name="commandId"/> in <paramref name="currentIds"/> and returns the updated list.</summary>
    public static IReadOnlyList<string> TogglePinnedCommand(IReadOnlyList<string>? currentIds, string commandId)
        => IsPinned(currentIds, commandId)
            ? UnpinCommand(currentIds, commandId)
            : PinCommand(currentIds, commandId);

    /// <summary>Returns <c>true</c> if <paramref name="commandId"/> is present in <paramref name="currentIds"/>.</summary>
    public static bool IsPinned(IReadOnlyList<string>? currentIds, string commandId)
    {
        if (currentIds is null || string.IsNullOrWhiteSpace(commandId))
        {
            return false;
        }

        for (int i = 0; i < currentIds.Count; i++)
        {
            if (string.Equals(currentIds[i], commandId, StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Pins <paramref name="commandId"/> to this toolbar.</summary>
    public void Pin(string commandId)
    {
        var current = CurrentPinnedIds();
        var next = PinCommand(current, commandId);
        CommitPinned(next);
    }

    /// <summary>Unpins <paramref name="commandId"/> from this toolbar.</summary>
    public void Unpin(string commandId)
    {
        var current = CurrentPinnedIds();
        var next = UnpinCommand(current, commandId);
        CommitPinned(next);
    }

    /// <summary>Toggles whether <paramref name="commandId"/> is pinned to this toolbar.</summary>
    public void TogglePin(string commandId)
    {
        var current = CurrentPinnedIds();
        var next = TogglePinnedCommand(current, commandId);
        CommitPinned(next);
    }

    /// <summary>Currently effective pinned command IDs (controlled or local).</summary>
    public IReadOnlyList<string> EffectivePinnedCommandIds => CurrentPinnedIds();

    /// <summary>Currently effective toolbar placement (controlled or local).</summary>
    public RibbonQuickAccessPlacement EffectivePlacement => Placement ?? _localPlacement.Peek() ?? DefaultPlacement;

    /// <summary>Updates the toolbar placement (<see cref="RibbonQuickAccessPlacement.Above"/> or <see cref="RibbonQuickAccessPlacement.Below"/>).</summary>
    public void SetPlacement(RibbonQuickAccessPlacement next)
    {
        if (Placement is null)
        {
            _localPlacement.Value = next;
        }
        OnPlacementChange?.Invoke(next);
    }

    private IReadOnlyList<string> CurrentPinnedIds()
    {
        if (PinnedCommandIds is not null)
        {
            return PinnedCommandIds;
        }
        return _localPinned.Peek() ?? DefaultPinnedCommandIds ?? Array.Empty<string>();
    }

    private void CommitPinned(IReadOnlyList<string> next)
    {
        if (PinnedCommandIds is null)
        {
            _localPinned.Value = next;
        }
        OnPinnedCommandIdsChange?.Invoke(next);
    }

    protected override Node Build()
    {
        IReadOnlyList<string> pinnedIds = PinnedCommandIds
            ?? _localPinned.Value
            ?? DefaultPinnedCommandIds
            ?? Array.Empty<string>();
        RibbonQuickAccessPlacement placement = Placement ?? _localPlacement.Value ?? DefaultPlacement;
        bool customizeOpen = _customizeOpen.Value;

        var available = AvailableCommands ?? Array.Empty<RibbonCommandItem>();
        var staticItems = StaticItems ?? Array.Empty<RibbonCommandItem>();

        var lookup = new Dictionary<string, RibbonCommandItem>(StringComparer.Ordinal);
        for (int i = 0; i < available.Count; i++)
        {
            var cmd = available[i];
            if (cmd.Kind == RibbonCommandKind.Separator) continue;
            string key = cmd.EffectiveQuickAccessKey;
            if (!string.IsNullOrEmpty(key) && !lookup.ContainsKey(key))
            {
                lookup[key] = cmd;
            }
        }

        var rowChildren = new NodeList(staticItems.Count + pinnedIds.Count + 2);

        for (int i = 0; i < staticItems.Count; i++)
        {
            var item = staticItems[i];
            if (!item.IsVisible || item.Kind == RibbonCommandKind.Separator) continue;
            rowChildren.Add(BuildCompactCommand(
                item,
                key: "qat-static-" + (string.IsNullOrEmpty(item.Id) ? i.ToString(CultureInfo.InvariantCulture) : item.Id),
                allowUnpin: false));
        }

        for (int i = 0; i < pinnedIds.Count; i++)
        {
            string id = pinnedIds[i];
            if (!lookup.TryGetValue(id, out var cmd) || !cmd.IsVisible)
            {
                continue;
            }

            rowChildren.Add(BuildCompactCommand(
                cmd,
                key: "qat-pin-" + id,
                allowUnpin: true));
        }

        if (IsCustomizeButtonVisible)
        {
            rowChildren.Add(BuildCustomizeMenu(available, pinnedIds, placement, customizeOpen));
        }

        var toolbar = ArcRibbonParts.Style(
            new Div
            {
                Role = Role.Toolbar,
                Children = rowChildren,
            },
            "arc-ribbon-qat",
            "inline-flex min-h-[28px] items-center gap-0.5 px-1.5 py-0.5",
            Class,
            Rest);
        toolbar.Attributes["aria-label"] = "Quick Access Toolbar";
        toolbar.Attributes["data-placement"] = placement == RibbonQuickAccessPlacement.Below ? "below" : "above";
        return toolbar;
    }

    private Node BuildCompactCommand(RibbonCommandItem item, string key, bool allowUnpin)
    {
        Action<string>? onTogglePin = allowUnpin ? TogglePin : null;

        return item.Kind switch
        {
            RibbonCommandKind.Toggle => new RibbonToggleButton
            {
                Key = key,
                Id = item.Id,
                Label = item.Label,
                Icon = item.Icon,
                Size = RibbonItemSize.Small,
                MinSize = RibbonItemSize.Small,
                EffectiveSize = RibbonItemSize.Small,
                Tooltip = item.Tooltip,
                Description = item.Description,
                Shortcut = item.Shortcut,
                IsEnabled = item.IsEnabled,
                IsChecked = item.IsChecked,
                OnCheckedChange = item.ChangeChecked,
                OnClick = item.OnClick,
                CanPinToQuickAccess = allowUnpin,
                QuickAccessKey = item.QuickAccessKey,
                IsPinnedToQuickAccess = allowUnpin,
                OnToggleQuickAccessPin = onTogglePin,
                OnInvoked = OnItemInvoked,
                SourceCommand = item,
                InvocationSource = "quick-access",
            },

            RibbonCommandKind.DropDown => new RibbonDropDownButton
            {
                Key = key,
                Id = item.Id,
                Label = item.Label,
                Icon = item.Icon,
                Size = RibbonItemSize.Small,
                MinSize = RibbonItemSize.Small,
                EffectiveSize = RibbonItemSize.Small,
                Tooltip = item.Tooltip,
                Description = item.Description,
                Shortcut = item.Shortcut,
                IsEnabled = item.IsEnabled,
                OnClick = item.OnClick,
                MenuItems = item.MenuItems ?? Array.Empty<RibbonMenuItem>(),
                OnSelectItem = item.OnSelectItem,
                CanPinToQuickAccess = allowUnpin,
                QuickAccessKey = item.QuickAccessKey,
                IsPinnedToQuickAccess = allowUnpin,
                OnToggleQuickAccessPin = onTogglePin,
                OnInvoked = OnItemInvoked,
                SourceCommand = item,
                InvocationSource = "quick-access",
            },

            RibbonCommandKind.Split => new RibbonSplitButton
            {
                Key = key,
                Id = item.Id,
                Label = item.Label,
                Icon = item.Icon,
                Size = RibbonItemSize.Small,
                MinSize = RibbonItemSize.Small,
                EffectiveSize = RibbonItemSize.Small,
                Tooltip = item.Tooltip,
                Description = item.Description,
                Shortcut = item.Shortcut,
                IsEnabled = item.IsEnabled,
                OnClick = item.OnClick,
                MenuItems = item.MenuItems ?? Array.Empty<RibbonMenuItem>(),
                OnSelectItem = item.OnSelectItem,
                CanPinToQuickAccess = allowUnpin,
                QuickAccessKey = item.QuickAccessKey,
                IsPinnedToQuickAccess = allowUnpin,
                OnToggleQuickAccessPin = onTogglePin,
                OnInvoked = OnItemInvoked,
                SourceCommand = item,
                InvocationSource = "quick-access",
            },

            _ => new RibbonButton
            {
                Key = key,
                Id = item.Id,
                Label = item.Label,
                Icon = item.Icon,
                Size = RibbonItemSize.Small,
                MinSize = RibbonItemSize.Small,
                EffectiveSize = RibbonItemSize.Small,
                Tooltip = item.Tooltip,
                Description = item.Description,
                Shortcut = item.Shortcut,
                IsEnabled = item.IsEnabled,
                OnClick = item.OnClick,
                CanPinToQuickAccess = allowUnpin,
                QuickAccessKey = item.QuickAccessKey,
                IsPinnedToQuickAccess = allowUnpin,
                OnToggleQuickAccessPin = onTogglePin,
                OnInvoked = OnItemInvoked,
                SourceCommand = item,
                InvocationSource = "quick-access",
            },
        };
    }

    private Node BuildCustomizeMenu(
        IReadOnlyList<RibbonCommandItem> available,
        IReadOnlyList<string> pinnedIds,
        RibbonQuickAccessPlacement placement,
        bool open)
    {
        var customizeBtn = new UIButton
        {
            Class = ArcRibbonParts.Cn(
                "inline-flex h-[24px] w-[22px] items-center justify-center rounded-control border text-muted transition-colors outline-none cursor-pointer " +
                "hover:bg-surface-muted hover:text-foreground focus-visible:ring-2 focus-visible:ring-focus-ring",
                open ? "border-border bg-surface-muted text-foreground" : "border-transparent bg-transparent"),
            Children =
            [
                ArcRibbonParts.Glyph(
                    ArcIcons.ChevronDown,
                    ArcRibbonParts.Cn("size-3.5 pointer-events-none arc-ribbon-chevron", open ? "rotate-180" : null)),
            ],
        };
        customizeBtn.Attributes["type"] = "button";
        customizeBtn.Attributes["aria-label"] = "Customize Quick Access Toolbar";
        customizeBtn.Attributes["aria-haspopup"] = "menu";
        customizeBtn.Attributes["aria-expanded"] = open ? "true" : "false";
        customizeBtn.Attributes["data-slot"] = "arc-ribbon-qat-customize";

        var menuChildren = new NodeList
        {
            new Div
            {
                Key = "qat-menu-header",
                Class = "px-2.5 py-1 text-[11px] font-semibold tracking-wide text-muted select-none",
                Children = [new UIText("Customize Quick Access Toolbar")],
            },
        };

        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < available.Count; i++)
        {
            var cmd = available[i];
            if (!cmd.CanPinToQuickAccess || cmd.Kind == RibbonCommandKind.Separator)
            {
                continue;
            }
            string key = cmd.EffectiveQuickAccessKey;
            if (string.IsNullOrEmpty(key) || !seen.Add(key))
            {
                continue;
            }

            bool pinned = IsPinned(pinnedIds, key);
            string capturedKey = key;
            var checkIcon = pinned
                ? (Node)ArcRibbonParts.Glyph(ArcIcons.Check, "size-3.5 shrink-0 text-accent pointer-events-none")
                : new Span { Class = "size-3.5 shrink-0" };

            var rowChildren = new NodeList(3) { checkIcon };
            if (cmd.Icon is not null)
            {
                rowChildren.Add(ArcRibbonParts.Glyph(cmd.Icon, "size-3.5 shrink-0 text-secondary pointer-events-none"));
            }
            rowChildren.Add(new UIText(string.IsNullOrEmpty(cmd.Label) ? capturedKey : cmd.Label)
            {
                Class = "flex-1 truncate text-left text-xs font-medium",
            });

            var toggleRow = new UIButton
            {
                Key = "qat-opt-" + capturedKey,
                Role = Role.MenuItem,
                Class = ArcRibbonParts.MenuItemBaseClass,
                OnClick = e =>
                {
                    if (e.DefaultPrevented) return;
                    TogglePin(capturedKey);
                },
                Children = rowChildren,
            };
            toggleRow.Attributes["type"] = "button";
            toggleRow.Attributes["data-slot"] = "arc-ribbon-qat-option";
            toggleRow.Attributes["data-checked"] = pinned ? "true" : "false";
            menuChildren.Add(toggleRow);
        }

        menuChildren.Add(new Div
        {
            Key = "qat-menu-sep",
            Role = Role.Separator,
            Class = "my-1 h-px bg-border-subtle",
        });

        var nextPlacement = placement == RibbonQuickAccessPlacement.Above
            ? RibbonQuickAccessPlacement.Below
            : RibbonQuickAccessPlacement.Above;
        string placementLabel = nextPlacement == RibbonQuickAccessPlacement.Below
            ? "Show Below the Ribbon"
            : "Show Above the Ribbon";

        var placementRow = new UIButton
        {
            Key = "qat-placement-toggle",
            Role = Role.MenuItem,
            Class = ArcRibbonParts.MenuItemBaseClass,
            OnClick = e =>
            {
                if (e.DefaultPrevented) return;
                _customizeOpen.Value = false;
                SetPlacement(nextPlacement);
            },
            Children =
            [
                ArcRibbonParts.Glyph(
                    nextPlacement == RibbonQuickAccessPlacement.Below ? ArcIcons.ArrowDown : ArcIcons.ArrowUp,
                    "size-3.5 shrink-0 text-secondary pointer-events-none"),
                new UIText(placementLabel) { Class = "flex-1 truncate text-left text-xs font-medium" },
            ],
        };
        placementRow.Attributes["type"] = "button";
        placementRow.Attributes["data-slot"] = "arc-ribbon-qat-placement";
        menuChildren.Add(placementRow);

        var menuAttrs = ArcRibbonParts.AttributesFor(
            "arc-ribbon-qat-menu",
            ArcRibbonParts.MenuSurfaceClass,
            null,
            null);
        menuAttrs["role"] = "menu";

        return new PopoverPrimitive.Root
        {
            Key = "qat-customize-root",
            Open = open,
            OnOpenChange = next => _customizeOpen.Value = next,
            Children =
            [
                ArcRibbonParts.WrapTooltip(
                    new PopoverPrimitive.Trigger
                    {
                        AsChild = true,
                        Children = [customizeBtn],
                    },
                    "Customize Quick Access Toolbar"),
                new PopoverPrimitive.Portal
                {
                    Children =
                    [
                        new PopoverPrimitive.Content
                        {
                            Side = Side.Bottom,
                            Align = PopperAlign.Start,
                            SideOffset = 4f,
                            CollisionPadding = 10f,
                            Attributes = menuAttrs,
                            Children = [new Div { Class = "flex flex-col gap-0.5", Children = menuChildren }],
                        },
                    ],
                },
            ],
        };
    }
}
