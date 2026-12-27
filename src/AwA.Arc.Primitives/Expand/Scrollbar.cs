using System;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Layout;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Visibility behavior for Arc themed scrollbars.</summary>
public enum ScrollbarVisibility
{
    /// <summary>Visible whenever the scroll container overflows.</summary>
    Auto,

    /// <summary>Track is always visible (thumb stays hidden when there is no overflow).</summary>
    Always,

    /// <summary>Visible while the pointer hovers the scroll area or during active scrolling, then fades after <see cref="ScrollArea.ScrollHideDelay"/>.</summary>
    Hover,

    /// <summary>Visible while scrolling or interacting with the scrollbar, then fades after <see cref="ScrollArea.ScrollHideDelay"/>.</summary>
    Scroll,

    /// <summary>Hides the Arc custom overlay scrollbar (falls back to platform/native scrolling behavior).</summary>
    Hidden,
}

/// <summary>Interactive size preset for <see cref="Scrollbar"/>.</summary>
public enum ScrollbarSize
{
    /// <summary>Standard desktop thickness driven by <c>--arc-scrollbar-size</c> (8px compact / 10px comfortable).</summary>
    Default,

    /// <summary>Expanded touch-friendly track and thumb target (18px track, 44px minimum thumb length).</summary>
    Touch,
}

internal sealed class ArcScrollAreaScope
{
    internal ScrollController? Controller;
    internal Ref<Element>? Viewport;
    internal ScrollbarVisibility Visibility = ScrollbarVisibility.Auto;
    internal ScrollbarSize Size = ScrollbarSize.Default;
    internal Direction? Dir;
    internal int ScrollHideDelay = 600;
    internal bool HasBothTracks;
    internal bool VerticalEnabled = true;
    internal bool HorizontalEnabled;
    internal bool Hovered;

    internal bool HasCorner =>
        HasBothTracks && Controller is { } c && c.MaxOffset.X > 0.5 && c.MaxOffset.Y > 0.5;

    internal event Action? HoverChanged;

    internal void SetHovered(bool hovered)
    {
        if (Hovered == hovered) return;
        Hovered = hovered;
        HoverChanged?.Invoke();
    }
}

/// <summary>
/// Themeable Arc overlay scrollbar driven by <c>--arc-scrollbar-*</c> design tokens
/// (<c>--arc-scrollbar-track</c>, <c>--arc-scrollbar-thumb</c>, <c>--arc-scrollbar-thumb-hover</c>,
/// <c>--arc-scrollbar-thumb-active</c>, <c>--arc-scrollbar-size</c>, <c>--arc-scrollbar-radius</c>).
/// Works automatically inside <see cref="ScrollArea"/> or standalone when bound to a <see cref="ScrollController"/>.
/// Supports Light, Dark, High-Contrast, RTL logical placement, pointer drag, track jump, wheel forwarding,
/// touch-sized thumbs, and zero-rebuild visual translation while scrolling.
/// </summary>
public sealed partial class Scrollbar : Component
{
    private const string BaseClass =
        "absolute z-20 flex touch-none p-[2px] transition-opacity duration-150 select-none motion-reduce:transition-none";

    private const string VerticalClass = "top-0 end-0 bottom-0";
    private const string HorizontalClass = "start-0 end-0 bottom-0 flex-col";

    private readonly Ref<Element> _track = new();
    private readonly Ref<Element> _thumb = new();
    private ArcScrollAreaScope? _scope;
    private ScrollController? _attachedController;
    private UIRoot? _attachedRoot;
    private IDisposable? _hideTimer;
    private int _hideTimerVersion;
    private bool _recentlyScrolled;
    private bool _pointerOver;
    private bool _dragging;
    private float _dragStartPointer;
    private double _dragStartOffset;
    private long _dragPointerId = -1;

    private bool? _lastVisible;
    private bool? _lastPointerAuto;
    private bool? _lastThumbVisible;
    private bool? _lastDragging;
    private bool? _lastCornerReserved;
    private bool? _lastCornerHorizontal;
    private bool? _lastHorizontal;
    private double _lastThumbLen = -1;
    private double _lastThumbPos = double.NaN;

    /// <summary>Axis controlled by this scrollbar (<see cref="ScrollOrientation.Vertical"/> or <see cref="ScrollOrientation.Horizontal"/>).</summary>
    public ScrollOrientation Orientation { get; set; } = ScrollOrientation.Vertical;

    /// <summary>Optional standalone scroll controller. When null, binds to the enclosing <see cref="ScrollArea"/>.</summary>
    public ScrollController? ScrollController { get; set; }

    /// <summary>Optional visibility mode override. When null, inherits from the enclosing <see cref="ScrollArea"/> or defaults to <see cref="ScrollbarVisibility.Auto"/>.</summary>
    public ScrollbarVisibility? Visibility { get; set; }

    /// <summary>Optional size preset override (<see cref="ScrollbarSize.Default"/> or <see cref="ScrollbarSize.Touch"/>).</summary>
    public ScrollbarSize? Size { get; set; }

    /// <summary>Optional hide delay in milliseconds for <see cref="ScrollbarVisibility.Hover"/> and <see cref="ScrollbarVisibility.Scroll"/> modes.</summary>
    public int? ScrollHideDelay { get; set; }

    /// <summary>Optional text direction override for RTL horizontal scrollbars.</summary>
    public Direction? Dir { get; set; }

    /// <summary>Keeps the scrollbar visible even when idle or without overflow.</summary>
    public bool ForceMount { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private ScrollController? EffectiveController => ScrollController ?? _scope?.Controller;
    private ScrollbarVisibility EffectiveVisibility => Visibility ?? _scope?.Visibility ?? ScrollbarVisibility.Auto;
    private ScrollbarSize EffectiveSize => Size ?? _scope?.Size ?? ScrollbarSize.Default;
    private int EffectiveHideDelay => ScrollHideDelay ?? _scope?.ScrollHideDelay ?? 600;

    protected override Node Build()
    {
        TryUse<ArcScrollAreaScope>(out var scope);
        if (!ReferenceEquals(_scope, scope))
        {
            if (_scope is not null) _scope.HoverChanged -= OnHoverChanged;
            _scope = scope;
            if (_scope is not null) _scope.HoverChanged += OnHoverChanged;
        }
        RebindController(EffectiveController);

        bool horizontal = Orientation == ScrollOrientation.Horizontal;
        var size = EffectiveSize;
        string sizeAttr = size == ScrollbarSize.Touch ? "touch" : "default";

        var thumb = ArcParts.Style(
            new Div { Ref = _thumb },
            "arc-scrollbar-thumb",
            ArcParts.Cn(
                "absolute transition-colors duration-150 motion-reduce:transition-none",
                horizontal
                    ? (size == ScrollbarSize.Touch ? "inset-y-[3px]" : "inset-y-[2px]")
                    : (size == ScrollbarSize.Touch ? "inset-x-[3px]" : "inset-x-[2px]")),
            null,
            null);

        var bar = ArcParts.Style(
            new Div { Ref = _track, Children = [thumb] },
            "arc-scrollbar",
            ArcParts.Cn(BaseClass, horizontal ? HorizontalClass : VerticalClass),
            Class,
            Rest);
        bar.Attributes["data-orientation"] = horizontal ? "horizontal" : "vertical";
        bar.Attributes["data-size"] = sizeAttr;
        bar.Attributes["data-dragging"] = _dragging ? "true" : "false";
        bar.Attributes["aria-hidden"] = "true";

        bar.OnPointerDown = EventComposition.Chain(bar.OnPointerDown, OnTrackPointerDown);
        bar.OnPointerMove = EventComposition.Chain(bar.OnPointerMove, OnTrackPointerMove);
        bar.OnPointerUp = EventComposition.Chain(bar.OnPointerUp, OnTrackPointerUp);
        bar.OnPointerCancel = EventComposition.Chain(bar.OnPointerCancel, OnTrackPointerUp);
        bar.OnPointerEnter = EventComposition.Chain(bar.OnPointerEnter, OnTrackPointerEnter);
        bar.OnPointerLeave = EventComposition.Chain(bar.OnPointerLeave, OnTrackPointerLeave);
        bar.OnWheel = EventComposition.Chain(bar.OnWheel, OnTrackWheel);

        UseEffect(() =>
        {
            SyncGeometry();
            return null;
        }, ForceMount, Orientation, Visibility, Size, EffectiveController);

        return bar;
    }

    protected override void OnMount()
    {
        _attachedRoot = Root;
        if (_attachedRoot is not null) _attachedRoot.LayoutCompleted += OnLayoutCompleted;
        SyncGeometry();
    }

    protected override void OnUnmount()
    {
        CancelHideTimer();
        _recentlyScrolled = false;
        _pointerOver = false;
        if (_scope is not null) _scope.HoverChanged -= OnHoverChanged;
        _scope = null;
        RebindController(null);
        if (_attachedRoot is not null) _attachedRoot.LayoutCompleted -= OnLayoutCompleted;
        _attachedRoot = null;
        _dragging = false;
        _dragPointerId = -1;
        _lastVisible = null;
        _lastPointerAuto = null;
        _lastThumbVisible = null;
        _lastDragging = null;
        _lastCornerReserved = null;
        _lastCornerHorizontal = null;
        _lastHorizontal = null;
        _lastThumbLen = -1;
        _lastThumbPos = double.NaN;
    }

    private void OnHoverChanged()
    {
        if (_scope is { Hovered: false } && EffectiveVisibility == ScrollbarVisibility.Hover && _lastVisible == true)
        {
            Linger();
        }
        SyncGeometry();
    }

    private void OnTrackPointerEnter(PointerEvent _)
    {
        if (_pointerOver) return;
        _pointerOver = true;
        SyncGeometry();
    }

    private void OnTrackPointerLeave(PointerEvent _)
    {
        if (!_pointerOver) return;
        _pointerOver = false;
        if (_lastVisible == true && EffectiveVisibility is ScrollbarVisibility.Scroll or ScrollbarVisibility.Hover)
        {
            Linger();
        }
        SyncGeometry();
    }

    private void Linger()
    {
        _recentlyScrolled = true;
        ScheduleHideTimer();
    }

    private void OnTrackWheel(WheelEvent e)
    {
        if (e.DefaultPrevented || EffectiveController is not { } controller) return;
        bool horizontal = Orientation == ScrollOrientation.Horizontal;
        double dx = e.DeltaX;
        double dy = e.DeltaY;
        if (IsRtlHorizontal(true)) dx = -dx;
        if (horizontal && dx == 0)
        {
            dx = dy;
            dy = 0;
        }
        if (_scope is not null)
        {
            if (!_scope.HorizontalEnabled) dx = 0;
            if (!_scope.VerticalEnabled) dy = 0;
        }
        double x = controller.OffsetX;
        double y = controller.OffsetY;
        double nx = Math.Clamp(x + dx, 0, controller.MaxOffset.X);
        double ny = Math.Clamp(y + dy, 0, controller.MaxOffset.Y);
        if (Math.Abs(nx - x) < 0.01 && Math.Abs(ny - y) < 0.01) return;
        e.PreventDefault();
        controller.JumpTo(nx, ny);
    }

    private void RebindController(ScrollController? next)
    {
        if (ReferenceEquals(_attachedController, next)) return;
        if (_attachedController is not null)
        {
            _attachedController.Scrolled -= OnScrolled;
            _attachedController.ScrollEnd -= OnScrollEnd;
        }
        _attachedController = next;
        if (_attachedController is not null)
        {
            _attachedController.Scrolled += OnScrolled;
            _attachedController.ScrollEnd += OnScrollEnd;
        }
    }

    private void OnScrolled(ScrollEvent _)
    {
        _recentlyScrolled = true;
        CancelHideTimer();
        if (_attachedController is not { IsScrolling: true }) ScheduleHideTimer();
        SyncGeometry();
    }

    private void OnScrollEnd()
    {
        if (_recentlyScrolled) ScheduleHideTimer();
        SyncGeometry();
    }

    private void ScheduleHideTimer()
    {
        CancelHideTimer();
        int delay = EffectiveHideDelay;
        var clock = Root?.Clock;
        if (delay <= 0 || clock is null)
        {
            _recentlyScrolled = false;
            return;
        }
        int version = _hideTimerVersion;
        _hideTimer = clock.Schedule(TimeSpan.FromMilliseconds(delay), () =>
        {
            if (version != _hideTimerVersion) return;
            _hideTimer = null;
            _recentlyScrolled = false;
            SyncGeometry();
        });
    }

    private void CancelHideTimer()
    {
        _hideTimerVersion++;
        _hideTimer?.Dispose();
        _hideTimer = null;
    }

    private void OnLayoutCompleted(UIRoot _) => SyncGeometry();

    private bool IsRtlHorizontal(bool horizontal)
    {
        if (!horizontal) return false;
        var explicitDir = Dir ?? _scope?.Dir;
        if (explicitDir.HasValue) return explicitDir.Value == Direction.Rtl;
        var target = _scope?.Viewport?.Current ?? _track.Current;
        if (target?.ComputedStyle is { Direction: AwAUI.Css.Values.CssDirection.Rtl }) return true;
        return ArcThemeManager.Peek().Direction == ArcTextDirection.Rtl;
    }

    private void OnTrackPointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left || EffectiveController is not { } controller || _track.Current is not { } track) return;
        bool horizontal = Orientation == ScrollOrientation.Horizontal;
        bool rtl = IsRtlHorizontal(horizontal);
        var trackRect = track.GetBoundingClientRect();
        double maxOffset = horizontal ? controller.MaxOffset.X : controller.MaxOffset.Y;
        if (maxOffset <= 0.5) return;

        e.PreventDefault();
        track.SetPointerCapture(e.PointerId);
        _dragging = true;
        _dragPointerId = e.PointerId;
        _dragStartPointer = horizontal ? e.Position.X : e.Position.Y;
        _dragStartOffset = horizontal ? controller.OffsetX : controller.OffsetY;

        if (_thumb.Current is { } thumb)
        {
            var thumbRect = thumb.GetBoundingClientRect();
            bool onThumb = horizontal
                ? e.Position.X >= thumbRect.X && e.Position.X <= thumbRect.Right
                : e.Position.Y >= thumbRect.Y && e.Position.Y <= thumbRect.Bottom;
            if (!onThumb)
            {
                float trackLen = Math.Max(1f, (horizontal ? trackRect.Width : trackRect.Height) - 4f);
                float thumbLen = horizontal ? thumbRect.Width : thumbRect.Height;
                float travel = Math.Max(1f, trackLen - thumbLen);
                float clickPos = (horizontal ? e.Position.X - (trackRect.X + 2f) : e.Position.Y - (trackRect.Y + 2f)) - thumbLen * 0.5f;
                double physicalRatio = Math.Clamp(clickPos / travel, 0.0, 1.0);
                double ratio = rtl ? 1.0 - physicalRatio : physicalRatio;
                double next = ratio * maxOffset;
                _dragStartOffset = next;
                if (horizontal) controller.JumpTo(next, controller.OffsetY);
                else controller.JumpTo(controller.OffsetX, next);
            }
        }
        SyncGeometry();
    }

    private void OnTrackPointerMove(PointerEvent e)
    {
        if (!_dragging || e.PointerId != _dragPointerId || EffectiveController is not { } controller || _track.Current is not { } track) return;
        bool horizontal = Orientation == ScrollOrientation.Horizontal;
        bool rtl = IsRtlHorizontal(horizontal);
        var trackRect = track.GetBoundingClientRect();
        double maxOffset = horizontal ? controller.MaxOffset.X : controller.MaxOffset.Y;
        if (maxOffset <= 0.5) return;

        float trackLen = Math.Max(1f, (horizontal ? trackRect.Width : trackRect.Height) - 4f);
        float minFallback = EffectiveSize == ScrollbarSize.Touch ? 44f : 24f;
        float thumbLen = _thumb.Current is { } thumb
            ? (horizontal ? thumb.GetBoundingClientRect().Width : thumb.GetBoundingClientRect().Height)
            : minFallback;
        float travel = Math.Max(1f, trackLen - thumbLen);
        float delta = (horizontal ? e.Position.X : e.Position.Y) - _dragStartPointer;
        if (rtl) delta = -delta;
        double next = Math.Clamp(_dragStartOffset + delta / travel * maxOffset, 0.0, maxOffset);
        if (horizontal) controller.JumpTo(next, controller.OffsetY);
        else controller.JumpTo(controller.OffsetX, next);
    }

    private void OnTrackPointerUp(PointerEvent e)
    {
        if (!_dragging || e.PointerId != _dragPointerId) return;
        _dragging = false;
        _dragPointerId = -1;
        _track.Current?.ReleasePointerCapture(e.PointerId);
        SyncGeometry();
    }

    private void SyncGeometry()
    {
        var track = _track.Current;
        var thumb = _thumb.Current;
        var controller = EffectiveController;
        if (track is null || thumb is null || controller is null) return;

        bool horizontal = Orientation == ScrollOrientation.Horizontal;
        double viewportLen = horizontal ? controller.ViewportSize.Width : controller.ViewportSize.Height;
        double contentLen = horizontal ? controller.ContentSize.Width : controller.ContentSize.Height;
        double maxOffset = Math.Max(0, contentLen - viewportLen);
        bool overflow = viewportLen > 0 && maxOffset > 0.5;
        bool bothOverflow = _scope?.HasCorner == true;
        double cornerPx = EffectiveSize == ScrollbarSize.Touch ? 18 : ArcThemeManager.PeekTokens().ScrollbarSize;

        if (_lastCornerReserved != bothOverflow || _lastCornerHorizontal != horizontal)
        {
            _lastCornerReserved = bothOverflow;
            _lastCornerHorizontal = horizontal;
            if (horizontal)
            {
                track.SetStyleOverride("inset-inline-end", bothOverflow ? Px(cornerPx) : null);
                track.SetStyleOverride("bottom", null);
            }
            else
            {
                track.SetStyleOverride("bottom", bothOverflow ? Px(cornerPx) : null);
                track.SetStyleOverride("inset-inline-end", null);
            }
        }

        if (_lastDragging != _dragging)
        {
            _lastDragging = _dragging;
            track.SetAttributeOverride("data-dragging", _dragging ? "true" : "false");
        }

        var visibility = EffectiveVisibility;
        bool active = _dragging || _pointerOver || controller.IsScrolling || _recentlyScrolled;
        bool visible = visibility != ScrollbarVisibility.Hidden && (ForceMount || visibility == ScrollbarVisibility.Always || (overflow && (visibility switch
        {
            ScrollbarVisibility.Auto => true,
            ScrollbarVisibility.Scroll => active,
            _ => (_scope?.Hovered ?? false) || active,
        })));

        bool pointerAuto = overflow && visible;
        if (_lastVisible != visible)
        {
            _lastVisible = visible;
            track.SetStyleOverride("opacity", visible ? "1" : "0");
            track.SetAttributeOverride("data-state", visible ? "visible" : "hidden");
        }
        if (_lastPointerAuto != pointerAuto)
        {
            _lastPointerAuto = pointerAuto;
            track.SetStyleOverride("pointer-events", pointerAuto ? "auto" : "none");
        }
        if (_lastThumbVisible != overflow)
        {
            _lastThumbVisible = overflow;
            thumb.SetStyleOverride("opacity", overflow ? null : "0");
        }
        if (!overflow) return;

        var trackRect = track.GetBoundingClientRect();
        double measuredTrack = horizontal ? trackRect.Width : trackRect.Height;
        double rawTrackLen = measuredTrack > 0.5 ? measuredTrack : Math.Max(1, viewportLen - (bothOverflow ? cornerPx : 0));
        double trackLen = Math.Max(1, rawTrackLen - 4);
        double preferredMinThumb = EffectiveSize == ScrollbarSize.Touch ? 44 : 24;
        double minThumbLen = Math.Min(preferredMinThumb, trackLen / 2);
        double thumbLen = Math.Clamp(trackLen * (viewportLen / contentLen), minThumbLen, trackLen);
        double travel = Math.Max(0, trackLen - thumbLen);
        double offset = horizontal ? controller.OffsetX : controller.OffsetY;
        double ratio = maxOffset > 0 ? Math.Clamp(offset / maxOffset, 0.0, 1.0) : 0;
        bool rtl = IsRtlHorizontal(horizontal);
        double thumbPos = (rtl ? 1.0 - ratio : ratio) * travel;

        if (_lastHorizontal != horizontal || Math.Abs(_lastThumbLen - thumbLen) > 0.01)
        {
            _lastHorizontal = horizontal;
            _lastThumbLen = thumbLen;
            if (horizontal)
            {
                thumb.SetStyleOverride("left", "2px");
                thumb.SetStyleOverride("width", Px(thumbLen));
                thumb.SetStyleOverride("top", null);
                thumb.SetStyleOverride("height", null);
            }
            else
            {
                thumb.SetStyleOverride("top", "2px");
                thumb.SetStyleOverride("height", Px(thumbLen));
                thumb.SetStyleOverride("left", null);
                thumb.SetStyleOverride("width", null);
            }
        }

        if (_lastThumbPos != thumbPos)
        {
            _lastThumbPos = thumbPos;
            thumb.SetVisualOverride(horizontal
                ? new VisualProps { TranslateX = (float)thumbPos }
                : new VisualProps { TranslateY = (float)thumbPos });
        }
    }

    private static string Px(double value) => value.ToString("0.##", CultureInfo.InvariantCulture) + "px";
}

/// <summary>Corner element rendered at the intersection of vertical and horizontal <see cref="Scrollbar"/> tracks.</summary>
public sealed partial class ScrollAreaCorner : Component
{
    private readonly Ref<Element> _corner = new();
    private ArcScrollAreaScope? _scope;
    private ScrollController? _attachedController;
    private UIRoot? _attachedRoot;
    private bool? _lastVisible;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        TryUse<ArcScrollAreaScope>(out var scope);
        _scope = scope;
        RebindController(scope?.Controller);
        var corner = ArcParts.Style(
            new Div { Ref = _corner },
            "arc-scroll-area-corner",
            "pointer-events-none absolute end-0 bottom-0 z-20 bg-scrollbar-track",
            Class,
            Rest);
        corner.Style = scope?.Size == ScrollbarSize.Touch
            ? "width: 18px; height: 18px;"
            : "width: var(--arc-scrollbar-size, 10px); height: var(--arc-scrollbar-size, 10px);";
        corner.Attributes["aria-hidden"] = "true";
        return corner;
    }

    protected override void OnMount()
    {
        _attachedRoot = Root;
        if (_attachedRoot is not null) _attachedRoot.LayoutCompleted += OnLayoutCompleted;
        SyncCorner();
    }

    protected override void OnUnmount()
    {
        RebindController(null);
        if (_attachedRoot is not null) _attachedRoot.LayoutCompleted -= OnLayoutCompleted;
        _attachedRoot = null;
        _scope = null;
        _lastVisible = null;
    }

    private void RebindController(ScrollController? next)
    {
        if (ReferenceEquals(_attachedController, next)) return;
        if (_attachedController is not null) _attachedController.Scrolled -= OnScrolled;
        _attachedController = next;
        if (_attachedController is not null) _attachedController.Scrolled += OnScrolled;
    }

    private void OnScrolled(ScrollEvent _) => SyncCorner();

    private void OnLayoutCompleted(UIRoot _) => SyncCorner();

    private void SyncCorner()
    {
        var el = _corner.Current;
        if (el is null) return;
        bool visible = _scope?.HasCorner == true;
        if (_lastVisible == visible) return;
        _lastVisible = visible;
        el.SetStyleOverride("opacity", visible ? "1" : "0");
        el.SetAttributeOverride("data-state", visible ? "visible" : "hidden");
    }
}
