using System;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using DialogPrimitive = AwAUI.Controls.Primitives.Dialog;

namespace AwA.Arc;

/// <summary>Viewport edge from which a <see cref="Drawer"/> slides in.</summary>
public enum DrawerSide
{
    Right,
    Left,
    Top,
    Bottom,
}

/// <summary>Edge-docked modal drawer root built on <see cref="DialogPrimitive"/>.</summary>
public sealed partial class Drawer : Component
{
    public bool? Open { get; set; }
    public bool DefaultOpen { get; set; }
    public bool Modal { get; set; } = true;
    public Action<bool>? OpenChanged { get; set; }
    public Action<bool>? OnOpenChange { get; set; }
    public NodeList? Children { get; set; }

    protected override Node Build() => new DialogPrimitive.Root
    {
        Open = Open,
        DefaultOpen = DefaultOpen,
        Modal = Modal,
        OnOpenChange = OpenChanged + OnOpenChange,
        Children = Children,
    };
}

/// <summary>Element that opens the enclosing <see cref="Drawer"/> on click.</summary>
public sealed partial class DrawerTrigger : Component
{
    public bool AsChild { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build() => new DialogPrimitive.Trigger
    {
        AsChild = AsChild,
        Children = Children,
        Attributes = ArcParts.AttributesFor("arc-drawer-trigger", null, Class, Rest),
    };
}

/// <summary>Element that closes the enclosing <see cref="Drawer"/> on click.</summary>
public sealed partial class DrawerClose : Component
{
    public bool AsChild { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build() => new DialogPrimitive.Close
    {
        AsChild = AsChild,
        Children = Children,
        Attributes = ArcParts.AttributesFor("arc-drawer-close", null, Class, Rest),
    };
}

/// <summary>Sliding drawer panel with directional slide animation driven by <c>data-side</c>.</summary>
public sealed partial class DrawerContent : Component
{
    private const string OverlayClass =
        "fixed inset-0 z-50 bg-scrim " +
        "data-[state=open]:animate-arc-backdrop-in data-[state=closed]:animate-arc-backdrop-out";

    private const string BaseSurfaceClass =
        "fixed z-50 flex flex-col gap-4 bg-surface-raised p-6 text-foreground shadow-floating outline-none " +
        "data-[state=open]:animate-arc-drawer-in data-[state=closed]:animate-arc-drawer-out";

    private const string CloseButtonClass =
        "absolute top-5 right-5 inline-flex size-8 items-center justify-center rounded-pill border border-border bg-surface-muted/65 text-secondary " +
        "arc-press-96 hover:bg-surface-muted hover:text-foreground outline-none " +
        "focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-surface-raised disabled:pointer-events-none disabled:opacity-40 cursor-pointer";

    public DrawerSide Side { get; set; } = DrawerSide.Right;
    public bool ShowCloseButton { get; set; } = true;
    public string? CloseLabel { get; set; }
    public int ZOrder { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    /// <summary>
    /// Optional lazy body factory invoked only while the drawer is open (and during its exit animation),
    /// avoiding eager subtree construction while closed.
    /// </summary>
    public Func<Node?>? RenderBody { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public Action<FocusScopeAutoFocusEvent>? OnOpenAutoFocus { get; set; }
    public Action<FocusScopeAutoFocusEvent>? OnCloseAutoFocus { get; set; }
    public Action<DismissableLayerEvent<Element>>? OnEscapeKeyDown { get; set; }
    public Action<DismissableLayerEvent<Element>>? OnPointerDownOutside { get; set; }
    public Action<DismissableLayerEvent<Element>>? OnFocusOutside { get; set; }
    public Action<DismissableLayerEvent<Element>>? OnInteractOutside { get; set; }

    protected override bool PropsEqual(Component other) =>
        RenderBody is null
        && other is DrawerContent o
        && o.RenderBody is null
        && Side == o.Side
        && ShowCloseButton == o.ShowCloseButton
        && CloseLabel == o.CloseLabel
        && ZOrder == o.ZOrder
        && Class == o.Class
        && Equals(Children, o.Children)
        && Equals(Rest, o.Rest)
        && Equals(OnOpenAutoFocus, o.OnOpenAutoFocus)
        && Equals(OnCloseAutoFocus, o.OnCloseAutoFocus)
        && Equals(OnEscapeKeyDown, o.OnEscapeKeyDown)
        && Equals(OnPointerDownOutside, o.OnPointerDownOutside)
        && Equals(OnFocusOutside, o.OnFocusOutside)
        && Equals(OnInteractOutside, o.OnInteractOutside);

    protected override Node Build()
    {
        var children = new NodeList(Children);
        if (RenderBody is not null)
        {
            children.Add(new LazyOverlayBody { RenderBody = RenderBody });
        }
        if (ShowCloseButton)
        {
            string closeLabel = string.IsNullOrEmpty(CloseLabel)
                ? ArcLocalization.Text(this, "arc.Common.Close", "Close")
                : CloseLabel;
            children.Add(new DrawerClose
            {
                Class = CloseButtonClass,
                Rest = new AttributeDictionary { ["type"] = "button", ["aria-label"] = closeLabel },
                Children = [ArcParts.Glyph(ArcIcons.X, "size-4 pointer-events-none")],
            });
        }

        string sideClass = Side switch
        {
            DrawerSide.Left => "inset-y-0 left-0 h-full w-3/4 max-w-[min(480px,calc(100vw-1rem))] border-y border-r border-border rounded-r-[22px]",
            DrawerSide.Top => "inset-x-0 top-0 w-full max-h-[min(512px,85vh)] border-x border-b border-border rounded-b-[22px]",
            DrawerSide.Bottom => "inset-x-0 bottom-0 w-full max-h-[min(512px,85vh)] border-x border-t border-border rounded-t-[22px]",
            _ => "inset-y-0 right-0 h-full w-3/4 max-w-[min(480px,calc(100vw-1rem))] border-y border-l border-border rounded-l-[22px]",
        };

        string sideName = Side switch
        {
            DrawerSide.Left => "left",
            DrawerSide.Top => "top",
            DrawerSide.Bottom => "bottom",
            _ => "right",
        };

        var attrs = ArcParts.AttributesFor("arc-drawer-content", BaseSurfaceClass + " " + sideClass, Class, Rest);
        attrs["data-side"] = sideName;

        var overlay = new DialogPrimitive.Overlay
        {
            Attributes = ArcParts.AttributesFor("arc-drawer-backdrop", OverlayClass, null, null),
        };

        var content = new DialogPrimitive.Content
        {
            Attributes = attrs,
            Children = children,
            OnOpenAutoFocus = OnOpenAutoFocus,
            OnCloseAutoFocus = OnCloseAutoFocus,
            OnEscapeKeyDown = OnEscapeKeyDown,
            OnPointerDownOutside = OnPointerDownOutside,
            OnFocusOutside = OnFocusOutside,
            OnInteractOutside = OnInteractOutside,
        };

        return new DialogPrimitive.Portal
        {
            ZOrder = ZOrder,
            Children = [overlay, content],
        };
    }
}

/// <summary>Header stack for a <see cref="Drawer"/>.</summary>
public sealed partial class DrawerHeader : Component
{
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build() => ArcParts.Style(
        new Div { Children = Children ?? new NodeList() },
        "arc-drawer-header",
        "flex flex-col gap-1.5 text-left pr-8",
        Class,
        Rest);
}

/// <summary>Accessible heading for a <see cref="Drawer"/>.</summary>
public sealed partial class DrawerTitle : Component
{
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build() => new DialogPrimitive.Title
    {
        Children = Children,
        Attributes = ArcParts.AttributesFor("arc-drawer-title", "text-lg font-semibold leading-snug tracking-tight text-foreground", Class, Rest),
    };
}

/// <summary>Accessible description for a <see cref="Drawer"/>.</summary>
public sealed partial class DrawerDescription : Component
{
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build() => new DialogPrimitive.Description
    {
        Children = Children,
        Attributes = ArcParts.AttributesFor("arc-drawer-description", "text-sm leading-relaxed text-secondary", Class, Rest),
    };
}

/// <summary>Footer action row pinned to the bottom of a <see cref="Drawer"/>.</summary>
public sealed partial class DrawerFooter : Component
{
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build() => ArcParts.Style(
        new Div { Children = Children ?? new NodeList() },
        "arc-drawer-footer",
        "mt-auto flex flex-col-reverse gap-2 pt-2 sm:flex-row sm:justify-end",
        Class,
        Rest);
}
