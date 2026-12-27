using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using AwA.Arc.Gestures;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Mobile;

/// <summary>
/// Mobile bottom sheet with multi-detent height snapping, upward rubber-band overscroll,
/// drag/keyboard detent stepping, 44px grabber hit target, haptics, and <see cref="MobileBackNavigation"/>.
/// </summary>
public sealed partial class Sheet : Component
{
    private const double RubberStretch = 72;
    private const double DismissDragThreshold = 84;

    private static int s_nextId;
    private readonly string _idBase = "arc-mobile-sheet-" + Interlocked.Increment(ref s_nextId).ToString(CultureInfo.InvariantCulture);
    private readonly ControllableState<bool> _open = new();
    private readonly ControllableState<int> _detentIndex = new();
    private readonly Ref<Element> _panelRef = new();
    private IDisposable? _backRegistration;
    private long? _pointerId;
    private double _startY;
    private double _liveDragY;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    public bool? Open { get; set; }
    public bool DefaultOpen { get; set; }
    public Action<bool>? OpenChanged { get; set; }
    public string? Title { get; set; }
    public double[]? Detents { get; set; }
    public int? ActiveDetentIndex { get; set; }
    public int DefaultDetentIndex { get; set; }
    public Action<int>? ActiveDetentIndexChanged { get; set; }
    public bool ShowGrabber { get; set; } = true;
    public bool DismissOnBackdrop { get; set; } = true;
    public NodeList? Children { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Snaps the sheet to the clamped detent index.</summary>
    public void SnapTo(int index)
    {
        double[] stops = ResolveStops();
        if (stops.Length == 0) return;
        int clamped = Math.Clamp(index, 0, stops.Length - 1);
        int current = ActiveDetentIndex ?? _detentIndex.Value;
        if (clamped != current)
        {
            Haptics.Trigger(HapticKind.Light);
            _detentIndex.Set(clamped);
        }
    }

    /// <summary>Expands the sheet to its tallest detent.</summary>
    public void Expand()
    {
        double[] stops = ResolveStops();
        if (stops.Length > 0) SnapTo(stops.Length - 1);
    }

    /// <summary>Collapses the sheet to its lowest detent.</summary>
    public void Collapse() => SnapTo(0);

    protected override void OnUnmount()
    {
        _backRegistration?.Dispose();
        _backRegistration = null;
    }

    protected override Node Build()
    {
        _buildCount++;
        bool isOpen = _open.Sync(Open, DefaultOpen, OpenChanged);
        double[] stops = ResolveStops();
        bool hasDetents = stops.Length > 0;
        int maxIdx = hasDetents ? stops.Length - 1 : 0;
        int defaultIdx = Math.Clamp(DefaultDetentIndex, 0, maxIdx);
        int detentIdx = hasDetents
            ? Math.Clamp(_detentIndex.Sync(ActiveDetentIndex, defaultIdx, ActiveDetentIndexChanged), 0, maxIdx)
            : 0;
        bool dismissible = DismissOnBackdrop;

        UseEffect(() =>
        {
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
            if (!isOpen && _liveDragY != 0)
            {
                _liveDragY = 0;
                ClearPanelDragOverrides();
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

        var panelChildren = new NodeList();

        if (ShowGrabber)
        {
            var pill = new Div { Class = "h-[5px] w-10 rounded-pill bg-border-strong" };
            pill.Attributes["aria-hidden"] = "true";

            var grabber = new UIButton
            {
                Class = "flex min-h-[44px] min-w-[44px] w-full items-center justify-center border-0 bg-transparent p-0 touch-none cursor-grab outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Children = [pill],
                OnPointerDown = e =>
                {
                    _pointerId = e.PointerId;
                    _startY = e.Position.Y;
                    _liveDragY = 0;
                    _panelRef.Current?.SetStyleOverride("transition", "none");
                    e.CurrentTarget?.SetPointerCapture(e.PointerId);
                },
                OnPointerMove = e =>
                {
                    if (_pointerId != e.PointerId) return;
                    double delta = e.Position.Y - _startY;
                    bool canExpandUp = hasDetents && detentIdx < stops.Length - 1;
                    double dragY = delta < 0 && !canExpandUp
                        ? -RubberBand.Apply(-delta, RubberStretch)
                        : delta;
                    _liveDragY = dragY;
                    if (_panelRef.Current is { IsAttached: true } panelEl)
                    {
                        panelEl.SetStyleOverride("transform", FormattableString.Invariant($"translateY({dragY:0.##}px)"));
                    }
                },
                OnPointerUp = e => FinishDrag(e, stops, detentIdx, cancelled: false),
                OnPointerCancel = e => FinishDrag(e, stops, detentIdx, cancelled: true),
                OnKeyDown = e =>
                {
                    switch (e.Key)
                    {
                        case "ArrowUp":
                            if (hasDetents && detentIdx < stops.Length - 1)
                            {
                                e.PreventDefault();
                                SnapTo(detentIdx + 1);
                            }
                            break;
                        case "ArrowDown":
                            e.PreventDefault();
                            if (hasDetents && detentIdx > 0)
                            {
                                SnapTo(detentIdx - 1);
                            }
                            else if (dismissible)
                            {
                                _open.Set(false);
                            }
                            break;
                        case "Escape":
                            if (dismissible)
                            {
                                e.PreventDefault();
                                _open.Set(false);
                            }
                            break;
                    }
                },
            };
            grabber.Attributes["type"] = "button";
            grabber.Attributes["data-slot"] = "arc-mobile-sheet-grabber";
            grabber.Attributes["aria-label"] = hasDetents
                ? ArcLocalization.Text(this, "arc.Mobile.Sheet.ResizeOrDismiss", "Resize or dismiss sheet")
                : ArcLocalization.Text(this, "arc.Mobile.Sheet.Dismiss", "Dismiss sheet");
            MobileParts.TouchTarget(grabber);
            panelChildren.Add(grabber);
        }

        string? titleId = null;
        if (!string.IsNullOrEmpty(Title))
        {
            titleId = _idBase + "-title";
            var titleNode = new UIText(Title)
            {
                Class = "px-5 pb-3 text-[17px] font-semibold tracking-tight text-foreground",
            };
            titleNode.Attributes["id"] = titleId;
            titleNode.Attributes["data-slot"] = "arc-mobile-sheet-title";
            panelChildren.Add(titleNode);
        }

        var body = new Div
        {
            Class = "flex flex-1 flex-col gap-3 overflow-y-auto px-5 pb-5",
            Children = Children ?? new NodeList(),
        };
        body.Attributes["data-slot"] = "arc-mobile-sheet-body";
        panelChildren.Add(body);

        string heightStyle = hasDetents
            ? "height: " + (stops[detentIdx] * 100.0).ToString("0.##", CultureInfo.InvariantCulture) + "vh; "
            : "max-height: 90vh; ";

        var panel = new Div
        {
            Ref = _panelRef,
            Class = "arc-mobile-sheet relative z-10 mx-auto flex w-full max-w-[540px] flex-col overflow-hidden rounded-t-[24px] border-t border-x border-border bg-surface-raised text-foreground shadow-floating",
            Style = heightStyle,
            Children = panelChildren,
        };
        panel.Attributes["data-slot"] = "arc-mobile-sheet-panel";
        panel.Attributes["role"] = "dialog";
        panel.Attributes["aria-modal"] = "true";
        if (titleId is not null)
        {
            panel.Attributes["aria-labelledby"] = titleId;
        }

        var scrim = new Div
        {
            Class = "absolute inset-0 bg-scrim",
            OnPointerDown = _ =>
            {
                if (dismissible)
                {
                    _open.Set(false);
                }
            },
        };
        scrim.Attributes["data-slot"] = "arc-mobile-sheet-scrim";

        var root = new Div
        {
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
        root.Attributes["data-state"] = "open";
        root.Attributes["data-detent-index"] = detentIdx.ToString(CultureInfo.InvariantCulture);

        var styledRoot = MobileParts.Style(
            root,
            "arc-mobile-sheet",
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

    private void FinishDrag(PointerEvent e, double[] stops, int detentIdx, bool cancelled)
    {
        if (_pointerId != e.PointerId) return;
        _pointerId = null;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        double delta = _liveDragY;
        _liveDragY = 0;
        ClearPanelDragOverrides();

        if (cancelled) return;

        if (stops.Length > 0)
        {
            if (delta <= -48 && detentIdx < stops.Length - 1)
            {
                SnapTo(detentIdx + 1);
                return;
            }
            if (delta >= 48)
            {
                if (detentIdx > 0)
                {
                    SnapTo(detentIdx - 1);
                    return;
                }
                if (DismissOnBackdrop && delta >= DismissDragThreshold)
                {
                    Haptics.Trigger(HapticKind.Light);
                    _open.Set(false);
                }
            }
        }
        else if (DismissOnBackdrop && delta >= DismissDragThreshold)
        {
            Haptics.Trigger(HapticKind.Light);
            _open.Set(false);
        }
    }

    private void ClearPanelDragOverrides()
    {
        if (_panelRef.Current is { } panelEl)
        {
            panelEl.SetStyleOverride("transition", null);
            panelEl.SetStyleOverride("transform", null);
        }
    }

    private double[] ResolveStops()
    {
        if (Detents is null || Detents.Length == 0)
        {
            return Array.Empty<double>();
        }
        return Detents
            .Where(d => double.IsFinite(d) && d > 0)
            .Select(d => Math.Clamp(d, 0.15, 0.96))
            .Distinct()
            .OrderBy(d => d)
            .ToArray();
    }
}
