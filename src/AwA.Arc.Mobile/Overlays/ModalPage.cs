using System;
using System.Globalization;
using System.Threading;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>Presentation style of a mobile <see cref="ModalPage"/>.</summary>
public enum ModalPagePresentation
{
    Sheet,
    FullScreen,
}

/// <summary>
/// Full-height modal page sheet for multi-field mobile flows with header bar (leading/trailing actions,
/// 44px close button), scrollable content, optional footer, pull-down dismissal, and back navigation support.
/// </summary>
public sealed partial class ModalPage : Component
{
    private static int s_nextId;
    private readonly string _idBase = "arc-mobile-modal-page-" + Interlocked.Increment(ref s_nextId).ToString(CultureInfo.InvariantCulture);
    private readonly ControllableState<bool> _open = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _scrimRef = new();
    private IDisposable? _backRegistration;
    private long? _pointerId;
    private double _startY;
    private double _liveDragY;
    private bool _dragMoved;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    public bool? Open { get; set; }
    public bool DefaultOpen { get; set; }
    public Action<bool>? OpenChanged { get; set; }
    public string? Title { get; set; }
    public ModalPagePresentation Presentation { get; set; } = ModalPagePresentation.Sheet;
    public Node? LeadingAction { get; set; }
    public Node? TrailingAction { get; set; }
    public Node? Footer { get; set; }
    public bool Dismissible { get; set; } = true;
    public bool ShowCloseButton { get; set; } = true;
    public NodeList? Children { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _backRegistration?.Dispose();
        _backRegistration = null;
    }

    protected override Node Build()
    {
        _buildCount++;
        bool isOpen = _open.Sync(Open, DefaultOpen, OpenChanged);
        bool dismissible = Dismissible;
        bool isFullScreen = Presentation == ModalPagePresentation.FullScreen;

        UseEffect(() =>
        {
            _backRegistration?.Dispose();
            _backRegistration = null;
            if (isOpen)
            {
                _backRegistration = MobileBackNavigation.Register(MobileBackPriority.Overlay, () =>
                {
                    if (!_open.Value) return false;
                    if (Dismissible)
                    {
                        _open.Set(false);
                    }
                    return true;
                });
            }
            if (!isOpen && _liveDragY != 0)
            {
                _liveDragY = 0;
                ClearDragOverrides();
            }
            return () =>
            {
                _backRegistration?.Dispose();
                _backRegistration = null;
            };
        }, isOpen, dismissible);

        if (!isOpen)
        {
            return new Fragment();
        }

        var surfaceChildren = new NodeList();

        if (!isFullScreen && dismissible)
        {
            var pill = new Div { Class = "h-1.5 w-10 rounded-pill bg-border-strong" };
            pill.Attributes["aria-hidden"] = "true";
            var grabber = new UIButton
            {
                Class = "flex min-h-[44px] w-full items-center justify-center border-0 bg-transparent p-0 touch-none cursor-grab outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Children = [pill],
                OnPointerDown = e =>
                {
                    _pointerId = e.PointerId;
                    _startY = e.Position.Y;
                    _liveDragY = 0;
                    _dragMoved = false;
                    _surfaceRef.Current?.SetStyleOverride("transition", "none");
                    e.CurrentTarget?.SetPointerCapture(e.PointerId);
                },
                OnPointerMove = e =>
                {
                    if (_pointerId != e.PointerId) return;
                    double dy = Math.Max(0, e.Position.Y - _startY);
                    if (dy > 4) _dragMoved = true;
                    _liveDragY = dy;
                    _surfaceRef.Current?.SetStyleOverride("transform", FormattableString.Invariant($"translateY({dy:0.##}px)"));
                    double alpha = Math.Clamp(1.0 - dy / 320.0, 0.2, 1.0);
                    _scrimRef.Current?.SetStyleOverride("opacity", alpha.ToString("0.###", CultureInfo.InvariantCulture));
                },
                OnPointerUp = e => FinishDrag(e, cancelled: false),
                OnPointerCancel = e => FinishDrag(e, cancelled: true),
                OnClick = _ =>
                {
                    if (!_dragMoved) _open.Set(false);
                },
            };
            grabber.Attributes["type"] = "button";
            grabber.Attributes["aria-label"] = ArcLocalization.Text(this, "arc.Mobile.ModalPage.Dismiss", "Dismiss modal page");
            grabber.Attributes["data-slot"] = "arc-mobile-modal-page-grabber";
            MobileParts.TouchTarget(grabber);
            surfaceChildren.Add(grabber);
        }

        Node leadingSlot = LeadingAction is not null
            ? new Div { Class = "flex min-w-[44px] items-center justify-start", Children = [LeadingAction] }
            : new Div { Class = "min-w-[44px]" };

        Node trailingSlot;
        if (TrailingAction is not null)
        {
            trailingSlot = new Div { Class = "flex min-w-[44px] items-center justify-end", Children = [TrailingAction] };
        }
        else if (ShowCloseButton)
        {
            var closeBtn = new IconButton
            {
                Icon = ArcIcons.X,
                AriaLabel = ArcLocalization.Text(this, "arc.Mobile.ModalPage.Close", "Close"),
                Variant = IconButtonVariant.Plain,
                OnClick = _ => _open.Set(false),
            };
            trailingSlot = new Div { Class = "flex min-w-[44px] items-center justify-end", Children = [closeBtn] };
        }
        else
        {
            trailingSlot = new Div { Class = "min-w-[44px]" };
        }

        string? titleId = null;
        var titleChildren = new NodeList();
        if (!string.IsNullOrEmpty(Title))
        {
            titleId = _idBase + "-title";
            var titleNode = new UIText(Title) { Class = "text-[16px] font-semibold text-foreground truncate" };
            titleNode.Attributes["id"] = titleId;
            titleChildren.Add(titleNode);
        }

        var titleEl = new Div
        {
            Class = "flex min-w-0 flex-1 items-center justify-center px-2",
            Children = titleChildren,
        };

        var header = new Div
        {
            Class = "flex min-h-[52px] shrink-0 items-center justify-between gap-2 border-b border-border-subtle px-3",
            Children = [leadingSlot, titleEl, trailingSlot],
        };
        header.Attributes["data-slot"] = "arc-mobile-modal-page-header";
        surfaceChildren.Add(header);

        var body = new Div
        {
            Class = "flex flex-1 flex-col overflow-y-auto p-4",
            Children = Children ?? new NodeList(),
        };
        body.Attributes["data-slot"] = "arc-mobile-modal-page-body";
        surfaceChildren.Add(body);

        if (Footer is not null)
        {
            var footerSlot = new Div
            {
                Class = "shrink-0 border-t border-border-subtle px-4 py-3 bg-surface",
                Children = [Footer],
            };
            footerSlot.Attributes["data-slot"] = "arc-mobile-modal-page-footer";
            surfaceChildren.Add(footerSlot);
        }

        var surface = new Div
        {
            Ref = _surfaceRef,
            Class = MobileParts.Cn(
                "arc-mobile-sheet relative z-10 flex w-full flex-col overflow-hidden bg-background text-foreground shadow-floating",
                isFullScreen
                    ? "h-full"
                    : "mt-4 h-[calc(100%-1rem)] rounded-t-[24px] border-t border-x border-border"),
            Children = surfaceChildren,
        };
        surface.Attributes["data-slot"] = "arc-mobile-modal-page-surface";
        surface.Attributes["role"] = "dialog";
        surface.Attributes["aria-modal"] = "true";
        if (titleId is not null)
        {
            surface.Attributes["aria-labelledby"] = titleId;
        }

        var scrim = new Div
        {
            Ref = _scrimRef,
            Class = "absolute inset-0 bg-scrim",
            OnPointerDown = _ =>
            {
                if (dismissible && !isFullScreen)
                {
                    _open.Set(false);
                }
            },
        };
        scrim.Attributes["data-slot"] = "arc-mobile-modal-page-scrim";

        var root = new Div
        {
            Children = [scrim, surface],
            OnKeyDown = e =>
            {
                if (e.Key == "Escape" && dismissible)
                {
                    e.PreventDefault();
                    _open.Set(false);
                }
            },
        };
        root.Attributes["data-state"] = "open";
        root.Attributes["data-presentation"] = isFullScreen ? "fullscreen" : "sheet";

        var styledRoot = MobileParts.Style(
            root,
            "arc-mobile-modal-page",
            "fixed inset-0 z-50 flex flex-col justify-end",
            Class,
            Rest);

        return new FocusScope
        {
            Active = true,
            Loop = true,
            Trapped = true,
            Children = [styledRoot],
        };
    }

    private void ClearDragOverrides()
    {
        if (_surfaceRef.Current is { } s)
        {
            s.SetStyleOverride("transition", null);
            s.SetStyleOverride("transform", null);
        }
        _scrimRef.Current?.SetStyleOverride("opacity", null);
    }

    private void FinishDrag(PointerEvent e, bool cancelled)
    {
        if (_pointerId != e.PointerId) return;
        _pointerId = null;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        double offset = _liveDragY;
        _liveDragY = 0;
        ClearDragOverrides();
        if (!cancelled && Dismissible && offset >= 100)
        {
            Haptics.Trigger(HapticKind.Light);
            _open.Set(false);
        }
    }
}
