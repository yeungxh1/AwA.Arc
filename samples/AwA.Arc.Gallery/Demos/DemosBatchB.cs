using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcDialog = AwA.Arc.Dialog;
using ArcInput = AwA.Arc.Input;
using ArcPopover = AwA.Arc.Popover;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Catalog;

public static partial class ComponentDemoRegistry
{
    static partial void RegisterBatchB(Dictionary<string, ComponentPageSpec> map)
    {
        RegisterMenus(map);
        RegisterOverlays(map);
        RegisterNavigation(map);
        RegisterExpand(map);
        RegisterMessages(map);
        RegisterProgress(map);
        RegisterAvatars(map);
        RegisterCards(map);
    }

    private static AwAUI.UI.Svg Glyph(SvgDocument icon, string cls = "size-4 shrink-0 pointer-events-none")
    {
        var svg = new AwAUI.UI.Svg(icon) { Class = cls };
        svg.Attributes["aria-hidden"] = "true";
        return svg;
    }

    private static bool BatchB_Bool(IReadOnlyDictionary<string, object> values, string key, bool fallback) =>
        values.TryGetValue(key, out var raw) && raw is bool b ? b : fallback;

    private static string BatchB_String(IReadOnlyDictionary<string, object> values, string key, string fallback) =>
        values.TryGetValue(key, out var raw) && raw is string s ? s : fallback;

    private static int BatchB_Int(IReadOnlyDictionary<string, object> values, string key, int fallback) =>
        values.TryGetValue(key, out var raw)
            ? Convert.ToInt32(Math.Round(Convert.ToDouble(raw, CultureInfo.InvariantCulture)))
            : fallback;

    private static string BatchB_EscapeAttr(string value) =>
        value.Replace("&", "&amp;", StringComparison.Ordinal)
             .Replace("\"", "&quot;", StringComparison.Ordinal)
             .Replace("<", "&lt;", StringComparison.Ordinal)
             .Replace(">", "&gt;", StringComparison.Ordinal);

    private static string BatchB_EscapeCs(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
             .Replace("\"", "\\\"", StringComparison.Ordinal);

    private static Side BatchB_ParseSide(string value) => value switch
    {
        "Top" => Side.Top,
        "Right" => Side.Right,
        "Left" => Side.Left,
        _ => Side.Bottom,
    };

    private static PopperAlign BatchB_ParseAlign(string value) => value switch
    {
        "Start" => PopperAlign.Start,
        "End" => PopperAlign.End,
        _ => PopperAlign.Center,
    };

    private static DrawerSide BatchB_ParseDrawerSide(string value) => value switch
    {
        "Left" => DrawerSide.Left,
        "Top" => DrawerSide.Top,
        "Bottom" => DrawerSide.Bottom,
        _ => DrawerSide.Right,
    };

    private static TabsVariant BatchB_ParseTabsVariant(string value) =>
        string.Equals(value, "Line", StringComparison.Ordinal) ? TabsVariant.Line : TabsVariant.Pill;

    private static AlertTone BatchB_ParseAlertTone(string value) => value switch
    {
        "Neutral" => AlertTone.Neutral,
        "Success" => AlertTone.Success,
        "Warning" => AlertTone.Warning,
        "Danger" => AlertTone.Danger,
        _ => AlertTone.Info,
    };

    private static ProgressTone BatchB_ParseProgressTone(string value) => value switch
    {
        "Success" => ProgressTone.Success,
        "Warning" => ProgressTone.Warning,
        "Danger" => ProgressTone.Danger,
        _ => ProgressTone.Accent,
    };

    private static ControlSize BatchB_ParseControlSize(string value) => value switch
    {
        "Small" => ControlSize.Small,
        "Large" => ControlSize.Large,
        _ => ControlSize.Medium,
    };

    private static PresenceStatus BatchB_ParsePresenceStatus(string value) => value switch
    {
        "None" => PresenceStatus.None,
        "Away" => PresenceStatus.Away,
        "Busy" => PresenceStatus.Busy,
        "Offline" => PresenceStatus.Offline,
        _ => PresenceStatus.Online,
    };

    private static BadgeVariant BatchB_ParseBadgeVariant(string value) => value switch
    {
        "Default" => BadgeVariant.Default,
        "Accent" => BadgeVariant.Accent,
        "Secondary" => BadgeVariant.Secondary,
        "Outline" => BadgeVariant.Outline,
        "Warning" => BadgeVariant.Warning,
        "Danger" => BadgeVariant.Danger,
        _ => BadgeVariant.Success,
    };

    // =========================================================================
    // 1. Menus: dropdown-menu, context-menu, user-menu
    // =========================================================================

    private static void RegisterMenus(Dictionary<string, ComponentPageSpec> map)
    {
        map["dropdown-menu"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Actions",
                    "Elevated Arc action menus with icons, keyboard shortcut hints, separators, disabled items, and destructive commands.",
                    toasts => new Div
                    {
                        Class = "flex flex-wrap items-center gap-3",
                        Children =
                        [
                            new DropdownMenu
                            {
                                Trigger = new ArcButton
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Children =
                                    [
                                        new UIText("Actions"),
                                        Glyph(ArcIcons.ChevronDown, "size-4 text-secondary pointer-events-none"),
                                    ],
                                },
                                Items =
                                [
                                    new ArcMenuItem("rename", "Rename", "⌘R", ArcIcons.Pencil,
                                        OnClick: () => toasts.Show("Rename", "Opening inline project renamer.", ToastTone.Info)),
                                    new ArcMenuItem("dup", "Duplicate", "⌘D", ArcIcons.Copy,
                                        OnClick: () => toasts.Show("Duplicate", "Created a fresh copy.", ToastTone.Success)),
                                    ArcMenuItem.Separator("sep-actions"),
                                    new ArcMenuItem("delete", "Delete", "⌫", ArcIcons.Trash2, Danger: true,
                                        OnClick: () => toasts.Show("Delete requested", "Destructive action confirmed.", ToastTone.Danger)),
                                ],
                            },
                            new DropdownMenu
                            {
                                Trigger = new ArcButton
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Children =
                                    [
                                        Glyph(ArcIcons.Share2, "size-4 pointer-events-none"),
                                        new UIText("Share"),
                                        Glyph(ArcIcons.ChevronDown, "size-4 text-secondary pointer-events-none"),
                                    ],
                                },
                                Items =
                                [
                                    new ArcMenuItem("link", "Copy link", "⇧⌘C", ArcIcons.Link,
                                        OnClick: () => toasts.Show("Link copied", "Anyone in your workspace can view.", ToastTone.Success)),
                                    new ArcMenuItem("email", "Email", null, ArcIcons.Mail,
                                        OnClick: () => toasts.Show("Email invite", "Drafting workspace invite.")),
                                    new ArcMenuItem("pdf", "Export PDF", null, ArcIcons.Download, IsEnabled: false),
                                    new ArcMenuItem("embed", "Embed", null, ArcIcons.Code,
                                        OnClick: () => toasts.Show("Embed snippet", "Copied responsive embed code.", ToastTone.Info)),
                                ],
                            },
                        ],
                    },
                    """
                    new DropdownMenu
                    {
                        Trigger = new Button
                        {
                            Variant = ButtonVariant.Secondary,
                            Children = ["Actions"],
                        },
                        Items =
                        [
                            new ArcMenuItem("rename", "Rename", "⌘R", ArcIcons.Pencil, OnClick: Rename),
                            new ArcMenuItem("dup", "Duplicate", "⌘D", ArcIcons.Copy, OnClick: Duplicate),
                            ArcMenuItem.Separator(),
                            new ArcMenuItem("delete", "Delete", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-3">
                        <DropdownMenu Trigger="@actionsTrigger" Items="@actionsItems" />
                        <DropdownMenu Trigger="@shareTrigger" Items="@shareItems" />
                    </div>

                    @code {
                        Node actionsTrigger => new Button
                        {
                            Variant = ButtonVariant.Secondary,
                            Children = ["Actions"],
                        };

                        IReadOnlyList<ArcMenuItem> actionsItems =>
                        [
                            new ArcMenuItem("rename", "Rename", "⌘R", ArcIcons.Pencil, OnClick: Rename),
                            new ArcMenuItem("dup", "Duplicate", "⌘D", ArcIcons.Copy, OnClick: Duplicate),
                            ArcMenuItem.Separator(),
                            new ArcMenuItem("delete", "Delete", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
                        ];
                    }
                    """),

                new ComponentDemoSection(
                    "Placement & Alignment",
                    "Configure Side and Align to anchor menus cleanly near toolbar edges.",
                    toasts => new Div
                    {
                        Class = "flex flex-wrap items-center gap-3",
                        Children =
                        [
                            new DropdownMenu
                            {
                                Side = Side.Bottom,
                                Align = PopperAlign.End,
                                Trigger = new ArcButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    Children = [Glyph(ArcIcons.Ellipsis), new UIText("End aligned")],
                                },
                                Items =
                                [
                                    new ArcMenuItem("inspect", "Inspect tokens", null, ArcIcons.Code,
                                        OnClick: () => toasts.Show("Inspecting tokens", tone: ToastTone.Info)),
                                    new ArcMenuItem("export", "Export JSON", null, ArcIcons.Download,
                                        OnClick: () => toasts.Show("Exported JSON", tone: ToastTone.Success)),
                                ],
                            },
                            new DropdownMenu
                            {
                                Side = Side.Top,
                                Align = PopperAlign.Start,
                                Trigger = new ArcButton
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Small,
                                    Children = [new UIText("Open upward"), Glyph(ArcIcons.ChevronUp, "size-3.5 text-secondary")],
                                },
                                Items =
                                [
                                    new ArcMenuItem("docs", "Documentation", null, ArcIcons.BookOpen,
                                        OnClick: () => toasts.Show("Opening documentation")),
                                    new ArcMenuItem("keys", "Keyboard shortcuts", "?", ArcIcons.Keyboard,
                                        OnClick: () => toasts.Show("Shortcuts panel opened")),
                                ],
                            },
                        ],
                    },
                    """
                    new DropdownMenu
                    {
                        Side = Side.Top,
                        Align = PopperAlign.End,
                        SideOffset = 8f,
                        Trigger = new Button { Variant = ButtonVariant.Ghost, Children = ["More"] },
                        Items = [new ArcMenuItem("export", "Export JSON", Icon: ArcIcons.Download)],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <DropdownMenu Side="@Side.Top"
                                  Align="@PopperAlign.End"
                                  SideOffset="8f"
                                  Trigger="@moreTrigger"
                                  Items="@moreItems" />

                    @code {
                        Node moreTrigger => new Button { Variant = ButtonVariant.Ghost, Children = ["More"] };
                        IReadOnlyList<ArcMenuItem> moreItems =>
                        [
                            new ArcMenuItem("inspect", "Inspect tokens", Icon: ArcIcons.Code),
                            new ArcMenuItem("export", "Export JSON", Icon: ArcIcons.Download),
                        ];
                    }
                    """),
            ],
            [
                new ApiPropSpec("Trigger", "Node?", "null", "Anchor element that toggles the menu when clicked."),
                new ApiPropSpec("Items", "IReadOnlyList<ArcMenuItem>?", "null", "Menu items and separators rendered inside the floating surface."),
                new ApiPropSpec("Side", "Side", "Side.Bottom", "Preferred edge relative to the trigger before collision flipping."),
                new ApiPropSpec("Align", "PopperAlign", "PopperAlign.Start", "Alignment along the trigger cross-axis."),
                new ApiPropSpec("SideOffset", "float", "6f", "Distance in pixels between trigger and menu surface."),
                new ApiPropSpec("Open / OpenChanged", "bool? / Action<bool>?", "null", "Optional controlled open state and change callback."),
            ],
            "Group destructive commands beneath an ArcMenuItem.Separator() and set Danger = true so they stand apart visually.");

        map["context-menu"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "File Tiles",
                    "Right-click (or Control+click on macOS) either file card to open contextual actions anchored at the pointer.",
                    toasts => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-4",
                        Children =
                        [
                            new ContextMenu
                            {
                                Items =
                                [
                                    new ArcMenuItem("copy-link", "Copy link", "⌘C", ArcIcons.Copy,
                                        OnClick: () => toasts.Show("Link copied", "Copied share link for Q3 report.pdf.", ToastTone.Success)),
                                    new ArcMenuItem("rename", "Rename", "⌘R", ArcIcons.Pencil,
                                        OnClick: () => toasts.Show("Rename", "Editing Q3 report.pdf.", ToastTone.Info)),
                                    ArcMenuItem.Separator("report-sep"),
                                    new ArcMenuItem("delete", "Delete file", "⌫", ArcIcons.Trash2, Danger: true,
                                        OnClick: () => toasts.Show("Deleted", "Moved Q3 report.pdf to trash.", ToastTone.Danger)),
                                ],
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex w-56 flex-col gap-2.5 rounded-[18px] border border-border-subtle bg-surface p-4 shadow-resting transition-colors hover:bg-surface-raised cursor-context-menu",
                                        Children =
                                        [
                                            Glyph(ArcIcons.FileText, "size-5 text-secondary pointer-events-none"),
                                            new UIText("Q3 report.pdf") { Class = "text-sm font-medium text-foreground" },
                                            new UIText("PDF · 2.4 MB — right-click") { Class = "text-xs text-muted" },
                                        ],
                                    },
                                ],
                            },
                            new ContextMenu
                            {
                                Items =
                                [
                                    new ArcMenuItem("open", "Open", "⌘O", ArcIcons.ExternalLink,
                                        OnClick: () => toasts.Show("Opened", "Viewing Launch.png at 100%.")),
                                    new ArcMenuItem("rename-img", "Rename", "⌘R", ArcIcons.Pencil,
                                        OnClick: () => toasts.Show("Rename", "Editing Launch.png.")),
                                    new ArcMenuItem("share-img", "Share", null, ArcIcons.Share2, IsEnabled: false),
                                    ArcMenuItem.Separator("launch-sep"),
                                    new ArcMenuItem("trash-img", "Move to trash", "⌫", ArcIcons.Trash2, Danger: true,
                                        OnClick: () => toasts.Show("Moved to trash", "Launch.png can be restored for 30 days.", ToastTone.Danger)),
                                ],
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex w-56 flex-col gap-2.5 rounded-[18px] border border-border-subtle bg-surface p-4 shadow-resting transition-colors hover:bg-surface-raised cursor-context-menu",
                                        Children =
                                        [
                                            Glyph(ArcIcons.Image, "size-5 text-secondary pointer-events-none"),
                                            new UIText("Launch.png") { Class = "text-sm font-medium text-foreground" },
                                            new UIText("PNG · 1.8 MB — right-click") { Class = "text-xs text-muted" },
                                        ],
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new ContextMenu
                    {
                        Items =
                        [
                            new ArcMenuItem("copy", "Copy link", "⌘C", ArcIcons.Copy, OnClick: CopyLink),
                            new ArcMenuItem("rename", "Rename", "⌘R", ArcIcons.Pencil, OnClick: Rename),
                            ArcMenuItem.Separator(),
                            new ArcMenuItem("delete", "Delete file", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
                        ],
                        Children = [fileTile],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <ContextMenu Items="@fileActions">
                        <div class="flex w-56 flex-col gap-2.5 rounded-[18px] border border-border-subtle bg-surface p-4">
                            <text class="text-sm font-medium text-foreground">Q3 report.pdf</text>
                            <text class="text-xs text-muted">PDF · 2.4 MB — right-click</text>
                        </div>
                    </ContextMenu>

                    @code {
                        IReadOnlyList<ArcMenuItem> fileActions =>
                        [
                            new ArcMenuItem("copy", "Copy link", "⌘C", ArcIcons.Copy, OnClick: CopyLink),
                            new ArcMenuItem("rename", "Rename", "⌘R", ArcIcons.Pencil, OnClick: Rename),
                            ArcMenuItem.Separator(),
                            new ArcMenuItem("delete", "Delete file", "⌫", ArcIcons.Trash2, Danger: true, OnClick: Delete),
                        ];
                    }
                    """),
            ],
            [
                new ApiPropSpec("Items", "IReadOnlyList<ArcMenuItem>?", "null", "Contextual commands and separators shown on secondary click."),
                new ApiPropSpec("Children", "NodeList?", "null", "Interactive target region that listens for right-click / Ctrl+click."),
                new ApiPropSpec("Open", "bool?", "null", "Optional controlled open state."),
                new ApiPropSpec("DefaultOpen", "bool", "false", "Initial open state when uncontrolled."),
                new ApiPropSpec("OpenChanged", "Action<bool>?", "null", "Callback raised whenever the context menu opens or dismisses."),
            ],
            "Always expose critical context-menu commands through a visible button or keyboard shortcut as well for discoverability.");

        map["user-menu"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Top Bar",
                    "Compact avatar pill trigger with live presence indicator, account summary header, and workspace actions.",
                    toasts => new Div
                    {
                        Class = "flex flex-wrap items-center gap-4",
                        Children =
                        [
                            new UserMenu
                            {
                                Name = "Maya Lin",
                                Email = "maya@arc.design",
                                StatusColor = "bg-success",
                                Items =
                                [
                                    new ArcMenuItem("profile", "Profile & preferences", "⌘,", ArcIcons.User,
                                        OnClick: () => toasts.Show("Profile", "Opened Maya Lin's account settings.")),
                                    new ArcMenuItem("billing", "Billing & plan", null, ArcIcons.CreditCard,
                                        OnClick: () => toasts.Show("Billing", "Pro Workspace — 14 seats active.", ToastTone.Info)),
                                    new ArcMenuItem("keys", "API keys", null, ArcIcons.Key,
                                        OnClick: () => toasts.Show("API Keys", "3 active tokens found.")),
                                    ArcMenuItem.Separator("user-sep"),
                                    new ArcMenuItem("signout", "Sign out", "⇧⌘Q", ArcIcons.LogOut, Danger: true,
                                        OnClick: () => toasts.Show("Signed out", "Session ended cleanly.", ToastTone.Warning)),
                                ],
                            },
                        ],
                    },
                    """
                    new UserMenu
                    {
                        Name = "Maya Lin",
                        Email = "maya@arc.design",
                        StatusColor = "bg-success",
                        Items =
                        [
                            new ArcMenuItem("profile", "Profile & preferences", "⌘,", ArcIcons.User, OnClick: OpenProfile),
                            new ArcMenuItem("billing", "Billing & plan", Icon: ArcIcons.CreditCard, OnClick: OpenBilling),
                            ArcMenuItem.Separator(),
                            new ArcMenuItem("signout", "Sign out", "⇧⌘Q", ArcIcons.LogOut, Danger: true, OnClick: SignOut),
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <UserMenu Name="Maya Lin"
                              Email="maya@arc.design"
                              StatusColor="bg-success"
                              Items="@accountItems" />

                    @code {
                        IReadOnlyList<ArcMenuItem> accountItems =>
                        [
                            new ArcMenuItem("profile", "Profile & preferences", "⌘,", ArcIcons.User, OnClick: OpenProfile),
                            new ArcMenuItem("billing", "Billing & plan", Icon: ArcIcons.CreditCard, OnClick: OpenBilling),
                            ArcMenuItem.Separator(),
                            new ArcMenuItem("signout", "Sign out", "⇧⌘Q", ArcIcons.LogOut, Danger: true, OnClick: SignOut),
                        ];
                    }
                    """),

                new ComponentDemoSection(
                    "Presence",
                    "Pass any semantic Tailwind background token or CSS color via StatusColor to reflect user availability.",
                    toasts => new Div
                    {
                        Class = "flex flex-wrap items-center gap-3",
                        Children =
                        [
                            new UserMenu
                            {
                                Name = "Devon Park",
                                Email = "devon@arc.design",
                                StatusColor = "bg-success",
                                Items = [new ArcMenuItem("s1", "Set status: Away", null, ArcIcons.Clock, OnClick: () => toasts.Show("Status updated", "Now Away."))],
                            },
                            new UserMenu
                            {
                                Name = "Nora Sato",
                                Email = "nora@arc.design",
                                StatusColor = "bg-warning",
                                Items = [new ArcMenuItem("s2", "Resume notifications", null, ArcIcons.Bell, OnClick: () => toasts.Show("Notifications resumed", tone: ToastTone.Success))],
                            },
                            new UserMenu
                            {
                                Name = "Liam Brooks",
                                Initials = "LB",
                                Email = "liam@arc.design",
                                StatusColor = "bg-danger",
                                Items = [new ArcMenuItem("s3", "Clear Do Not Disturb", null, ArcIcons.BellOff, OnClick: () => toasts.Show("Do Not Disturb cleared"))],
                            },
                        ],
                    },
                    """
                    new UserMenu
                    {
                        Name = "Nora Sato",
                        Email = "nora@arc.design",
                        StatusColor = "bg-warning",
                        Items = [new ArcMenuItem("status", "Resume notifications", Icon: ArcIcons.Bell)],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-3">
                        <UserMenu Name="Devon Park" Email="devon@arc.design" StatusColor="bg-success" Items="@items" />
                        <UserMenu Name="Nora Sato" Email="nora@arc.design" StatusColor="bg-warning" Items="@items" />
                        <UserMenu Name="Liam Brooks" Initials="LB" Email="liam@arc.design" StatusColor="bg-danger" Items="@items" />
                    </div>
                    """),
            ],
            [
                new ApiPropSpec("Name", "string", "\"\"", "Display name shown in the trigger pill and menu header."),
                new ApiPropSpec("Email", "string?", "null", "Secondary email line rendered inside the dropdown header."),
                new ApiPropSpec("Initials", "string?", "null", "Optional explicit initials overriding automatic derivation from Name."),
                new ApiPropSpec("StatusColor", "string?", "null", "Tailwind bg-* class or CSS color for the avatar presence dot."),
                new ApiPropSpec("Items", "IReadOnlyList<ArcMenuItem>?", "null", "Account actions rendered beneath the profile header."),
                new ApiPropSpec("Align / Side", "PopperAlign / Side", "End / Bottom", "Popover anchor alignment relative to the user pill."),
            ]);
    }

    // =========================================================================
    // 2. Overlays: dialog, drawer, bottom-sheet, popover, hover-card, tooltip
    // =========================================================================

    private static void RegisterOverlays(Dictionary<string, ComponentPageSpec> map)
    {
        var dialogPlayground = new ComponentPlaygroundSpec(
            "Dialog",
            [
                new PlaygroundKnob(
                    "Title",
                    PlaygroundKnobKind.Text,
                    "Rename project",
                    Group: "Content",
                    Presets: ["Rename project", "Edit workspace", "Delete project"]),
                new PlaygroundKnob(
                    "Description",
                    PlaygroundKnobKind.Text,
                    "Choose a short name your team will recognize.",
                    Group: "Content",
                    Presets: ["Choose a short name your team will recognize.", "This change updates your workspace URL immediately."]),
                new PlaygroundKnob("ShowCloseButton", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob("Modal", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
            ],
            (values, toasts) => new BatchB_DialogFormDemo
            {
                DialogTitle = BatchB_String(values, "Title", "Rename project"),
                DialogDescription = BatchB_String(values, "Description", "Choose a short name your team will recognize."),
                ShowCloseButton = BatchB_Bool(values, "ShowCloseButton", true),
                Modal = BatchB_Bool(values, "Modal", true),
                Toasts = toasts,
            },
            values =>
            {
                string title = BatchB_EscapeAttr(BatchB_String(values, "Title", "Rename project"));
                string desc = BatchB_EscapeAttr(BatchB_String(values, "Description", "Choose a short name your team will recognize."));
                bool showClose = BatchB_Bool(values, "ShowCloseButton", true);
                bool modal = BatchB_Bool(values, "Modal", true);
                string modalAttr = modal ? "" : " Modal=\"false\"";
                string closeAttr = showClose ? "" : " ShowCloseButton=\"false\"";
                return $"""
                @using AwA.Arc

                <Dialog{modalAttr}>
                    <DialogTrigger AsChild="true">
                        <Button Variant="@ButtonVariant.Secondary">{title}</Button>
                    </DialogTrigger>
                    <DialogContent{closeAttr}>
                        <DialogHeader>
                            <DialogTitle>{title}</DialogTitle>
                            <DialogDescription>{desc}</DialogDescription>
                        </DialogHeader>
                        <Input @bind-Value="_projectName" Placeholder="Atlas redesign" />
                        <DialogFooter>
                            <DialogClose AsChild="true">
                                <Button Variant="@ButtonVariant.Secondary">Cancel</Button>
                            </DialogClose>
                            <Button @onclick="Save">Save</Button>
                        </DialogFooter>
                    </DialogContent>
                </Dialog>
                """;
            },
            values =>
            {
                string title = BatchB_EscapeCs(BatchB_String(values, "Title", "Rename project"));
                string desc = BatchB_EscapeCs(BatchB_String(values, "Description", "Choose a short name your team will recognize."));
                bool showClose = BatchB_Bool(values, "ShowCloseButton", true);
                bool modal = BatchB_Bool(values, "Modal", true);
                string modalLine = modal ? "" : "    Modal = false,\n";
                string closeLine = showClose ? "" : "            ShowCloseButton = false,\n";
                return $$"""
                new Dialog
                {
                {{modalLine}}    Children =
                    [
                        new DialogTrigger
                        {
                            AsChild = true,
                            Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["{{title}}"] }],
                        },
                        new DialogContent
                        {
                {{closeLine}}            Children =
                            [
                                new DialogHeader
                                {
                                    Children =
                                    [
                                        new DialogTitle { Children = ["{{title}}"] },
                                        new DialogDescription { Children = ["{{desc}}"] },
                                    ],
                                },
                                new Input { Placeholder = "Atlas redesign" },
                                new DialogFooter
                                {
                                    Children =
                                    [
                                        new DialogClose { AsChild = true, Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Cancel"] }] },
                                        new Button { Children = ["Save"], OnClick = _ => Save() },
                                    ],
                                },
                            ],
                        },
                    ],
                };
                """;
            });

        map["dialog"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Short Form",
                    "Centered modal dialog with backdrop blur scrim, focus trapping, Escape dismissal, and spring pop-in.",
                    toasts => new BatchB_DialogFormDemo { Toasts = toasts },
                    """
                    new Dialog
                    {
                        Children =
                        [
                            new DialogTrigger
                            {
                                AsChild = true,
                                Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Rename project"] }],
                            },
                            new DialogContent
                            {
                                Children =
                                [
                                    new DialogHeader
                                    {
                                        Children =
                                        [
                                            new DialogTitle { Children = ["Rename project"] },
                                            new DialogDescription { Children = ["Choose a short name your team will recognize."] },
                                        ],
                                    },
                                    new Input { Placeholder = "Atlas redesign" },
                                    new DialogFooter
                                    {
                                        Children =
                                        [
                                            new DialogClose { AsChild = true, Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Cancel"] }] },
                                            new Button { Children = ["Save"], OnClick = _ => Save() },
                                        ],
                                    },
                                ],
                            },
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Dialog>
                        <DialogTrigger AsChild="true">
                            <Button Variant="@ButtonVariant.Secondary">Rename project</Button>
                        </DialogTrigger>
                        <DialogContent>
                            <DialogHeader>
                                <DialogTitle>Rename project</DialogTitle>
                                <DialogDescription>Choose a short name your team will recognize.</DialogDescription>
                            </DialogHeader>
                            <Input @bind-Value="_name" Placeholder="Atlas redesign" />
                            <DialogFooter>
                                <DialogClose AsChild="true">
                                    <Button Variant="@ButtonVariant.Secondary">Cancel</Button>
                                </DialogClose>
                                <Button @onclick="Save">Save</Button>
                            </DialogFooter>
                        </DialogContent>
                    </Dialog>
                    """,
                    Playground: dialogPlayground),

                new ComponentDemoSection(
                    "Confirmation",
                    "Pair Dialog with a Danger primary action for irreversible operations.",
                    toasts => new ArcDialog
                    {
                        Children =
                        [
                            new DialogTrigger
                            {
                                AsChild = true,
                                Children = [new ArcButton { Variant = ButtonVariant.Danger, Children = [Glyph(ArcIcons.Trash2), new UIText("Delete project")] }],
                            },
                            new DialogContent
                            {
                                Class = "sm:max-w-md",
                                Children =
                                [
                                    new DialogHeader
                                    {
                                        Children =
                                        [
                                            new DialogTitle { Children = ["Delete Atlas redesign?"] },
                                            new DialogDescription
                                            {
                                                Children = ["All branches, preview deployments, and audit logs will be permanently removed. This action cannot be undone."],
                                            },
                                        ],
                                    },
                                    new DialogFooter
                                    {
                                        Children =
                                        [
                                            new DialogClose
                                            {
                                                AsChild = true,
                                                Children = [new ArcButton { Variant = ButtonVariant.Secondary, Children = ["Keep project"] }],
                                            },
                                            new DialogClose
                                            {
                                                AsChild = true,
                                                Children =
                                                [
                                                    new ArcButton
                                                    {
                                                        Variant = ButtonVariant.Danger,
                                                        Children = ["Delete project"],
                                                        OnClick = _ => toasts.Show("Project deleted", "Atlas redesign has been permanently removed.", ToastTone.Danger),
                                                    },
                                                ],
                                            },
                                        ],
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new Dialog
                    {
                        Children =
                        [
                            new DialogTrigger { AsChild = true, Children = [new Button { Variant = ButtonVariant.Danger, Children = ["Delete project"] }] },
                            new DialogContent
                            {
                                Children =
                                [
                                    new DialogHeader { Children = [new DialogTitle { Children = ["Delete Atlas redesign?"] }] },
                                    new DialogFooter { Children = [new DialogClose { AsChild = true, Children = [new Button { Variant = ButtonVariant.Danger, Children = ["Delete project"] }] }] },
                                ],
                            },
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <Dialog>
                        <DialogTrigger AsChild="true">
                            <Button Variant="@ButtonVariant.Danger">Delete project</Button>
                        </DialogTrigger>
                        <DialogContent class="sm:max-w-md">
                            <DialogHeader>
                                <DialogTitle>Delete Atlas redesign?</DialogTitle>
                                <DialogDescription>This action cannot be undone.</DialogDescription>
                            </DialogHeader>
                            <DialogFooter>
                                <DialogClose AsChild="true">
                                    <Button Variant="@ButtonVariant.Secondary">Keep project</Button>
                                </DialogClose>
                                <DialogClose AsChild="true">
                                    <Button Variant="@ButtonVariant.Danger" @onclick="Delete">Delete project</Button>
                                </DialogClose>
                            </DialogFooter>
                        </DialogContent>
                    </Dialog>
                    """),
            ],
            [
                new ApiPropSpec("Open", "bool?", "null", "Controlled open state; omit for uncontrolled DialogTrigger toggling."),
                new ApiPropSpec("DefaultOpen", "bool", "false", "Initial open state when uncontrolled."),
                new ApiPropSpec("Modal", "bool", "true", "Traps focus and blocks pointer interaction with background elements."),
                new ApiPropSpec("OpenChanged", "Action<bool>?", "null", "Invoked when the dialog opens or dismisses via backdrop, Escape, or DialogClose."),
                new ApiPropSpec("DialogContent.ShowCloseButton", "bool", "true", "Renders the top-right dismiss icon button inside the modal surface."),
            ],
            "Always provide DialogTitle and DialogDescription inside DialogHeader so screen readers announce the modal context.");

        var drawerPlayground = new ComponentPlaygroundSpec(
            "Drawer",
            [
                new PlaygroundKnob(
                    "Side",
                    PlaygroundKnobKind.Choice,
                    "Right",
                    Group: "Placement",
                    Choices:
                    [
                        new PlaygroundChoice("Right", "Right"),
                        new PlaygroundChoice("Left", "Left"),
                        new PlaygroundChoice("Top", "Top"),
                        new PlaygroundChoice("Bottom", "Bottom"),
                    ]),
                new PlaygroundKnob(
                    "Title",
                    PlaygroundKnobKind.Text,
                    "Filters",
                    Group: "Content",
                    Presets: ["Filters", "Inspector panel", "Activity log"]),
                new PlaygroundKnob("ShowCloseButton", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
            ],
            (values, toasts) =>
            {
                var side = BatchB_ParseDrawerSide(BatchB_String(values, "Side", "Right"));
                string title = BatchB_String(values, "Title", "Filters");
                bool showClose = BatchB_Bool(values, "ShowCloseButton", true);
                return new BatchB_DrawerPlaygroundDemo
                {
                    Side = side,
                    DrawerTitle = title,
                    ShowCloseButton = showClose,
                    Toasts = toasts,
                };
            },
            values =>
            {
                string side = BatchB_String(values, "Side", "Right");
                string title = BatchB_EscapeAttr(BatchB_String(values, "Title", "Filters"));
                bool showClose = BatchB_Bool(values, "ShowCloseButton", true);
                string closeAttr = showClose ? "" : " ShowCloseButton=\"false\"";
                return $"""
                @using AwA.Arc

                <Drawer>
                    <DrawerTrigger AsChild="true">
                        <Button Variant="@ButtonVariant.Secondary">Open {title} ({side})</Button>
                    </DrawerTrigger>
                    <DrawerContent Side="@DrawerSide.{side}"{closeAttr}>
                        <DrawerHeader>
                            <DrawerTitle>{title}</DrawerTitle>
                            <DrawerDescription>Narrow the list without leaving it.</DrawerDescription>
                        </DrawerHeader>
                        <Switch Label="Only open invoices" DefaultChecked="true" />
                        <Switch Label="Include drafts" />
                        <DrawerFooter>
                            <DrawerClose AsChild="true">
                                <Button Variant="@ButtonVariant.Secondary">Cancel</Button>
                            </DrawerClose>
                            <DrawerClose AsChild="true">
                                <Button>Apply</Button>
                            </DrawerClose>
                        </DrawerFooter>
                    </DrawerContent>
                </Drawer>
                """;
            },
            values =>
            {
                string side = BatchB_String(values, "Side", "Right");
                string title = BatchB_EscapeCs(BatchB_String(values, "Title", "Filters"));
                bool showClose = BatchB_Bool(values, "ShowCloseButton", true);
                string closeLine = showClose ? "" : "\n            ShowCloseButton = false,";
                return $$"""
                new Drawer
                {
                    Children =
                    [
                        new DrawerTrigger
                        {
                            AsChild = true,
                            Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Open {{title}}"] }],
                        },
                        new DrawerContent
                        {
                            Side = DrawerSide.{{side}},{{closeLine}}
                            Children =
                            [
                                new DrawerHeader
                                {
                                    Children =
                                    [
                                        new DrawerTitle { Children = ["{{title}}"] },
                                        new DrawerDescription { Children = ["Narrow the list without leaving it."] },
                                    ],
                                },
                                new Switch { Label = "Only open invoices", DefaultChecked = true },
                                new DrawerFooter
                                {
                                    Children = [new DrawerClose { AsChild = true, Children = [new Button { Children = ["Apply"] }] }],
                                },
                            ],
                        },
                    ],
                };
                """;
            });

        map["drawer"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Edge-docked modal drawer with backdrop blur scrim, spring slide-in, and focus trapping.",
                    toasts => new BatchB_DrawerPlaygroundDemo { Toasts = toasts },
                    """
                    new Drawer
                    {
                        Children =
                        [
                            new DrawerTrigger
                            {
                                AsChild = true,
                                Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Open Filters"] }],
                            },
                            new DrawerContent
                            {
                                Side = DrawerSide.Right,
                                Children =
                                [
                                    new DrawerHeader
                                    {
                                        Children =
                                        [
                                            new DrawerTitle { Children = ["Filters"] },
                                            new DrawerDescription { Children = ["Narrow the list without leaving it."] },
                                        ],
                                    },
                                    new DrawerFooter
                                    {
                                        Children = [new DrawerClose { AsChild = true, Children = [new Button { Children = ["Apply"] }] }],
                                    },
                                ],
                            },
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Drawer>
                        <DrawerTrigger AsChild="true">
                            <Button Variant="@ButtonVariant.Secondary">Open Filters</Button>
                        </DrawerTrigger>
                        <DrawerContent Side="@DrawerSide.Right">
                            <DrawerHeader>
                                <DrawerTitle>Filters</DrawerTitle>
                                <DrawerDescription>Narrow the list without leaving it.</DrawerDescription>
                            </DrawerHeader>
                            <Switch Label="Only open invoices" DefaultChecked="true" />
                            <DrawerFooter>
                                <DrawerClose AsChild="true">
                                    <Button>Apply</Button>
                                </DrawerClose>
                            </DrawerFooter>
                        </DrawerContent>
                    </Drawer>
                    """,
                    Playground: drawerPlayground),

                new ComponentDemoSection(
                    "Sides",
                    "Dock a Drawer along any of the four viewport edges: Right, Left, Top, or Bottom.",
                    toasts => new Div
                    {
                        Class = "flex flex-wrap items-center gap-2.5",
                        Children =
                        [
                            BuildDrawerButton(DrawerSide.Right, "Right", "Filters", "Narrow the list without leaving it.", toasts),
                            BuildDrawerButton(DrawerSide.Left, "Left", "Workspace navigation", "Switch between design systems, tokens, and release branches.", toasts),
                            BuildDrawerButton(DrawerSide.Top, "Top", "Quick command bar", "Broadcast announcements or switch environments from the top edge.", toasts),
                            BuildDrawerButton(DrawerSide.Bottom, "Bottom", "Activity log", "Recent builds and deployment telemetry docked to the bottom edge.", toasts),
                        ],
                    },
                    """
                    new DrawerContent
                    {
                        Side = DrawerSide.Left,
                        Children = [header, body, footer],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-2.5">
                        <Drawer>
                            <DrawerTrigger AsChild="true"><Button Variant="@ButtonVariant.Secondary">Right</Button></DrawerTrigger>
                            <DrawerContent Side="@DrawerSide.Right">...</DrawerContent>
                        </Drawer>
                        <Drawer>
                            <DrawerTrigger AsChild="true"><Button Variant="@ButtonVariant.Secondary">Left</Button></DrawerTrigger>
                            <DrawerContent Side="@DrawerSide.Left">...</DrawerContent>
                        </Drawer>
                    </div>
                    """),
            ],
            [
                new ApiPropSpec("Open / DefaultOpen", "bool? / bool", "null / false", "Controlled or uncontrolled visibility state of the drawer."),
                new ApiPropSpec("Modal", "bool", "true", "Locks background pointer events and traps keyboard focus while open."),
                new ApiPropSpec("OpenChanged", "Action<bool>?", "null", "Callback invoked when open state changes."),
                new ApiPropSpec("DrawerContent.Side", "DrawerSide", "DrawerSide.Right", "Viewport edge from which the panel slides in (Right, Left, Top, Bottom)."),
                new ApiPropSpec("DrawerContent.ShowCloseButton", "bool", "true", "Renders the built-in close button in the top-right corner."),
            ]);

        var bottomSheetPlayground = new ComponentPlaygroundSpec(
            "BottomSheet",
            [
                new PlaygroundKnob(
                    "Title",
                    PlaygroundKnobKind.Text,
                    "Weekend in Lisbon",
                    Group: "Content",
                    Presets: ["Weekend in Lisbon", "Share design spec", "Quick actions"]),
                new PlaygroundKnob(
                    "Description",
                    PlaygroundKnobKind.Text,
                    "Drag the handle downward or click the scrim to dismiss.",
                    Group: "Content",
                    Presets: ["Drag the handle downward or click the scrim to dismiss.", "Choose how teammates can access this design spec."]),
            ],
            (values, toasts) => new BatchB_BottomSheetDemo
            {
                SheetTitle = BatchB_String(values, "Title", "Weekend in Lisbon"),
                SheetDescription = BatchB_String(values, "Description", "Drag the handle downward or click the scrim to dismiss."),
                Toasts = toasts,
            },
            values =>
            {
                string title = BatchB_EscapeAttr(BatchB_String(values, "Title", "Weekend in Lisbon"));
                string desc = BatchB_EscapeAttr(BatchB_String(values, "Description", "Drag the handle downward or click the scrim to dismiss."));
                return $$"""
                @using AwA.Arc

                <BottomSheet Title="{{title}}"
                             Description="{{desc}}"
                             Trigger="@openTrigger">
                    <Button Variant="@ButtonVariant.Ghost" @onclick="CopyLink">Copy share link</Button>
                    <Button Variant="@ButtonVariant.Ghost" @onclick="Invite">Invite teammates</Button>
                </BottomSheet>

                @code {
                    Node openTrigger => new Button
                    {
                        Variant = ButtonVariant.Secondary,
                        Children = ["Open bottom sheet"],
                    };
                }
                """;
            },
            values =>
            {
                string title = BatchB_EscapeCs(BatchB_String(values, "Title", "Weekend in Lisbon"));
                string desc = BatchB_EscapeCs(BatchB_String(values, "Description", "Drag the handle downward or click the scrim to dismiss."));
                return $$"""
                new BottomSheet
                {
                    Title = "{{title}}",
                    Description = "{{desc}}",
                    Trigger = new Button { Variant = ButtonVariant.Secondary, Children = ["Open bottom sheet"] },
                    Children =
                    [
                        new Button { Variant = ButtonVariant.Ghost, Children = ["Copy share link"] },
                        new Button { Variant = ButtonVariant.Ghost, Children = ["Invite teammates"] },
                    ],
                };
                """;
            });

        map["bottom-sheet"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Bottom-docked modal sheet with backdrop blur scrim, spring slide-in, and interactive drag-to-dismiss handle.",
                    toasts => new BatchB_BottomSheetDemo { Toasts = toasts },
                    """
                    new BottomSheet
                    {
                        Title = "Weekend in Lisbon",
                        Description = "Drag the handle downward or click the scrim to dismiss.",
                        Trigger = new Button { Variant = ButtonVariant.Secondary, Children = ["Open bottom sheet"] },
                        Children =
                        [
                            new Button { Variant = ButtonVariant.Ghost, Children = ["Copy share link"] },
                            new Button { Variant = ButtonVariant.Ghost, Children = ["Invite teammates"] },
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <BottomSheet Title="Weekend in Lisbon"
                                 Description="Drag the handle downward or click the scrim to dismiss."
                                 Trigger="@openTrigger">
                        <Button Variant="@ButtonVariant.Ghost">Copy share link</Button>
                        <Button Variant="@ButtonVariant.Ghost">Invite teammates</Button>
                    </BottomSheet>

                    @code {
                        Node openTrigger => new Button
                        {
                            Variant = ButtonVariant.Secondary,
                            Children = ["Open bottom sheet"],
                        };
                    }
                    """,
                    Playground: bottomSheetPlayground),
            ],
            [
                new ApiPropSpec("Title", "string?", "null", "Accessible sheet heading rendered below the drag handle."),
                new ApiPropSpec("Description", "string?", "null", "Supporting copy rendered beneath the title."),
                new ApiPropSpec("Trigger", "Node?", "null", "Element that opens the sheet when clicked."),
                new ApiPropSpec("Open / OpenChanged", "bool? / Action<bool>?", "null", "Controlled open state and change notification."),
                new ApiPropSpec("Children", "NodeList?", "null", "Scrollable sheet body content."),
            ],
            "Grab the top pill handle and drag downward to dismiss, or tap outside the sheet on the scrim backdrop.");

        var popoverPlayground = new ComponentPlaygroundSpec(
            "Popover",
            [
                new PlaygroundKnob(
                    "Side",
                    PlaygroundKnobKind.Choice,
                    "Bottom",
                    Group: "Placement",
                    Choices:
                    [
                        new PlaygroundChoice("Top", "Top"),
                        new PlaygroundChoice("Right", "Right"),
                        new PlaygroundChoice("Bottom", "Bottom"),
                        new PlaygroundChoice("Left", "Left"),
                    ]),
                new PlaygroundKnob(
                    "Align",
                    PlaygroundKnobKind.Choice,
                    "Center",
                    Group: "Placement",
                    Choices:
                    [
                        new PlaygroundChoice("Start", "Start"),
                        new PlaygroundChoice("Center", "Center"),
                        new PlaygroundChoice("End", "End"),
                    ]),
                new PlaygroundKnob("SideOffset", PlaygroundKnobKind.Number, 6, Group: "Placement", Min: 0, Max: 20, Step: 2, IsInteger: true),
            ],
            (values, toasts) =>
            {
                var side = BatchB_ParseSide(BatchB_String(values, "Side", "Bottom"));
                var align = BatchB_ParseAlign(BatchB_String(values, "Align", "Center"));
                int offset = BatchB_Int(values, "SideOffset", 6);
                return new ArcPopover
                {
                    Children =
                    [
                        new PopoverTrigger
                        {
                            AsChild = true,
                            Children = [new ArcButton { Variant = ButtonVariant.Secondary, Children = [Glyph(ArcIcons.Filter), new UIText("Filter")] }],
                        },
                        new PopoverContent
                        {
                            Side = side,
                            Align = align,
                            SideOffset = offset,
                            Class = "w-72",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col gap-3",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex flex-col gap-0.5",
                                            Children =
                                            [
                                                new UIText("Status") { Class = "text-sm font-semibold text-foreground" },
                                                new UIText("Filter items by workflow state.") { Class = "text-xs text-secondary" },
                                            ],
                                        },
                                        new ArcInput { Size = ControlSize.Small, Placeholder = "Any" },
                                        new ArcButton
                                        {
                                            Size = ControlSize.Small,
                                            Class = "w-full",
                                            Children = ["Apply"],
                                            OnClick = _ => toasts.Show("Filter applied", $"Anchored {side} / {align} (+{offset}px).", ToastTone.Success),
                                        },
                                    ],
                                },
                            ],
                        },
                    ],
                };
            },
            values =>
            {
                string side = BatchB_String(values, "Side", "Bottom");
                string align = BatchB_String(values, "Align", "Center");
                int offset = BatchB_Int(values, "SideOffset", 6);
                return $"""
                @using AwA.Arc

                <Popover>
                    <PopoverTrigger AsChild="true">
                        <Button Variant="@ButtonVariant.Secondary">Filter</Button>
                    </PopoverTrigger>
                    <PopoverContent Side="@Side.{side}" Align="@PopperAlign.{align}" SideOffset="{offset}f" class="w-72">
                        <text class="text-sm font-semibold">Status</text>
                        <Input Size="@ControlSize.Small" Placeholder="Any" />
                        <Button Size="@ControlSize.Small" class="w-full">Apply</Button>
                    </PopoverContent>
                </Popover>
                """;
            },
            values =>
            {
                string side = BatchB_String(values, "Side", "Bottom");
                string align = BatchB_String(values, "Align", "Center");
                int offset = BatchB_Int(values, "SideOffset", 6);
                return $$"""
                new Popover
                {
                    Children =
                    [
                        new PopoverTrigger
                        {
                            AsChild = true,
                            Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Filter"] }],
                        },
                        new PopoverContent
                        {
                            Side = Side.{{side}},
                            Align = PopperAlign.{{align}},
                            SideOffset = {{offset}}f,
                            Children = [new Input { Placeholder = "Any" }, new Button { Children = ["Apply"] }],
                        },
                    ],
                };
                """;
            });

        map["popover"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Small Form",
                    "Anchored floating panel with collision flipping and directional popup animation.",
                    toasts => new ArcPopover
                    {
                        Children =
                        [
                            new PopoverTrigger
                            {
                                AsChild = true,
                                Children = [new ArcButton { Variant = ButtonVariant.Secondary, Children = [Glyph(ArcIcons.Filter), new UIText("Filter")] }],
                            },
                            new PopoverContent
                            {
                                Class = "w-72",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex flex-col gap-3",
                                        Children =
                                        [
                                            new UIText("Status") { Class = "text-sm font-semibold text-foreground" },
                                            new ArcInput { Size = ControlSize.Small, Placeholder = "Any" },
                                            new ArcButton
                                            {
                                                Size = ControlSize.Small,
                                                Class = "w-full",
                                                Children = ["Apply"],
                                                OnClick = _ => toasts.Show("Filter applied", "Updated visible rows.", ToastTone.Success),
                                            },
                                        ],
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new Popover
                    {
                        Children =
                        [
                            new PopoverTrigger
                            {
                                AsChild = true,
                                Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Filter"] }],
                            },
                            new PopoverContent
                            {
                                Side = Side.Bottom,
                                Align = PopperAlign.Center,
                                Children = [new Input { Placeholder = "Any" }, new Button { Children = ["Apply"] }],
                            },
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Popover>
                        <PopoverTrigger AsChild="true">
                            <Button Variant="@ButtonVariant.Secondary">Filter</Button>
                        </PopoverTrigger>
                        <PopoverContent Side="@Side.Bottom" Align="@PopperAlign.Center" class="w-72">
                            <text class="text-sm font-semibold">Status</text>
                            <Input Size="@ControlSize.Small" Placeholder="Any" />
                            <Button Size="@ControlSize.Small" class="w-full">Apply</Button>
                        </PopoverContent>
                    </Popover>
                    """,
                    Playground: popoverPlayground),

                new ComponentDemoSection(
                    "Sides",
                    "Popovers automatically flip on viewport collisions while honoring your preferred Side.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center gap-2.5",
                        Children =
                        [
                            BuildSidePopover(Side.Top, "Top"),
                            BuildSidePopover(Side.Bottom, "Bottom"),
                            BuildSidePopover(Side.Left, "Left"),
                            BuildSidePopover(Side.Right, "Right"),
                        ],
                    },
                    """
                    new PopoverContent
                    {
                        Side = Side.Right,
                        SideOffset = 8f,
                        AvoidCollisions = true,
                        Children = [new Text("Opens on the right side.")],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <Popover>
                        <PopoverTrigger AsChild="true">
                            <Button Variant="@ButtonVariant.Secondary">Right</Button>
                        </PopoverTrigger>
                        <PopoverContent Side="@Side.Right" SideOffset="8f" AvoidCollisions="true">
                            <text>Opens on the right side.</text>
                        </PopoverContent>
                    </Popover>
                    """),
            ],
            [
                new ApiPropSpec("Open / DefaultOpen", "bool? / bool", "null / false", "Controlled or uncontrolled visibility state."),
                new ApiPropSpec("Modal", "bool", "false", "When true, traps focus and blocks outside pointer events."),
                new ApiPropSpec("PopoverContent.Side", "Side", "Side.Bottom", "Preferred side relative to PopoverTrigger."),
                new ApiPropSpec("PopoverContent.Align", "PopperAlign", "PopperAlign.Center", "Alignment along the cross-axis (Start, Center, End)."),
                new ApiPropSpec("PopoverContent.SideOffset", "float", "6f", "Gap in pixels between trigger and popover surface."),
                new ApiPropSpec("PopoverContent.AvoidCollisions", "bool", "true", "Flips and shifts the popover to remain inside the viewport."),
            ]);

        map["hover-card"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Mention",
                    "Rich profile card triggered on pointer hover or keyboard focus with configurable open and close delays.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center gap-2 text-sm text-secondary",
                        Children =
                        [
                            new UIText("Reviewed by"),
                            new HoverCard
                            {
                                OpenDelayMs = 200,
                                CloseDelayMs = 150,
                                Children =
                                [
                                    new HoverCardTrigger
                                    {
                                        AsChild = true,
                                        Children =
                                        [
                                            new UIButton("@maya")
                                            {
                                                Class = "inline-flex items-center font-semibold text-accent underline decoration-accent/40 underline-offset-4 hover:text-accent-strong cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-control",
                                            },
                                        ],
                                    },
                                    new HoverCardContent
                                    {
                                        Class = "w-80",
                                        Children =
                                        [
                                            new Div
                                            {
                                                Class = "flex items-start gap-3",
                                                Children =
                                                [
                                                    new Avatar { Name = "Maya Chen", Size = ControlSize.Medium, Status = PresenceStatus.Online },
                                                    new Div
                                                    {
                                                        Class = "flex min-w-0 flex-1 flex-col gap-1",
                                                        Children =
                                                        [
                                                            new Div
                                                            {
                                                                Class = "flex items-center gap-2",
                                                                Children =
                                                                [
                                                                    new UIText("Maya Chen") { Class = "text-sm font-semibold text-foreground" },
                                                                    new Badge { Variant = BadgeVariant.Secondary, Children = ["Payments"] },
                                                                ],
                                                            },
                                                            new UIText("Product designer, Payments. Designs checkout and billing flows. Previously at Linear.") { Class = "text-xs leading-relaxed text-secondary" },
                                                            new Div
                                                            {
                                                                Class = "mt-1 flex items-center gap-3 text-xs text-muted",
                                                                Children =
                                                                [
                                                                    new UIText("12 projects"),
                                                                    new UIText("48 reviews"),
                                                                    new UIText("Lisbon"),
                                                                ],
                                                            },
                                                        ],
                                                    },
                                                ],
                                            },
                                        ],
                                    },
                                ],
                            },
                            new UIText("— hover or focus the handle to inspect."),
                        ],
                    },
                    """
                    new HoverCard
                    {
                        OpenDelayMs = 200,
                        CloseDelayMs = 150,
                        Children =
                        [
                            new HoverCardTrigger { AsChild = true, Children = [new Button { Variant = ButtonVariant.Ghost, Children = ["@maya"] }] },
                            new HoverCardContent
                            {
                                Children = [new Text("Maya Chen — Product designer, Payments.")],
                            },
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <HoverCard OpenDelayMs="200" CloseDelayMs="150">
                        <HoverCardTrigger AsChild="true">
                            <Button Variant="@ButtonVariant.Ghost">@@maya</Button>
                        </HoverCardTrigger>
                        <HoverCardContent class="w-80">
                            <div class="flex items-start gap-3">
                                <Avatar Name="Maya Chen" Status="@PresenceStatus.Online" />
                                <div class="flex flex-col gap-1">
                                    <text class="text-sm font-semibold">Maya Chen</text>
                                    <text class="text-xs text-secondary">Product designer, Payments.</text>
                                </div>
                            </div>
                        </HoverCardContent>
                    </HoverCard>
                    """),
            ],
            [
                new ApiPropSpec("OpenDelayMs", "int", "250", "Delay in milliseconds before opening on pointer hover."),
                new ApiPropSpec("CloseDelayMs", "int", "150", "Grace period in milliseconds before closing after pointer leave."),
                new ApiPropSpec("Open / DefaultOpen", "bool? / bool", "null / false", "Optional controlled or initial open state."),
                new ApiPropSpec("HoverCardContent.Side", "Side", "Side.Bottom", "Preferred placement relative to the trigger."),
                new ApiPropSpec("HoverCardContent.Align", "PopperAlign", "PopperAlign.Center", "Alignment along the trigger cross-axis."),
            ],
            "Use HoverCard for read-only supplementary context; use Popover when the user needs to click inputs or submit forms.");

        var tooltipPlayground = new ComponentPlaygroundSpec(
            "Tooltip",
            [
                new PlaygroundKnob(
                    "Content",
                    PlaygroundKnobKind.Text,
                    "Copy link",
                    Group: "Content",
                    Presets: ["Copy link", "Share with your team", "Save workspace (⌘S)"]),
                new PlaygroundKnob(
                    "Side",
                    PlaygroundKnobKind.Choice,
                    "Top",
                    Group: "Placement",
                    Choices:
                    [
                        new PlaygroundChoice("Top", "Top"),
                        new PlaygroundChoice("Right", "Right"),
                        new PlaygroundChoice("Bottom", "Bottom"),
                        new PlaygroundChoice("Left", "Left"),
                    ]),
                new PlaygroundKnob("DelayMs", PlaygroundKnobKind.Number, 150, Group: "Timing", Min: 0, Max: 600, Step: 50, IsInteger: true),
            ],
            (values, _) =>
            {
                string content = BatchB_String(values, "Content", "Copy link");
                var side = BatchB_ParseSide(BatchB_String(values, "Side", "Top"));
                int delay = BatchB_Int(values, "DelayMs", 150);
                return new Tooltip
                {
                    Content = content,
                    Side = side,
                    DelayMs = delay,
                    Children = [new ArcButton { Variant = ButtonVariant.Secondary, Children = ["Hover or focus me"] }],
                };
            },
            values =>
            {
                string content = BatchB_EscapeAttr(BatchB_String(values, "Content", "Copy link"));
                string side = BatchB_String(values, "Side", "Top");
                int delay = BatchB_Int(values, "DelayMs", 150);
                return $"""
                @using AwA.Arc

                <Tooltip Content="{content}" Side="@Side.{side}" DelayMs="{delay}">
                    <Button Variant="@ButtonVariant.Secondary">Hover or focus me</Button>
                </Tooltip>
                """;
            },
            values =>
            {
                string content = BatchB_EscapeCs(BatchB_String(values, "Content", "Copy link"));
                string side = BatchB_String(values, "Side", "Top");
                int delay = BatchB_Int(values, "DelayMs", 150);
                return $$"""
                new Tooltip
                {
                    Content = "{{content}}",
                    Side = Side.{{side}},
                    DelayMs = {{delay}},
                    Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Hover or focus me"] }],
                };
                """;
            });

        map["tooltip"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "High-contrast pill hint displayed on pointer hover or keyboard focus with configurable placement and delay.",
                    _ => new Tooltip
                    {
                        Content = "Copy link",
                        Side = Side.Top,
                        DelayMs = 150,
                        Children = [new ArcButton { Variant = ButtonVariant.Secondary, Children = ["Hover or focus me"] }],
                    },
                    """
                    new Tooltip
                    {
                        Content = "Copy link",
                        Side = Side.Top,
                        DelayMs = 150,
                        Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Hover or focus me"] }],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Tooltip Content="Copy link" Side="@Side.Top" DelayMs="150">
                        <Button Variant="@ButtonVariant.Secondary">Hover or focus me</Button>
                    </Tooltip>
                    """,
                    Playground: tooltipPlayground),

                new ComponentDemoSection(
                    "Sides",
                    "Anchor hints to any edge; tooltips automatically flip if they would overflow the viewport.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center gap-3",
                        Children =
                        [
                            new Tooltip { Content = "Copy link", Side = Side.Top, DelayMs = 150, Children = [new ArcButton { Variant = ButtonVariant.Secondary, Children = ["Top"] }] },
                            new Tooltip { Content = "Share with your team", Side = Side.Bottom, DelayMs = 150, Children = [new ArcButton { Variant = ButtonVariant.Secondary, Children = ["Bottom"] }] },
                            new Tooltip { Content = "Archive", Side = Side.Left, DelayMs = 150, Children = [new ArcButton { Variant = ButtonVariant.Secondary, Children = ["Left"] }] },
                            new Tooltip { Content = "Delete forever", Side = Side.Right, DelayMs = 150, Children = [new ArcButton { Variant = ButtonVariant.Secondary, Children = ["Right"] }] },
                        ],
                    },
                    """
                    new Tooltip { Content = "Copy link", Side = Side.Top, Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Top"] }] };
                    new Tooltip { Content = "Share with your team", Side = Side.Bottom, Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Bottom"] }] };
                    new Tooltip { Content = "Archive", Side = Side.Left, Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Left"] }] };
                    new Tooltip { Content = "Delete forever", Side = Side.Right, Children = [new Button { Variant = ButtonVariant.Secondary, Children = ["Right"] }] };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-3">
                        <Tooltip Content="Copy link" Side="@Side.Top"><Button Variant="@ButtonVariant.Secondary">Top</Button></Tooltip>
                        <Tooltip Content="Share with your team" Side="@Side.Bottom"><Button Variant="@ButtonVariant.Secondary">Bottom</Button></Tooltip>
                        <Tooltip Content="Archive" Side="@Side.Left"><Button Variant="@ButtonVariant.Secondary">Left</Button></Tooltip>
                        <Tooltip Content="Delete forever" Side="@Side.Right"><Button Variant="@ButtonVariant.Secondary">Right</Button></Tooltip>
                    </div>
                    """),

                new ComponentDemoSection(
                    "Icon Toolbar",
                    "Pair concise keyboard-shortcut tooltips with icon-only buttons for accessible compact toolbars.",
                    toasts => new Div
                    {
                        Class = "inline-flex items-center gap-1 rounded-panel border border-border bg-surface p-1 shadow-resting",
                        Children =
                        [
                            new Tooltip
                            {
                                Content = "Bold (⌘B)",
                                DelayMs = 120,
                                Children = [new ArcButton { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, Children = [Glyph(ArcIcons.Bold)], OnClick = _ => toasts.Show("Toggled Bold") }],
                            },
                            new Tooltip
                            {
                                Content = "Italic (⌘I)",
                                DelayMs = 120,
                                Children = [new ArcButton { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, Children = [Glyph(ArcIcons.Italic)], OnClick = _ => toasts.Show("Toggled Italic") }],
                            },
                            new Tooltip
                            {
                                Content = "Underline (⌘U)",
                                DelayMs = 120,
                                Children = [new ArcButton { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, Children = [Glyph(ArcIcons.Underline)], OnClick = _ => toasts.Show("Toggled Underline") }],
                            },
                            new Tooltip
                            {
                                Content = "Insert link (⌘K)",
                                DelayMs = 120,
                                Children = [new ArcButton { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, Children = [Glyph(ArcIcons.Link)], OnClick = _ => toasts.Show("Link dialog opened") }],
                            },
                        ],
                    },
                    """
                    new Tooltip
                    {
                        Content = "Bold (⌘B)",
                        DelayMs = 120,
                        Children = [new Button { Variant = ButtonVariant.Ghost, Size = ControlSize.Small, Children = [icon] }],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="inline-flex items-center gap-1 rounded-panel border border-border bg-surface p-1">
                        <Tooltip Content="Bold (⌘B)" DelayMs="120">
                            <Button Variant="@ButtonVariant.Ghost" Size="@ControlSize.Small" @onclick="ToggleBold">B</Button>
                        </Tooltip>
                        <Tooltip Content="Italic (⌘I)" DelayMs="120">
                            <Button Variant="@ButtonVariant.Ghost" Size="@ControlSize.Small" @onclick="ToggleItalic">I</Button>
                        </Tooltip>
                    </div>
                    """),
            ],
            [
                new ApiPropSpec("Content", "string?", "null", "Short plain-text hint displayed inside the high-contrast pill."),
                new ApiPropSpec("Side", "Side", "Side.Top", "Preferred edge relative to the wrapped trigger."),
                new ApiPropSpec("SideOffset", "float", "6f", "Distance in pixels between trigger and tooltip pill."),
                new ApiPropSpec("DelayMs", "int", "300", "Hover delay in milliseconds before showing the tooltip."),
                new ApiPropSpec("CloseDelayMs", "int", "100", "Delay in milliseconds before hiding after pointer leave."),
            ]);
    }

    private static Drawer BuildDrawerButton(DrawerSide side, string label, string title, string description, ToastStore toasts) => new Drawer
    {
        Children =
        [
            new DrawerTrigger
            {
                AsChild = true,
                Children = [new ArcButton { Variant = ButtonVariant.Secondary, Children = [label] }],
            },
            new DrawerContent
            {
                Side = side,
                Children =
                [
                    new DrawerHeader
                    {
                        Children =
                        [
                            new DrawerTitle { Children = [title] },
                            new DrawerDescription { Children = [description] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-3 py-2 text-sm text-secondary",
                        Children =
                        [
                            new Div
                            {
                                Class = "rounded-control border border-border bg-surface p-3.5 text-foreground",
                                Children =
                                [
                                    new UIText($"Docked side: DrawerSide.{side}") { Class = "font-medium text-foreground" },
                                    new UIText("Press Escape or click the scrim backdrop to dismiss smoothly.") { Class = "mt-1 text-xs text-secondary" },
                                ],
                            },
                        ],
                    },
                    new DrawerFooter
                    {
                        Children =
                        [
                            new DrawerClose
                            {
                                AsChild = true,
                                Children = [new ArcButton { Variant = ButtonVariant.Secondary, Children = ["Cancel"] }],
                            },
                            new DrawerClose
                            {
                                AsChild = true,
                                Children =
                                [
                                    new ArcButton
                                    {
                                        Children = ["Apply"],
                                        OnClick = _ => toasts.Show("Drawer saved", $"Applied changes from {side} drawer.", ToastTone.Success),
                                    },
                                ],
                            },
                        ],
                    },
                ],
            },
        ],
    };

    private static ArcPopover BuildSidePopover(Side side, string label) => new ArcPopover
    {
        Children =
        [
            new PopoverTrigger
            {
                AsChild = true,
                Children = [new ArcButton { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = [label] }],
            },
            new PopoverContent
            {
                Side = side,
                Class = "w-56",
                Children =
                [
                    new UIText($"Side.{side}") { Class = "text-sm font-semibold text-foreground" },
                    new UIText("Automatically flips if viewport space runs out.") { Class = "mt-1 text-xs text-secondary" },
                ],
            },
        ],
    };

    // =========================================================================
    // 3. Navigation: tabs, breadcrumb, pagination
    // =========================================================================

    private static void RegisterNavigation(Dictionary<string, ComponentPageSpec> map)
    {
        var tabsPlayground = new ComponentPlaygroundSpec(
            "Tabs",
            [
                new PlaygroundKnob(
                    "Variant",
                    PlaygroundKnobKind.Choice,
                    "Pill",
                    Group: "Appearance",
                    Choices:
                    [
                        new PlaygroundChoice("Pill", "Pill"),
                        new PlaygroundChoice("Line", "Line"),
                    ]),
                new PlaygroundKnob("ShowIcons", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            ],
            (values, _) =>
            {
                var variant = BatchB_ParseTabsVariant(BatchB_String(values, "Variant", "Pill"));
                bool showIcons = BatchB_Bool(values, "ShowIcons", true);
                string panelClass = variant == TabsVariant.Pill
                    ? "rounded-panel border border-border bg-surface p-4 text-sm text-secondary"
                    : "pt-3 text-sm text-secondary";
                return new Tabs
                {
                    DefaultValue = "overview",
                    Variant = variant,
                    Class = "w-full max-w-lg",
                    Children =
                    [
                        new TabsList
                        {
                            Children =
                            [
                                new TabsTrigger { Value = "overview", Icon = showIcons ? ArcIcons.LayoutGrid : null, Children = ["Overview"] },
                                new TabsTrigger { Value = "activity", Icon = showIcons ? ArcIcons.Activity : null, Children = ["Activity"] },
                                new TabsTrigger { Value = "settings", Icon = showIcons ? ArcIcons.Settings : null, Children = ["Settings"] },
                                new TabsTrigger { Value = "archived", Disabled = true, Children = ["Archived"] },
                            ],
                        },
                        new TabsContent
                        {
                            Value = "overview",
                            Class = panelClass,
                            Children = ["Revenue is up 12% this quarter. Three new regions went live and churn held steady."],
                        },
                        new TabsContent
                        {
                            Value = "activity",
                            Class = panelClass,
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col gap-2 text-sm text-secondary",
                                    Children =
                                    [
                                        new UIText("Maya merged \"Billing v2\" · 2h ago"),
                                        new UIText("Leo opened 3 issues · 5h ago"),
                                        new UIText("Ana deployed to production · yesterday"),
                                        new UIText("Kai rotated the API keys · 2 days ago"),
                                    ],
                                },
                            ],
                        },
                        new TabsContent
                        {
                            Value = "settings",
                            Class = panelClass,
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col gap-3",
                                    Children =
                                    [
                                        new UIText("Workspace name, members and billing live here.") { Class = "text-sm text-secondary" },
                                        new Switch { Label = "Email digests", DefaultChecked = true },
                                    ],
                                },
                            ],
                        },
                    ],
                };
            },
            values =>
            {
                string variant = BatchB_String(values, "Variant", "Pill");
                bool showIcons = BatchB_Bool(values, "ShowIcons", true);
                string ovIcon = showIcons ? " Icon=\"@ArcIcons.LayoutGrid\"" : "";
                string actIcon = showIcons ? " Icon=\"@ArcIcons.Activity\"" : "";
                string setIcon = showIcons ? " Icon=\"@ArcIcons.Settings\"" : "";
                return $"""
                @using AwA.Arc

                <Tabs DefaultValue="overview" Variant="@TabsVariant.{variant}" class="w-full max-w-lg">
                    <TabsList>
                        <TabsTrigger Value="overview"{ovIcon}>Overview</TabsTrigger>
                        <TabsTrigger Value="activity"{actIcon}>Activity</TabsTrigger>
                        <TabsTrigger Value="settings"{setIcon}>Settings</TabsTrigger>
                        <TabsTrigger Value="archived" Disabled="true">Archived</TabsTrigger>
                    </TabsList>
                    <TabsContent Value="overview">
                        <text>Revenue is up 12% this quarter. Three new regions went live and churn held steady.</text>
                    </TabsContent>
                    <TabsContent Value="activity">
                        <text>Maya merged "Billing v2" · 2h ago</text>
                    </TabsContent>
                    <TabsContent Value="settings">
                        <Switch Label="Email digests" DefaultChecked="true" />
                    </TabsContent>
                </Tabs>
                """;
            },
            values =>
            {
                string variant = BatchB_String(values, "Variant", "Pill");
                bool showIcons = BatchB_Bool(values, "ShowIcons", true);
                string ovIcon = showIcons ? ", Icon = ArcIcons.LayoutGrid" : "";
                string actIcon = showIcons ? ", Icon = ArcIcons.Activity" : "";
                string setIcon = showIcons ? ", Icon = ArcIcons.Settings" : "";
                return $$"""
                new Tabs
                {
                    DefaultValue = "overview",
                    Variant = TabsVariant.{{variant}},
                    Children =
                    [
                        new TabsList
                        {
                            Children =
                            [
                                new TabsTrigger { Value = "overview"{{ovIcon}}, Children = ["Overview"] },
                                new TabsTrigger { Value = "activity"{{actIcon}}, Children = ["Activity"] },
                                new TabsTrigger { Value = "settings"{{setIcon}}, Children = ["Settings"] },
                                new TabsTrigger { Value = "archived", Disabled = true, Children = ["Archived"] },
                            ],
                        },
                        new TabsContent { Value = "overview", Children = [new Text("Revenue is up 12% this quarter.")] },
                        new TabsContent { Value = "activity", Children = [new Text("Maya merged Billing v2 · 2h ago")] },
                        new TabsContent { Value = "settings", Children = [new Switch { Label = "Email digests", DefaultChecked = true }] },
                    ],
                };
                """;
            });

        map["tabs"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Default",
                    "Sliding-indicator tab bar coordinating active triggers and blur-swapped tab panels across Pill and Line variants.",
                    _ => new Tabs
                    {
                        DefaultValue = "overview",
                        Variant = TabsVariant.Pill,
                        Class = "w-full max-w-lg",
                        Children =
                        [
                            new TabsList
                            {
                                Children =
                                [
                                    new TabsTrigger { Value = "overview", Icon = ArcIcons.LayoutGrid, Children = ["Overview"] },
                                    new TabsTrigger { Value = "activity", Icon = ArcIcons.Activity, Children = ["Activity"] },
                                    new TabsTrigger { Value = "settings", Icon = ArcIcons.Settings, Children = ["Settings"] },
                                    new TabsTrigger { Value = "archived", Disabled = true, Children = ["Archived"] },
                                ],
                            },
                            new TabsContent
                            {
                                Value = "overview",
                                Class = "rounded-panel border border-border bg-surface p-4 text-sm text-secondary",
                                Children = ["Revenue is up 12% this quarter. Three new regions went live and churn held steady."],
                            },
                            new TabsContent
                            {
                                Value = "activity",
                                Class = "rounded-panel border border-border bg-surface p-4 text-sm text-secondary",
                                Children = ["Maya merged \"Billing v2\" · 2h ago. Leo opened 3 issues · 5h ago."],
                            },
                            new TabsContent
                            {
                                Value = "settings",
                                Class = "rounded-panel border border-border bg-surface p-4 text-sm text-secondary",
                                Children = ["Workspace name, members and billing live here."],
                            },
                        ],
                    },
                    """
                    new Tabs
                    {
                        DefaultValue = "overview",
                        Variant = TabsVariant.Pill,
                        Children =
                        [
                            new TabsList
                            {
                                Children =
                                [
                                    new TabsTrigger { Value = "overview", Icon = ArcIcons.LayoutGrid, Children = ["Overview"] },
                                    new TabsTrigger { Value = "activity", Icon = ArcIcons.Activity, Children = ["Activity"] },
                                    new TabsTrigger { Value = "settings", Icon = ArcIcons.Settings, Children = ["Settings"] },
                                ],
                            },
                            new TabsContent { Value = "overview", Children = [new Text("Revenue is up 12% this quarter.")] },
                            new TabsContent { Value = "activity", Children = [new Text("Maya merged Billing v2 · 2h ago")] },
                            new TabsContent { Value = "settings", Children = [new Text("Workspace settings")] },
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Tabs DefaultValue="overview" Variant="@TabsVariant.Pill" class="w-full max-w-lg">
                        <TabsList>
                            <TabsTrigger Value="overview" Icon="@ArcIcons.LayoutGrid">Overview</TabsTrigger>
                            <TabsTrigger Value="activity" Icon="@ArcIcons.Activity">Activity</TabsTrigger>
                            <TabsTrigger Value="settings" Icon="@ArcIcons.Settings">Settings</TabsTrigger>
                        </TabsList>
                        <TabsContent Value="overview">
                            <text>Revenue is up 12% this quarter.</text>
                        </TabsContent>
                        <TabsContent Value="activity">
                            <text>Maya merged "Billing v2" · 2h ago</text>
                        </TabsContent>
                        <TabsContent Value="settings">
                            <text>Workspace name, members and billing live here.</text>
                        </TabsContent>
                    </Tabs>
                    """,
                    Playground: tabsPlayground),

                new ComponentDemoSection(
                    "Line Variant",
                    "Minimal bottom-bordered tab strip with a gliding accent underline indicator for page-level sections.",
                    _ => new Tabs
                    {
                        DefaultValue = "tokens",
                        Variant = TabsVariant.Line,
                        Class = "w-full max-w-lg",
                        Children =
                        [
                            new TabsList
                            {
                                Children =
                                [
                                    new TabsTrigger { Value = "tokens", Children = ["Tokens"] },
                                    new TabsTrigger { Value = "motion", Children = ["Motion"] },
                                    new TabsTrigger { Value = "legacy", Disabled = true, Children = ["Deprecated"] },
                                ],
                            },
                            new TabsContent
                            {
                                Value = "tokens",
                                Class = "pt-3 text-sm text-secondary",
                                Children = ["Semantic OKLCH ramps adapt automatically between light and dark appearances."],
                            },
                            new TabsContent
                            {
                                Value = "motion",
                                Class = "pt-3 text-sm text-secondary",
                                Children = ["Physical spring presets respect ArcMotionLevel (Full, Reduced, Off)."],
                            },
                        ],
                    },
                    """
                    new Tabs
                    {
                        DefaultValue = "tokens",
                        Variant = TabsVariant.Line,
                        Children =
                        [
                            new TabsList
                            {
                                Children =
                                [
                                    new TabsTrigger { Value = "tokens", Children = ["Tokens"] },
                                    new TabsTrigger { Value = "motion", Children = ["Motion"] },
                                    new TabsTrigger { Value = "legacy", Disabled = true, Children = ["Deprecated"] },
                                ],
                            },
                            new TabsContent { Value = "tokens", Children = [new Text("Token overview")] },
                            new TabsContent { Value = "motion", Children = [new Text("Motion overview")] },
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <Tabs DefaultValue="tokens" Variant="@TabsVariant.Line" class="w-full max-w-lg">
                        <TabsList>
                            <TabsTrigger Value="tokens">Tokens</TabsTrigger>
                            <TabsTrigger Value="motion">Motion</TabsTrigger>
                            <TabsTrigger Value="legacy" Disabled="true">Deprecated</TabsTrigger>
                        </TabsList>
                        <TabsContent Value="tokens">
                            <text>Semantic OKLCH ramps adapt automatically between light and dark appearances.</text>
                        </TabsContent>
                        <TabsContent Value="motion">
                            <text>Physical spring presets respect ArcMotionLevel (Full, Reduced, Off).</text>
                        </TabsContent>
                    </Tabs>
                    """),
            ],
            [
                new ApiPropSpec("Value / DefaultValue", "string? / string?", "null / null", "Controlled or initial active tab value matching TabsTrigger.Value."),
                new ApiPropSpec("ValueChanged", "Action<string>?", "null", "Callback fired whenever the active tab changes."),
                new ApiPropSpec("Variant", "TabsVariant", "TabsVariant.Pill", "Visual style of the tab strip (Pill or Line)."),
                new ApiPropSpec("TabsTrigger.Icon", "SvgDocument?", "null", "Optional leading Lucide glyph rendered inside the tab button."),
                new ApiPropSpec("TabsContent.ForceMount", "bool", "false", "Keeps inactive tab panels mounted in the tree with display:none."),
            ]);

        map["breadcrumb"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Default",
                    "Hierarchical path trail with interactive ancestor links, chevron separators, and bold current-page emphasis.",
                    toasts => new Breadcrumb
                    {
                        Items =
                        [
                            new BreadcrumbItem("Workspace", OnClick: () => toasts.Show("Navigated", "Jumped to Workspace root.")),
                            new BreadcrumbItem("Design System", OnClick: () => toasts.Show("Navigated", "Jumped to Design System.")),
                            new BreadcrumbItem("Navigation", OnClick: () => toasts.Show("Navigated", "Jumped to Navigation category.")),
                            new BreadcrumbItem("Breadcrumb", IsCurrent: true),
                        ],
                    },
                    """
                    new Breadcrumb
                    {
                        Items =
                        [
                            new BreadcrumbItem("Workspace", OnClick: GoWorkspace),
                            new BreadcrumbItem("Design System", OnClick: GoDesignSystem),
                            new BreadcrumbItem("Navigation", OnClick: GoNavigation),
                            new BreadcrumbItem("Breadcrumb", IsCurrent: true),
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Breadcrumb Items="@trail" />

                    @code {
                        IReadOnlyList<BreadcrumbItem> trail =>
                        [
                            new BreadcrumbItem("Workspace", OnClick: GoWorkspace),
                            new BreadcrumbItem("Design System", OnClick: GoDesignSystem),
                            new BreadcrumbItem("Navigation", OnClick: GoNavigation),
                            new BreadcrumbItem("Breadcrumb", IsCurrent: true),
                        ];
                    }
                    """),

                new ComponentDemoSection(
                    "Custom Separator",
                    "Supply any Node to Separator to replace the default chevron glyph.",
                    toasts => new Breadcrumb
                    {
                        Separator = new UIText("/") { Class = "px-0.5 text-muted" },
                        Items =
                        [
                            new BreadcrumbItem("src", OnClick: () => toasts.Show("Opened /src")),
                            new BreadcrumbItem("AwA.Arc", OnClick: () => toasts.Show("Opened /src/AwA.Arc")),
                            new BreadcrumbItem("Navigation", OnClick: () => toasts.Show("Opened /src/AwA.Arc/Navigation")),
                            new BreadcrumbItem("Breadcrumb.cs", IsCurrent: true),
                        ],
                    },
                    """
                    new Breadcrumb
                    {
                        Separator = new Text("/") { Class = "text-muted" },
                        Items =
                        [
                            new BreadcrumbItem("src", OnClick: OpenSrc),
                            new BreadcrumbItem("AwA.Arc", OnClick: OpenArc),
                            new BreadcrumbItem("Breadcrumb.cs", IsCurrent: true),
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <Breadcrumb Separator="@slash" Items="@pathItems" />

                    @code {
                        Node slash => new Text("/") { Class = "px-0.5 text-muted" };
                        IReadOnlyList<BreadcrumbItem> pathItems =>
                        [
                            new BreadcrumbItem("src", OnClick: OpenSrc),
                            new BreadcrumbItem("AwA.Arc", OnClick: OpenArc),
                            new BreadcrumbItem("Breadcrumb.cs", IsCurrent: true),
                        ];
                    }
                    """),
            ],
            [
                new ApiPropSpec("Items", "IReadOnlyList<BreadcrumbItem>?", "null", "Ordered trail segments with Label, Href, OnClick, and IsCurrent."),
                new ApiPropSpec("Separator", "Node?", "ChevronRight", "Optional custom divider node rendered between segments."),
                new ApiPropSpec("Class", "string?", "null", "Additional Tailwind classes merged onto the nav root."),
                new ApiPropSpec("BreadcrumbItem.IsCurrent", "bool", "false", "Marks the final segment with aria-current=\"page\" and bold foreground."),
            ]);

        var paginationPlayground = new ComponentPlaygroundSpec(
            "Pagination",
            [
                new PlaygroundKnob("TotalPages", PlaygroundKnobKind.Number, 12, Group: "Range", Min: 3, Max: 30, Step: 1, IsInteger: true),
                new PlaygroundKnob("SiblingCount", PlaygroundKnobKind.Number, 1, Group: "Range", Min: 0, Max: 3, Step: 1, IsInteger: true),
            ],
            (values, toasts) => new BatchB_PaginationDemo
            {
                TotalPages = BatchB_Int(values, "TotalPages", 12),
                SiblingCount = BatchB_Int(values, "SiblingCount", 1),
                Toasts = toasts,
            },
            values =>
            {
                int total = BatchB_Int(values, "TotalPages", 12);
                int siblings = BatchB_Int(values, "SiblingCount", 1);
                return $$"""
                @using AwA.Arc

                <Pagination Page="@_page.Value"
                            TotalPages="{{total}}"
                            SiblingCount="{{siblings}}"
                            PageChanged="next => _page.Value = next" />

                @code {
                    readonly State<int> _page = new(3);
                }
                """;
            },
            values =>
            {
                int total = BatchB_Int(values, "TotalPages", 12);
                int siblings = BatchB_Int(values, "SiblingCount", 1);
                return $$"""
                new Pagination
                {
                    Page = _page.Value,
                    TotalPages = {{total}},
                    SiblingCount = {{siblings}},
                    PageChanged = next => _page.Value = next,
                };
                """;
            });

        map["pagination"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Default",
                    "Smart page selector with automatic ellipsis collapsing, active accent pill, and prev/next navigation.",
                    toasts => new BatchB_PaginationDemo { Toasts = toasts },
                    """
                    new Pagination
                    {
                        Page = currentPage,
                        TotalPages = 12,
                        SiblingCount = 1,
                        PageChanged = next => currentPage = next,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Pagination Page="@_page.Value"
                                TotalPages="12"
                                SiblingCount="1"
                                PageChanged="next => _page.Value = next" />

                    @code {
                        readonly State<int> _page = new(3);
                    }
                    """,
                    Playground: paginationPlayground),

                new ComponentDemoSection(
                    "Boundary Pages",
                    "Increase SiblingCount to reveal more neighboring page numbers around the active page.",
                    _ => new Pagination
                    {
                        DefaultPage = 8,
                        TotalPages = 20,
                        SiblingCount = 2,
                    },
                    """
                    new Pagination
                    {
                        DefaultPage = 8,
                        TotalPages = 20,
                        SiblingCount = 2,
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <Pagination DefaultPage="8" TotalPages="20" SiblingCount="2" />
                    """),
            ],
            [
                new ApiPropSpec("Page / DefaultPage", "int? / int", "null / 1", "Controlled or initial 1-based page index."),
                new ApiPropSpec("PageChanged", "Action<int>?", "null", "Callback raised when a different page is selected."),
                new ApiPropSpec("TotalPages", "int", "1", "Total number of available pages (clamped to >= 1)."),
                new ApiPropSpec("SiblingCount", "int", "1", "Number of page buttons shown on each side of the active page."),
                new ApiPropSpec("Class", "string?", "null", "Additional Tailwind classes merged onto the nav container."),
            ]);
    }

    // =========================================================================
    // 4. Expand: accordion, expandable-card, expandable-text, scroll-area, resizable-panels
    // =========================================================================

    private static void RegisterExpand(Dictionary<string, ComponentPageSpec> map)
    {
        var accordionPlayground = new ComponentPlaygroundSpec(
            "Accordion",
            [
                new PlaygroundKnob("Multiple", PlaygroundKnobKind.Switch, false, Group: "Behavior"),
                new PlaygroundKnob("Collapsible", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
                new PlaygroundKnob("Disabled", PlaygroundKnobKind.Switch, false, Group: "State"),
            ],
            (values, _) =>
            {
                bool multiple = BatchB_Bool(values, "Multiple", false);
                bool collapsible = BatchB_Bool(values, "Collapsible", true);
                bool disabled = BatchB_Bool(values, "Disabled", false);
                return new Accordion
                {
                    Key = multiple ? "faq-multi" : "faq-single",
                    DefaultValue = "free-plan",
                    DefaultValues = ["free-plan", "change-plans"],
                    Multiple = multiple,
                    Collapsible = collapsible,
                    Disabled = disabled,
                    Class = "w-full max-w-xl",
                    Children =
                    [
                        new AccordionItem
                        {
                            Value = "free-plan",
                            Title = "What is included in the free plan?",
                            Subtitle = "Projects, collaborators & history",
                            Children = ["Unlimited projects, three collaborators and a week of version history. Upgrade any time to add more people and keep history for a year."],
                        },
                        new AccordionItem
                        {
                            Value = "change-plans",
                            Title = "Can I change plans later?",
                            Subtitle = "Prorated automatically",
                            Children = ["Yes. Plan changes apply immediately and the difference is prorated on your next invoice."],
                        },
                        new AccordionItem
                        {
                            Value = "refunds",
                            Title = "How do refunds work?",
                            Subtitle = "30-day annual guarantee",
                            Children = ["Annual plans can be refunded within 30 days. Monthly plans can be cancelled at any time and stay active until the end of the period."],
                        },
                        new AccordionItem
                        {
                            Value = "nonprofits",
                            Title = "Do you offer discounts for nonprofits?",
                            Subtitle = "50% off every paid plan",
                            Children = ["Registered nonprofits and schools get 50% off every paid plan. Contact support with your registration details."],
                        },
                    ],
                };
            },
            values =>
            {
                bool multiple = BatchB_Bool(values, "Multiple", false);
                bool collapsible = BatchB_Bool(values, "Collapsible", true);
                bool disabled = BatchB_Bool(values, "Disabled", false);
                var attrs = new StringBuilder();
                if (multiple) attrs.Append(" Multiple=\"true\"");
                else attrs.Append(" DefaultValue=\"free-plan\"");
                if (!collapsible) attrs.Append(" Collapsible=\"false\"");
                if (disabled) attrs.Append(" Disabled=\"true\"");
                return $"""
                @using AwA.Arc

                <Accordion{attrs} class="w-full max-w-xl">
                    <AccordionItem Value="free-plan" Title="What is included in the free plan?">
                        <text>Unlimited projects, three collaborators and a week of version history.</text>
                    </AccordionItem>
                    <AccordionItem Value="change-plans" Title="Can I change plans later?">
                        <text>Yes. Plan changes apply immediately and the difference is prorated on your next invoice.</text>
                    </AccordionItem>
                    <AccordionItem Value="refunds" Title="How do refunds work?">
                        <text>Annual plans can be refunded within 30 days.</text>
                    </AccordionItem>
                    <AccordionItem Value="nonprofits" Title="Do you offer discounts for nonprofits?">
                        <text>Registered nonprofits and schools get 50% off every paid plan.</text>
                    </AccordionItem>
                </Accordion>
                """;
            },
            values =>
            {
                bool multiple = BatchB_Bool(values, "Multiple", false);
                bool collapsible = BatchB_Bool(values, "Collapsible", true);
                bool disabled = BatchB_Bool(values, "Disabled", false);
                var lines = new StringBuilder();
                if (multiple)
                {
                    lines.AppendLine("    Multiple = true,");
                    lines.AppendLine("    DefaultValues = [\"free-plan\", \"change-plans\"],");
                }
                else
                {
                    lines.AppendLine("    DefaultValue = \"free-plan\",");
                }
                if (!collapsible) lines.AppendLine("    Collapsible = false,");
                if (disabled) lines.AppendLine("    Disabled = true,");
                return $$"""
                new Accordion
                {
                {{lines}}    Children =
                    [
                        new AccordionItem { Value = "free-plan", Title = "What is included in the free plan?", Children = ["Unlimited projects, three collaborators and a week of version history."] },
                        new AccordionItem { Value = "change-plans", Title = "Can I change plans later?", Children = ["Yes. Plan changes apply immediately."] },
                        new AccordionItem { Value = "refunds", Title = "How do refunds work?", Children = ["Annual plans can be refunded within 30 days."] },
                        new AccordionItem { Value = "nonprofits", Title = "Do you offer discounts for nonprofits?", Children = ["Registered nonprofits and schools get 50% off every paid plan."] },
                    ],
                };
                """;
            });

        map["accordion"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Default",
                    "Multi-item FAQ disclosure list with spring-driven height transitions, rotating chevrons, and hairline dividers.",
                    _ => new Accordion
                    {
                        DefaultValue = "free-plan",
                        Collapsible = true,
                        Class = "w-full max-w-xl",
                        Children =
                        [
                            new AccordionItem
                            {
                                Value = "free-plan",
                                Title = "What is included in the free plan?",
                                Subtitle = "Projects, collaborators & history",
                                Children = ["Unlimited projects, three collaborators and a week of version history. Upgrade any time to add more people and keep history for a year."],
                            },
                            new AccordionItem
                            {
                                Value = "change-plans",
                                Title = "Can I change plans later?",
                                Subtitle = "Prorated automatically",
                                Children = ["Yes. Plan changes apply immediately and the difference is prorated on your next invoice."],
                            },
                            new AccordionItem
                            {
                                Value = "refunds",
                                Title = "How do refunds work?",
                                Subtitle = "30-day annual guarantee",
                                Children = ["Annual plans can be refunded within 30 days. Monthly plans can be cancelled at any time and stay active until the end of the period."],
                            },
                            new AccordionItem
                            {
                                Value = "nonprofits",
                                Title = "Do you offer discounts for nonprofits?",
                                Subtitle = "50% off every paid plan",
                                Children = ["Registered nonprofits and schools get 50% off every paid plan. Contact support with your registration details."],
                            },
                        ],
                    },
                    """
                    new Accordion
                    {
                        DefaultValue = "free-plan",
                        Collapsible = true,
                        Children =
                        [
                            new AccordionItem
                            {
                                Value = "free-plan",
                                Title = "What is included in the free plan?",
                                Children = ["Unlimited projects, three collaborators and a week of version history."],
                            },
                            new AccordionItem
                            {
                                Value = "change-plans",
                                Title = "Can I change plans later?",
                                Children = ["Yes. Plan changes apply immediately and the difference is prorated on your next invoice."],
                            },
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Accordion DefaultValue="free-plan" Collapsible="true" class="w-full max-w-xl">
                        <AccordionItem Value="free-plan" Title="What is included in the free plan?">
                            <text>Unlimited projects, three collaborators and a week of version history.</text>
                        </AccordionItem>
                        <AccordionItem Value="change-plans" Title="Can I change plans later?">
                            <text>Yes. Plan changes apply immediately and the difference is prorated on your next invoice.</text>
                        </AccordionItem>
                        <AccordionItem Value="refunds" Title="How do refunds work?">
                            <text>Annual plans can be refunded within 30 days.</text>
                        </AccordionItem>
                        <AccordionItem Value="nonprofits" Title="Do you offer discounts for nonprofits?">
                            <text>Registered nonprofits and schools get 50% off every paid plan.</text>
                        </AccordionItem>
                    </Accordion>
                    """,
                    Playground: accordionPlayground),

                new ComponentDemoSection(
                    "Multiple",
                    "Enable Multiple = true so users can keep several FAQ sections expanded simultaneously.",
                    _ => new Accordion
                    {
                        Multiple = true,
                        DefaultValues = ["free-plan", "change-plans"],
                        Class = "w-full max-w-xl",
                        Children =
                        [
                            new AccordionItem
                            {
                                Value = "free-plan",
                                Title = "What is included in the free plan?",
                                Children = ["Unlimited projects, three collaborators and a week of version history. Upgrade any time to add more people and keep history for a year."],
                            },
                            new AccordionItem
                            {
                                Value = "change-plans",
                                Title = "Can I change plans later?",
                                Children = ["Yes. Plan changes apply immediately and the difference is prorated on your next invoice."],
                            },
                            new AccordionItem
                            {
                                Value = "refunds",
                                Title = "How do refunds work?",
                                Children = ["Annual plans can be refunded within 30 days. Monthly plans can be cancelled at any time and stay active until the end of the period."],
                            },
                            new AccordionItem
                            {
                                Value = "enterprise",
                                Title = "Custom SSO agreement (disabled)",
                                Disabled = true,
                                Children = ["Managed directly by your account team."],
                            },
                        ],
                    },
                    """
                    new Accordion
                    {
                        Multiple = true,
                        DefaultValues = ["free-plan", "change-plans"],
                        Children =
                        [
                            new AccordionItem { Value = "free-plan", Title = "What is included in the free plan?", Children = ["..."] },
                            new AccordionItem { Value = "change-plans", Title = "Can I change plans later?", Children = ["..."] },
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <Accordion Multiple="true" DefaultValues="@openKeys" class="w-full max-w-xl">
                        <AccordionItem Value="free-plan" Title="What is included in the free plan?">
                            <text>Unlimited projects, three collaborators and a week of version history.</text>
                        </AccordionItem>
                        <AccordionItem Value="change-plans" Title="Can I change plans later?">
                            <text>Yes. Plan changes apply immediately and the difference is prorated.</text>
                        </AccordionItem>
                        <AccordionItem Value="enterprise" Title="Custom SSO agreement (disabled)" Disabled="true">
                            <text>Managed directly by your account team.</text>
                        </AccordionItem>
                    </Accordion>

                    @code {
                        IReadOnlyList<string> openKeys => ["free-plan", "change-plans"];
                    }
                    """),
            ],
            [
                new ApiPropSpec("Value / DefaultValue", "string? / string", "null / \"\"", "Controlled or initial expanded key in single-open mode."),
                new ApiPropSpec("Multiple", "bool", "false", "Allows more than one AccordionItem to remain open at once."),
                new ApiPropSpec("Values / DefaultValues", "IReadOnlyList<string>?", "null", "Controlled or initial set of open keys when Multiple is true."),
                new ApiPropSpec("Collapsible", "bool", "true", "Allows closing the currently open item in single-open mode."),
                new ApiPropSpec("AccordionItem.Subtitle", "string?", "null", "Optional muted secondary line beneath the item heading."),
            ]);

        map["expandable-card"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Default",
                    "Elevated Arc surface card whose detail body expands smoothly when the header is clicked.",
                    toasts => new Div
                    {
                        Class = "flex w-full max-w-xl flex-col gap-3",
                        Children =
                        [
                            new ExpandableCard
                            {
                                Title = "Webhook delivery log",
                                Description = "POST https://api.arc.design/v1/hooks/deploy",
                                Badge = "200 OK",
                                DefaultExpanded = true,
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex flex-col gap-2 text-sm text-secondary",
                                        Children =
                                        [
                                            new UIText("Delivered in 118 ms to eu-west-1 with HMAC-SHA256 signature verified."),
                                            new Div
                                            {
                                                Class = "flex items-center gap-2 pt-1",
                                                Children =
                                                [
                                                    new ArcButton
                                                    {
                                                        Size = ControlSize.Small,
                                                        Variant = ButtonVariant.Secondary,
                                                        Children = [Glyph(ArcIcons.RefreshCw, "size-3.5"), new UIText("Replay webhook")],
                                                        OnClick = _ => toasts.Show("Webhook replayed", "Returned 200 OK in 94 ms.", ToastTone.Success),
                                                    },
                                                ],
                                            },
                                        ],
                                    },
                                ],
                            },
                            new ExpandableCard
                            {
                                Title = "Environment secrets",
                                Description = "4 encrypted variables scoped to production",
                                Badge = "Protected",
                                Children =
                                [
                                    new UIText("Secrets are injected at container startup and masked automatically in build logs.") { Class = "text-sm text-secondary" },
                                ],
                            },
                        ],
                    },
                    """
                    new ExpandableCard
                    {
                        Title = "Webhook delivery log",
                        Description = "POST https://api.arc.design/v1/hooks/deploy",
                        Badge = "200 OK",
                        DefaultExpanded = true,
                        Children = [new Text("Delivered in 118 ms with verified signature.")],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex w-full max-w-xl flex-col gap-3">
                        <ExpandableCard Title="Webhook delivery log"
                                        Description="POST https://api.arc.design/v1/hooks/deploy"
                                        Badge="200 OK"
                                        DefaultExpanded="true">
                            <text class="text-sm text-secondary">Delivered in 118 ms to eu-west-1 with HMAC-SHA256 signature verified.</text>
                        </ExpandableCard>
                        <ExpandableCard Title="Environment secrets"
                                        Description="4 encrypted variables scoped to production"
                                        Badge="Protected">
                            <text class="text-sm text-secondary">Secrets are injected at container startup and masked in build logs.</text>
                        </ExpandableCard>
                    </div>
                    """),
            ],
            [
                new ApiPropSpec("Title", "string", "\"\"", "Primary header title rendered inside the clickable header bar."),
                new ApiPropSpec("Description", "string?", "null", "Optional muted summary shown beneath the title."),
                new ApiPropSpec("Badge", "string?", "null", "Optional compact pill badge positioned beside the title."),
                new ApiPropSpec("Expanded / DefaultExpanded", "bool? / bool", "null / false", "Controlled or initial expansion state."),
                new ApiPropSpec("ExpandedChanged", "Action<bool>?", "null", "Callback fired whenever the card expands or collapses."),
            ]);

        map["expandable-text"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Default",
                    "Long-form copy truncated cleanly at PreviewLength with an inline accent toggle button.",
                    _ => new Div
                    {
                        Class = "w-full max-w-xl rounded-panel border border-border bg-surface p-5 shadow-resting",
                        Children =
                        [
                            new ExpandableText
                            {
                                PreviewLength = 150,
                                Text = "AwA.Arc combines perceptually uniform OKLCH color ramps, damped harmonic spring physics, and accessible Radix-inspired primitives into a cohesive cross-platform UI kit. Every component adapts seamlessly across light and dark appearances, compact and comfortable density scales, and eight curated accent palettes without requiring manual stylesheet overrides.",
                            },
                        ],
                    },
                    """
                    new ExpandableText
                    {
                        PreviewLength = 150,
                        MoreLabel = "Show more",
                        LessLabel = "Show less",
                        Text = "Long release notes or product description...",
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <ExpandableText PreviewLength="150"
                                    MoreLabel="Show more"
                                    LessLabel="Show less"
                                    Text="AwA.Arc combines perceptually uniform OKLCH color ramps, damped harmonic spring physics, and accessible primitives into a cohesive cross-platform UI kit." />
                    """),

                new ComponentDemoSection(
                    "Custom Toggle Labels",
                    "Customize MoreLabel and LessLabel to match editorial or changelog copy.",
                    _ => new Div
                    {
                        Class = "w-full max-w-xl rounded-panel border border-border bg-surface p-5 shadow-resting",
                        Children =
                        [
                            new ExpandableText
                            {
                                PreviewLength = 95,
                                MoreLabel = "Read full release note",
                                LessLabel = "Collapse note",
                                Text = "Release 0.1.0 introduces 67 components across 22 categories, including interactive charts, freehand signature capture, elastic overscroll sliders, and zero-reflection NativeAOT compilation.",
                            },
                        ],
                    },
                    """
                    new ExpandableText
                    {
                        PreviewLength = 95,
                        MoreLabel = "Read full release note",
                        LessLabel = "Collapse note",
                        Text = "Release 0.1.0 introduces 67 components...",
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <ExpandableText PreviewLength="95"
                                    MoreLabel="Read full release note"
                                    LessLabel="Collapse note"
                                    Text="Release 0.1.0 introduces 67 components across 22 categories, including interactive charts and NativeAOT compilation." />
                    """),
            ],
            [
                new ApiPropSpec("Text", "string", "\"\"", "Full text content to display or truncate."),
                new ApiPropSpec("PreviewLength", "int", "160", "Character threshold beyond which text is truncated with an ellipsis."),
                new ApiPropSpec("MoreLabel", "string", "\"Show more\"", "Toggle label displayed while collapsed."),
                new ApiPropSpec("LessLabel", "string", "\"Show less\"", "Toggle label displayed while expanded."),
                new ApiPropSpec("Expanded / ExpandedChanged", "bool? / Action<bool>?", "null", "Optional controlled expansion state and change callback."),
            ]);

        map["scroll-area"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Vertical",
                    "Bounded vertical scroll viewport backed by a stable ScrollController and keyboard focus ring.",
                    _ =>
                    {
                        var rows = new NodeList();
                        string[] versions =
                        [
                            "v0.1.0 — Initial Arc component suite",
                            "v0.1.1 — OKLCH accent generator & 8 presets",
                            "v0.1.2 — Spring press-scale & ElasticSlider",
                            "v0.1.3 — Popover collision flipping",
                            "v0.1.4 — BottomSheet drag-to-dismiss gesture",
                            "v0.1.5 — Charts: Sparkline, Bar, Line, Donut, Gauge",
                            "v0.1.6 — Table sorting & row selection",
                            "v0.1.7 — ResizablePanels keyboard & double-click reset",
                            "v0.1.8 — ToastStack FIFO clock-driven auto-dismiss",
                            "v0.1.9 — AwA.Arc.Themes.Corners squircle profiles",
                        ];
                        for (int i = 0; i < versions.Length; i++)
                        {
                            rows.Add(new Div
                            {
                                Key = i,
                                Class = "flex items-center justify-between border-b border-border-subtle px-4 py-2.5 last:border-b-0 text-sm",
                                Children =
                                [
                                    new UIText(versions[i]) { Class = "text-foreground" },
                                    new UIText($"#{10 + i}") { Class = "text-xs text-muted tabular-nums" },
                                ],
                            });
                        }

                        return new ScrollArea
                        {
                            MaxHeight = "220px",
                            Class = "w-full max-w-md rounded-panel border border-border bg-surface shadow-resting",
                            Children = [new Div { Class = "flex flex-col", Children = rows }],
                        };
                    },
                    """
                    new ScrollArea
                    {
                        MaxHeight = "220px",
                        Orientation = ScrollOrientation.Vertical,
                        Class = "w-full max-w-md rounded-panel border border-border bg-surface",
                        Children = [changelogList],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <ScrollArea MaxHeight="220px" Orientation="@ScrollOrientation.Vertical" class="w-full max-w-md rounded-panel border border-border bg-surface">
                        <div class="flex flex-col divide-y divide-border-subtle">
                            <div class="px-4 py-2.5 text-sm">v0.1.0 — Initial Arc component suite</div>
                            <div class="px-4 py-2.5 text-sm">v0.1.1 — OKLCH accent generator &amp; 8 presets</div>
                            <div class="px-4 py-2.5 text-sm">v0.1.2 — Spring press-scale &amp; ElasticSlider</div>
                        </div>
                    </ScrollArea>
                    """),

                new ComponentDemoSection(
                    "Horizontal Strip",
                    "Set Orientation = ScrollOrientation.Horizontal for overflowing galleries and card strips.",
                    _ =>
                    {
                        var cards = new NodeList();
                        string[] presets = ["Indigo", "Emerald", "Amber", "Rose", "Violet", "Cyan", "Slate", "Coral"];
                        for (int i = 0; i < presets.Length; i++)
                        {
                            cards.Add(new Div
                            {
                                Key = i,
                                Class = "flex h-20 w-36 shrink-0 flex-col justify-between rounded-control border border-border bg-surface-raised p-3 shadow-resting",
                                Children =
                                [
                                    new UIText(presets[i]) { Class = "text-sm font-semibold text-foreground" },
                                    new UIText("Accent ramp") { Class = "text-xs text-muted" },
                                ],
                            });
                        }

                        return new ScrollArea
                        {
                            Orientation = ScrollOrientation.Horizontal,
                            Class = "w-full max-w-lg rounded-panel border border-border bg-surface-muted/50",
                            ViewportClass = "p-3",
                            Children = [new Div { Class = "flex flex-row gap-3 w-max", Children = cards }],
                        };
                    },
                    """
                    new ScrollArea
                    {
                        Orientation = ScrollOrientation.Horizontal,
                        Class = "w-full max-w-lg rounded-panel border border-border",
                        ViewportClass = "p-3",
                        Children = [new Div { Class = "flex flex-row gap-3 w-max", Children = cards }],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <ScrollArea Orientation="@ScrollOrientation.Horizontal" class="w-full max-w-lg rounded-panel border border-border" ViewportClass="p-3">
                        <div class="flex flex-row gap-3 w-max">
                            <div class="h-20 w-36 shrink-0 rounded-control border border-border bg-surface-raised p-3">Indigo</div>
                            <div class="h-20 w-36 shrink-0 rounded-control border border-border bg-surface-raised p-3">Emerald</div>
                            <div class="h-20 w-36 shrink-0 rounded-control border border-border bg-surface-raised p-3">Amber</div>
                        </div>
                    </ScrollArea>
                    """),
            ],
            [
                new ApiPropSpec("MaxHeight", "string?", "null", "Optional CSS max-height constraint applied to the root and viewport."),
                new ApiPropSpec("Orientation", "ScrollOrientation", "Vertical", "Scrollable axis configuration: Vertical, Horizontal, or Both."),
                new ApiPropSpec("ScrollController", "ScrollController?", "null", "Optional external ScrollController for programmatic scrolling."),
                new ApiPropSpec("Children", "NodeList?", "null", "Content rendered inside the scrollable viewport."),
                new ApiPropSpec("Class", "string?", "null", "Additional Tailwind classes merged onto the outer wrapper."),
                new ApiPropSpec("ViewportClass", "string?", "null", "Additional Tailwind classes merged onto the inner scrollable viewport (e.g. padding)."),
            ]);

        map["resizable-panels"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Default",
                    "Drag the divider handle (or focus and press arrow keys; double-click to reset) to resize mail folders and reading panes smoothly.",
                    _ => new BatchB_ResizablePanelsDemo(),
                    """
                    new ResizablePanels
                    {
                        InitialRatio = 0.36,
                        MinRatio = 0.2,
                        MaxRatio = 0.8,
                        Class = "h-56 w-full",
                        First = foldersPane,
                        Second = readingPane,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <ResizablePanels InitialRatio="0.36"
                                     MinRatio="0.2"
                                     MaxRatio="0.8"
                                     Ratio="@_ratio.Value"
                                     RatioChanged="r => _ratio.Value = r"
                                     First="@foldersPane"
                                     Second="@readingPane"
                                     class="h-48 w-full" />

                    @code {
                        readonly State<double> _ratio = new(0.36);
                    }
                    """),

                new ComponentDemoSection(
                    "Vertical",
                    "Set Vertical = true to stack panes top-to-bottom with a horizontal resize handle.",
                    _ => new ResizablePanels
                    {
                        Vertical = true,
                        InitialRatio = 0.55,
                        MinRatio = 0.25,
                        MaxRatio = 0.75,
                        Class = "h-64 w-full max-w-xl",
                        First = new Div
                        {
                            Class = "flex size-full flex-col justify-center gap-1 bg-surface p-4",
                            Children =
                            [
                                new UIText("Editor Viewport") { Class = "text-sm font-semibold text-foreground" },
                                new UIText("Drag the horizontal handle below to resize the output console.") { Class = "text-xs text-secondary" },
                            ],
                        },
                        Second = new Div
                        {
                            Class = "flex size-full flex-col justify-center gap-1 bg-surface-muted/60 p-4",
                            Children =
                            [
                                new UIText("Output Console") { Class = "text-xs font-semibold uppercase tracking-wider text-muted" },
                                new UIText("Build succeeded in 1.2s — 0 warnings, 0 errors.") { Class = "font-mono text-xs text-success" },
                            ],
                        },
                    },
                    """
                    new ResizablePanels
                    {
                        Vertical = true,
                        InitialRatio = 0.55,
                        Class = "h-64 w-full",
                        First = topPane,
                        Second = bottomConsole,
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <ResizablePanels Vertical="true"
                                     InitialRatio="0.55"
                                     MinRatio="0.25"
                                     MaxRatio="0.75"
                                     First="@editorPane"
                                     Second="@consolePane"
                                     class="h-64 w-full" />
                    """),
            ],
            [
                new ApiPropSpec("Vertical", "bool", "false", "Stacks panes top-to-bottom when true, or side-by-side when false."),
                new ApiPropSpec("InitialRatio", "double", "0.5", "Starting split ratio (0..1) and double-click reset target."),
                new ApiPropSpec("MinRatio / MaxRatio", "double", "0.15 / 0.85", "Minimum and maximum allowed ratio bounds for the first pane."),
                new ApiPropSpec("Ratio / RatioChanged", "double? / Action<double>?", "null", "Optional controlled split ratio and live drag callback."),
                new ApiPropSpec("First / Second", "Node?", "null", "Nodes rendered inside the leading and trailing panes."),
            ]);
    }

    // =========================================================================
    // 5. Messages: alert, toast, announcement-bar
    // =========================================================================

    private static void RegisterMessages(Dictionary<string, ComponentPageSpec> map)
    {
        var alertPlayground = new ComponentPlaygroundSpec(
            "Alert",
            [
                new PlaygroundKnob(
                    "Tone",
                    PlaygroundKnobKind.Choice,
                    "Success",
                    Group: "Appearance",
                    Choices:
                    [
                        new PlaygroundChoice("Neutral", "Neutral"),
                        new PlaygroundChoice("Info", "Info"),
                        new PlaygroundChoice("Success", "Success"),
                        new PlaygroundChoice("Warning", "Warning"),
                        new PlaygroundChoice("Danger", "Danger"),
                    ]),
                new PlaygroundKnob(
                    "Title",
                    PlaygroundKnobKind.Text,
                    "Domain verified",
                    Group: "Content",
                    Presets: ["Domain verified", "Scheduled maintenance on Sunday", "Payment failed"]),
                new PlaygroundKnob("Dismissible", PlaygroundKnobKind.Switch, true, Group: "Behavior"),
            ],
            (values, toasts) => new BatchB_DismissibleAlertDemo
            {
                Tone = BatchB_ParseAlertTone(BatchB_String(values, "Tone", "Success")),
                AlertTitle = BatchB_String(values, "Title", "Domain verified"),
                AlertDescription = "Emails from acme.dev will now be delivered. Content below closes the gap when dismissed.",
                Dismissible = BatchB_Bool(values, "Dismissible", true),
                Toasts = toasts,
            },
            values =>
            {
                string tone = BatchB_String(values, "Tone", "Success");
                string title = BatchB_EscapeAttr(BatchB_String(values, "Title", "Domain verified"));
                bool dismissible = BatchB_Bool(values, "Dismissible", true);
                string dismissAttr = dismissible ? "\n       Dismissible=\"true\"\n       OnDismiss=\"OnDismiss\"" : "";
                return $"""
                @using AwA.Arc

                <Alert Tone="@AlertTone.{tone}"
                       Title="{title}"
                       Description="Emails from acme.dev will now be delivered."{dismissAttr} />
                """;
            },
            values =>
            {
                string tone = BatchB_String(values, "Tone", "Success");
                string title = BatchB_EscapeCs(BatchB_String(values, "Title", "Domain verified"));
                bool dismissible = BatchB_Bool(values, "Dismissible", true);
                string dismissLine = dismissible ? "\n    Dismissible = true,\n    OnDismiss = () => NotifyDismissed()," : "";
                return $$"""
                new Alert
                {
                    Tone = AlertTone.{{tone}},
                    Title = "{{title}}",
                    Description = "Emails from acme.dev will now be delivered.",{{dismissLine}}
                };
                """;
            });

        map["alert"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Dismiss",
                    "Inline semantic status banner with automatic tone glyph and optional interactive dismissal.",
                    toasts => new BatchB_DismissibleAlertDemo { Toasts = toasts },
                    """
                    new Alert
                    {
                        Tone = AlertTone.Success,
                        Title = "Domain verified",
                        Description = "Emails from acme.dev will now be delivered.",
                        Dismissible = true,
                        OnDismiss = () => NotifyDismissed(),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Alert Tone="@AlertTone.Success"
                           Title="Domain verified"
                           Description="Emails from acme.dev will now be delivered."
                           Dismissible="true"
                           OnDismiss="OnDismiss" />
                    """,
                    Playground: alertPlayground),

                new ComponentDemoSection(
                    "Tones",
                    "Five semantic tones communicate neutral context, information, confirmation, caution, and errors.",
                    _ => new Div
                    {
                        Class = "flex w-full max-w-xl flex-col gap-3",
                        Children =
                        [
                            new Alert
                            {
                                Tone = AlertTone.Neutral,
                                Title = "Your card expires next month",
                                Description = "Update your payment method to keep your plan active.",
                            },
                            new Alert
                            {
                                Tone = AlertTone.Info,
                                Title = "Keyboard navigation active",
                                Description = "Use Tab, Arrow keys, and Escape to traverse floating surfaces.",
                            },
                            new Alert
                            {
                                Tone = AlertTone.Success,
                                Title = "Domain verified",
                                Description = "Emails from acme.dev will now be delivered.",
                            },
                            new Alert
                            {
                                Tone = AlertTone.Warning,
                                Title = "You're close to your storage limit",
                                Description = "Free up space or upgrade before uploads pause.",
                            },
                            new Alert
                            {
                                Tone = AlertTone.Danger,
                                Title = "Payment failed",
                                Description = "We couldn't charge the card ending in 4242.",
                            },
                        ],
                    },
                    """
                    new Alert { Tone = AlertTone.Neutral, Title = "Your card expires next month", Description = "Update your payment method to keep your plan active." };
                    new Alert { Tone = AlertTone.Success, Title = "Domain verified", Description = "Emails from acme.dev will now be delivered." };
                    new Alert { Tone = AlertTone.Warning, Title = "You're close to your storage limit", Description = "Free up space or upgrade before uploads pause." };
                    new Alert { Tone = AlertTone.Danger, Title = "Payment failed", Description = "We couldn't charge the card ending in 4242." };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex w-full max-w-xl flex-col gap-3">
                        <Alert Tone="@AlertTone.Neutral" Title="Your card expires next month" Description="Update your payment method to keep your plan active." />
                        <Alert Tone="@AlertTone.Success" Title="Domain verified" Description="Emails from acme.dev will now be delivered." />
                        <Alert Tone="@AlertTone.Warning" Title="You're close to your storage limit" Description="Free up space or upgrade before uploads pause." />
                        <Alert Tone="@AlertTone.Danger" Title="Payment failed" Description="We couldn't charge the card ending in 4242." />
                    </div>
                    """),
            ],
            [
                new ApiPropSpec("Tone", "AlertTone", "AlertTone.Neutral", "Semantic visual style: Neutral, Info, Success, Warning, or Danger."),
                new ApiPropSpec("Title", "string?", "null", "Optional bold heading displayed at the top of the alert."),
                new ApiPropSpec("Description", "string?", "null", "Optional supporting message beneath the title."),
                new ApiPropSpec("Icon", "SvgDocument?", "Tone default", "Optional custom Lucide glyph overriding the default tone icon."),
                new ApiPropSpec("Dismissible / OnDismiss", "bool / Action?", "false / null", "Shows a close button and notifies when the user dismisses the alert."),
            ]);

        map["toast"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "From Anywhere",
                    "Click any button below to enqueue live notifications into the gallery's global ToastStore with clock-driven auto-dismiss.",
                    toasts => new Div
                    {
                        Class = "flex flex-col gap-3",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-wrap items-center gap-2.5",
                                Children =
                                [
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Secondary,
                                        Children = ["Default"],
                                        OnClick = _ => toasts.Show("Draft saved", "Synced to local workspace cache."),
                                    },
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Secondary,
                                        Children = [Glyph(ArcIcons.Info, "size-4 text-accent"), new UIText("Info")],
                                        OnClick = _ => toasts.Show("Update available", "AwA.Arc v0.2.0 is ready to install.", ToastTone.Info),
                                    },
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Secondary,
                                        Children = [Glyph(ArcIcons.CircleCheck, "size-4 text-success"), new UIText("Success")],
                                        OnClick = _ => toasts.Show("Release published", "Build #418 is now live in production.", ToastTone.Success),
                                    },
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Secondary,
                                        Children = [Glyph(ArcIcons.TriangleAlert, "size-4 text-warning"), new UIText("Warning")],
                                        OnClick = _ => toasts.Show("High memory usage", "Worker pool reached 82% allocation.", ToastTone.Warning),
                                    },
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Danger,
                                        Children = [Glyph(ArcIcons.CircleAlert, "size-4"), new UIText("Danger")],
                                        OnClick = _ => toasts.Show("Sync failed", "Could not reach origin server after 3 retries.", ToastTone.Danger),
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-wrap items-center gap-2.5",
                                Children =
                                [
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Primary,
                                        Children = [Glyph(ArcIcons.Undo2), new UIText("With Undo action")],
                                        OnClick = _ => toasts.Show(new ToastOptions
                                        {
                                            Title = "Conversation archived",
                                            Description = "Moved to Archive folder.",
                                            Tone = ToastTone.Default,
                                            ActionLabel = "Undo",
                                            DurationMs = 6000,
                                            OnAction = () => toasts.Show("Restored", "Conversation returned to your inbox.", ToastTone.Success),
                                        }),
                                    },
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Secondary,
                                        Children = ["Loading"],
                                        OnClick = _ => toasts.Show("Uploading assets", "Syncing 14 files to edge cache...", ToastTone.Loading, 5000),
                                    },
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Secondary,
                                        Children = ["Stack 3 toasts"],
                                        OnClick = _ =>
                                        {
                                            toasts.Show("Build queued", "Commit 8a4f21c entered CI.", ToastTone.Info, 6000);
                                            toasts.Show("Tests passed", "All 96 assertions green.", ToastTone.Success, 6000);
                                            toasts.Show("Deploy live", "Hover the stack to fan out and pause timers.", ToastTone.Default, 6000);
                                        },
                                    },
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Ghost,
                                        Children = ["Clear all"],
                                        OnClick = _ => toasts.Clear(),
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    // Mount once near your root:
                    new ToastStack { Store = toasts, Position = ToastPosition.BottomRight };

                    // Trigger from anywhere:
                    toasts.Show("Release published", "Build #418 is live.", ToastTone.Success);
                    toasts.Show(new ToastOptions
                    {
                        Title = "Conversation archived",
                        Description = "Moved to Archive folder.",
                        ActionLabel = "Undo",
                        DurationMs = 6000,
                        OnAction = () => toasts.Show("Restored", tone: ToastTone.Success),
                    });
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-2.5">
                        <Button Variant="@ButtonVariant.Secondary" @onclick="NotifySuccess">Success</Button>
                        <Button Variant="@ButtonVariant.Secondary" @onclick="NotifyInfo">Info</Button>
                        <Button Variant="@ButtonVariant.Primary" @onclick="NotifyUndo">With Undo</Button>
                    </div>

                    <ToastStack Store="@_toasts" Position="@ToastPosition.BottomRight" />

                    @code {
                        readonly ToastStore _toasts = new();

                        void NotifySuccess() => _toasts.Show("Release published", "Build #418 is live.", ToastTone.Success);
                        void NotifyInfo() => _toasts.Show("Update available", "AwA.Arc v0.2.0 is ready.", ToastTone.Info);
                        void NotifyUndo() => _toasts.Show(new ToastOptions
                        {
                            Title = "Conversation archived",
                            Description = "Moved to Archive folder.",
                            ActionLabel = "Undo",
                            DurationMs = 6000,
                            OnAction = () => _toasts.Show("Restored", tone: ToastTone.Success),
                        });
                    }
                    """),
            ],
            [
                new ApiPropSpec("Store", "ToastStore?", "null", "Reactive store managing active toast entries and dismissal."),
                new ApiPropSpec("Position", "ToastPosition", "BottomRight", "Viewport anchor: TopRight, BottomRight, TopCenter, or BottomCenter."),
                new ApiPropSpec("VisibleToasts", "int", "3", "Number of visible stacked layers when collapsed; hover or focus fans out all entries and pauses timers."),
                new ApiPropSpec("ToastOptions.Tone", "ToastTone", "ToastTone.Default", "Visual border & icon tone: Default, Info, Success, Warning, Danger, Loading."),
                new ApiPropSpec("ToastOptions.DurationMs", "int", "5000", "Auto-dismiss timeout in milliseconds (paused on hover/focus); <= 0 disables auto-dismiss."),
                new ApiPropSpec("ToastOptions.ActionLabel / OnAction", "string? / Action?", "null", "Optional inline action button rendered inside the toast card."),
            ],
            "Mount a single ToastStack at your application root and pass its ToastStore down to features or callbacks.");

        map["announcement-bar"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Remembered Dismissal",
                    "Top-level announcement strip with an accent pill badge, inline CTA arrow button, and interactive dismiss control.",
                    toasts => new BatchB_AnnouncementBarDemo { Toasts = toasts },
                    """
                    new AnnouncementBar
                    {
                        Badge = "New",
                        Message = "AwA.Arc 0.1 ships with 67 OKLCH-themed controls and spring motion.",
                        ActionLabel = "Read changelog",
                        OnAction = () => OpenChangelog(),
                        Dismissible = true,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <AnnouncementBar Badge="New"
                                     Message="AwA.Arc 0.1 ships with 67 OKLCH-themed controls and spring motion."
                                     ActionLabel="Read changelog"
                                     OnAction="OpenChangelog"
                                     Dismissible="true" />
                    """),

                new ComponentDemoSection(
                    "Persistent Notice",
                    "Set Dismissible = false for critical maintenance or staging notices that should remain visible.",
                    toasts => new Div
                    {
                        Class = "w-full overflow-hidden rounded-panel border border-border",
                        Children =
                        [
                            new AnnouncementBar
                            {
                                Badge = "Staging",
                                Message = "Scheduled maintenance tonight — staging resets at 00:00 UTC.",
                                ActionLabel = "Switch to prod",
                                Dismissible = false,
                                OnAction = () => toasts.Show("Environment switch", "Switched preview context to Production.", ToastTone.Info),
                            },
                        ],
                    },
                    """
                    new AnnouncementBar
                    {
                        Badge = "Staging",
                        Message = "Scheduled maintenance tonight — staging resets at 00:00 UTC.",
                        ActionLabel = "Switch to prod",
                        Dismissible = false,
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <AnnouncementBar Badge="Staging"
                                     Message="Scheduled maintenance tonight — staging resets at 00:00 UTC."
                                     ActionLabel="Switch to prod"
                                     Dismissible="false" />
                    """),
            ],
            [
                new ApiPropSpec("Badge", "string?", "null", "Optional accent pill rendered before the announcement message."),
                new ApiPropSpec("Message", "string?", "null", "Main single-line announcement copy."),
                new ApiPropSpec("ActionLabel / OnAction", "string? / Action?", "null", "Optional trailing inline action link with right-arrow icon."),
                new ApiPropSpec("Dismissible", "bool", "true", "Displays a close button that hides the bar when clicked."),
                new ApiPropSpec("OnDismiss", "Action?", "null", "Callback fired after the user dismisses the bar."),
            ]);
    }

    // =========================================================================
    // 6. Progress: progress, skeleton, stepper, countdown, usage-meter
    // =========================================================================

    private static void RegisterProgress(Dictionary<string, ComponentPageSpec> map)
    {
        var progressPlayground = new ComponentPlaygroundSpec(
            "Progress",
            [
                new PlaygroundKnob("Value", PlaygroundKnobKind.Number, 64, Group: "Value", Min: 0, Max: 100, Step: 4, IsInteger: true),
                new PlaygroundKnob("Indeterminate", PlaygroundKnobKind.Switch, false, Group: "Value"),
                new PlaygroundKnob(
                    "Tone",
                    PlaygroundKnobKind.Choice,
                    "Accent",
                    Group: "Appearance",
                    Choices:
                    [
                        new PlaygroundChoice("Accent", "Accent"),
                        new PlaygroundChoice("Success", "Success"),
                        new PlaygroundChoice("Warning", "Warning"),
                        new PlaygroundChoice("Danger", "Danger"),
                    ]),
                new PlaygroundKnob(
                    "Size",
                    PlaygroundKnobKind.Choice,
                    "Medium",
                    Group: "Appearance",
                    Choices:
                    [
                        new PlaygroundChoice("Small", "Small"),
                        new PlaygroundChoice("Medium", "Medium"),
                        new PlaygroundChoice("Large", "Large"),
                    ]),
                new PlaygroundKnob("ShowLabel", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            ],
            (values, _) =>
            {
                int val = BatchB_Int(values, "Value", 64);
                bool ind = BatchB_Bool(values, "Indeterminate", false);
                var tone = BatchB_ParseProgressTone(BatchB_String(values, "Tone", "Accent"));
                var size = BatchB_ParseControlSize(BatchB_String(values, "Size", "Medium"));
                bool showLabel = BatchB_Bool(values, "ShowLabel", true);
                return new Div
                {
                    Class = "w-full max-w-lg",
                    Children =
                    [
                        new Progress
                        {
                            Label = ind ? "Syncing workspace…" : val >= 100 ? "Upload complete" : "Uploading 4 files",
                            Value = val,
                            Max = 100,
                            Indeterminate = ind,
                            Tone = tone,
                            Size = size,
                            ShowLabel = showLabel,
                        },
                    ],
                };
            },
            values =>
            {
                int val = BatchB_Int(values, "Value", 64);
                bool ind = BatchB_Bool(values, "Indeterminate", false);
                string tone = BatchB_String(values, "Tone", "Accent");
                string size = BatchB_String(values, "Size", "Medium");
                bool showLabel = BatchB_Bool(values, "ShowLabel", true);
                var sb = new StringBuilder();
                sb.AppendLine("@using AwA.Arc");
                sb.AppendLine();
                sb.Append("<Progress Label=\"Uploading 4 files\"");
                if (ind) sb.Append(" Indeterminate=\"true\"");
                else sb.Append(string.Format(CultureInfo.InvariantCulture, " Value=\"{0}\" Max=\"100\"", val));
                if (tone != "Accent") sb.Append($" Tone=\"@ProgressTone.{tone}\"");
                if (size != "Medium") sb.Append($" Size=\"@ControlSize.{size}\"");
                if (showLabel) sb.Append(" ShowLabel=\"true\"");
                sb.Append(" />");
                return sb.ToString();
            },
            values =>
            {
                int val = BatchB_Int(values, "Value", 64);
                bool ind = BatchB_Bool(values, "Indeterminate", false);
                string tone = BatchB_String(values, "Tone", "Accent");
                string size = BatchB_String(values, "Size", "Medium");
                bool showLabel = BatchB_Bool(values, "ShowLabel", true);
                string valLine = ind ? "    Indeterminate = true," : string.Format(CultureInfo.InvariantCulture, "    Value = {0},\n    Max = 100,", val);
                return $$"""
                new Progress
                {
                    Label = "Uploading 4 files",
                {{valLine}}
                    Tone = ProgressTone.{{tone}},
                    Size = ControlSize.{{size}},
                    ShowLabel = {{(showLabel ? "true" : "false")}},
                };
                """;
            });

        map["progress"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Determinate and indeterminate linear progress track with semantic tones and live percentage readout.",
                    _ => new BatchB_ProgressDemo(),
                    """
                    new Progress
                    {
                        Label = "Uploading 4 files",
                        Value = 64,
                        Max = 100,
                        ShowLabel = true,
                        Tone = ProgressTone.Accent,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Progress Label="Uploading 4 files" Value="64" Max="100" ShowLabel="true" />
                    """,
                    Playground: progressPlayground),

                new ComponentDemoSection(
                    "Counted Value",
                    "Advance, complete, or toggle indeterminate mode interactively to see smooth fill transitions.",
                    _ => new BatchB_ProgressDemo(),
                    """
                    new Progress
                    {
                        Label = "Uploading 4 files",
                        Value = _value.Value,
                        Max = 100,
                        ShowLabel = true,
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex w-full max-w-lg flex-col gap-4">
                        <Progress Label="Uploading 4 files" Value="@_value.Value" Max="100" ShowLabel="true" />
                        <div class="flex items-center gap-2">
                            <Button Variant="@ButtonVariant.Secondary" Size="@ControlSize.Small" @onclick="Advance">Advance</Button>
                            <Button Variant="@ButtonVariant.Secondary" Size="@ControlSize.Small" @onclick="() => _value.Value = 100">Complete</Button>
                            <Button Variant="@ButtonVariant.Ghost" Size="@ControlSize.Small" @onclick="() => _value.Value = 35">Reset</Button>
                        </div>
                    </div>

                    @code {
                        readonly State<double> _value = new(35);
                        void Advance() => _value.Value = Math.Min(100, _value.Peek() + 20);
                    }
                    """),

                new ComponentDemoSection(
                    "Tones, Sizes & Indeterminate",
                    "Choose from Accent, Success, Warning, and Danger tones, three track heights, or Indeterminate shimmer.",
                    _ => new Div
                    {
                        Class = "flex w-full max-w-lg flex-col gap-4",
                        Children =
                        [
                            new Progress { Label = "Accent (Small)", Value = 42, ShowLabel = true, Tone = ProgressTone.Accent, Size = ControlSize.Small },
                            new Progress { Label = "Success (Medium)", Value = 100, ShowLabel = true, Tone = ProgressTone.Success, Size = ControlSize.Medium },
                            new Progress { Label = "Warning (Medium)", Value = 78, ShowLabel = true, Tone = ProgressTone.Warning, Size = ControlSize.Medium },
                            new Progress { Label = "Danger (Large)", Value = 94, ShowLabel = true, Tone = ProgressTone.Danger, Size = ControlSize.Large },
                            new Progress { Label = "Syncing index (Indeterminate)", Indeterminate = true, Tone = ProgressTone.Accent },
                        ],
                    },
                    """
                    new Progress { Label = "Success", Value = 100, ShowLabel = true, Tone = ProgressTone.Success };
                    new Progress { Label = "Warning", Value = 78, ShowLabel = true, Tone = ProgressTone.Warning };
                    new Progress { Label = "Syncing", Indeterminate = true };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex w-full max-w-lg flex-col gap-4">
                        <Progress Label="Accent (Small)" Value="42" ShowLabel="true" Size="@ControlSize.Small" />
                        <Progress Label="Success (Medium)" Value="100" ShowLabel="true" Tone="@ProgressTone.Success" />
                        <Progress Label="Warning (Medium)" Value="78" ShowLabel="true" Tone="@ProgressTone.Warning" />
                        <Progress Label="Danger (Large)" Value="94" ShowLabel="true" Tone="@ProgressTone.Danger" Size="@ControlSize.Large" />
                        <Progress Label="Syncing index" Indeterminate="true" />
                    </div>
                    """),
            ],
            [
                new ApiPropSpec("Value / Max", "double", "0 / 100", "Current progress value and upper bound."),
                new ApiPropSpec("Indeterminate", "bool", "false", "Displays an animated shimmer bar when total duration is unknown."),
                new ApiPropSpec("Tone", "ProgressTone", "ProgressTone.Accent", "Fill color tone: Accent, Success, Warning, or Danger."),
                new ApiPropSpec("Size", "ControlSize", "ControlSize.Medium", "Track thickness preset (Small, Medium, Large)."),
                new ApiPropSpec("ShowLabel / Label", "bool / string?", "false / null", "Shows percentage readout and optional descriptive label above the track."),
            ]);

        map["skeleton"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Into Content",
                    "Shimmering placeholders shaped to match your loaded card layout — toggle to compare loading vs. loaded states.",
                    _ => new BatchB_SkeletonDemo(),
                    """
                    new Div
                    {
                        Class = "flex items-center gap-3",
                        Children =
                        [
                            new Skeleton { Shape = SkeletonShape.Circle, Width = "44px" },
                            new Skeleton { Shape = SkeletonShape.Text, Lines = 2 },
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-col gap-4 rounded-panel border border-border bg-surface p-5">
                        <div class="flex items-center gap-3">
                            <Skeleton Shape="@SkeletonShape.Circle" Width="44px" />
                            <div class="flex flex-1 flex-col gap-2">
                                <Skeleton Shape="@SkeletonShape.Text" Width="45%" />
                                <Skeleton Shape="@SkeletonShape.Text" Width="30%" Height="10px" />
                            </div>
                        </div>
                        <Skeleton Shape="@SkeletonShape.Text" Lines="3" />
                    </div>
                    """),

                new ComponentDemoSection(
                    "Lines & Shapes",
                    "Built-in Rectangle, Circle, and multi-line Text presets cover avatars, thumbnails, and copy blocks.",
                    _ => new Div
                    {
                        Class = "flex w-full max-w-md flex-col gap-4",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-3",
                                Children =
                                [
                                    new Skeleton { Shape = SkeletonShape.Circle, Width = "36px" },
                                    new Skeleton { Shape = SkeletonShape.Circle, Width = "48px" },
                                    new Skeleton { Shape = SkeletonShape.Rectangle, Width = "140px", Height = "36px" },
                                ],
                            },
                            new Skeleton { Shape = SkeletonShape.Text, Lines = 3 },
                            new Skeleton { Shape = SkeletonShape.Rectangle, Height = "72px" },
                        ],
                    },
                    """
                    new Skeleton { Shape = SkeletonShape.Circle, Width = "48px" };
                    new Skeleton { Shape = SkeletonShape.Text, Lines = 3 };
                    new Skeleton { Shape = SkeletonShape.Rectangle, Height = "72px" };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex w-full max-w-md flex-col gap-4">
                        <div class="flex items-center gap-3">
                            <Skeleton Shape="@SkeletonShape.Circle" Width="36px" />
                            <Skeleton Shape="@SkeletonShape.Circle" Width="48px" />
                            <Skeleton Shape="@SkeletonShape.Rectangle" Width="140px" Height="36px" />
                        </div>
                        <Skeleton Shape="@SkeletonShape.Text" Lines="3" />
                        <Skeleton Shape="@SkeletonShape.Rectangle" Height="72px" />
                    </div>
                    """),
            ],
            [
                new ApiPropSpec("Shape", "SkeletonShape", "Rectangle", "Preset geometry: Rectangle, Circle, or Text."),
                new ApiPropSpec("Width / Height", "string?", "null", "Optional CSS dimension overrides (e.g. \"120px\" or \"60%\")."),
                new ApiPropSpec("Lines", "int", "1", "Number of text lines rendered when Shape is SkeletonShape.Text."),
                new ApiPropSpec("Class", "string?", "null", "Additional Tailwind classes merged onto the placeholder root."),
            ]);

        map["stepper"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Checkout",
                    "Interactive multi-step workflow indicator — click any step directly or advance with Back / Next.",
                    toasts => new BatchB_StepperDemo { Toasts = toasts },
                    """
                    new Stepper
                    {
                        ActiveIndex = step,
                        OnStepClick = idx => step = idx,
                        Steps =
                        [
                            new StepItem("Account", "Workspace details"),
                            new StepItem("Tokens", "Accent & density"),
                            new StepItem("Review", "Verify settings"),
                            new StepItem("Launch", "Go live"),
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Stepper ActiveIndex="@_step.Value"
                             OnStepClick="idx => _step.Value = idx"
                             Steps="@steps" />

                    @code {
                        readonly State<int> _step = new(1);
                        IReadOnlyList<StepItem> steps =>
                        [
                            new StepItem("Account", "Workspace details"),
                            new StepItem("Tokens", "Accent & density"),
                            new StepItem("Review", "Verify settings"),
                            new StepItem("Launch", "Go live"),
                        ];
                    }
                    """),

                new ComponentDemoSection(
                    "Vertical with Error",
                    "Set Vertical = true for narrow sidebars and override any StepItem.Status to highlight a failure.",
                    _ => new Stepper
                    {
                        Vertical = true,
                        ActiveIndex = 2,
                        Class = "max-w-sm",
                        Steps =
                        [
                            new StepItem("Compile binaries", "Completed in 4.2s"),
                            new StepItem("Run unit tests", "184 passed, 0 failed"),
                            new StepItem("Sign release bundle", "Certificate expired — renewal required", StepStatus.Error),
                            new StepItem("Publish artifacts", "Waiting on signing step"),
                        ],
                    },
                    """
                    new Stepper
                    {
                        Vertical = true,
                        ActiveIndex = 2,
                        Steps =
                        [
                            new StepItem("Compile binaries", "Completed in 4.2s"),
                            new StepItem("Sign release bundle", "Certificate expired", StepStatus.Error),
                            new StepItem("Publish artifacts", "Pending"),
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <Stepper Vertical="true" ActiveIndex="2" Steps="@releaseSteps" class="max-w-sm" />

                    @code {
                        IReadOnlyList<StepItem> releaseSteps =>
                        [
                            new StepItem("Compile binaries", "Completed in 4.2s"),
                            new StepItem("Run unit tests", "184 passed, 0 failed"),
                            new StepItem("Sign release bundle", "Certificate expired", StepStatus.Error),
                            new StepItem("Publish artifacts", "Pending"),
                        ];
                    }
                    """),
            ],
            [
                new ApiPropSpec("Steps", "IReadOnlyList<StepItem>?", "null", "Ordered sequence of StepItem(Title, Description, Status)."),
                new ApiPropSpec("ActiveIndex", "int", "0", "Zero-based index of the current active step."),
                new ApiPropSpec("OnStepClick", "Action<int>?", "null", "Makes step items interactive buttons and reports clicked indices."),
                new ApiPropSpec("Vertical", "bool", "false", "Switches layout from horizontal top rail to vertical timeline rail."),
                new ApiPropSpec("StepItem.Status", "StepStatus?", "Auto", "Explicit override (Pending, Active, Completed, Error) instead of index inference."),
            ]);

        map["countdown"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Duration with Pause",
                    "Live UIClock-driven countdown timer with tabular digit tiles and built-in Pause / Start / Reset controls.",
                    toasts => new Countdown
                    {
                        Duration = TimeSpan.FromMinutes(2) + TimeSpan.FromSeconds(30),
                        AutoStart = true,
                        ShowControls = true,
                        OnCompleted = () => toasts.Show("Timer complete", "Countdown reached 00:00.", ToastTone.Success),
                    },
                    """
                    new Countdown
                    {
                        Duration = TimeSpan.FromMinutes(2.5),
                        AutoStart = true,
                        ShowControls = true,
                        OnCompleted = () => toasts.Show("Timer complete", tone: ToastTone.Success),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Countdown Duration="@TimeSpan.FromMinutes(2.5)"
                               AutoStart="true"
                               ShowControls="true"
                               OnCompleted="OnTimerDone" />
                    """),

                new ComponentDemoSection(
                    "Launch Window",
                    "Durations of 1 hour or longer automatically include an HRS segment; test a short 5-second timer with Start.",
                    toasts => new Div
                    {
                        Class = "flex flex-wrap items-start gap-8",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col items-center gap-2",
                                Children =
                                [
                                    new UIText("Launch window") { Class = "text-xs font-medium text-secondary" },
                                    new Countdown
                                    {
                                        Duration = TimeSpan.FromHours(1) + TimeSpan.FromMinutes(45) + TimeSpan.FromSeconds(12),
                                        AutoStart = true,
                                        ShowControls = false,
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-col items-center gap-2",
                                Children =
                                [
                                    new UIText("5s completion test") { Class = "text-xs font-medium text-secondary" },
                                    new Countdown
                                    {
                                        Duration = TimeSpan.FromSeconds(5),
                                        AutoStart = false,
                                        ShowControls = true,
                                        OnCompleted = () => toasts.Show("5-second timer finished!", "OnCompleted callback invoked.", ToastTone.Success),
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new Countdown
                    {
                        Duration = TimeSpan.FromHours(1.75),
                        AutoStart = true,
                        ShowControls = false,
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <Countdown Duration="@TimeSpan.FromHours(1.75)" AutoStart="true" ShowControls="false" />
                    """),
            ],
            [
                new ApiPropSpec("Duration", "TimeSpan", "1 minute", "Initial countdown duration; displays HRS automatically when >= 1 hour."),
                new ApiPropSpec("AutoStart", "bool", "true", "Starts ticking immediately when mounted."),
                new ApiPropSpec("ShowControls", "bool", "false", "Renders Start/Pause and Reset pill buttons beneath the digit tiles."),
                new ApiPropSpec("OnCompleted", "Action?", "null", "Invoked once when the remaining time reaches zero."),
            ]);

        var usageMeterPlayground = new ComponentPlaygroundSpec(
            "UsageMeter",
            [
                new PlaygroundKnob("Used", PlaygroundKnobKind.Number, 62, Group: "Usage", Min: 0, Max: 100, Step: 2, IsInteger: true),
                new PlaygroundKnob("FormatBytes", PlaygroundKnobKind.Switch, true, Group: "Format"),
                new PlaygroundKnob(
                    "Label",
                    PlaygroundKnobKind.Text,
                    "Cloud storage",
                    Group: "Content",
                    Presets: ["Cloud storage", "Artifact cache", "Build minutes"]),
            ],
            (values, _) =>
            {
                int used = BatchB_Int(values, "Used", 62);
                bool fmtBytes = BatchB_Bool(values, "FormatBytes", true);
                string label = BatchB_String(values, "Label", "Cloud storage");
                const double gig = 1024.0 * 1024.0 * 1024.0;
                return new Div
                {
                    Class = "w-full max-w-lg",
                    Children =
                    [
                        new UsageMeter
                        {
                            Label = label,
                            Used = fmtBytes ? used * gig : used * 10.0,
                            Total = fmtBytes ? 100.0 * gig : 1000.0,
                            Unit = fmtBytes ? null : "min",
                            FormatBytes = fmtBytes,
                        },
                    ],
                };
            },
            values =>
            {
                int used = BatchB_Int(values, "Used", 62);
                bool fmtBytes = BatchB_Bool(values, "FormatBytes", true);
                string label = BatchB_EscapeAttr(BatchB_String(values, "Label", "Cloud storage"));
                return fmtBytes
                    ? $"""
                    @using AwA.Arc

                    <UsageMeter Label="{label}"
                                Used="@({used}L * 1024 * 1024 * 1024)"
                                Total="@(100L * 1024 * 1024 * 1024)"
                                FormatBytes="true" />
                    """
                    : $"""
                    @using AwA.Arc

                    <UsageMeter Label="{label}"
                                Used="{used * 10}"
                                Total="1000"
                                Unit="min" />
                    """;
            },
            values =>
            {
                int used = BatchB_Int(values, "Used", 62);
                bool fmtBytes = BatchB_Bool(values, "FormatBytes", true);
                string label = BatchB_EscapeCs(BatchB_String(values, "Label", "Cloud storage"));
                return fmtBytes
                    ? $$"""
                    new UsageMeter
                    {
                        Label = "{{label}}",
                        Used = {{used}}L * 1024 * 1024 * 1024,
                        Total = 100L * 1024 * 1024 * 1024,
                        FormatBytes = true,
                    };
                    """
                    : $$"""
                    new UsageMeter
                    {
                        Label = "{{label}}",
                        Used = {{used * 10}},
                        Total = 1000,
                        Unit = "min",
                    };
                    """;
            });

        map["usage-meter"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Storage",
                    "Quota bar that transitions automatically from Accent to Warning (>= 75%) and Danger (>= 90%).",
                    _ => new BatchB_UsageMeterDemo(),
                    """
                    new UsageMeter
                    {
                        Label = "Cloud storage",
                        Used = 62L * 1024 * 1024 * 1024,
                        Total = 100L * 1024 * 1024 * 1024,
                        FormatBytes = true,
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <UsageMeter Label="Cloud storage"
                                Used="@(62L * 1024 * 1024 * 1024)"
                                Total="@(100L * 1024 * 1024 * 1024)"
                                FormatBytes="true" />
                    """,
                    Playground: usageMeterPlayground),

                new ComponentDemoSection(
                    "Threshold Tiers",
                    "Compare normal, warning (almost full), and danger (near limit) states side by side with unit and byte formatting.",
                    _ => new Div
                    {
                        Class = "flex w-full max-w-lg flex-col gap-4",
                        Children =
                        [
                            new UsageMeter { Label = "API Requests", Used = 420_000, Total = 1_000_000, Unit = "req" },
                            new UsageMeter { Label = "Build Minutes", Used = 810, Total = 1000, Unit = "min" },
                            new UsageMeter
                            {
                                Label = "Artifact Cache",
                                Used = 9.4 * 1024 * 1024 * 1024,
                                Total = 10.0 * 1024 * 1024 * 1024,
                                FormatBytes = true,
                            },
                        ],
                    },
                    """
                    new UsageMeter { Label = "API Requests", Used = 420_000, Total = 1_000_000, Unit = "req" };
                    new UsageMeter { Label = "Build Minutes", Used = 810, Total = 1000, Unit = "min" };
                    new UsageMeter { Label = "Artifact Cache", Used = 9.4e9, Total = 10e9, FormatBytes = true };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex w-full max-w-lg flex-col gap-4">
                        <UsageMeter Label="API Requests" Used="420000" Total="1000000" Unit="req" />
                        <UsageMeter Label="Build Minutes" Used="810" Total="1000" Unit="min" />
                        <UsageMeter Label="Artifact Cache" Used="9400000000" Total="10000000000" FormatBytes="true" />
                    </div>
                    """),
            ],
            [
                new ApiPropSpec("Label", "string?", "null", "Resource name shown at the top-left of the meter."),
                new ApiPropSpec("Used / Total", "double", "0 / 100", "Consumed quantity and total capacity."),
                new ApiPropSpec("Unit", "string?", "null", "Suffix appended when FormatBytes is false (e.g. \"req\", \"min\")."),
                new ApiPropSpec("FormatBytes", "bool", "false", "Formats Used and Total via ArcFormatting.Bytes (KB, MB, GB)."),
                new ApiPropSpec("WarningThreshold / DangerThreshold", "double", "0.75 / 0.9", "Utilization ratios (0..1) that trigger Warning and Danger tones."),
            ]);
    }

    // =========================================================================
    // 7. Avatars: avatar, avatar-group, badge
    // =========================================================================

    private static void RegisterAvatars(Dictionary<string, ComponentPageSpec> map)
    {
        var avatarPlayground = new ComponentPlaygroundSpec(
            "Avatar",
            [
                new PlaygroundKnob(
                    "Name",
                    PlaygroundKnobKind.Text,
                    "Maya Lin",
                    Group: "Identity",
                    Presets: ["Maya Lin", "Devon Park", "Ada Lovelace", "Nora Sato"]),
                new PlaygroundKnob(
                    "Size",
                    PlaygroundKnobKind.Choice,
                    "Medium",
                    Group: "Appearance",
                    Choices:
                    [
                        new PlaygroundChoice("Small", "Small"),
                        new PlaygroundChoice("Medium", "Medium"),
                        new PlaygroundChoice("Large", "Large"),
                    ]),
                new PlaygroundKnob(
                    "Status",
                    PlaygroundKnobKind.Choice,
                    "Online",
                    Group: "Presence",
                    Choices:
                    [
                        new PlaygroundChoice("None", "None"),
                        new PlaygroundChoice("Online", "Online"),
                        new PlaygroundChoice("Away", "Away"),
                        new PlaygroundChoice("Busy", "Busy"),
                        new PlaygroundChoice("Offline", "Offline"),
                    ]),
            ],
            (values, _) =>
            {
                string name = BatchB_String(values, "Name", "Maya Lin");
                var size = BatchB_ParseControlSize(BatchB_String(values, "Size", "Medium"));
                var status = BatchB_ParsePresenceStatus(BatchB_String(values, "Status", "Online"));
                return new Avatar
                {
                    Name = name,
                    Size = size,
                    Status = status,
                };
            },
            values =>
            {
                string name = BatchB_EscapeAttr(BatchB_String(values, "Name", "Maya Lin"));
                string size = BatchB_String(values, "Size", "Medium");
                string status = BatchB_String(values, "Status", "Online");
                string sizeAttr = size == "Medium" ? "" : $" Size=\"@ControlSize.{size}\"";
                string statusAttr = status == "None" ? "" : $" Status=\"@PresenceStatus.{status}\"";
                return $"""
                @using AwA.Arc

                <Avatar Name="{name}"{sizeAttr}{statusAttr} />
                """;
            },
            values =>
            {
                string name = BatchB_EscapeCs(BatchB_String(values, "Name", "Maya Lin"));
                string size = BatchB_String(values, "Size", "Medium");
                string status = BatchB_String(values, "Status", "Online");
                return $$"""
                new Avatar
                {
                    Name = "{{name}}",
                    Size = ControlSize.{{size}},
                    Status = PresenceStatus.{{status}},
                };
                """;
            });

        map["avatar"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Status",
                    "Circular identity badge with deterministic OKLCH tint derived from Name, initials fallback, and presence status dot.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center gap-4",
                        Children =
                        [
                            new Avatar { Name = "Maya Lin", Status = PresenceStatus.Online },
                            new Avatar { Name = "Devon Park", Status = PresenceStatus.Away },
                            new Avatar { Name = "Nora Sato", Status = PresenceStatus.Busy },
                            new Avatar { Name = "Liam Brooks", Status = PresenceStatus.Offline },
                            new Avatar { Name = "Elena Vance", Status = PresenceStatus.None },
                        ],
                    },
                    """
                    new Avatar { Name = "Maya Lin", Status = PresenceStatus.Online };
                    new Avatar { Name = "Devon Park", Status = PresenceStatus.Away };
                    new Avatar { Name = "Nora Sato", Status = PresenceStatus.Busy };
                    new Avatar { Name = "Liam Brooks", Status = PresenceStatus.Offline };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-4">
                        <Avatar Name="Maya Lin" Status="@PresenceStatus.Online" />
                        <Avatar Name="Devon Park" Status="@PresenceStatus.Away" />
                        <Avatar Name="Nora Sato" Status="@PresenceStatus.Busy" />
                        <Avatar Name="Liam Brooks" Status="@PresenceStatus.Offline" />
                    </div>
                    """,
                    Playground: avatarPlayground),

                new ComponentDemoSection(
                    "Sizes & Explicit Initials",
                    "Avatars scale cleanly across Small, Medium, and Large presets with optional manual Initials.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center gap-4",
                        Children =
                        [
                            new Avatar { Name = "Ada Lovelace", Size = ControlSize.Small, Status = PresenceStatus.Online },
                            new Avatar { Name = "Alan Turing", Size = ControlSize.Medium, Status = PresenceStatus.Online },
                            new Avatar { Name = "Grace Hopper", Size = ControlSize.Large, Status = PresenceStatus.Online },
                            new Avatar { Name = "Arc Bot", Initials = "AI", Size = ControlSize.Large },
                        ],
                    },
                    """
                    new Avatar { Name = "Ada Lovelace", Size = ControlSize.Small };
                    new Avatar { Name = "Alan Turing", Size = ControlSize.Medium };
                    new Avatar { Name = "Grace Hopper", Size = ControlSize.Large, Status = PresenceStatus.Online };
                    new Avatar { Name = "Arc Bot", Initials = "AI", Size = ControlSize.Large };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-4">
                        <Avatar Name="Ada Lovelace" Size="@ControlSize.Small" Status="@PresenceStatus.Online" />
                        <Avatar Name="Alan Turing" Size="@ControlSize.Medium" Status="@PresenceStatus.Online" />
                        <Avatar Name="Grace Hopper" Size="@ControlSize.Large" Status="@PresenceStatus.Online" />
                        <Avatar Name="Arc Bot" Initials="AI" Size="@ControlSize.Large" />
                    </div>
                    """),
            ],
            [
                new ApiPropSpec("Name", "string?", "null", "Full display name used for aria-label, initials fallback, and deterministic OKLCH hue."),
                new ApiPropSpec("Initials", "string?", "null", "Optional explicit 1-2 character initials overriding Name derivation."),
                new ApiPropSpec("Src", "string?", "null", "Optional image URI, resource, or file path."),
                new ApiPropSpec("Size", "ControlSize", "ControlSize.Medium", "Avatar diameter preset (Small 32px, Medium 40px, Large 48px)."),
                new ApiPropSpec("Status", "PresenceStatus", "PresenceStatus.None", "Bottom-right presence dot: None, Online, Away, Busy, Offline."),
            ]);

        map["avatar-group"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Team",
                    "Overlapping ring-bordered avatar stack that automatically collapses excess members into a +N overflow pill.",
                    _ => new AvatarGroup
                    {
                        Max = 4,
                        Size = ControlSize.Medium,
                        Items =
                        [
                            ("Maya Lin", null),
                            ("Devon Park", null),
                            ("Nora Sato", null),
                            ("Liam Brooks", null),
                            ("Elena Vance", null),
                            ("Theo Grant", null),
                            ("Sora Chen", null),
                        ],
                    },
                    """
                    new AvatarGroup
                    {
                        Max = 4,
                        Size = ControlSize.Medium,
                        Items =
                        [
                            ("Maya Lin", null),
                            ("Devon Park", null),
                            ("Nora Sato", null),
                            ("Liam Brooks", null),
                            ("Elena Vance", null),
                            ("Theo Grant", null),
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <AvatarGroup Max="4" Size="@ControlSize.Medium" Items="@team" />

                    @code {
                        IReadOnlyList<(string Name, string? Src)> team =>
                        [
                            ("Maya Lin", null),
                            ("Devon Park", null),
                            ("Nora Sato", null),
                            ("Liam Brooks", null),
                            ("Elena Vance", null),
                            ("Theo Grant", null),
                        ];
                    }
                    """),

                new ComponentDemoSection(
                    "Sizes & Limits",
                    "Spacing, ring width, and overflow pill sizing adapt automatically to ControlSize.",
                    _ =>
                    {
                        (string Name, string? Src)[] team =
                        [
                            ("Maya Lin", null),
                            ("Devon Park", null),
                            ("Nora Sato", null),
                            ("Liam Brooks", null),
                            ("Elena Vance", null),
                        ];
                        return new Div
                        {
                            Class = "flex flex-wrap items-center gap-6",
                            Children =
                            [
                                new AvatarGroup { Max = 3, Size = ControlSize.Small, Items = team },
                                new AvatarGroup { Max = 3, Size = ControlSize.Medium, Items = team },
                                new AvatarGroup { Max = 3, Size = ControlSize.Large, Items = team },
                            ],
                        };
                    },
                    """
                    new AvatarGroup { Max = 3, Size = ControlSize.Small, Items = team };
                    new AvatarGroup { Max = 3, Size = ControlSize.Medium, Items = team };
                    new AvatarGroup { Max = 3, Size = ControlSize.Large, Items = team };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-6">
                        <AvatarGroup Max="3" Size="@ControlSize.Small" Items="@team" />
                        <AvatarGroup Max="3" Size="@ControlSize.Medium" Items="@team" />
                        <AvatarGroup Max="3" Size="@ControlSize.Large" Items="@team" />
                    </div>
                    """),
            ],
            [
                new ApiPropSpec("Items", "IReadOnlyList<(string Name, string? Src)>?", "null", "Convenience tuple list rendered automatically as ringed Avatar nodes."),
                new ApiPropSpec("Max", "int", "4", "Maximum avatars shown before collapsing the remainder into +N."),
                new ApiPropSpec("Size", "ControlSize", "ControlSize.Medium", "Size applied to both visible avatars and the overflow badge."),
                new ApiPropSpec("Children", "NodeList?", "null", "Optional custom Avatar children when Items is not provided."),
            ]);

        var badgePlayground = new ComponentPlaygroundSpec(
            "Badge",
            [
                new PlaygroundKnob(
                    "Variant",
                    PlaygroundKnobKind.Choice,
                    "Success",
                    Group: "Appearance",
                    Choices:
                    [
                        new PlaygroundChoice("Default", "Default"),
                        new PlaygroundChoice("Accent", "Accent"),
                        new PlaygroundChoice("Secondary", "Secondary"),
                        new PlaygroundChoice("Outline", "Outline"),
                        new PlaygroundChoice("Success", "Success"),
                        new PlaygroundChoice("Warning", "Warning"),
                        new PlaygroundChoice("Danger", "Danger"),
                    ]),
                new PlaygroundKnob(
                    "Label",
                    PlaygroundKnobKind.Text,
                    "Operational",
                    Group: "Content",
                    Presets: ["Operational", "Beta", "Degraded", "Outage"]),
                new PlaygroundKnob("ShowDot", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            ],
            (values, _) =>
            {
                var variant = BatchB_ParseBadgeVariant(BatchB_String(values, "Variant", "Success"));
                string label = BatchB_String(values, "Label", "Operational");
                bool showDot = BatchB_Bool(values, "ShowDot", true);
                return new Badge
                {
                    Variant = variant,
                    ShowDot = showDot,
                    Children = [label],
                };
            },
            values =>
            {
                string variant = BatchB_String(values, "Variant", "Success");
                string label = BatchB_EscapeAttr(BatchB_String(values, "Label", "Operational"));
                bool showDot = BatchB_Bool(values, "ShowDot", true);
                string dotAttr = showDot ? " ShowDot=\"true\"" : "";
                return $"""
                @using AwA.Arc

                <Badge Variant="@BadgeVariant.{variant}"{dotAttr}>{label}</Badge>
                """;
            },
            values =>
            {
                string variant = BatchB_String(values, "Variant", "Success");
                string label = BatchB_EscapeCs(BatchB_String(values, "Label", "Operational"));
                bool showDot = BatchB_Bool(values, "ShowDot", true);
                string dotProp = showDot ? ", ShowDot = true" : "";
                return $$"""
                new Badge { Variant = BadgeVariant.{{variant}}{{dotProp}}, Children = ["{{label}}"] };
                """;
            });

        map["badge"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Tones",
                    "Compact pill labels across all seven semantic variants with optional status dots.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center gap-2.5",
                        Children =
                        [
                            new Badge { Variant = BadgeVariant.Default, Children = ["Default"] },
                            new Badge { Variant = BadgeVariant.Accent, Children = ["Accent"] },
                            new Badge { Variant = BadgeVariant.Secondary, Children = ["Secondary"] },
                            new Badge { Variant = BadgeVariant.Outline, Children = ["Outline"] },
                            new Badge { Variant = BadgeVariant.Success, Children = ["Success"] },
                            new Badge { Variant = BadgeVariant.Warning, Children = ["Warning"] },
                            new Badge { Variant = BadgeVariant.Danger, Children = ["Danger"] },
                        ],
                    },
                    """
                    new Badge { Variant = BadgeVariant.Default, Children = ["Default"] };
                    new Badge { Variant = BadgeVariant.Accent, Children = ["Accent"] };
                    new Badge { Variant = BadgeVariant.Secondary, Children = ["Secondary"] };
                    new Badge { Variant = BadgeVariant.Outline, Children = ["Outline"] };
                    new Badge { Variant = BadgeVariant.Success, Children = ["Success"] };
                    new Badge { Variant = BadgeVariant.Warning, Children = ["Warning"] };
                    new Badge { Variant = BadgeVariant.Danger, Children = ["Danger"] };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-2.5">
                        <Badge Variant="@BadgeVariant.Default">Default</Badge>
                        <Badge Variant="@BadgeVariant.Accent">Accent</Badge>
                        <Badge Variant="@BadgeVariant.Secondary">Secondary</Badge>
                        <Badge Variant="@BadgeVariant.Outline">Outline</Badge>
                        <Badge Variant="@BadgeVariant.Success">Success</Badge>
                        <Badge Variant="@BadgeVariant.Warning">Warning</Badge>
                        <Badge Variant="@BadgeVariant.Danger">Danger</Badge>
                    </div>
                    """,
                    Playground: badgePlayground),

                new ComponentDemoSection(
                    "Status Dots",
                    "Set ShowDot = true to prepend a tone-matched circular indicator for live statuses.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center gap-2.5",
                        Children =
                        [
                            new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = ["Operational"] },
                            new Badge { Variant = BadgeVariant.Warning, ShowDot = true, Children = ["Degraded"] },
                            new Badge { Variant = BadgeVariant.Danger, ShowDot = true, Children = ["Outage"] },
                            new Badge { Variant = BadgeVariant.Secondary, ShowDot = true, Children = ["Beta"] },
                            new Badge { Variant = BadgeVariant.Default, ShowDot = true, Children = ["Queued"] },
                        ],
                    },
                    """
                    new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = ["Operational"] };
                    new Badge { Variant = BadgeVariant.Warning, ShowDot = true, Children = ["Degraded"] };
                    new Badge { Variant = BadgeVariant.Danger, ShowDot = true, Children = ["Outage"] };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="flex flex-wrap items-center gap-2.5">
                        <Badge Variant="@BadgeVariant.Success" ShowDot="true">Operational</Badge>
                        <Badge Variant="@BadgeVariant.Warning" ShowDot="true">Degraded</Badge>
                        <Badge Variant="@BadgeVariant.Danger" ShowDot="true">Outage</Badge>
                        <Badge Variant="@BadgeVariant.Secondary" ShowDot="true">Beta</Badge>
                    </div>
                    """),
            ],
            [
                new ApiPropSpec("Variant", "BadgeVariant", "BadgeVariant.Default", "Semantic style: Default, Accent, Secondary, Outline, Success, Warning, Danger."),
                new ApiPropSpec("ShowDot", "bool", "false", "Prepends a small tone-matched indicator dot before Children."),
                new ApiPropSpec("Children", "NodeList?", "null", "Badge text or inline icon + text content."),
                new ApiPropSpec("Class", "string?", "null", "Additional Tailwind classes merged onto the pill."),
            ]);
    }

    // =========================================================================
    // 8. Cards: card, metric-card, empty-state
    // =========================================================================

    private static void RegisterCards(Dictionary<string, ComponentPageSpec> map)
    {
        var cardPlayground = new ComponentPlaygroundSpec(
            "Card",
            [
                new PlaygroundKnob(
                    "Title",
                    PlaygroundKnobKind.Text,
                    "Weekly digest",
                    Group: "Content",
                    Presets: ["Weekly digest", "Arc Production Cluster", "Quarterly review"]),
                new PlaygroundKnob("Elevated", PlaygroundKnobKind.Switch, false, Group: "Surface"),
                new PlaygroundKnob("Interactive", PlaygroundKnobKind.Switch, true, Group: "Surface"),
            ],
            (values, toasts) =>
            {
                string title = BatchB_String(values, "Title", "Weekly digest");
                bool elevated = BatchB_Bool(values, "Elevated", false);
                bool interactive = BatchB_Bool(values, "Interactive", true);
                return new Card
                {
                    Elevated = elevated,
                    Interactive = interactive,
                    OnClick = interactive ? _ => toasts.Show(title, "Card clicked.", ToastTone.Info) : null,
                    Class = "w-full max-w-md",
                    Children =
                    [
                        new CardHeader
                        {
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center justify-between gap-2",
                                    Children =
                                    [
                                        new CardTitle { Children = [title] },
                                        new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = ["Healthy"] },
                                    ],
                                },
                                new CardDescription { Children = ["Highlights from every team, every Friday."] },
                            ],
                        },
                        new CardContent
                        {
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center justify-between rounded-control bg-surface-muted/70 px-3.5 py-2.5 text-sm",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex items-center gap-2.5",
                                            Children =
                                            [
                                                new Avatar { Name = "Lin Park", Size = ControlSize.Small },
                                                new UIText("Lin Park") { Class = "font-medium text-foreground" },
                                            ],
                                        },
                                        new UIText("Updated 2h ago") { Class = "text-xs text-muted" },
                                    ],
                                },
                            ],
                        },
                        new CardFooter
                        {
                            Class = "justify-end",
                            Children =
                            [
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Small,
                                    Children = ["View logs"],
                                    OnClick = _ => toasts.Show("Logs opened", "Streaming live edge logs."),
                                },
                                new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Children = ["Open"],
                                    OnClick = _ => toasts.Show("Opened", $"Viewing {title}.", ToastTone.Success),
                                },
                            ],
                        },
                    ],
                };
            },
            values =>
            {
                string title = BatchB_EscapeAttr(BatchB_String(values, "Title", "Weekly digest"));
                bool elevated = BatchB_Bool(values, "Elevated", false);
                bool interactive = BatchB_Bool(values, "Interactive", true);
                var attrs = new StringBuilder();
                if (elevated) attrs.Append(" Elevated=\"true\"");
                if (interactive) attrs.Append(" Interactive=\"true\"");
                return $"""
                @using AwA.Arc

                <Card{attrs} class="w-full max-w-md">
                    <CardHeader>
                        <CardTitle>{title}</CardTitle>
                        <CardDescription>Highlights from every team, every Friday.</CardDescription>
                    </CardHeader>
                    <CardContent>
                        <text class="text-sm text-secondary">Lin Park · Updated 2 hours ago</text>
                    </CardContent>
                    <CardFooter class="justify-end">
                        <Button Variant="@ButtonVariant.Secondary" Size="@ControlSize.Small">View logs</Button>
                        <Button Size="@ControlSize.Small">Open</Button>
                    </CardFooter>
                </Card>
                """;
            },
            values =>
            {
                string title = BatchB_EscapeCs(BatchB_String(values, "Title", "Weekly digest"));
                bool elevated = BatchB_Bool(values, "Elevated", false);
                bool interactive = BatchB_Bool(values, "Interactive", true);
                var lines = new StringBuilder();
                if (elevated) lines.AppendLine("    Elevated = true,");
                if (interactive) lines.AppendLine("    Interactive = true,");
                return $$"""
                new Card
                {
                {{lines}}    Class = "w-full max-w-md",
                    Children =
                    [
                        new CardHeader
                        {
                            Children =
                            [
                                new CardTitle { Children = ["{{title}}"] },
                                new CardDescription { Children = ["Highlights from every team, every Friday."] },
                            ],
                        },
                        new CardContent { Children = [new Text("Lin Park · Updated 2 hours ago")] },
                        new CardFooter { Children = [new Button { Children = ["Open"] }] },
                    ],
                };
                """;
            });

        map["card"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Status Updates",
                    "Modular Arc surface container composed with CardHeader, CardTitle, CardDescription, CardContent, and CardFooter.",
                    toasts => new Card
                    {
                        Class = "w-full max-w-md",
                        Children =
                        [
                            new CardHeader
                            {
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex items-center justify-between gap-2",
                                        Children =
                                        [
                                            new CardTitle { Children = ["Weekly digest"] },
                                            new Badge { Variant = BadgeVariant.Success, ShowDot = true, Children = ["Healthy"] },
                                        ],
                                    },
                                    new CardDescription { Children = ["Highlights from every team, every Friday."] },
                                ],
                            },
                            new CardContent
                            {
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex items-center justify-between rounded-control bg-surface-muted/70 px-3.5 py-2.5 text-sm",
                                        Children =
                                        [
                                            new UIText("Active release") { Class = "text-secondary" },
                                            new UIText("v0.1.0-rc4") { Class = "font-mono font-semibold text-foreground" },
                                        ],
                                    },
                                ],
                            },
                            new CardFooter
                            {
                                Class = "justify-end",
                                Children =
                                [
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Secondary,
                                        Size = ControlSize.Small,
                                        Children = ["View logs"],
                                        OnClick = _ => toasts.Show("Logs opened", "Streaming live edge logs."),
                                    },
                                    new ArcButton
                                    {
                                        Size = ControlSize.Small,
                                        Children = ["Deploy now"],
                                        OnClick = _ => toasts.Show("Deployment started", "Rolling out v0.1.0-rc4.", ToastTone.Success),
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new Card
                    {
                        Class = "w-full max-w-md",
                        Children =
                        [
                            new CardHeader
                            {
                                Children =
                                [
                                    new CardTitle { Children = ["Weekly digest"] },
                                    new CardDescription { Children = ["Highlights from every team, every Friday."] },
                                ],
                            },
                            new CardContent { Children = [bodyNode] },
                            new CardFooter { Children = [new Button { Children = ["Deploy now"] }] },
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <Card class="w-full max-w-md">
                        <CardHeader>
                            <CardTitle>Weekly digest</CardTitle>
                            <CardDescription>Highlights from every team, every Friday.</CardDescription>
                        </CardHeader>
                        <CardContent>
                            <text class="text-sm text-secondary">Active release: v0.1.0-rc4</text>
                        </CardContent>
                        <CardFooter class="justify-end">
                            <Button Variant="@ButtonVariant.Secondary" Size="@ControlSize.Small">View logs</Button>
                            <Button Size="@ControlSize.Small">Deploy now</Button>
                        </CardFooter>
                    </Card>
                    """,
                    Playground: cardPlayground),

                new ComponentDemoSection(
                    "Elevated & Interactive",
                    "Toggle Elevated for raised shadow hierarchy and Interactive (or OnClick) for clickable card surfaces.",
                    toasts => new Div
                    {
                        Class = "grid w-full max-w-xl grid-cols-1 gap-4 sm:grid-cols-2",
                        Children =
                        [
                            new Card
                            {
                                Elevated = true,
                                Children =
                                [
                                    new CardHeader
                                    {
                                        Children =
                                        [
                                            new CardTitle { Children = ["Elevated surface"] },
                                            new CardDescription { Children = ["Uses bg-surface-raised and shadow-raised for floating emphasis."] },
                                        ],
                                    },
                                ],
                            },
                            new Card
                            {
                                Interactive = true,
                                OnClick = _ => toasts.Show("Card clicked", "Interactive hover border and pointer cursor active.", ToastTone.Info),
                                Children =
                                [
                                    new CardHeader
                                    {
                                        Children =
                                        [
                                            new CardTitle { Children = ["Interactive card"] },
                                            new CardDescription { Children = ["Hover to see border emphasis — click anywhere on this card."] },
                                        ],
                                    },
                                ],
                            },
                        ],
                    },
                    """
                    new Card { Elevated = true, Children = [header] };
                    new Card { Interactive = true, OnClick = _ => Select(), Children = [header] };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="grid w-full max-w-xl grid-cols-1 gap-4 sm:grid-cols-2">
                        <Card Elevated="true">
                            <CardHeader>
                                <CardTitle>Elevated surface</CardTitle>
                                <CardDescription>Uses bg-surface-raised and shadow-raised.</CardDescription>
                            </CardHeader>
                        </Card>
                        <Card Interactive="true" @onclick="SelectCard">
                            <CardHeader>
                                <CardTitle>Interactive card</CardTitle>
                                <CardDescription>Hover to see border emphasis.</CardDescription>
                            </CardHeader>
                        </Card>
                    </div>
                    """),
            ],
            [
                new ApiPropSpec("Elevated", "bool", "false", "Applies bg-surface-raised and shadow-raised instead of resting chrome."),
                new ApiPropSpec("Interactive", "bool", "false", "Enables pointer cursor and hover border/shadow transitions."),
                new ApiPropSpec("OnClick", "Action<PointerEvent>?", "null", "Optional click handler; automatically enables interactive styling."),
                new ApiPropSpec("Children", "NodeList?", "null", "Modular CardHeader, CardTitle, CardDescription, CardContent, and CardFooter slots."),
                new ApiPropSpec("Class", "string?", "null", "Additional Tailwind classes merged onto the card container."),
            ]);

        map["metric-card"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Default",
                    "KPI showcase tiles with tabular display figures, directional trend delta pills, icons, and optional Sparkline footers.",
                    _ => new Div
                    {
                        Class = "grid w-full grid-cols-1 gap-4 md:grid-cols-3",
                        Children =
                        [
                            new MetricCard
                            {
                                Label = "Uptime",
                                Value = "99.98%",
                                Delta = "+0.02%",
                                DeltaPositive = true,
                                Subtext = "Last 30 days",
                                Icon = ArcIcons.Activity,
                            },
                            new MetricCard
                            {
                                Label = "Orders",
                                Value = "1,204",
                                Delta = "+12%",
                                DeltaPositive = true,
                                Subtext = "vs last week",
                                Icon = ArcIcons.DollarSign,
                                Footer = new Sparkline
                                {
                                    Values = [820, 910, 870, 990, 1040, 1010, 1204],
                                    Width = 180f,
                                    Height = 30f,
                                },
                            },
                            new MetricCard
                            {
                                Label = "p95 latency",
                                Value = "182 ms",
                                Delta = "-8%",
                                DeltaPositive = false,
                                Subtext = "vs yesterday",
                                Icon = ArcIcons.Clock,
                            },
                        ],
                    },
                    """
                    new MetricCard
                    {
                        Label = "Orders",
                        Value = "1,204",
                        Delta = "+12%",
                        DeltaPositive = true,
                        Subtext = "vs last week",
                        Icon = ArcIcons.DollarSign,
                        Footer = new Sparkline { Values = [820, 910, 870, 990, 1040, 1010, 1204], Width = 180f, Height = 30f },
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <div class="grid w-full grid-cols-1 gap-4 md:grid-cols-3">
                        <MetricCard Label="Uptime" Value="99.98%" Delta="+0.02%" DeltaPositive="true" Subtext="Last 30 days" Icon="@ArcIcons.Activity" />
                        <MetricCard Label="Orders" Value="1,204" Delta="+12%" DeltaPositive="true" Subtext="vs last week" Icon="@ArcIcons.DollarSign" Footer="@ordersSparkline" />
                        <MetricCard Label="p95 latency" Value="182 ms" Delta="-8%" DeltaPositive="false" Subtext="vs yesterday" Icon="@ArcIcons.Clock" />
                    </div>

                    @code {
                        Node ordersSparkline => new Sparkline { Values = [820, 910, 870, 990, 1040, 1010, 1204], Width = 180f, Height = 30f };
                    }
                    """),
            ],
            [
                new ApiPropSpec("Label", "string?", "null", "Metric title rendered in muted secondary typography."),
                new ApiPropSpec("Value", "string?", "null", "Primary formatted figure rendered in bold tabular numerals."),
                new ApiPropSpec("Delta", "string?", "null", "Trend delta label rendered inside a rounded pill next to Value."),
                new ApiPropSpec("DeltaPositive", "bool?", "null", "true = success pill + TrendingUp, false = danger + TrendingDown, null = neutral."),
                new ApiPropSpec("Icon", "SvgDocument?", "null", "Optional top-right Lucide icon badge."),
                new ApiPropSpec("Footer", "Node?", "null", "Optional bottom slot separated by a subtle hairline divider (e.g. Sparkline)."),
            ]);

        map["empty-state"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "First Use",
                    "Centered zero-data placeholder with a soft icon badge, clear guidance, and primary call-to-action.",
                    toasts => new EmptyState
                    {
                        Icon = ArcIcons.Package,
                        Title = "No projects yet",
                        Description = "Projects keep your files, people and conversations in one place.",
                        ActionLabel = "New project",
                        OnAction = () => toasts.Show("Project wizard", "Ready to create your first project.", ToastTone.Info),
                    },
                    """
                    new EmptyState
                    {
                        Icon = ArcIcons.Package,
                        Title = "No projects yet",
                        Description = "Projects keep your files, people and conversations in one place.",
                        ActionLabel = "New project",
                        OnAction = () => CreateProject(),
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <EmptyState Icon="@ArcIcons.Package"
                                Title="No projects yet"
                                Description="Projects keep your files, people and conversations in one place."
                                ActionLabel="New project"
                                OnAction="CreateProject" />
                    """),

                new ComponentDemoSection(
                    "Zero Results",
                    "Provide custom button combinations via Actions when users need both a primary and secondary recovery path.",
                    toasts => new EmptyState
                    {
                        Icon = ArcIcons.Search,
                        Title = "No matching components",
                        Description = "No entries matched your active filters. Try clearing your query or browsing all categories.",
                        Actions =
                        [
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Children = ["Reset filters"],
                                OnClick = _ => toasts.Show("Filters reset", "Showing all 67 components.", ToastTone.Success),
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                Children = ["Browse docs"],
                                OnClick = _ => toasts.Show("Opened docs"),
                            },
                        ],
                    },
                    """
                    new EmptyState
                    {
                        Icon = ArcIcons.Search,
                        Title = "No matching components",
                        Description = "Try clearing your query or browsing all categories.",
                        Actions =
                        [
                            new Button { Size = ControlSize.Small, Children = ["Reset filters"] },
                            new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = ["Browse docs"] },
                        ],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <EmptyState Icon="@ArcIcons.Search"
                                Title="No matching components"
                                Description="Try clearing your query or browsing all categories."
                                Actions="@recoveryActions" />

                    @code {
                        NodeList recoveryActions =>
                        [
                            new Button { Size = ControlSize.Small, Children = ["Reset filters"], OnClick = _ => Reset() },
                            new Button { Variant = ButtonVariant.Secondary, Size = ControlSize.Small, Children = ["Browse docs"] },
                        ];
                    }
                    """),
            ],
            [
                new ApiPropSpec("Icon", "SvgDocument?", "ArcIcons.Inbox", "Lucide glyph shown inside the centered icon badge."),
                new ApiPropSpec("Title", "string?", "null", "Primary empty-state headline."),
                new ApiPropSpec("Description", "string?", "null", "Concise guidance explaining what appears here and how to populate it."),
                new ApiPropSpec("ActionLabel / OnAction", "string? / Action?", "null", "Built-in primary accent CTA pill button and click callback."),
                new ApiPropSpec("Actions", "NodeList?", "null", "Optional custom action buttons rendered alongside or instead of ActionLabel."),
            ]);
    }
}

// =============================================================================
// Interactive Stateful Demo Components (Batch B)
// =============================================================================

internal sealed partial class BatchB_DialogFormDemo : Component
{
    private readonly State<bool> _open = new(false);
    private readonly State<string> _name = new("Atlas redesign");
    private readonly State<string> _savedName = new("Atlas redesign");

    public string DialogTitle { get; set; } = "Rename project";
    public string DialogDescription { get; set; } = "Choose a short name your team will recognize.";
    public bool ShowCloseButton { get; set; } = true;
    public bool Modal { get; set; } = true;
    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        return new Div
        {
            Class = "flex flex-col items-center gap-3",
            Children =
            [
                new ArcDialog
                {
                    Open = _open.Value,
                    Modal = Modal,
                    OpenChanged = v => _open.Value = v,
                    Children =
                    [
                        new DialogTrigger
                        {
                            AsChild = true,
                            Children = [new ArcButton { Variant = ButtonVariant.Secondary, Children = [DialogTitle] }],
                        },
                        new DialogContent
                        {
                            ShowCloseButton = ShowCloseButton,
                            Children =
                            [
                                new DialogHeader
                                {
                                    Children =
                                    [
                                        new DialogTitle { Children = [DialogTitle] },
                                        new DialogDescription { Children = [DialogDescription] },
                                    ],
                                },
                                new Div
                                {
                                    Class = "flex flex-col gap-1.5 py-1",
                                    Children =
                                    [
                                        new UIText("Project name") { Class = "text-xs font-medium text-foreground" },
                                        new ArcInput
                                        {
                                            Value = _name.Value,
                                            ValueChanged = v => _name.Value = v,
                                            Placeholder = "Atlas redesign",
                                        },
                                    ],
                                },
                                new DialogFooter
                                {
                                    Children =
                                    [
                                        new DialogClose
                                        {
                                            AsChild = true,
                                            Children = [new ArcButton { Variant = ButtonVariant.Secondary, Children = ["Cancel"] }],
                                        },
                                        new ArcButton
                                        {
                                            Children = ["Save"],
                                            OnClick = _ =>
                                            {
                                                string updated = string.IsNullOrWhiteSpace(_name.Peek()) ? "Atlas redesign" : _name.Peek().Trim();
                                                _savedName.Value = updated;
                                                _open.Value = false;
                                                Toasts?.Show("Project saved", $"Renamed to \"{updated}\".", ToastTone.Success);
                                            },
                                        },
                                    ],
                                },
                            ],
                        },
                    ],
                },
                new UIText($"Project: {_savedName.Value}") { Class = "text-xs text-secondary" },
            ],
        };
    }
}

internal sealed partial class BatchB_DrawerPlaygroundDemo : Component
{
    private readonly State<bool> _onlyOpen = new(true);
    private readonly State<bool> _includeDrafts = new(false);
    private readonly State<bool> _showArchived = new(false);
    private readonly State<string> _owner = new("");

    public DrawerSide Side { get; set; } = DrawerSide.Right;
    public string DrawerTitle { get; set; } = "Filters";
    public bool ShowCloseButton { get; set; } = true;
    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        return new Drawer
        {
            Children =
            [
                new DrawerTrigger
                {
                    AsChild = true,
                    Children = [new ArcButton { Variant = ButtonVariant.Secondary, Children = [$"Open {DrawerTitle} ({Side})"] }],
                },
                new DrawerContent
                {
                    Side = Side,
                    ShowCloseButton = ShowCloseButton,
                    Children =
                    [
                        new DrawerHeader
                        {
                            Children =
                            [
                                new DrawerTitle { Children = [DrawerTitle] },
                                new DrawerDescription { Children = ["Narrow the list without leaving it."] },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col gap-3.5 py-2",
                            Children =
                            [
                                new Switch { Label = "Only open invoices", Checked = _onlyOpen.Value, CheckedChanged = v => _onlyOpen.Value = v },
                                new Switch { Label = "Include drafts", Checked = _includeDrafts.Value, CheckedChanged = v => _includeDrafts.Value = v },
                                new Switch { Label = "Show archived", Checked = _showArchived.Value, CheckedChanged = v => _showArchived.Value = v },
                                new Div
                                {
                                    Class = "flex flex-col gap-1.5 pt-1",
                                    Children =
                                    [
                                        new UIText("Owner") { Class = "text-xs font-medium text-secondary" },
                                        new ArcInput
                                        {
                                            Value = _owner.Value,
                                            ValueChanged = v => _owner.Value = v,
                                            Placeholder = "Anyone",
                                        },
                                    ],
                                },
                            ],
                        },
                        new DrawerFooter
                        {
                            Children =
                            [
                                new DrawerClose
                                {
                                    AsChild = true,
                                    Children = [new ArcButton { Variant = ButtonVariant.Secondary, Children = ["Cancel"] }],
                                },
                                new DrawerClose
                                {
                                    AsChild = true,
                                    Children =
                                    [
                                        new ArcButton
                                        {
                                            Children = ["Apply"],
                                            OnClick = _ => Toasts?.Show("Filters applied", $"Docked {Side} · Open={_onlyOpen.Peek()}, Drafts={_includeDrafts.Peek()}.", ToastTone.Success),
                                        },
                                    ],
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class BatchB_BottomSheetDemo : Component
{
    private readonly State<bool> _open = new(false);

    public string SheetTitle { get; set; } = "Weekend in Lisbon";
    public string SheetDescription { get; set; } = "Drag the handle downward or click the scrim to dismiss.";
    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        return new BottomSheet
        {
            Open = _open.Value,
            OpenChanged = v => _open.Value = v,
            Title = SheetTitle,
            Description = SheetDescription,
            Detents = [0.46, 0.88],
            ShowCloseButton = true,
            Trigger = new ArcButton
            {
                Variant = ButtonVariant.Secondary,
                Children = ["Open bottom sheet"],
            },
            Children =
            [
                BuildOption("Copy share link", "Anyone with the workspace URL can view.", ArcIcons.Link, "Link copied", ToastTone.Success),
                BuildOption("Invite teammates", "Send email invites with Editor permissions.", ArcIcons.Users, "Invites sent", ToastTone.Info),
                BuildOption("Export itinerary", "Bundle notes and stops as a portable archive.", ArcIcons.Download, "Export queued", ToastTone.Default),
            ],
        };
    }

    private Node BuildOption(string title, string subtitle, SvgDocument icon, string toastTitle, ToastTone tone)
    {
        var iconNode = new AwAUI.UI.Svg(icon) { Class = "size-4 shrink-0 text-accent pointer-events-none" };
        iconNode.Attributes["aria-hidden"] = "true";

        return new UIButton
        {
            Class = "flex w-full items-center gap-3 rounded-control border border-border bg-surface p-3 text-left transition-colors hover:bg-surface-muted outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
            OnClick = _ =>
            {
                _open.Value = false;
                Toasts?.Show(toastTitle, subtitle, tone);
            },
            Children =
            [
                new Div
                {
                    Class = "flex size-9 shrink-0 items-center justify-center rounded-control bg-accent-subtle",
                    Children = [iconNode],
                },
                new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col",
                    Children =
                    [
                        new UIText(title) { Class = "text-sm font-medium text-foreground" },
                        new UIText(subtitle) { Class = "text-xs text-secondary" },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class BatchB_PaginationDemo : Component
{
    private readonly State<int> _page = new(3);

    public int TotalPages { get; set; } = 12;
    public int SiblingCount { get; set; } = 1;
    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        int totalPages = Math.Max(1, TotalPages);
        int page = Math.Clamp(_page.Value, 1, totalPages);
        int startItem = (page - 1) * 20 + 1;
        int endItem = page * 20;
        int totalItems = totalPages * 20;

        return new Div
        {
            Class = "flex flex-col items-center gap-3",
            Children =
            [
                new Pagination
                {
                    Page = page,
                    TotalPages = totalPages,
                    SiblingCount = Math.Max(0, SiblingCount),
                    PageChanged = next =>
                    {
                        _page.Value = next;
                        Toasts?.Show($"Page {next}", $"Loaded records {((next - 1) * 20 + 1)}–{next * 20}.", ToastTone.Default, 1800);
                    },
                },
                new UIText(string.Format(CultureInfo.InvariantCulture, "Showing {0}–{1} of {2} items (Page {3} of {4})", startItem, endItem, totalItems, page, totalPages))
                {
                    Class = "text-xs text-secondary tabular-nums",
                },
            ],
        };
    }
}

internal sealed partial class BatchB_ResizablePanelsDemo : Component
{
    private readonly State<double> _ratio = new(0.36);

    protected override Node Build()
    {
        int leftPct = (int)Math.Round(_ratio.Value * 100);
        int rightPct = 100 - leftPct;

        return new Div
        {
            Class = "flex w-full max-w-xl flex-col gap-2.5",
            Children =
            [
                new ResizablePanels
                {
                    InitialRatio = 0.36,
                    MinRatio = 0.2,
                    MaxRatio = 0.8,
                    Ratio = _ratio.Value,
                    RatioChanged = r => _ratio.Value = r,
                    Class = "h-48 w-full",
                    First = new Div
                    {
                        Class = "flex size-full flex-col justify-between bg-surface-muted/50 p-4",
                        Children =
                        [
                            new UIText("Folders") { Class = "text-xs font-semibold uppercase tracking-wider text-muted" },
                            new UIText(string.Format(CultureInfo.InvariantCulture, "{0}%", leftPct))
                            {
                                Class = "text-2xl font-bold text-foreground tabular-nums",
                            },
                            new UIText("Inbox, Drafts, Sent, Archive") { Class = "text-xs text-secondary" },
                        ],
                    },
                    Second = new Div
                    {
                        Class = "flex size-full flex-col justify-between bg-surface p-4",
                        Children =
                        [
                            new UIText("Reading pane") { Class = "text-xs font-semibold uppercase tracking-wider text-muted" },
                            new UIText(string.Format(CultureInfo.InvariantCulture, "{0}%", rightPct))
                            {
                                Class = "text-2xl font-bold text-foreground tabular-nums",
                            },
                            new UIText("Quarterly review — double-click divider to reset") { Class = "text-xs text-secondary" },
                        ],
                    },
                },
            ],
        };
    }
}

internal sealed partial class BatchB_DismissibleAlertDemo : Component
{
    private readonly State<bool> _visible = new(true);
    private readonly State<int> _generation = new(0);

    public AlertTone Tone { get; set; } = AlertTone.Success;
    public string AlertTitle { get; set; } = "Domain verified";
    public string AlertDescription { get; set; } = "Emails from acme.dev will now be delivered.";
    public bool Dismissible { get; set; } = true;
    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        if (!_visible.Value)
        {
            return new Div
            {
                Class = "flex items-center gap-3",
                Children =
                [
                    new UIText("Alert dismissed.") { Class = "text-sm text-secondary" },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        Children = ["Show again"],
                        OnClick = _ =>
                        {
                            _generation.Update(g => g + 1);
                            _visible.Value = true;
                        },
                    },
                ],
            };
        }

        return new Div
        {
            Class = "w-full max-w-xl",
            Children =
            [
                new Alert
                {
                    Key = _generation.Value,
                    Tone = Tone,
                    Title = AlertTitle,
                    Description = AlertDescription,
                    Dismissible = Dismissible,
                    OnDismiss = () =>
                    {
                        _visible.Value = false;
                        Toasts?.Show("Alert dismissed", "Click Show again to restore it.");
                    },
                },
            ],
        };
    }
}

internal sealed partial class BatchB_AnnouncementBarDemo : Component
{
    private readonly State<bool> _visible = new(true);
    private readonly State<int> _generation = new(0);

    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        if (!_visible.Value)
        {
            return new Div
            {
                Class = "flex items-center gap-3",
                Children =
                [
                    new UIText("Announcement dismissed.") { Class = "text-sm text-secondary" },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        Children = ["Restore banner"],
                        OnClick = _ =>
                        {
                            _generation.Update(g => g + 1);
                            _visible.Value = true;
                        },
                    },
                ],
            };
        }

        return new Div
        {
            Class = "w-full overflow-hidden rounded-panel border border-border",
            Children =
            [
                new AnnouncementBar
                {
                    Key = _generation.Value,
                    Badge = "New",
                    Message = "AwA.Arc 0.1 ships with 67 OKLCH-themed controls and damped spring motion.",
                    ActionLabel = "Read changelog",
                    Dismissible = true,
                    OnAction = () => Toasts?.Show("Changelog", "Opened AwA.Arc 0.1 release highlights.", ToastTone.Info),
                    OnDismiss = () => _visible.Value = false,
                },
            ],
        };
    }
}

internal sealed partial class BatchB_ProgressDemo : Component
{
    private readonly State<double> _value = new(60);
    private readonly State<bool> _indeterminate = new(false);

    protected override Node Build()
    {
        double val = _value.Value;
        bool ind = _indeterminate.Value;
        var tone = val >= 100 ? ProgressTone.Success : ProgressTone.Accent;

        return new Div
        {
            Class = "flex w-full max-w-lg flex-col gap-4",
            Children =
            [
                new Progress
                {
                    Label = ind ? "Preparing upload…" : val >= 100 ? "Upload complete" : "Uploading assets",
                    Value = val,
                    Max = 100,
                    Indeterminate = ind,
                    ShowLabel = true,
                    Tone = tone,
                },
                new Div
                {
                    Class = "flex flex-wrap items-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            Disabled = ind || val <= 0,
                            Children = ["-10%"],
                            OnClick = _ => _value.Value = Math.Max(0, _value.Peek() - 10),
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            Disabled = ind || val >= 100,
                            Children = ["+10%"],
                            OnClick = _ => _value.Value = Math.Min(100, _value.Peek() + 10),
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            Children = [ind ? "Determinate" : "Indeterminate"],
                            OnClick = _ => _indeterminate.Update(v => !v),
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            Children = ["Reset"],
                            OnClick = _ =>
                            {
                                _indeterminate.Value = false;
                                _value.Value = 60;
                            },
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class BatchB_SkeletonDemo : Component
{
    private readonly State<bool> _loading = new(true);

    protected override Node Build()
    {
        bool loading = _loading.Value;

        Node cardBody = loading
            ? new Div
            {
                Class = "flex flex-col gap-4 rounded-panel border border-border bg-surface p-5 shadow-resting",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-3",
                        Children =
                        [
                            new Skeleton { Shape = SkeletonShape.Circle, Width = "44px" },
                            new Div
                            {
                                Class = "flex flex-1 flex-col gap-2",
                                Children =
                                [
                                    new Skeleton { Shape = SkeletonShape.Text, Width = "45%" },
                                    new Skeleton { Shape = SkeletonShape.Text, Width = "30%", Height = "10px" },
                                ],
                            },
                        ],
                    },
                    new Skeleton { Shape = SkeletonShape.Text, Lines = 3 },
                ],
            }
            : new Div
            {
                Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface p-5 shadow-resting",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-3",
                        Children =
                        [
                            new Avatar { Name = "Maya Lin", Size = ControlSize.Medium, Status = PresenceStatus.Online },
                            new Div
                            {
                                Class = "flex flex-col",
                                Children =
                                [
                                    new UIText("Maya Lin") { Class = "text-sm font-semibold text-foreground" },
                                    new UIText("Principal Design Engineer") { Class = "text-xs text-secondary" },
                                ],
                            },
                        ],
                    },
                    new UIText("Shipped unified OKLCH palette generation and spring-driven overlays across desktop and mobile targets.")
                    {
                        Class = "text-sm leading-relaxed text-secondary",
                    },
                ],
            };

        return new Div
        {
            Class = "flex w-full max-w-md flex-col gap-3",
            Children =
            [
                cardBody,
                new Div
                {
                    Class = "flex items-center",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            Children = [loading ? "Show loaded content" : "Show loading skeleton"],
                            OnClick = _ => _loading.Update(v => !v),
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class BatchB_StepperDemo : Component
{
    private static readonly StepItem[] s_steps =
    [
        new("Account", "Workspace details"),
        new("Tokens", "Accent & density"),
        new("Review", "Verify settings"),
        new("Launch", "Go live"),
    ];

    private readonly State<int> _active = new(1);

    public ToastStore? Toasts { get; set; }

    protected override Node Build()
    {
        int active = _active.Value;
        bool isComplete = active >= s_steps.Length;

        return new Div
        {
            Class = "flex w-full max-w-2xl flex-col gap-5",
            Children =
            [
                new Stepper
                {
                    Steps = s_steps,
                    ActiveIndex = active,
                    OnStepClick = idx => _active.Value = idx,
                },
                new Div
                {
                    Class = "flex items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface-muted/50 px-4 py-3",
                    Children =
                    [
                        new UIText(isComplete
                            ? "All steps completed — ready for release!"
                            : string.Format(CultureInfo.InvariantCulture, "Step {0} of {1}: {2}", active + 1, s_steps.Length, s_steps[active].Title))
                        {
                            Class = "text-sm font-medium text-foreground",
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Small,
                                    Disabled = active <= 0,
                                    Children = ["Back"],
                                    OnClick = _ => _active.Value = Math.Max(0, _active.Peek() - 1),
                                },
                                new ArcButton
                                {
                                    Size = ControlSize.Small,
                                    Children = [isComplete ? "Restart" : active == s_steps.Length - 1 ? "Finish" : "Next"],
                                    OnClick = _ =>
                                    {
                                        int cur = _active.Peek();
                                        if (cur >= s_steps.Length)
                                        {
                                            _active.Value = 0;
                                        }
                                        else
                                        {
                                            int next = cur + 1;
                                            _active.Value = next;
                                            if (next == s_steps.Length)
                                            {
                                                Toasts?.Show("Workflow complete", "All 4 onboarding steps finished.", ToastTone.Success);
                                            }
                                        }
                                    },
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }
}

internal sealed partial class BatchB_UsageMeterDemo : Component
{
    private const double Gig = 1024.0 * 1024.0 * 1024.0;
    private readonly State<double> _usedGb = new(54);

    protected override Node Build()
    {
        double gb = _usedGb.Value;

        return new Div
        {
            Class = "flex w-full max-w-lg flex-col gap-4",
            Children =
            [
                new UsageMeter
                {
                    Label = "Workspace object storage",
                    Used = gb * Gig,
                    Total = 100.0 * Gig,
                    FormatBytes = true,
                },
                new Div
                {
                    Class = "flex flex-wrap items-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            Disabled = gb <= 0,
                            Children = ["-15 GB"],
                            OnClick = _ => _usedGb.Value = Math.Max(0, _usedGb.Peek() - 15),
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            Disabled = gb >= 100,
                            Children = ["+15 GB"],
                            OnClick = _ => _usedGb.Value = Math.Min(100, _usedGb.Peek() + 15),
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            Children = ["Warning (82%)"],
                            OnClick = _ => _usedGb.Value = 82,
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Ghost,
                            Size = ControlSize.Small,
                            Children = ["Danger (95%)"],
                            OnClick = _ => _usedGb.Value = 95,
                        },
                    ],
                },
            ],
        };
    }
}
