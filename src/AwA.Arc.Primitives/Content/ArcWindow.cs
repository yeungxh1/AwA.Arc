using System;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Chrome display state for <see cref="ArcWindow"/>.</summary>
public enum ArcWindowState
{
    Normal,
    Maximized,
    Minimized,
    Closed,
}

/// <summary>
/// Framed Arc desktop application window shell combining <see cref="TitleBar"/>, optional sidebar,
/// scrollable content body, and optional status bar footer with minimize/maximize/close state transitions.
/// </summary>
public sealed partial class ArcWindow : Component
{
    private ControllableState<ArcWindowState> _windowState => field ??= new();

    /// <summary>Window title displayed in the title bar.</summary>
    public string Title { get; set; } = "Arc Window";

    /// <summary>Optional subtitle shown beside the title.</summary>
    public string? Subtitle { get; set; }

    /// <summary>Optional icon displayed in the title bar.</summary>
    public SvgDocument? Icon { get; set; }

    /// <summary>Caption button visual style (Windows or MacOS).</summary>
    public WindowCaptionStyle CaptionStyle { get; set; } = WindowCaptionStyle.Windows;

    /// <summary>Shows the built-in <see cref="TitleBar"/> (default true).</summary>
    public bool ShowTitleBar { get; set; } = true;

    /// <summary>Shows the minimize caption button in the title bar (default true).</summary>
    public bool CanMinimize { get; set; } = true;

    /// <summary>Shows the maximize/restore caption button in the title bar (default true).</summary>
    public bool CanMaximize { get; set; } = true;

    /// <summary>Shows the close caption button in the title bar (default true).</summary>
    public bool CanClose { get; set; } = true;

    /// <summary>
    /// Forwarded to <see cref="TitleBar.EnableWindowRegion"/> to emit <c>data-window-region="caption"</c>
    /// on the title bar (default true).
    /// </summary>
    public bool EnableWindowRegion { get; set; } = true;

    /// <summary>
    /// Forwarded to <see cref="TitleBar.EnableCaptionButtonsWindowRegion"/> to emit
    /// <c>data-window-region</c> on caption buttons (default true).
    /// </summary>
    public bool EnableCaptionButtonsWindowRegion { get; set; } = true;

    /// <summary>Controlled window state.</summary>
    public ArcWindowState? WindowState { get; set; }

    /// <summary>Initial uncontrolled window state (default <see cref="ArcWindowState.Normal"/>).</summary>
    public ArcWindowState DefaultWindowState { get; set; } = ArcWindowState.Normal;

    /// <summary>Invoked when the window state changes (minimize, maximize/restore, close).</summary>
    public Action<ArcWindowState>? WindowStateChanged { get; set; }

    /// <summary>Optional custom title bar actions rendered in the header.</summary>
    public NodeList? TitleBarActions { get; set; }

    /// <summary>Optional title bar center content.</summary>
    public Node? TitleBarCenter { get; set; }

    /// <summary>Optional left navigation sidebar slot.</summary>
    public Node? Sidebar { get; set; }

    /// <summary>Optional bottom status bar slot.</summary>
    public Node? StatusBar { get; set; }

    /// <summary>Main window content nodes.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Additional Tailwind classes merged onto the outer window frame.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var state = _windowState.Sync(WindowState, DefaultWindowState, WindowStateChanged);
        if (state == ArcWindowState.Closed)
        {
            return new Fragment();
        }

        bool isMaximized = state == ArcWindowState.Maximized;
        bool isMinimized = state == ArcWindowState.Minimized;

        var frameChildren = new NodeList(3);
        if (ShowTitleBar)
        {
            frameChildren.Add(new TitleBar
            {
                Title = Title,
                Subtitle = Subtitle,
                Icon = Icon,
                CaptionStyle = CaptionStyle,
                CanMinimize = CanMinimize,
                CanMaximize = CanMaximize,
                CanClose = CanClose,
                EnableWindowRegion = EnableWindowRegion,
                EnableCaptionButtonsWindowRegion = EnableCaptionButtonsWindowRegion,
                IsMaximized = isMaximized,
                CenterContent = TitleBarCenter,
                Actions = TitleBarActions,
                OnMinimize = () => _windowState.Set(isMinimized ? ArcWindowState.Normal : ArcWindowState.Minimized),
                OnMaximizeRestore = () => _windowState.Set(isMaximized ? ArcWindowState.Normal : ArcWindowState.Maximized),
                OnClose = () => _windowState.Set(ArcWindowState.Closed),
            });
        }

        if (!isMinimized)
        {
            var bodyChildren = new NodeList(2);
            if (Sidebar is not null)
            {
                bodyChildren.Add(new Div
                {
                    Class = "w-52 shrink-0 border-r border-border bg-surface-muted/30 p-3",
                    Children = [Sidebar],
                });
            }
            bodyChildren.Add(new Div
            {
                Class = "min-w-0 min-h-0 flex-1 overflow-auto p-4",
                Children = Children ?? new NodeList(),
            });

            frameChildren.Add(new Div
            {
                Class = "flex min-h-0 flex-1",
                Children = bodyChildren,
            });

            if (StatusBar is not null)
            {
                var status = new Div
                {
                    Class = "flex h-7 items-center justify-between border-t border-border bg-surface-muted/40 px-3 text-[11px] text-secondary",
                    Children = [StatusBar],
                };
                status.Attributes["data-slot"] = "arc-window-status-bar";
                frameChildren.Add(status);
            }
        }
        else
        {
            frameChildren.Add(new Div
            {
                Class = "flex items-center justify-between px-4 py-2 text-xs text-muted",
                Children = [new UIText("Window minimized")],
            });
        }

        var windowNode = new Div
        {
            Role = Role.Region,
            AriaLabel = Title,
            Children = frameChildren,
        };
        windowNode.Attributes["data-window-state"] = state.ToString().ToLowerInvariant();

        string defaults = isMaximized
            ? "flex w-full min-h-[280px] flex-col overflow-hidden rounded-none border border-border bg-surface shadow-floating"
            : "flex w-full min-h-[220px] flex-col overflow-hidden rounded-surface border border-border bg-surface shadow-floating";

        return ArcParts.Style(windowNode, "arc-window", defaults, Class, Rest);
    }
}
