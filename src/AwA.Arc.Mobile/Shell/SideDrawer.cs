using System;
using System.Globalization;
using System.Threading;
using AwAUI.Controls.Primitives;
using AwAUI.UI;

namespace AwA.Arc.Mobile;

/// <summary>Edge from which a mobile <see cref="SideDrawer"/> slides into view.</summary>
public enum SideDrawerEdge
{
    Left,
    Right,
}

/// <summary>
/// Mobile slide-out side drawer anchored to the left or right edge over <see cref="Children"/>,
/// with scrim dismissal, swipe-to-close gesture, Escape key support, and <see cref="MobileBackNavigation"/>.
/// </summary>
public sealed partial class SideDrawer : Component
{
    private const double DragSlop = 8;

    private static int s_nextId;
    private readonly string _idBase = "arc-mobile-side-drawer-" + Interlocked.Increment(ref s_nextId).ToString(CultureInfo.InvariantCulture);
    private readonly ControllableState<bool> _open = new();
    private readonly Ref<Element> _panelRef = new();
    private readonly Ref<Element> _scrimRef = new();
    private IDisposable? _backRegistration;
    private bool _wasOpen;
    private long? _pointerId;
    private double _startX;
    private double _startY;
    private double _liveDragX;
    private bool _pointerCaptured;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    public bool? Open { get; set; }
    public bool DefaultOpen { get; set; }
    public Action<bool>? OpenChanged { get; set; }
    public SideDrawerEdge Edge { get; set; } = SideDrawerEdge.Left;
    public double DrawerWidth { get; set; } = 280;
    public bool DismissOnBackdrop { get; set; } = true;
    public Node? Header { get; set; }
    public Node? Footer { get; set; }
    public Node? DrawerContent { get; set; }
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
        bool dismissible = DismissOnBackdrop;
        bool isRight = Edge == SideDrawerEdge.Right;
        double width = Math.Max(180, DrawerWidth);

        UseEffect(() =>
        {
            if (isOpen && !_wasOpen)
            {
                Haptics.Trigger(HapticKind.Light);
            }
            _wasOpen = isOpen;

            _backRegistration?.Dispose();
            _backRegistration = null;
            if (isOpen)
            {
                _backRegistration = MobileBackNavigation.Register(MobileBackPriority.Overlay, () =>
                {
                    if (!_open.Value) return false;
                    if (DismissOnBackdrop)
                    {
                        _open.Set(false);
                    }
                    return true;
                });
            }
            else if (_liveDragX != 0)
            {
                _liveDragX = 0;
                ClearDragOverrides();
            }

            return () =>
            {
                _backRegistration?.Dispose();
                _backRegistration = null;
            };
        }, isOpen, dismissible);

        var rootChildren = new NodeList();
        if (Children is { Count: > 0 })
        {
            var mainContent = new Div
            {
                Class = "flex h-full w-full flex-col",
                Children = Children,
            };
            mainContent.Attributes["data-slot"] = "arc-mobile-side-drawer-content";
            rootChildren.Add(mainContent);
        }

        if (isOpen)
        {
            string? headerId = null;
            var panelSections = new NodeList();
            if (Header is not null)
            {
                headerId = _idBase + "-header";
                var headerSlot = new Div
                {
                    Class = "shrink-0 border-b border-border-subtle p-4",
                    Children = [Header],
                };
                headerSlot.Attributes["id"] = headerId;
                headerSlot.Attributes["data-slot"] = "arc-mobile-side-drawer-header";
                panelSections.Add(headerSlot);
            }

            if (DrawerContent is not null)
            {
                var bodySlot = new Div
                {
                    Class = "flex flex-1 flex-col overflow-y-auto p-3",
                    Children = [DrawerContent],
                };
                bodySlot.Attributes["data-slot"] = "arc-mobile-side-drawer-body";
                panelSections.Add(bodySlot);
            }

            if (Footer is not null)
            {
                var footerSlot = new Div
                {
                    Class = "shrink-0 border-t border-border-subtle p-4",
                    Children = [Footer],
                };
                footerSlot.Attributes["data-slot"] = "arc-mobile-side-drawer-footer";
                panelSections.Add(footerSlot);
            }

            string style = string.Concat(
                "width: ",
                width.ToString("0.##", CultureInfo.InvariantCulture),
                "px; max-width: 85vw;");

            var panel = new Div
            {
                Ref = _panelRef,
                Class = MobileParts.Cn(
                    "arc-mobile-sheet relative z-10 flex h-full flex-col bg-surface-raised text-foreground shadow-floating touch-pan-y",
                    isRight ? "border-l border-border" : "border-r border-border"),
                Style = style,
                Children = panelSections,
                OnPointerDown = e =>
                {
                    if (!dismissible) return;
                    _pointerId = e.PointerId;
                    _startX = e.Position.X;
                    _startY = e.Position.Y;
                    _liveDragX = 0;
                    _pointerCaptured = false;
                },
                OnPointerMove = e =>
                {
                    if (_pointerId != e.PointerId || !dismissible) return;
                    double delta = e.Position.X - _startX;
                    double offset = isRight ? Math.Max(0, delta) : Math.Min(0, delta);
                    if (!_pointerCaptured)
                    {
                        double deltaY = e.Position.Y - _startY;
                        if (Math.Abs(offset) <= DragSlop || Math.Abs(deltaY) > Math.Abs(offset)) return;
                        _pointerCaptured = true;
                        _panelRef.Current?.SetStyleOverride("transition", "none");
                        e.CurrentTarget?.SetPointerCapture(e.PointerId);
                    }
                    _liveDragX = offset;
                    _panelRef.Current?.SetStyleOverride("transform", FormattableString.Invariant($"translateX({offset:0.##}px)"));
                    double alpha = Math.Clamp(1.0 - Math.Abs(offset) / Math.Max(120.0, width), 0.15, 1.0);
                    _scrimRef.Current?.SetStyleOverride("opacity", alpha.ToString("0.###", CultureInfo.InvariantCulture));
                },
                OnPointerUp = e => FinishSwipe(e, isRight, width, cancelled: false),
                OnPointerCancel = e => FinishSwipe(e, isRight, width, cancelled: true),
            };
            panel.Attributes["data-slot"] = "arc-mobile-side-drawer-panel";
            panel.Attributes["role"] = "dialog";
            panel.Attributes["aria-modal"] = "true";
            if (headerId is not null)
            {
                panel.Attributes["aria-labelledby"] = headerId;
            }
            else
            {
                panel.Attributes["aria-label"] = ArcLocalization.Text(this, "arc.Mobile.SideDrawer.Label", "Navigation drawer");
            }

            var scrim = new Div
            {
                Ref = _scrimRef,
                Class = "absolute inset-0 bg-scrim",
                OnPointerDown = _ =>
                {
                    if (dismissible)
                    {
                        _open.Set(false);
                    }
                },
            };
            scrim.Attributes["data-slot"] = "arc-mobile-side-drawer-scrim";

            var overlay = new Div
            {
                Class = MobileParts.Cn(
                    "absolute inset-0 z-50 flex",
                    isRight ? "justify-end" : "justify-start"),
                Children = [scrim, panel],
                OnKeyDown = e =>
                {
                    if (e.Key == "Escape" && dismissible)
                    {
                        e.PreventDefault();
                        _open.Set(false);
                    }
                },
            };
            overlay.Attributes["data-slot"] = "arc-mobile-side-drawer-overlay";
            rootChildren.Add(new FocusScope
            {
                Active = true,
                Loop = true,
                Trapped = true,
                Children = [overlay],
            });
        }

        var root = new Div { Children = rootChildren };
        root.Attributes["data-state"] = isOpen ? "open" : "closed";
        root.Attributes["data-edge"] = isRight ? "right" : "left";

        return MobileParts.Style(
            root,
            "arc-mobile-side-drawer",
            "relative flex h-full w-full flex-col",
            Class,
            Rest);
    }

    private void ClearDragOverrides()
    {
        if (_panelRef.Current is { } p)
        {
            p.SetStyleOverride("transition", null);
            p.SetStyleOverride("transform", null);
        }
        _scrimRef.Current?.SetStyleOverride("opacity", null);
    }

    private void FinishSwipe(PointerEvent e, bool isRight, double width, bool cancelled)
    {
        if (_pointerId != e.PointerId) return;
        _pointerId = null;
        if (_pointerCaptured)
        {
            _pointerCaptured = false;
            e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        }
        double offset = _liveDragX;
        _liveDragX = 0;
        ClearDragOverrides();

        if (cancelled || !DismissOnBackdrop) return;
        double closingDist = isRight ? offset : -offset;
        if (closingDist >= Math.Min(80, width * 0.35))
        {
            _open.Set(false);
        }
    }
}
