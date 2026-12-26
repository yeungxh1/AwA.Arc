using System;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc;

/// <summary>Platform chrome style for <see cref="WindowCaptionButtons"/>.</summary>
public enum WindowCaptionStyle
{
    Windows,
    MacOS,
}

/// <summary>
/// Window caption button cluster providing Minimize, Maximize/Restore, and Close actions
/// in either Windows icon style or macOS traffic-light style.
/// </summary>
public sealed partial class WindowCaptionButtons : Component
{
    /// <summary>Visual style of the caption controls (default <see cref="WindowCaptionStyle.Windows"/>).</summary>
    public WindowCaptionStyle StyleMode { get; set; } = WindowCaptionStyle.Windows;

    /// <summary>Whether the host window is currently maximized (switches Maximize icon to Restore).</summary>
    public bool IsMaximized { get; set; }

    /// <summary>Shows the minimize button when true (default true).</summary>
    public bool CanMinimize { get; set; } = true;

    /// <summary>Shows the maximize/restore button when true (default true).</summary>
    public bool CanMaximize { get; set; } = true;

    /// <summary>Shows the close button when true (default true).</summary>
    public bool CanClose { get; set; } = true;

    /// <summary>
    /// Emits AwAUI declarative <c>data-window-region</c> (<c>minimize</c>, <c>maximize</c>, <c>close</c>)
    /// attributes so extended client-area windows receive native OS hit-testing and Windows 11 Snap Layouts
    /// (default true).
    /// </summary>
    public bool EmitWindowRegions { get; set; } = true;

    /// <summary>Optional custom icon used for Maximize in Windows style (defaults to <see cref="ArcIcons.Maximize2"/>).</summary>
    public SvgDocument? MaximizeIcon { get; set; }

    /// <summary>Optional custom icon used for Restore in Windows style (defaults to <see cref="ArcIcons.Minimize2"/>).</summary>
    public SvgDocument? RestoreIcon { get; set; }

    /// <summary>Optional Tailwind classes merged onto Minimize and Maximize buttons.</summary>
    public string? ButtonClass { get; set; }

    /// <summary>Optional Tailwind classes merged onto the Close button (falls back to <see cref="ButtonClass"/> when null).</summary>
    public string? CloseButtonClass { get; set; }

    /// <summary>Invoked when Minimize is clicked.</summary>
    public Action? OnMinimize { get; set; }

    /// <summary>Invoked when Maximize or Restore is clicked.</summary>
    public Action? OnMaximizeRestore { get; set; }

    /// <summary>Invoked when Close is clicked.</summary>
    public Action? OnClose { get; set; }

    /// <summary>Additional Tailwind classes merged onto the cluster container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var buttons = new NodeList(3);

        if (StyleMode == WindowCaptionStyle.MacOS)
        {
            if (CanClose)
            {
                buttons.Add(MacDot("Close window", "arc-caption-close", "close", "bg-[#FF5F57] hover:brightness-95", CloseButtonClass ?? ButtonClass, OnClose));
            }
            if (CanMinimize)
            {
                buttons.Add(MacDot("Minimize window", "arc-caption-minimize", "minimize", "bg-[#FEBC2E] hover:brightness-95", ButtonClass, OnMinimize));
            }
            if (CanMaximize)
            {
                buttons.Add(MacDot(IsMaximized ? "Restore window" : "Maximize window", "arc-caption-maximize", "maximize", "bg-[#28C840] hover:brightness-95", ButtonClass, OnMaximizeRestore));
            }
        }
        else
        {
            if (CanMinimize)
            {
                buttons.Add(WinBtn(
                    ArcIcons.Minus,
                    "Minimize window",
                    "arc-caption-minimize",
                    "minimize",
                    "hover:bg-surface-muted text-secondary hover:text-foreground",
                    ButtonClass,
                    OnMinimize));
            }
            if (CanMaximize)
            {
                buttons.Add(WinBtn(
                    IsMaximized ? (RestoreIcon ?? ArcIcons.Minimize2) : (MaximizeIcon ?? ArcIcons.Maximize2),
                    IsMaximized ? "Restore window" : "Maximize window",
                    "arc-caption-maximize",
                    "maximize",
                    "hover:bg-surface-muted text-secondary hover:text-foreground",
                    ButtonClass,
                    OnMaximizeRestore));
            }
            if (CanClose)
            {
                buttons.Add(WinBtn(
                    ArcIcons.X,
                    "Close window",
                    "arc-caption-close",
                    "close",
                    "hover:bg-danger hover:text-accent-foreground text-secondary",
                    CloseButtonClass ?? ButtonClass,
                    OnClose));
            }
        }

        var root = new Div
        {
            Role = Role.Group,
            AriaLabel = "Window controls",
            Children = buttons,
        };
        root.Attributes["data-caption-style"] = StyleMode.ToString().ToLowerInvariant();
        root.Attributes["data-window-maximized"] = IsMaximized ? "true" : "false";

        return ArcParts.Style(
            root,
            "arc-window-caption-buttons",
            StyleMode == WindowCaptionStyle.MacOS
                ? "inline-flex items-center gap-2"
                : "inline-flex items-center gap-0.5",
            Class,
            Rest);
    }

    private UIButton WinBtn(SvgDocument icon, string label, string slot, string windowRegion, string hoverClass, string? extraClass, Action? onClick)
    {
        var btn = new UIButton
        {
            Class = ArcParts.Cn(
                "inline-flex h-8 w-9 items-center justify-center rounded-control transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                hoverClass,
                extraClass),
            OnClick = _ => onClick?.Invoke(),
            Children = [ArcParts.Glyph(icon, "size-3.5 pointer-events-none")],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = label;
        btn.Attributes["title"] = label;
        btn.Attributes["data-slot"] = slot;
        if (EmitWindowRegions)
        {
            btn.Attributes["data-window-region"] = windowRegion;
        }
        return btn;
    }

    private UIButton MacDot(string label, string slot, string windowRegion, string colorClass, string? extraClass, Action? onClick)
    {
        var btn = new UIButton
        {
            Class = ArcParts.Cn(
                "inline-flex size-3 items-center justify-center rounded-pill border border-black/15 transition-all outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                colorClass,
                extraClass),
            OnClick = _ => onClick?.Invoke(),
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = label;
        btn.Attributes["title"] = label;
        btn.Attributes["data-slot"] = slot;
        if (EmitWindowRegions)
        {
            btn.Attributes["data-window-region"] = windowRegion;
        }
        return btn;
    }
}
