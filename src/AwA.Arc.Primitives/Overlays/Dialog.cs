using System;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using DialogPrimitive = AwAUI.Controls.Primitives.Dialog;

namespace AwA.Arc;

/// <summary>Modal dialog root with controlled or uncontrolled open state.</summary>
public sealed partial class Dialog : Component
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

/// <summary>Element that opens the enclosing <see cref="Dialog"/> on click.</summary>
public sealed partial class DialogTrigger : Component
{
    public bool AsChild { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build() => new DialogPrimitive.Trigger
    {
        AsChild = AsChild,
        Children = Children,
        Attributes = ArcParts.AttributesFor("arc-dialog-trigger", null, Class, Rest),
    };
}

/// <summary>Element that closes the enclosing <see cref="Dialog"/> on click.</summary>
public sealed partial class DialogClose : Component
{
    public bool AsChild { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build() => new DialogPrimitive.Close
    {
        AsChild = AsChild,
        Children = Children,
        Attributes = ArcParts.AttributesFor("arc-dialog-close", null, Class, Rest),
    };
}

/// <summary>Centered Arc modal surface with scrim backdrop, entrance/exit animations, and close button.</summary>
public sealed partial class DialogContent : Component
{
    private const string OverlayClass =
        "fixed inset-0 z-50 bg-scrim " +
        "data-[state=open]:animate-arc-backdrop-in data-[state=closed]:animate-arc-backdrop-out";

    private const string SurfaceClass =
        "fixed top-1/2 left-1/2 z-50 flex w-full max-w-[min(440px,calc(100%-2rem))] -translate-x-1/2 -translate-y-1/2 " +
        "flex-col gap-4 rounded-surface border border-border bg-surface-raised p-6 text-foreground shadow-floating outline-none " +
        "data-[state=open]:animate-arc-dialog-in data-[state=closed]:animate-arc-dialog-out";

    private const string CloseButtonClass =
        "absolute top-5 right-5 inline-flex size-8 items-center justify-center rounded-pill border border-border bg-surface-muted/60 text-secondary " +
        "arc-press-96 hover:bg-surface-muted hover:text-foreground outline-none " +
        "focus-visible:ring-2 focus-visible:ring-focus-ring focus-visible:ring-offset-2 focus-visible:ring-offset-surface-raised disabled:pointer-events-none disabled:opacity-40 cursor-pointer";

    public bool ShowCloseButton { get; set; } = true;
    public string? CloseLabel { get; set; }
    public int ZOrder { get; set; }
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    /// <summary>Lazy body factory invoked only while the dialog portal is mounted (avoids eager construction when closed).</summary>
    public Func<Node>? RenderBody { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public Action<FocusScopeAutoFocusEvent>? OnOpenAutoFocus { get; set; }
    public Action<FocusScopeAutoFocusEvent>? OnCloseAutoFocus { get; set; }
    public Action<DismissableLayerEvent<Element>>? OnEscapeKeyDown { get; set; }
    public Action<DismissableLayerEvent<Element>>? OnPointerDownOutside { get; set; }
    public Action<DismissableLayerEvent<Element>>? OnFocusOutside { get; set; }
    public Action<DismissableLayerEvent<Element>>? OnInteractOutside { get; set; }

    protected override bool PropsEqual(Component other) =>
        RenderBody is null
        && other is DialogContent o
        && o.RenderBody is null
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
            children.Add(new LazyOverlayBody { Render = RenderBody });
        }
        if (ShowCloseButton)
        {
            string closeLabel = string.IsNullOrEmpty(CloseLabel)
                ? ArcLocalization.Text(this, "arc.Common.Close", "Close")
                : CloseLabel;
            children.Add(new DialogClose
            {
                Class = CloseButtonClass,
                Rest = new AttributeDictionary { ["type"] = "button", ["aria-label"] = closeLabel },
                Children = [ArcParts.Glyph(ArcIcons.X, "size-4 pointer-events-none")],
            });
        }

        var overlay = new DialogPrimitive.Overlay
        {
            Attributes = ArcParts.AttributesFor("arc-dialog-backdrop", OverlayClass, null, null),
        };

        var content = new DialogPrimitive.Content
        {
            Attributes = ArcParts.AttributesFor("arc-dialog-content", SurfaceClass, Class, Rest),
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

/// <summary>Header stack for a <see cref="Dialog"/> title and description.</summary>
public sealed partial class DialogHeader : Component
{
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build() => ArcParts.Style(
        new Div { Children = Children ?? new NodeList() },
        "arc-dialog-header",
        "flex flex-col gap-1.5 text-left pr-8",
        Class,
        Rest);
}

/// <summary>Accessible heading for a <see cref="Dialog"/>.</summary>
public sealed partial class DialogTitle : Component
{
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build() => new DialogPrimitive.Title
    {
        Children = Children,
        Attributes = ArcParts.AttributesFor("arc-dialog-title", "text-lg font-medium leading-snug tracking-tight text-foreground", Class, Rest),
    };
}

/// <summary>Accessible secondary description for a <see cref="Dialog"/>.</summary>
public sealed partial class DialogDescription : Component
{
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build() => new DialogPrimitive.Description
    {
        Children = Children,
        Attributes = ArcParts.AttributesFor("arc-dialog-description", "text-sm leading-relaxed text-secondary", Class, Rest),
    };
}

/// <summary>Action row positioned at the bottom of a <see cref="Dialog"/>.</summary>
public sealed partial class DialogFooter : Component
{
    public string? Class { get; set; }
    public NodeList? Children { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build() => ArcParts.Style(
        new Div { Children = Children ?? new NodeList() },
        "arc-dialog-footer",
        "flex flex-col-reverse gap-2 pt-2 sm:flex-row sm:justify-end",
        Class,
        Rest);
}

internal sealed partial class LazyOverlayBody : Component
{
    public Func<Node>? Render { get; set; }

    // Always rebuild: RenderBody may be a method group or a `this`-only lambda whose delegate compares equal
    // across parent rebuilds, which would otherwise freeze the lazily rendered body while open.
    protected override bool PropsEqual(Component other) => false;

    protected override Node Build() => Render?.Invoke() ?? new Fragment();
}
